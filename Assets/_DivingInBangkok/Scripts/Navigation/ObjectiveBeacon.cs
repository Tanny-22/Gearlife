using System.Collections.Generic;
using UnityEngine;

namespace DivingInBangkok
{
    /// <summary>
    /// Draws a parking box with a heading arrow at the current GPS destination
    /// (taxi pickup/drop-off, restaurant/customer). Reads GpsNavigator only.
    /// The box shows where the taxi should stop so the passenger door reaches the waiting point.
    /// It turns green when the taxi is inside the bay and the door is reachable.
    /// </summary>
    public sealed class ObjectiveBeacon : MonoBehaviour
    {
        [SerializeField] private GpsNavigator navigator;
        [SerializeField] private BoxCollider taxiChassis;
        [SerializeField] private Transform passengerDoor;
        [SerializeField] private Material groundMaterial;
        [SerializeField] private Material wallMaterial;
        [SerializeField] private Color pendingColor = new Color(1f, .78f, .18f, 1f);
        [SerializeField] private Color readyColor = new Color(.25f, 1f, .45f, 1f);
        [SerializeField, Min(.05f)] private float lineWidth = .18f;
        [SerializeField, Min(0f)] private float wallHeight = 1.1f;
        [SerializeField, Min(0f)] private float boxMargin = .35f;
        [SerializeField, Min(0f)] private float curbGap = .25f;
        [SerializeField, Range(0f, 1f)] private float groundAlpha = .85f;
        [SerializeField, Range(0f, 1f)] private float wallAlpha = .55f;
        [SerializeField, Min(0f)] private float pulseSpeed = 2.4f;
        [SerializeField, Range(0f, 1f)] private float pulseAmount = .3f;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock block;
        private GameObject visual;
        private MeshRenderer groundRenderer, wallRenderer;
        private Mesh groundMesh, wallMesh;
        private Transform target;
        private MissionTrigger trigger;
        private JobStop jobStop;

        public bool TaxiReady { get; private set; }

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            if (!navigator) navigator = FindFirstObjectByType<GpsNavigator>();
            visual = new GameObject("Parking Box Visual");
            visual.transform.SetParent(transform, false);
            groundRenderer = CreatePart("Ground Box And Arrow", groundMaterial, out groundMesh);
            wallRenderer = CreatePart("Glow Walls", wallMaterial, out wallMesh);
            visual.SetActive(false);
        }

