using UnityEngine;

namespace DivingInBangkok
{
    [CreateAssetMenu(menuName = "Diving in Bangkok/Vehicle Physics Config")]
    public sealed class VehiclePhysicsConfig : ScriptableObject
    {
        [Header("Chassis")]
        [Min(100f)] public float mass = 1380f;
        public Vector3 centerOfMass = new Vector3(0f, -0.30f, 0.05f);
        [Min(0f)] public float linearDamping = 0.10f;
        [Min(0f)] public float angularDamping = 0.65f;
        [Min(0f)] public float airResistance = 0.0015f;

        [Header("Drive and brakes")]
        [Min(0f)] public float driveTorque = 1250f;
        [Min(0f)] public float brakeTorque = 2600f;
        [Min(0f)] public float parkingTorque = 3400f;
        [Min(1f)] public float maxForwardKph = 65f;
        [Min(1f)] public float maxReverseKph = 19f;

        [Header("Steering")]
        [Range(0f, 45f)] public float lowSpeedSteeringAngle = 29f;
        [Range(0f, 45f)] public float highSpeedSteeringAngle = 9f;
        [Min(0f)] public float steeringResponse = 95f;
        [Min(0f)] public float fullSteeringUntilKph = 12f;
        [Min(1f)] public float reducedSteeringAtKph = 45f;
        [Tooltip("Steering keeps narrowing above reducedSteeringAtKph so high speeds stay stable.")]
        [Range(0f, 45f)] public float topSpeedSteeringAngle = 4.5f;
        [Min(1f)] public float topSpeedSteeringAtKph = 140f;

        [Header("Suspension and tires")]
        [Min(0.01f)] public float suspensionTravel = 0.23f;
        [Min(0f)] public float springRate = 38000f;
        [Min(0f)] public float suspensionDamping = 4550f;
        [Range(0f, 1f)] public float suspensionTargetPosition = 0.5f;
        [Min(0f)] public float longitudinalGrip = 1.0f;
        [Min(0f)] public float lateralGrip = 1.25f;

        public float SteeringLimit(float speedKph)
        {
            float reducedAt = Mathf.Max(fullSteeringUntilKph + 1f, reducedSteeringAtKph);
            float blend = Mathf.InverseLerp(fullSteeringUntilKph, reducedAt, speedKph);
            float angle = Mathf.Lerp(lowSpeedSteeringAngle, highSpeedSteeringAngle, blend);
            if (speedKph <= reducedAt) return angle;
            float topAt = Mathf.Max(reducedAt + 1f, topSpeedSteeringAtKph);
            return Mathf.Lerp(angle, Mathf.Min(angle, topSpeedSteeringAngle), Mathf.InverseLerp(reducedAt, topAt, speedKph));
        }

        public void ApplyChassis(Rigidbody body)
        {
            body.mass = mass;
            body.centerOfMass = centerOfMass;
            body.linearDamping = linearDamping;
            body.angularDamping = angularDamping;
        }

        public void ApplyWheel(WheelCollider wheel)
        {
            wheel.suspensionDistance = suspensionTravel;
            JointSpring spring = wheel.suspensionSpring;
            spring.spring = springRate;
            spring.damper = suspensionDamping;
            spring.targetPosition = suspensionTargetPosition;
            wheel.suspensionSpring = spring;

            WheelFrictionCurve forward = wheel.forwardFriction;
            forward.stiffness = longitudinalGrip;
            wheel.forwardFriction = forward;
            WheelFrictionCurve sideways = wheel.sidewaysFriction;
            sideways.stiffness = lateralGrip;
            wheel.sidewaysFriction = sideways;
        }
    }
}
