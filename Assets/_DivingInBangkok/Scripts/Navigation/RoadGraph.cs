using System;
using System.Collections.Generic;
using UnityEngine;

namespace DivingInBangkok
{
    public sealed class RoadGraph : MonoBehaviour
    {
        public enum Turn { None, Left, Right }

        [Serializable] private sealed class Node
        {
            public Transform point;
            public Link[] exits;
        }

        [Serializable] private sealed class Link
        {
            public Transform destination;
            public Transform[] via;
            public Turn turn;
            public string roadName;
        }

        [Serializable] private sealed class Stop
        {
            public Transform missionPoint;
            public Transform lanePoint;
        }

        public sealed class Edge
        {
            public int From;
            public int To;
            public Vector3[] Points;
            public float[] Distance;
            public float Length => Distance[Distance.Length - 1];
            public Turn Maneuver;
            public string RoadName;
            /// <summary>เส้นเดียวกันแต่วิ่งสวนทาง (มีเฉพาะแผนที่ที่สร้างจากถนน CityKit)</summary>
            public Edge Twin;
            public int Id;
        }

        public readonly struct RoadSnap
        {
            public readonly Edge Edge;
            public readonly int Segment;
            public readonly Vector3 Position;
            public readonly float Distance;

            public RoadSnap(Edge edge, int segment, Vector3 position, float distance)
            {
                Edge = edge;
                Segment = segment;
                Position = position;
                Distance = distance;
            }
        }

        [Header("สร้างแผนที่ถนนอัตโนมัติจาก CityRoadBuilder (ใส่ไว้ = ไม่ใช้ nodes/stops ด้านล่าง)")]
        [SerializeField, Tooltip("ถนนของเมือง CityKit เว้นว่าง = ใช้ข้อมูลแบบเดิม (nodes/stops)")] private CityRoadBuilder roadSource;
        [SerializeField, Range(15f, 80f), Tooltip("เลี้ยวเกินกี่องศาถึงนับเป็นเลี้ยวซ้าย/ขวาใน GPS")] private float turnAngle = 35f;
        [SerializeField, Min(5f), Tooltip("จุดหมายอยู่ห่างถนนได้ไกลสุดกี่เมตร")] private float pointSnapDistance = 40f;
        [SerializeField, Tooltip("ให้ GPS พากลับรถที่ทางแยกได้ (ปิด = ห้าม ยกเว้นถนนตัน)")] private bool allowJunctionUTurns;
        [SerializeField, Min(1f), Tooltip("ทางแยกที่รัศมีเท่านี้ขึ้นไปนับเป็นวงเวียน (วนกลับได้)")] private float roundaboutRadius = 15f;

        [Header("ข้อมูลแบบเดิม (ใช้เมื่อไม่ได้ใส่ roadSource)")]
        [SerializeField] private Node[] nodes;
        [SerializeField] private Stop[] stops;

        private int[] degree;
        private bool[] roundabout; // วงเวียน: วนกลับได้
        private Edge[][] outgoing;
        private Vector3[] positions;
        private readonly List<Edge> edges = new List<Edge>();
        private readonly Dictionary<Transform, int> stopNodes = new Dictionary<Transform, int>();
        private readonly List<Edge> reversed = new List<Edge>();
        private float[] costs;
        private Edge[] previous;
        private int[] parents;
        private bool[] visited;

        public IReadOnlyList<Edge> Edges => edges;

        public bool Generated => roadSource;
        public int NodeCount => positions != null ? positions.Length : 0;

        private void Awake()
        {
            if (roadSource) BuildFromRoads();
            else BuildLegacy();
        }