        private MeshRenderer CreatePart(string partName, Material material, out Mesh mesh)
        {
            var go = new GameObject(partName, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(visual.transform, false);
            mesh = new Mesh { name = partName };
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return r;
        }

        private void LateUpdate()
        {
            Transform next = navigator ? navigator.Destination : null;
            if (next && !next.gameObject.activeInHierarchy) next = null;
            if (next != target)
            {
                target = next;
                trigger = target ? target.GetComponent<MissionTrigger>() : null;
                jobStop = target ? target.GetComponent<JobStop>() : null;
                if (target) Place();
            }

            bool show = target;
            if (visual.activeSelf != show) visual.SetActive(show);
            if (!show) { TaxiReady = false; return; }

            TaxiReady = trigger && taxiChassis && passengerDoor &&
                        trigger.ContainsTaxi(taxiChassis) && trigger.CanReachDoor(passengerDoor.position)
                        || jobStop && taxiChassis && jobStop.Contains(taxiChassis.transform.position);
            float pulse = TaxiReady ? 1f : 1f - pulseAmount * .5f * (1f + Mathf.Sin(Time.time * pulseSpeed));
            Color c = TaxiReady ? readyColor : pendingColor;
            Apply(groundRenderer, c, groundAlpha * pulse);
            Apply(wallRenderer, c, wallAlpha * pulse);
        }

        private void Apply(Renderer r, Color c, float alpha)
        {
            c.a = alpha;
            block.SetColor(BaseColor, c);
            r.SetPropertyBlock(block);
        }

        private void Place()
        {
            // Defaults when the stop has no curb bay: a car-sized box at the stop, facing its forward.
            Vector3 center = target.position;
            Vector3 forward = Vector3.ProjectOnPlane(target.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < .01f) forward = Vector3.forward;
            Vector2 carHalf = taxiChassis ? new Vector2(taxiChassis.size.x, taxiChassis.size.z) * .5f : new Vector2(.95f, 2.15f);
            Vector2 half = carHalf + Vector2.one * boxMargin;

            BoxCollider zone = trigger && trigger.Curb ? trigger.Curb.Zone : null;
            if (zone)
            {
                Transform z = zone.transform;
                Vector3 bayHalf = Vector3.Scale(zone.size, z.lossyScale) * .5f;
                bool longX = bayHalf.x >= bayHalf.z;
                Vector3 alongAxis = Vector3.ProjectOnPlane(longX ? z.right : z.forward, Vector3.up).normalized;
                Vector3 acrossAxis = Vector3.Cross(Vector3.up, alongAxis);
                float alongHalf = longX ? bayHalf.x : bayHalf.z;
                float acrossHalf = longX ? bayHalf.z : bayHalf.x;
                Vector3 bayCenter = z.TransformPoint(zone.center);

                Vector3 anchor = trigger.PassengerAnchor ? trigger.PassengerAnchor.position : bayCenter + acrossAxis;
                Vector3 toAnchor = anchor - bayCenter;
                float anchorAcross = Vector3.Dot(toAnchor, acrossAxis);
                float anchorAlong = Vector3.Dot(toAnchor, alongAxis);

                // Door side (left/right of the taxi) must face the waiting passenger.
                float doorSide = 1f, doorBack = .75f;
                if (taxiChassis && passengerDoor)
                {
                    Vector3 local = taxiChassis.transform.InverseTransformPoint(passengerDoor.position) - taxiChassis.center;
                    doorSide = local.x >= 0f ? 1f : -1f;
                    doorBack = -local.z;
                }
                // Heading +along puts the taxi's right side on +across (Cross(up, along) = across).
                float side = anchorAcross >= 0f ? 1f : -1f;
                float sign = side * doorSide;
                forward = alongAxis * sign;

                // Slide the box so the door lines up with the passenger, but keep the car inside the bay.
                float limit = Mathf.Max(0f, alongHalf - carHalf.y - .1f);
                float carAlong = Mathf.Clamp(anchorAlong + sign * doorBack, -limit, limit);
                float carAcross = side * Mathf.Max(0f, acrossHalf - carHalf.x - curbGap);
                center = bayCenter + alongAxis * carAlong + acrossAxis * carAcross;
                half.x = Mathf.Min(half.x, acrossHalf);
                half.y = Mathf.Min(half.y, alongHalf);
            }

            center.y = GroundHeight(center) + .04f;
            transform.SetPositionAndRotation(center, Quaternion.LookRotation(forward, Vector3.up));
            BuildGround(half);
            BuildWalls(half);
        }

        private static float GroundHeight(Vector3 around)
        {
            float best = around.y - 1f;
            bool found = false;
            foreach (RaycastHit hit in Physics.RaycastAll(around + Vector3.up * 2.5f, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.rigidbody) continue;
                if (!found || hit.point.y > best) { best = hit.point.y; found = true; }
            }
            return found ? best : around.y - .3f;
        }

        private void BuildGround(Vector2 half)
        {
            var v = new List<Vector3>();
            var t = new List<int>();
            float w = lineWidth;
            // Box outline: four flat strips.
            AddQuad(v, t, new Vector3(-half.x, 0, -half.y), new Vector3(half.x, 0, -half.y), new Vector3(half.x, 0, -half.y + w), new Vector3(-half.x, 0, -half.y + w));
            AddQuad(v, t, new Vector3(-half.x, 0, half.y - w), new Vector3(half.x, 0, half.y - w), new Vector3(half.x, 0, half.y), new Vector3(-half.x, 0, half.y));
            AddQuad(v, t, new Vector3(-half.x, 0, -half.y + w), new Vector3(-half.x + w, 0, -half.y + w), new Vector3(-half.x + w, 0, half.y - w), new Vector3(-half.x, 0, half.y - w));
            AddQuad(v, t, new Vector3(half.x - w, 0, -half.y + w), new Vector3(half.x, 0, -half.y + w), new Vector3(half.x, 0, half.y - w), new Vector3(half.x - w, 0, half.y - w));

            // Arrow pointing the way the taxi should face when parked.
            float aw = Mathf.Min(half.x * .55f, .55f), headW = Mathf.Min(half.x * .85f, 1f);
            float tail = -half.y * .55f, neck = half.y * .15f, tip = half.y * .7f;
            AddQuad(v, t, new Vector3(-aw * .5f, .01f, tail), new Vector3(aw * .5f, .01f, tail), new Vector3(aw * .5f, .01f, neck), new Vector3(-aw * .5f, .01f, neck));
            int b = v.Count;
            v.Add(new Vector3(-headW, .01f, neck)); v.Add(new Vector3(0f, .01f, tip)); v.Add(new Vector3(headW, .01f, neck));
            t.Add(b); t.Add(b + 1); t.Add(b + 2);

            groundMesh.Clear();
            groundMesh.SetVertices(v);
            groundMesh.SetTriangles(t, 0);
            groundMesh.uv = new Vector2[v.Count];
            groundMesh.RecalculateBounds();
        }

        private void BuildWalls(Vector2 half)
        {
            var v = new List<Vector3>();
            var t = new List<int>();
            var uv = new List<Vector2>();
            Vector3[] corners =
            {
                new Vector3(-half.x, 0, -half.y), new Vector3(half.x, 0, -half.y),
                new Vector3(half.x, 0, half.y), new Vector3(-half.x, 0, half.y)
            };
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = corners[i], b = corners[(i + 1) % 4];
                int s = v.Count;
                v.Add(a); v.Add(b); v.Add(b + Vector3.up * wallHeight); v.Add(a + Vector3.up * wallHeight);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(1, 0)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(0, 1));
                t.Add(s); t.Add(s + 2); t.Add(s + 1); t.Add(s); t.Add(s + 3); t.Add(s + 2);
            }
            wallMesh.Clear();
            wallMesh.SetVertices(v);
            wallMesh.SetUVs(0, uv);
            wallMesh.SetTriangles(t, 0);
            wallMesh.RecalculateBounds();
        }

        private static void AddQuad(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int s = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            t.Add(s); t.Add(s + 2); t.Add(s + 1); t.Add(s); t.Add(s + 3); t.Add(s + 2);
        }
    }
}
