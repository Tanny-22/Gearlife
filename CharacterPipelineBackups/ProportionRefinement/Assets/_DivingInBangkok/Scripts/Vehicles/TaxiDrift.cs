using UnityEngine;

namespace DivingInBangkok
{
    public sealed class TaxiDrift : MonoBehaviour
    {
        [SerializeField] private WheelCollider frontLeft, frontRight, rearLeft, rearRight;
        [SerializeField] private VehiclePhysicsConfig physics;
        [SerializeField] private bool enableDrift = true;
        [SerializeField, Min(0f)] private float entryKph = 24f;
        [SerializeField, Min(0f)] private float exitKph = 16f;
        [SerializeField, Range(0f, 1f)] private float entrySteering = .40f;
        [SerializeField, Range(.1f, 1f)] private float driftGripMultiplier = .42f;
        [SerializeField, Range(0f, 1f)] private float loadTransferInfluence = .24f;
        [SerializeField, Min(.1f)] private float gripLossRate = 8f;
        [SerializeField, Min(.1f)] private float tractionRecoveryRate = 2.2f;
        [SerializeField, Min(0f)] private float counterSteerAssist = 1.4f;
        [SerializeField, Min(0f)] private float skidEffectThreshold = .35f;
        [SerializeField] private Transform leftContact, rightContact;
        [SerializeField] private TrailRenderer leftTrail, rightTrail;
        [SerializeField] private ParticleSystem leftSmoke, rightSmoke;
        [SerializeField] private AudioSource screech;

        private float grip = 1f;
        private float roadGrip = 1f;
        private bool engaged;
        public bool IsDrifting { get; private set; }

        public void Step(float dt, Vector3 localVelocity, float steering, bool handbrake, bool canDrift)
        {
            if (!isActiveAndEnabled) return;
            float speed = localVelocity.z * 3.6f;
            bool leftGrounded = rearLeft.GetGroundHit(out WheelHit left);
            bool rightGrounded = rearRight.GetGroundHit(out WheelHit right);
            if (!enableDrift || !canDrift || !handbrake || speed < exitKph || !leftGrounded || !rightGrounded)
                engaged = false;
            else if (!engaged)
                engaged = speed >= entryKph && Mathf.Abs(steering) >= entrySteering;

            float load = left.force + right.force;
            if (frontLeft.GetGroundHit(out WheelHit frontA)) load += frontA.force;
            if (frontRight.GetGroundHit(out WheelHit frontB)) load += frontB.force;
            float rearShare = load > 0f ? (left.force + right.force) / load : .5f;
            float unloaded = Mathf.Clamp01((.5f - rearShare) * 2f);
            float target = engaged ? driftGripMultiplier * (1f - unloaded * loadTransferInfluence) : 1f;
            bool counterSteering = Mathf.Abs(localVelocity.x) > .5f && steering * localVelocity.x > .1f;
            float rate = engaged ? gripLossRate : tractionRecoveryRate * (counterSteering ? 1f + counterSteerAssist : 1f);
            grip = Mathf.MoveTowards(grip, target, rate * dt);
            ApplyGrip(rearLeft);
            ApplyGrip(rearRight);

            float slip = Mathf.Max(Mathf.Abs(left.sidewaysSlip), Mathf.Abs(right.sidewaysSlip));
            IsDrifting = enableDrift && canDrift && grip < .93f && (leftGrounded || rightGrounded) &&
                Mathf.Abs(localVelocity.x) > .65f && slip >= skidEffectThreshold;
            SetSkid(leftGrounded && IsDrifting, left, leftContact, leftTrail, leftSmoke);
            SetSkid(rightGrounded && IsDrifting, right, rightContact, rightTrail, rightSmoke);
            if (screech)
            {
                screech.volume = IsDrifting ? Mathf.Clamp01(slip) * .35f : 0f;
                if (IsDrifting && !screech.isPlaying) screech.Play();
                else if (!IsDrifting && screech.isPlaying) screech.Stop();
            }
        }

        public void SetRoadGrip(float multiplier)
        {
            roadGrip = multiplier;
            ApplyGrip(rearLeft);
            ApplyGrip(rearRight);
        }

        private void ApplyGrip(WheelCollider wheel)
        {
            WheelFrictionCurve friction = wheel.sidewaysFriction;
            friction.stiffness = physics.lateralGrip * grip * roadGrip;
            wheel.sidewaysFriction = friction;
        }

        private static void SetSkid(bool active, WheelHit hit, Transform contact, TrailRenderer trail, ParticleSystem smoke)
        {
            if (active && !trail.emitting) trail.Clear();
            trail.emitting = active;
            var emission = smoke.emission;
            emission.enabled = active;
            if (active) contact.position = hit.point + hit.normal * .035f;
        }

        private void OnDisable()
        {
            grip = 1f;
            engaged = IsDrifting = false;
            if (physics && rearLeft && rearRight) { ApplyGrip(rearLeft); ApplyGrip(rearRight); }
            if (leftTrail && leftSmoke) SetSkid(false, default, leftContact, leftTrail, leftSmoke);
            if (rightTrail && rightSmoke) SetSkid(false, default, rightContact, rightTrail, rightSmoke);
            if (screech) screech.Stop();
        }
    }
}