        // ---------- สร้างจากถนน CityKit: ทางแยก = จุด, ถนนแต่ละเส้น = ทางไป+ทางกลับ ----------
        private void BuildFromRoads()
        {
            Transform root = roadSource.transform;
            var nodeList = new List<Vector3>();
            var lists = new List<List<Edge>>();
            int NodeAt(Vector3 world)
            {
                for (int i = 0; i < nodeList.Count; i++)
                {
                    Vector3 d = nodeList[i] - world;
                    if (d.x * d.x + d.z * d.z < 9f && Mathf.Abs(d.y) < 2f) return i;
                }
                nodeList.Add(world);
                lists.Add(new List<Edge>());
                return nodeList.Count - 1;
            }

            float lift = roadSource.roadHeight;
            var circles = new List<int>();
            foreach (var j in roadSource.junctions)
            {
                int node = NodeAt(root.TransformPoint(j.position) + Vector3.up * lift);
                if (j.radius >= roundaboutRadius) circles.Add(node);
            }

            foreach (var road in roadSource.roads)
            {
                if (road == null || road.points == null || road.points.Length < 2) continue;
                var pts = new List<Vector3>(road.points.Length);
                foreach (var p in road.points) pts.Add(root.TransformPoint(p) + Vector3.up * lift);
                int a = NodeAt(pts[0]);
                int b = NodeAt(pts[pts.Count - 1]);
                pts[0] = nodeList[a];
                pts[pts.Count - 1] = nodeList[b];
                if (a == b && pts.Count < 3) continue;
                string label = road.label != null && road.label.StartsWith("Road_") ? "" : road.label;
                var forward = MakeEdge(a, b, pts, label);
                pts.Reverse();
                var backward = MakeEdge(b, a, pts, label);
                forward.Twin = backward;
                backward.Twin = forward;
                lists[a].Add(forward);
                lists[b].Add(backward);
                edges.Add(forward);
                edges.Add(backward);
            }

            int n = nodeList.Count;
            positions = nodeList.ToArray();
            outgoing = new Edge[n][];
            degree = new int[n];
            roundabout = new bool[n];
            foreach (int c in circles) roundabout[c] = true;
            for (int i = 0; i < n; i++) { outgoing[i] = lists[i].ToArray(); degree[i] = outgoing[i].Length; }
            costs = new float[n];
            previous = new Edge[n];
            parents = new int[n];
            visited = new bool[n];
        }

        private static Edge MakeEdge(int from, int to, List<Vector3> points, string roadName)
        {
            var array = points.ToArray();
            var accumulated = new float[array.Length];
            for (int k = 1; k < array.Length; k++)
                accumulated[k] = accumulated[k - 1] + Vector3.Distance(array[k - 1], array[k]);
            return new Edge { From = from, To = to, Points = array, Distance = accumulated, RoadName = roadName };
        }

        private void BuildLegacy()
        {
            var indices = new Dictionary<Transform, int>(nodes.Length);
            outgoing = new Edge[nodes.Length][];
            positions = new Vector3[nodes.Length];
            costs = new float[nodes.Length];
            previous = new Edge[nodes.Length];
            parents = new int[nodes.Length];
            visited = new bool[nodes.Length];
            for (int i = 0; i < nodes.Length; i++)
            {
                indices.Add(nodes[i].point, i);
                positions[i] = nodes[i].point.position;
            }

            for (int i = 0; i < nodes.Length; i++)
            {
                Link[] links = nodes[i].exits;
                outgoing[i] = new Edge[links.Length];
                for (int j = 0; j < links.Length; j++)
                {
                    Link link = links[j];
                    int to = indices[link.destination];
                    Vector3[] points = new Vector3[link.via.Length + 2];
                    points[0] = positions[i];
                    for (int k = 0; k < link.via.Length; k++)
                        points[k + 1] = link.via[k].position;
                    points[points.Length - 1] = positions[to];
                    float[] accumulated = new float[points.Length];
                    for (int k = 1; k < points.Length; k++)
                        accumulated[k] = accumulated[k - 1] + Vector3.Distance(points[k - 1], points[k]);

                    var edge = new Edge { From = i, To = to, Points = points, Distance = accumulated, Maneuver = link.turn, RoadName = link.roadName };
                    outgoing[i][j] = edge;
                    edges.Add(edge);
                }
            }

            foreach (Stop stop in stops)
                stopNodes.Add(stop.missionPoint, indices[stop.lanePoint]);
        }

        public bool TrySnap(Vector3 world, Vector3 forward, float maxDistance, float wrongHeadingCost, out RoadSnap snap, Edge preferred = null, float holdBias = 0f)
        {
            // Keep world elevation so stacked roads remain separate.
            forward = forward.normalized;
            snap = default;
            float score = float.PositiveInfinity;
            foreach (Edge edge in edges)
            for (int i = 0; i < edge.Points.Length - 1; i++)
            {
                Vector3 start = edge.Points[i];
                Vector3 delta = edge.Points[i + 1] - start;
                if (delta.sqrMagnitude < .0001f) continue;
                float along = Mathf.Clamp01(Vector3.Dot(world - start, delta) / delta.sqrMagnitude);
                Vector3 projected = start + delta * along;
                float distance = Vector3.Distance(world, projected);
                if (distance > maxDistance) continue;

                float candidate = distance + (1f - Vector3.Dot(forward, delta.normalized)) * wrongHeadingCost;
                if (edge == preferred && along > .02f && along < .98f) candidate -= holdBias;
                if (candidate >= score) continue;
                score = candidate;
                snap = new RoadSnap(edge, i, projected, edge.Distance[i] + delta.magnitude * along);
            }

            return snap.Edge != null;
        }

