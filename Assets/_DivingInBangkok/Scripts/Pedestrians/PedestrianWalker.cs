using UnityEngine;

namespace DivingInBangkok
{
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public sealed class PedestrianWalker : MonoBehaviour
    {
        private enum State { Sidewalk, Waiting, Crossing, Recovering }
        [SerializeField] private CrosswalkController crosswalk;
        [SerializeField] private IncidentManager incidents;
        [SerializeField] private Transform nearRouteEnd, farRouteEnd;
        [SerializeField] private bool startFarSide;
        [SerializeField, Min(.1f)] private float walkSpeed = 1.55f;
        [SerializeField, Min(0f)] private float sidewalkRestSeconds = 2.5f;
        [SerializeField, Range(-.5f, .5f)] private float lateralOffset;
        private readonly RaycastHit[] obstacles = new RaycastHit[12];
        private Rigidbody body;
        private CapsuleCollider capsule;
        private State state;
        private bool farSide, leavingCurb;
        private float wait;
        private float blockedTime;
        private bool returningToCurb;

        public bool IsCrossing => state == State.Crossing;
        public bool IsWaiting => state == State.Waiting;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            capsule = GetComponent<CapsuleCollider>();
            farSide = startFarSide;
            wait = sidewalkRestSeconds;
        }

        private void FixedUpdate() => Advance(Time.fixedDeltaTime);

        public void Advance(float seconds)
        {
            if (state == State.Waiting || seconds <= 0f) return;
            if (wait > 0f) { wait -= seconds; return; }
            if (state == State.Recovering)
            {
                body.position = Curb(farSide);
                capsule.enabled = true;
                state = State.Sidewalk;
                leavingCurb = true;
                return;
            }

            bool crossingNow = state == State.Crossing;
            Vector3 target = crossingNow ? Curb(returningToCurb ? farSide : !farSide)
                : leavingCurb ? (farSide ? farRouteEnd.position : nearRouteEnd.position) + crosswalk.transform.right * lateralOffset : Curb(farSide);
            Vector3 to = target - body.position;
            Vector3 flat = Vector3.ProjectOnPlane(to, Vector3.up);
            if (flat.sqrMagnitude > .018f)
            {
                Vector3 direction = flat.normalized;
                if (Blocked(direction))
                {
                    blockedTime += seconds;
                    if (crossingNow && blockedTime >= 2.5f) returningToCurb = true;
                    return;
                }

                blockedTime = 0f;
                body.MovePosition(Vector3.MoveTowards(body.position, target, walkSpeed * seconds));
                body.MoveRotation(Quaternion.LookRotation(direction));
                return;
            }

            if (crossingNow)
            {
                if (!returningToCurb) farSide = !farSide;
                state = State.Sidewalk;
                leavingCurb = true;
            }
            else if (leavingCurb)
            {
                leavingCurb = false;
                wait = sidewalkRestSeconds;
            }
            else
            {
                state = State.Waiting;
                crosswalk.Request(this);
            }
        }

        public void BeginCrossing()
        {
            if (!IsWaiting) return;
            returningToCurb = false;
            blockedTime = 0f;
            state = State.Crossing;
        }

        private Vector3 Curb(bool far) => crosswalk.Curb(far) + crosswalk.transform.right * lateralOffset;

        private bool Blocked(Vector3 direction)
        {
            Vector3 origin = body.position + Vector3.up * .7f;
            int count = Physics.SphereCastNonAlloc(origin, .22f, direction, obstacles, .62f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (obstacles[i].collider != capsule && obstacles[i].rigidbody != body) return true;
            return false;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!incidents || state == State.Recovering || !collision.rigidbody ||
                !collision.rigidbody.TryGetComponent(out TaxiPowertrain taxi) ||
                !incidents.ReportPedestrianImpact(taxi, collision.relativeVelocity.magnitude)) return;

            state = State.Recovering;
            farSide = (Curb(true) - body.position).sqrMagnitude < (Curb(false) - body.position).sqrMagnitude;
            wait = .85f;
            capsule.enabled = false;
            body.MoveRotation(body.rotation * Quaternion.Euler(0f, 0f, 35f));
        }
    }
}
