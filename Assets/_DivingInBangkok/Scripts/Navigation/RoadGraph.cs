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

        [SerializeField] private Node[] nodes;
        [SerializeField] private Stop[] stops;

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

        private void Awake()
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


    }
}