        public bool TryGetDestination(Transform target, out int node, out Vector3 world)
        {
            if (target && stopNodes.TryGetValue(target, out node))
            {
                world = positions[node];
                return true;
            }

            node = -1;
            world = default;
            return false;
        }

        public bool TryPlan(RoadSnap from, int goal, List<Vector3> path,
            out Turn turn, out float turnMeters, out float remaining)
        {
            path.Clear();
            turn = from.Edge.Maneuver;
            turnMeters = 0f;
            remaining = from.Edge.Length - from.Distance;
            int start = from.Edge.To;

            Array.Fill(costs, float.PositiveInfinity);
            Array.Clear(visited, 0, visited.Length);
            costs[start] = 0f;
            for (int count = 0; count < costs.Length; count++)
            {
                int current = -1;
                float best = float.PositiveInfinity;
                for (int i = 0; i < costs.Length; i++)
                    if (!visited[i] && costs[i] < best) { best = costs[i]; current = i; }
                if (current < 0 || current == goal) break;

                visited[current] = true;
                foreach (Edge edge in outgoing[current])
                {
                    float candidate = best + edge.Length;
                    if (candidate >= costs[edge.To]) continue;
                    costs[edge.To] = candidate;
                    previous[edge.To] = edge;
                    parents[edge.To] = current;
                }
            }

            if (float.IsPositiveInfinity(costs[goal])) return false;

            path.Add(from.Position);
            for (int i = from.Segment + 1; i < from.Edge.Points.Length; i++)
                path.Add(from.Edge.Points[i]);

            reversed.Clear();
            for (int node = goal; node != start; node = parents[node])
                reversed.Add(previous[node]);

            for (int i = reversed.Count - 1; i >= 0; i--)
            {
                Edge edge = reversed[i];
                if (turn == Turn.None && edge.Maneuver != Turn.None)
                {
                    turn = edge.Maneuver;
                    turnMeters = remaining;
                }

                for (int k = 1; k < edge.Points.Length; k++)
                    path.Add(edge.Points[k]);
                remaining += edge.Length;
            }
            return true;
        }

        public bool TryMeasureRoute(Transform from, Transform to, List<Vector3> scratch, out float meters)
        {
            meters = float.PositiveInfinity;
            if (from == to || !TryGetDestination(from, out int start, out _) ||
                !TryGetDestination(to, out int goal, out _)) return false;
            foreach (var edge in outgoing[start])
                if (TryPlan(new RoadSnap(edge, 0, edge.Points[0], 0f), goal, scratch, out _, out _, out float total))
                    meters = Mathf.Min(meters, total);
            return !float.IsPositiveInfinity(meters);
        }

        public bool TryPlanBetween(RoadSnap from, RoadSnap target, List<Vector3> path)
        {
            if (from.Edge == target.Edge && from.Distance <= target.Distance)
            {
                path.Clear();
                path.Add(from.Position);
                for (int i = from.Segment + 1; i <= target.Segment; i++) path.Add(from.Edge.Points[i]);
            }
            else
            {
                if (!TryPlan(from, target.Edge.From, path, out _, out _, out _)) return false;
                for (int i = 1; i <= target.Segment; i++) path.Add(target.Edge.Points[i]);
            }
            path.Add(target.Position);
            return true;
        }

        // ---------- นำทางไปตำแหน่งใดก็ได้ (จุดรับส่งที่ไม่ได้ลงทะเบียนเป็น stop) ----------

        /// <summary>เกาะถนนที่ใกล้สุดโดยไม่สนทิศ</summary>
        public bool TrySnapPoint(Vector3 world, out RoadSnap snap) =>
            TrySnap(world, Vector3.forward, pointSnapDistance, 0f, out snap);

        private static RoadSnap Mirror(RoadSnap snap)
        {
            Edge twin = snap.Edge.Twin;
            float distance = twin.Length - snap.Distance;
            int segment = 0;
            while (segment < twin.Points.Length - 2 && twin.Distance[segment + 1] < distance) segment++;
            return new RoadSnap(twin, segment, snap.Position, distance);
        }

