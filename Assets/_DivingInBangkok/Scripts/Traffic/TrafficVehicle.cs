using UnityEngine;

namespace DivingInBangkok
{
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public sealed class TrafficVehicle : MonoBehaviour
    {
        [SerializeField] private Rigidbody body;
        [SerializeField] private BoxCollider chassis;
        [SerializeField, Min(.1f)] private float acceleration = 2.3f;
        [SerializeField, Min(.1f)] private float braking = 4.5f;
        [SerializeField, Min(.2f)] private float followGap = 1.7f;
        [SerializeField, Min(1f)] private float detectionRange = 17f;

        private readonly RaycastHit[] hits = new RaycastHit[16];
        private TrafficRoute route;
        private float cruiseSpeed;
        private IntersectionController crossing;
        private float crossingRemaining;

        public float Speed { get; private set; }
        public float Progress { get; private set; }
        public TrafficRoute Route => route;

        public void Initialize(TrafficRoute lane, float progress, float speed)
        {
            ReleaseCrossing();
            route = lane;
            Progress = progress;
            cruiseSpeed = speed;
            Speed = 0f;
            route.GetPose(progress, out Vector3 position, out Quaternion rotation);
            body.position = position;
            body.rotation = rotation;
        }

        private void FixedUpdate() => Advance(Time.fixedDeltaTime);
        private void OnDisable() => ReleaseCrossing();

        public void Advance(float deltaTime)
        {
            if (!route || route.Length <= 0f)
                return;

            route.GetPose(Progress, out Vector3 position, out Quaternion rotation);
            float clearance = Clearance(position, rotation);
            float freeTravel = Mathf.Max(0f, clearance - followGap);
            float targetSpeed = Mathf.Min(cruiseSpeed, Mathf.Sqrt(2f * braking * freeTravel));

            TrafficRoute.SignalStop gate = null;
            float stopDistance = float.PositiveInfinity;
            if (!crossing)
            {
                gate = route.NextStop(Progress, out stopDistance);
                if (gate != null && stopDistance <= detectionRange && !gate.intersection.CanReserve(gate.approach))
                    targetSpeed = Mathf.Min(targetSpeed, Mathf.Sqrt(2f * braking * stopDistance));
            }

            Speed = Mathf.MoveTowards(Speed, targetSpeed, (Speed < targetSpeed ? acceleration : braking) * deltaTime);
            float motion = Mathf.Min(Speed * deltaTime, freeTravel);
            if (gate != null && motion > 0f && motion >= stopDistance)
            {
                if (gate.intersection.TryEnter(this, gate.approach))
                {
                    crossing = gate.intersection;
                    crossingRemaining = stopDistance + gate.CrossingLength;
                }
                else
                {
                    motion = stopDistance;
                }
            }

            Speed = motion / deltaTime;
            Progress = route.AdvanceDistance(Progress + motion);
            route.GetPose(Progress, out position, out rotation);
            body.MovePosition(position);
            body.MoveRotation(rotation);

            if (crossing)
            {
                crossingRemaining -= motion;
                if (crossingRemaining <= 0f)
                    ReleaseCrossing();
            }
        }

        private float Clearance(Vector3 position, Quaternion rotation)
        {
            Vector3 forward = rotation * Vector3.forward;
            Vector3 center = position + rotation * chassis.center;
            Vector3 half = chassis.size * .5f;
            const float probeDepth = .13f;
            Vector3 nose = center + forward * (half.z - probeDepth);
            Vector3 size = new Vector3(half.x * .90f, half.y * .9f, probeDepth);
            float closest = detectionRange;
            int count = Physics.BoxCastNonAlloc(nose, size, forward, hits, rotation, detectionRange,
                ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Rigidbody other = hits[i].rigidbody;
                if (other && other != body &&
                    (other.TryGetComponent<TrafficVehicle>(out _) || other.TryGetComponent<TaxiPowertrain>(out _) ||
                     other.TryGetComponent<PedestrianWalker>(out _) || other.TryGetComponent<PursuitAI>(out _)))
                    closest = Mathf.Min(closest, hits[i].distance);
            }
            return closest;
        }

        private void ReleaseCrossing()
        {
            if (crossing)
                crossing.Leave(this);
            crossing = null;
        }
    }
}
