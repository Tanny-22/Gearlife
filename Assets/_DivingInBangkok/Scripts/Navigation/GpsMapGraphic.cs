using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DivingInBangkok
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GpsMapGraphic : MaskableGraphic
    {
        [SerializeField] private Color roadColor = new Color(.28f, .35f, .44f);
        [SerializeField] private Color routeColor = new Color(.22f, .69f, 1f);
        [SerializeField] private Color carColor = Color.white;
        [SerializeField] private Color destinationColor = new Color(1f, .77f, .26f);
        [SerializeField, Min(10f), Tooltip("ระยะมองข้างหน้าน้อยสุด (เมตร) ตอนจุดเลี้ยวอยู่ใกล้")] private float forwardViewMeters = 65f;
        [Header("ซูมอัตโนมัติ")]
        [SerializeField, Tooltip("ซูมออกให้เห็นจุดเลี้ยวถัดไป")] private bool autoZoom = true;
        [SerializeField, Min(10f), Tooltip("ซูมออกได้ไกลสุด (เมตรข้างหน้า)")] private float maxViewMeters = 260f;
        [SerializeField, Min(1f), Tooltip("ความเร็วการซูม")] private float zoomSpeed = 2.5f;
        private float viewMeters = -1f, targetView;
        [SerializeField, Range(.15f,.45f)] private float vehicleAnchor = .25f;
        [SerializeField, Range(.65f,1f)] private float verticalScale = .88f;
        [SerializeField, Min(1f)] private float roadWidth = 3f;
        [SerializeField, Min(1f)] private float routeWidth = 6f;
        [SerializeField, Min(1f)] private float carSize = 9f;

        private IReadOnlyList<RoadGraph.Edge> roads;
        private IReadOnlyList<Vector3> route;
        private Vector3 car;
        private Vector3 target;
        private float heading;
        private bool hasTarget;

        public void SetRoads(IReadOnlyList<RoadGraph.Edge> graph)
        {
            roads = graph;
            SetVerticesDirty();
        }

        public void SetRoute(IReadOnlyList<Vector3> path, bool destinationVisible, Vector3 destination)
        {
            route = path;
            target = destination;
            hasTarget = destinationVisible;
            SetVerticesDirty();
        }

        /// <summary>บอกระยะถึงจุดเลี้ยวถัดไป (หรือถึงปลายทาง) จอจะซูมให้เห็นจุดนั้น ค่าติดลบ = ไม่มี</summary>
        public void SetLookAhead(float meters)
        {
            targetView = !autoZoom || meters < 0f ? forwardViewMeters
                : Mathf.Clamp(meters * 1.25f + 15f, forwardViewMeters, Mathf.Max(forwardViewMeters, maxViewMeters));
            if (viewMeters < 0f) viewMeters = targetView;
        }

        private void Update()
        {
            if (viewMeters < 0f) { viewMeters = forwardViewMeters; targetView = forwardViewMeters; }
            if (Mathf.Abs(viewMeters - targetView) < .5f) return;
            viewMeters = Mathf.Lerp(viewMeters, targetView, 1f - Mathf.Exp(-zoomSpeed * Time.unscaledDeltaTime));
            SetVerticesDirty();
        }

        public void SetVehicle(Vector3 location, float degrees)
        {
            if ((car - location).sqrMagnitude < .0004f && Mathf.Abs(Mathf.DeltaAngle(heading, degrees)) < .2f)
                return;

            car = location;
            heading = degrees;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (roads == null || roads.Count == 0) return;

            Rect rect = rectTransform.rect;
            Vector2 here = new Vector2(rect.center.x, Mathf.Lerp(rect.yMin, rect.yMax, vehicleAnchor));
            float radians = heading * Mathf.Deg2Rad;
            Vector2 forward = new Vector2(Mathf.Sin(radians), Mathf.Cos(radians));
            Vector2 right = new Vector2(forward.y, -forward.x);
            float vertical = (rect.yMax - here.y) / (viewMeters > 0f ? viewMeters : forwardViewMeters);
            Vector2 scale = new Vector2(vertical / verticalScale, vertical);

            foreach (RoadGraph.Edge edge in roads)
                DrawPath(mesh, edge.Points, rect, scale, here, right, forward, roadWidth, roadColor);
            if (route != null)
                DrawPath(mesh, route, rect, scale, here, right, forward, routeWidth, routeColor);

            if (hasTarget)
            {
                Vector2 goal = Project(target, scale, here, right, forward);
                if (rect.Contains(goal))
                    AddQuad(mesh, goal + Vector2.up * 7f, goal + Vector2.right * 7f,
                        goal + Vector2.down * 7f, goal + Vector2.left * 7f, destinationColor);
            }

            AddQuad(mesh, here + Vector2.up * carSize * 1.5f, here + new Vector2(carSize, -carSize),
                here + Vector2.down * carSize * .55f, here + new Vector2(-carSize, -carSize), carColor);
        }

        private Vector2 Project(Vector3 world, Vector2 scale, Vector2 anchor, Vector2 right, Vector2 forward)
        {
            Vector2 relative = Planar(world - car);
            return anchor + Vector2.Scale(new Vector2(Vector2.Dot(relative, right), Vector2.Dot(relative, forward)), scale);
        }

        private void DrawPath(VertexHelper mesh, IReadOnlyList<Vector3> points, Rect rect, Vector2 scale,
            Vector2 anchor, Vector2 right, Vector2 forward, float width, Color tint)
        {
            for (int i = 1; i < points.Count; i++)
            {
                Vector2 a = Project(points[i - 1], scale, anchor, right, forward);
                Vector2 b = Project(points[i], scale, anchor, right, forward);
                if (Mathf.Max(a.x, b.x) < rect.xMin || Mathf.Min(a.x, b.x) > rect.xMax ||
                    Mathf.Max(a.y, b.y) < rect.yMin || Mathf.Min(a.y, b.y) > rect.yMax) continue;
                Vector2 delta = b - a;
                if (delta.sqrMagnitude < .001f) continue;
                Vector2 side = new Vector2(-delta.y, delta.x).normalized * (width * .5f);
                AddQuad(mesh, a + side, b + side, b - side, a - side, tint);
            }
        }

        private static void AddQuad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color tint)
        {
            int i = mesh.currentVertCount;
            mesh.AddVert(a, tint, Vector2.zero);
            mesh.AddVert(b, tint, Vector2.zero);
            mesh.AddVert(c, tint, Vector2.zero);
            mesh.AddVert(d, tint, Vector2.zero);
            mesh.AddTriangle(i, i + 1, i + 2);
            mesh.AddTriangle(i, i + 2, i + 3);
        }

        private static Vector2 Planar(Vector3 p) => new Vector2(p.x, p.z);
    }
}
