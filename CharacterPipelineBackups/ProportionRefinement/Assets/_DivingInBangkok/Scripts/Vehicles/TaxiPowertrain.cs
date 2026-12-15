using UnityEngine;

namespace DivingInBangkok
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class TaxiPowertrain : MonoBehaviour
    {
        public enum Signal { Off, Left, Right, Hazard }

        [SerializeField] private Rigidbody body;
        [SerializeField] private TaxiTransmission transmission;
        [SerializeField] private WheelCollider frontLeft;
        [SerializeField] private WheelCollider frontRight;
        [SerializeField] private WheelCollider rearLeft;
        [SerializeField] private WheelCollider rearRight;
        [SerializeField] private VehiclePhysicsConfig physicsConfig;
        [SerializeField] private VehicleDamage damage;
        [SerializeField, Min(0f)] private float exitSpeedLimit = 0.25f;

        [SerializeField] private TaxiDrift drift;
        [SerializeField] private VehicleFuel fuel;
        [SerializeField] private TaxiTelemetry telemetry;

        public bool IsDrifting => drift && drift.IsDrifting;

        private float steeringInput;
        private float throttleInput;
        private float brakeInput;
        public float BrakeDemand => brakeInput;
        public float ThrottleDemand => throttleInput;
        private float driveTraction = 1f;
        public float RoadGripMultiplier { get; private set; } = 1f;

        public TaxiTransmission Transmission => transmission;
        public VehicleDamage Damage => damage;
        public bool EngineRunning { get; private set; }
        public bool ParkingBrake { get; private set; }
        public bool Headlights { get; private set; }
        public bool HighBeam { get; private set; }
        public bool IsSeated { get; private set; } = true;
        public Signal TurnSignal { get; private set; }
        public float SteeringDegrees { get; private set; }
        public float SpeedMetersPerSecond => body ? Vector3.ProjectOnPlane(body.linearVelocity, Vector3.up).magnitude : 0f;
        public float SpeedKph => SpeedMetersPerSecond * 3.6f;
        public float EngineRpm => telemetry ? telemetry.EngineRpm : 0f;
        public float IdleRpm => telemetry ? telemetry.IdleRpm : 0f;

        private void Awake()
        {
            if (!body || !transmission || !physicsConfig || !damage ||
                !frontLeft || !frontRight || !rearLeft || !rearRight)
            {
                Debug.LogError("Taxi powertrain references are incomplete.", this);
                enabled = false;
                return;
            }

            physicsConfig.ApplyChassis(body);
            physicsConfig.ApplyWheel(frontLeft);
            physicsConfig.ApplyWheel(frontRight);
            physicsConfig.ApplyWheel(rearLeft);
            physicsConfig.ApplyWheel(rearRight);
        }

        public void SetControls(float steering, float throttle, float brake)
        {
            steeringInput = Mathf.Clamp(steering, -1f, 1f);
            throttleInput = Mathf.Clamp01(throttle);
            brakeInput = Mathf.Clamp01(brake);
        }

        public void SetRoadGrip(float multiplier)
        {
            if (!physicsConfig || !frontLeft || !frontRight || !rearLeft || !rearRight) return;
            multiplier = Mathf.Clamp(multiplier, .65f, 1f);
            if (RoadGripMultiplier == multiplier) return;
            RoadGripMultiplier = multiplier;
            ApplyRoadGrip(frontLeft, true);
            ApplyRoadGrip(frontRight, true);
            ApplyRoadGrip(rearLeft, !drift);
            ApplyRoadGrip(rearRight, !drift);
            if (drift) drift.SetRoadGrip(multiplier);
        }

        private void ApplyRoadGrip(WheelCollider wheel, bool applyLateral)
        {
            WheelFrictionCurve forward = wheel.forwardFriction;
            forward.stiffness = physicsConfig.longitudinalGrip * RoadGripMultiplier;
            wheel.forwardFriction = forward;
            if (!applyLateral) return;
            WheelFrictionCurve sideways = wheel.sidewaysFriction;
            sideways.stiffness = physicsConfig.lateralGrip * RoadGripMultiplier;
            wheel.sidewaysFriction = sideways;
        }

        public void ToggleIgnition()
        {
            if (!IsSeated || !transmission)
                return;

            if (EngineRunning || transmission.CanStartEngine && (!fuel || fuel.HasFuel))
                EngineRunning = !EngineRunning;
        }

        public void ToggleParkingBrake()
        {
            if (IsSeated)
                ParkingBrake = !ParkingBrake;
        }

        public void ToggleSeat()
        {
            if (IsSeated && SpeedMetersPerSecond > exitSpeedLimit)
                return;

            IsSeated = !IsSeated;
            SetControls(0f, 0f, 0f);
        }

        public void ToggleHeadlights()
        {
            if (!IsSeated) return;
            Headlights = !Headlights;
            if (!Headlights) HighBeam = false;
        }

        public void ToggleHighBeam()
        {
            if (!IsSeated) return;
            HighBeam = !HighBeam;
            if (HighBeam) Headlights = true;
        }

        public void ToggleLeftSignal() => ToggleSignal(Signal.Left);
        public void ToggleRightSignal() => ToggleSignal(Signal.Right);
        public void ToggleHazards() => ToggleSignal(Signal.Hazard);

        private void ToggleSignal(Signal signal)
        {
            if (IsSeated)
                TurnSignal = TurnSignal == signal ? Signal.Off : signal;
        }

        private void FixedUpdate() => StepPhysics(Time.fixedDeltaTime);

        public void StepPhysics(float deltaTime)
        {
            if (!enabled)
                return;

            Vector3 planarVelocity = Vector3.ProjectOnPlane(body.linearVelocity, Vector3.up);
            float speed = planarVelocity.magnitude;
            float targetSteering = IsSeated ? steeringInput * physicsConfig.SteeringLimit(speed * 3.6f) : 0f;
            SteeringDegrees = Mathf.MoveTowards(SteeringDegrees, targetSteering, physicsConfig.steeringResponse * Mathf.Clamp(SettingsService.Current.steering, .35f, 2.25f) * deltaTime);
            body.AddForce(-planarVelocity * (speed * physicsConfig.airResistance), ForceMode.Acceleration);
            frontLeft.steerAngle = SteeringDegrees;
            frontRight.steerAngle = SteeringDegrees;

            float brake = IsSeated ? brakeInput * physicsConfig.brakeTorque : physicsConfig.parkingTorque;
            if (transmission.LocksWheels)
                brake = Mathf.Max(brake, physicsConfig.parkingTorque);

            float rearBrake = ParkingBrake ? Mathf.Max(brake, physicsConfig.parkingTorque) : brake;
            frontLeft.brakeTorque = frontRight.brakeTorque = brake;
            rearLeft.brakeTorque = rearRight.brakeTorque = rearBrake;
            if (drift) drift.Step(deltaTime, transform.InverseTransformDirection(planarVelocity),
                steeringInput, ParkingBrake, IsSeated && EngineRunning && transmission.DriveDirection > 0);

            float forwardSpeed = Vector3.Dot(planarVelocity, transform.forward);
            float engineDemand = IsSeated ? throttleInput : 0f;
            transmission.UpdatePowertrain(deltaTime, UpdateDrivenWheelRpm(forwardSpeed, deltaTime), engineDemand, EngineRunning);
            int direction = transmission.DriveDirection;
            float speedInGear = forwardSpeed * direction * 3.6f;
            float speedLimit = direction < 0 ? physicsConfig.maxReverseKph : physicsConfig.maxForwardKph;
            if (fuel && EngineRunning)
            {
                fuel.Consume(deltaTime, speed * deltaTime, engineDemand);
                if (!fuel.HasFuel) EngineRunning = false;
            }
            if (telemetry) telemetry.Step(deltaTime, speed, engineDemand, direction, EngineRunning, damage.Condition, transmission.CoupledRpm);
            float taperStart = speedLimit * (direction < 0 ? .9f : .965f);
            float availablePower = 1f - Mathf.InverseLerp(taperStart, speedLimit, speedInGear);
            float torque = EngineRunning && IsSeated && rearBrake == 0f
                ? physicsConfig.driveTorque * throttleInput * direction * transmission.TorqueFactor *
                  damage.DriveTorqueFactor * availablePower * driveTraction * 0.5f
                : 0f;
            rearLeft.motorTorque = rearRight.motorTorque = torque;
        }

        private float UpdateDrivenWheelRpm(float forwardSpeed, float deltaTime)
        {
            float radius = (rearLeft.radius + rearRight.radius) * .5f;
            float rollingRpm = forwardSpeed * 60f / (2f * Mathf.PI * radius);
            bool grounded = rearLeft.isGrounded && rearRight.isGrounded;
            float measured = grounded ? (rearLeft.rpm + rearRight.rpm) * .5f : rollingRpm;
            float rpmDifference = Mathf.Abs(measured - rollingRpm);
            float tolerance = 45f + Mathf.Abs(rollingRpm) * .18f;
            float slip = Mathf.InverseLerp(tolerance, 2.1f * tolerance, rpmDifference);

            // Cut torque during driven-wheel spin on wet roads, without changing tire grip or handbrake drift.
            bool limitTraction = RoadGripMultiplier < .99f && EngineRunning && transmission.DriveDirection > 0 &&
                IsSeated && !ParkingBrake && !IsDrifting && throttleInput > .05f;
            if (limitTraction)
            {
                float target = Mathf.Lerp(1f, .55f, slip);
                driveTraction = Mathf.MoveTowards(driveTraction, target, deltaTime * (target < driveTraction ? 9f : .9f));
            }
            else driveTraction = 1f;

            // At high slip the converter model uses road speed to avoid false upshifts.
            return Mathf.Lerp(measured, rollingRpm, slip);
        }
    }
}
