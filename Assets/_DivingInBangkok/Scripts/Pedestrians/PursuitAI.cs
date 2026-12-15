using System.Collections.Generic;
using UnityEngine;

namespace DivingInBangkok
{
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public sealed class PursuitAI : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float topSpeed = 9f;
        [SerializeField, Min(.1f)] private float replanSeconds = .55f;
        private readonly List<Vector3> path = new List<Vector3>();
        private readonly RaycastHit[] hits = new RaycastHit[16];
        private RoadGraph graph;
        private TaxiPowertrain target;
        private Rigidbody body;
        private BoxCollider chassis;
        private float nextPlan, speed, roadOffset;
        private int waypoint;
        public float BlockedSeconds { get; private set; }

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            chassis = GetComponent<BoxCollider>();
        }

        public void Initialize(RoadGraph roads, TaxiPowertrain taxi)
        {
            graph = roads;
            target = taxi;
            roadOffset = .58f;
            if (graph.TrySnap(body.position, body.rotation * Vector3.forward, 3f, 5f, out var spawn))
                roadOffset = body.position.y - spawn.Position.y;
        }

        private void FixedUpdate() => Advance(Time.fixedDeltaTime);

        public void Advance(float deltaTime)
        {
            if (!target || deltaTime <= 0f) return;
            nextPlan -= deltaTime;
            if (nextPlan <= 0f) Plan();
            while (waypoint < path.Count && (path[waypoint] + Vector3.up * roadOffset - body.position).sqrMagnitude < .075f)
                waypoint++;

            float remaining = Vector3.Distance(target.transform.position, body.position);
            if (waypoint >= path.Count || remaining < 4.5f)
            {
                speed = 0f;
                BlockedSeconds = remaining > 10f ? BlockedSeconds + deltaTime : 0f;
                return;
            }

            Vector3 to = path[waypoint] + Vector3.up * roadOffset - body.position;
            Quaternion desire = Quaternion.LookRotation(to.normalized);
            Quaternion rotation = Quaternion.RotateTowards(body.rotation, desire, 190f * deltaTime);
            float gap = Clearance(rotation);
            float travel = Mathf.Max(0f, gap - 1.25f);
            float desiredSpeed = Mathf.Min(topSpeed, Mathf.Sqrt(9f * travel));
            desiredSpeed *= Mathf.Lerp(.12f, 1f, Mathf.InverseLerp(.05f, 1f, Vector3.Dot(rotation * Vector3.forward, to.normalized)));
            speed = Mathf.MoveTowards(speed, desiredSpeed, (desiredSpeed > speed ? 3f : 7f) * deltaTime);
            float step = Mathf.Min(to.magnitude, Mathf.Min(speed * deltaTime, travel));
            Vector3 position = body.position + to.normalized * step;
            // Follow graph elevation instead of locking the spawn world's Y.
            body.MoveRotation(rotation);
            body.MovePosition(position);
            BlockedSeconds = step < .004f ? BlockedSeconds + deltaTime : 0f;
        }

        private void Plan()
        {
            nextPlan = replanSeconds;
            if (!graph.TrySnap(body.position, body.rotation * Vector3.forward, 6f, 5f, out var from) ||
                !graph.TrySnap(target.transform.position, target.transform.forward, 16f, 2f, out var to) ||
                !graph.TryPlanBetween(from, to, path))
            {
                path.Clear();
                return;
            }

            waypoint = 0;
        }

        private float Clearance(Quaternion rotation)
        {
            Vector3 forward = rotation * Vector3.forward;
            Vector3 half = chassis.size * .5f;
            Vector3 nose = body.position + rotation * chassis.center + forward * (half.z - .12f);
            int count = Physics.BoxCastNonAlloc(nose, new Vector3(half.x * .9f, half.y * .82f, .12f),
                forward, hits, rotation, 14f, ~0, QueryTriggerInteraction.Ignore);
            float gap = 14f;
            for (int i = 0; i < count; i++)
                if (hits[i].rigidbody != body) gap = Mathf.Min(gap, hits[i].distance);
            return gap;
        }


    }
}