        // ---------- ค้นเส้นทางแบบนับทีละเส้นถนน: ห้ามกลับรถที่ทางแยก (ยกเว้นถนนตัน) ----------

        private float[] edgeCost;
        private int[] edgePrev;
        private bool[] edgeDone;
        private readonly List<Edge> chain = new List<Edge>();

        /// <summary>จากเส้น a เลี้ยวเข้าเส้น b ได้ไหม (ห้ามกลับรถ ยกเว้นทางตัน)</summary>
        private bool AllowedTurn(Edge a, Edge b) =>
            b.From == a.To && (b != a.Twin || allowJunctionUTurns || degree == null || degree[a.To] <= 1 || roundabout[a.To]);

        private void EnsureEdgeIds()
        {
            if (edgeCost != null && edgeCost.Length == edges.Count) return;
            for (int i = 0; i < edges.Count; i++) edges[i].Id = i;
            edgeCost = new float[edges.Count];
            edgePrev = new int[edges.Count];
            edgeDone = new bool[edges.Count];
        }

        private void RunEdges(RoadSnap from)
        {
            EnsureEdgeIds();
            Array.Fill(edgeCost, float.PositiveInfinity);
            Array.Fill(edgePrev, -1);
            Array.Clear(edgeDone, 0, edgeDone.Length);
            edgeCost[from.Edge.Id] = from.Edge.Length - from.Distance;
            for (int count = 0; count < edgeCost.Length; count++)
            {
                int current = -1;
                float best = float.PositiveInfinity;
                for (int i = 0; i < edgeCost.Length; i++)
                    if (!edgeDone[i] && edgeCost[i] < best) { best = edgeCost[i]; current = i; }
                if (current < 0) break;
                edgeDone[current] = true;
                Edge e = edges[current];
                foreach (Edge next in outgoing[e.To])
                {
                    if (!AllowedTurn(e, next)) continue;
                    float candidate = best + next.Length;
                    if (candidate >= edgeCost[next.Id]) continue;
                    edgeCost[next.Id] = candidate;
                    edgePrev[next.Id] = current;
                }
            }
        }

        /// <summary>ระยะจากรถถึงจุดหมายบนเส้น goal (ต้อง RunEdges ก่อน) via = เส้นก่อนหน้าเข้าเส้น goal</summary>
        private float CostTo(RoadSnap from, RoadSnap goal, out int via)
        {
            via = -1;
            if (goal.Edge == from.Edge && goal.Distance >= from.Distance) return goal.Distance - from.Distance;
            float best = float.PositiveInfinity;
            foreach (Edge e in edges)
            {
                if (e.To != goal.Edge.From || !AllowedTurn(e, goal.Edge)) continue;
                float c = edgeCost[e.Id] + goal.Distance;
                if (c < best) { best = c; via = e.Id; }
            }
            return best;
        }

        /// <summary>ผู้สมัครปลายทาง: เส้นทางที่วิ่งทิศเดียวกับ approach (จอดฝั่งซ้ายของจุด) ถ้าไม่ระบุทิศ ใช้ได้ทั้งสองทิศ</summary>
        private int GoalOptions(RoadSnap goal, Vector3? approach, RoadSnap[] buffer)
        {
            int n = 0;
            foreach (var g in goal.Edge.Twin != null ? new[] { goal, Mirror(goal) } : new[] { goal })
            {
                if (approach.HasValue)
                {
                    Vector3 dir = g.Edge.Points[Mathf.Min(g.Segment + 1, g.Edge.Points.Length - 1)] - g.Edge.Points[g.Segment];
                    dir.y = 0f;
                    Vector3 want = approach.Value; want.y = 0f;
                    if (Vector3.Dot(dir, want) <= 0f) continue;
                }
                buffer[n++] = g;
            }
            if (n == 0) buffer[n++] = goal; // กันพลาด: ทิศไม่ตรงทั้งคู่
            return n;
        }

        private readonly RoadSnap[] goalBuffer = new RoadSnap[2];

