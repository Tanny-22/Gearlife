using UnityEngine;

namespace DivingInBangkok
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class VehicleDamage : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float minImpactSpeed = 2.5f;
        [SerializeField, Min(0f)] private float damagePerMeterPerSecond = 0.065f;
        [SerializeField, Range(0f, 1f)] private float minimumTorqueFactor = 0.38f;
        [SerializeField, Range(0f, 1f)] private float severeConditionThreshold = 0.30f;

        public float Condition { get; private set; } = 1f;
        public float DriveTorqueFactor => Mathf.Lerp(minimumTorqueFactor, 1f, Condition);
        public bool IsSeverelyDamaged => Condition <= severeConditionThreshold;

        public void RepairAll() => Condition = 1f;

        private void OnCollisionEnter(Collision collision)
        {
            float normalSpeed = 0f;
            Vector3 relativeVelocity = collision.relativeVelocity;
            for (int i = 0; i < collision.contactCount; i++)
            {
                float perpendicularSpeed = Mathf.Abs(Vector3.Dot(relativeVelocity, collision.GetContact(i).normal));
                normalSpeed = Mathf.Max(normalSpeed, perpendicularSpeed);
            }

            if (normalSpeed > minImpactSpeed)
                Condition = Mathf.Clamp01(Condition - (normalSpeed - minImpactSpeed) * damagePerMeterPerSecond);
        }
    }
}