        /// <summary>วางเส้นทางจากตำแหน่งรถไปยังจุดใดก็ได้ใกล้ถนน approach = ทิศที่รถควรวิ่งตอนถึง (ให้จุดอยู่ฝั่งซ้าย)</summary>
        public bool TryPlanToPoint(RoadSnap from, Vector3 target, List<Vector3> path,
            out Turn turn, out float turnMeters, out float remaining, Vector3? approach = null)
        {
            path.Clear();
            turn = Turn.None;
            turnMeters = 0f;
            remaining = float.PositiveInfinity;
            if (from.Edge == null || outgoing == null || !TrySnapPoint(target, out RoadSnap goal)) return false;

            RunEdges(from);
            RoadSnap best = default;
            int bestVia = -1;
            int count = GoalOptions(goal, approach, goalBuffer);
            for (int i = 0; i < count; i++)
            {
                float c = CostTo(from, goalBuffer[i], out int via);
                if (c < remaining) { remaining = c; best = goalBuffer[i]; bestVia = via; }
            }
            if (float.IsPositiveInfinity(remaining)) return false;

            path.Add(from.Position);
            if (bestVia < 0)
            {
                for (int i = from.Segment + 1; i <= best.Segment; i++) path.Add(from.Edge.Points[i]);
                path.Add(best.Position);
                return true;
            }

            chain.Clear();
            for (int id = bestVia; id >= 0; id = edgePrev[id]) chain.Add(edges[id]);
            chain.Reverse(); // chain[0] = เส้นที่รถอยู่
            chain.Add(best.Edge);

            for (int i = from.Segment + 1; i < from.Edge.Points.Length; i++) path.Add(from.Edge.Points[i]);
            float travelled = from.Edge.Length - from.Distance;
            for (int i = 1; i < chain.Count; i++)
            {
                if (turn == Turn.None)
                {
                    Turn step = ManeuverBetween(chain[i - 1], chain[i]);
                    if (step != Turn.None) { turn = step; turnMeters = travelled; }
                }
                if (i < chain.Count - 1)
                {
                    for (int k = 1; k < chain[i].Points.Length; k++) path.Add(chain[i].Points[k]);
                    travelled += chain[i].Length;
                }
            }
            for (int k = 1; k <= best.Segment; k++) path.Add(best.Edge.Points[k]);
            path.Add(best.Position);
            return true;
        }

        /// <summary>เกาะถนนโดยดูทิศรถ (ถ้าไม่มีทิศ = ไม่สนทิศ)</summary>
        private bool TrySnapHeading(Vector3 world, Vector3? forward, out RoadSnap snap) =>
            forward.HasValue ? TrySnap(world, forward.Value, pointSnapDistance, 20f, out snap) : TrySnapPoint(world, out snap);

        /// <summary>ระยะทางตามถนนระหว่างสองจุด (เมตร) ตามกติกาเดียวกับ GPS: ออกตามทิศ fromForward, ถึงฝั่งตาม toForward, ห้ามกลับรถที่แยก</summary>
        public bool TryMeasure(Vector3 from, Vector3? fromForward, Vector3 to, Vector3? toForward, out float meters)
        {
            meters = float.PositiveInfinity;
            if (outgoing == null || !TrySnapHeading(from, fromForward, out RoadSnap start) || !TrySnapPoint(to, out RoadSnap goal)) return false;
            var starts = fromForward.HasValue || start.Edge.Twin == null ? new[] { start } : new[] { start, Mirror(start) };
            var goals = new RoadSnap[2];
            int count = GoalOptions(goal, toForward, goals);
            foreach (var s in starts)
            {
                RunEdges(s);
                for (int i = 0; i < count; i++) meters = Mathf.Min(meters, CostTo(s, goals[i], out _));
            }
            return !float.IsPositiveInfinity(meters);
        }

        private Turn ManeuverBetween(Edge from, Edge to)
        {
            if (!Generated) return to.Maneuver;
            if (from == to || degree == null || degree[from.To] <= 2) return Turn.None;
            Vector3 a = Heading(from, false), b = Heading(to, true);
            float angle = Vector3.SignedAngle(a, b, Vector3.up);
            if (Mathf.Abs(angle) < turnAngle) return Turn.None;
            return angle > 0f ? Turn.Right : Turn.Left;
        }

        private static Vector3 Heading(Edge edge, bool atStart)
        {
            // ดูทิศถนนช่วง ~10 เมตรจากทางแยก
            Vector3[] p = edge.Points;
            Vector3 joint = atStart ? p[0] : p[p.Length - 1];
            Vector3 far = joint;
            for (int i = 1; i < p.Length; i++)
            {
                far = atStart ? p[i] : p[p.Length - 1 - i];
                if ((far - joint).sqrMagnitude > 100f) break;
            }
            Vector3 d = atStart ? far - joint : joint - far;
            d.y = 0f;
            return d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.forward;
        }


    }
}
