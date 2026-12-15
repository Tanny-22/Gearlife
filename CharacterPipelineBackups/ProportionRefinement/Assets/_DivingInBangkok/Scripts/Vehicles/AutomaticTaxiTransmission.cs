using UnityEngine;

namespace DivingInBangkok
{
    public sealed class AutomaticTaxiTransmission : TaxiTransmission
    {
        public enum Position { Park, Reverse, Neutral, Drive }

        [SerializeField, Min(0f)] private float shiftSpeedLimit = .3f;
        [SerializeField, Range(0f, 1f)] private float reverseTorqueFactor = .62f;
        [SerializeField, Min(.1f)] private float finalDrive = 4.10f;
        [SerializeField, Min(.1f)] private float reverseRatio = 2.80f;
        [SerializeField] private Vector3 forwardRatios = new Vector3(3.40f, 2.70f, 2.20f);
        [SerializeField, Min(.1f)] private float torqueReferenceRatio = 2.45f;
        [SerializeField, Min(.1f)] private float forwardTorqueLimit = 1.12f;
        [SerializeField, Min(.1f)] private float minimumGearHold = .48f;
        [SerializeField, Min(.01f)] private float shiftSeconds = .18f;

        private Position gear = Position.Park;
        private int forwardGear;
        private float holdRemaining, shiftRemaining;
        private float Ratio => gear == Position.Reverse ? reverseRatio : forwardRatios[forwardGear];

        public override int DriveDirection => gear == Position.Drive ? 1 : gear == Position.Reverse ? -1 : 0;
        public override bool LocksWheels => gear == Position.Park;
        public override bool CanStartEngine => gear == Position.Park || gear == Position.Neutral;
        public override float SelectorPosition => (int)gear / 3f;
        public override float CoupledRpm { get; protected set; }

        public override float TorqueFactor
        {
            get
            {
                if (gear == Position.Reverse) return reverseTorqueFactor;
                if (gear != Position.Drive) return 0f;
                float coupling = Mathf.Lerp(1f, .52f, shiftRemaining / shiftSeconds);
                return Mathf.Min(forwardTorqueLimit, Ratio / torqueReferenceRatio) * coupling;
            }
        }

        public override string GearLabel => gear switch
        {
            Position.Park => "P",
            Position.Reverse => "R",
            Position.Neutral => "N",
            _ => forwardGear == 0 ? "D1" : forwardGear == 1 ? "D2" : "D3"
        };

        public bool TrySelect(Position next, float speedMetersPerSecond)
        {
            if (next != Position.Neutral && speedMetersPerSecond > shiftSpeedLimit) return false;
            if (next == gear) return true;
            gear = next;
            ResetForwardGear();
            return true;
        }

        public override void UpdatePowertrain(float seconds, float drivenWheelRpm, float throttle, bool engineRunning)
        {
            if (gear != Position.Drive || !engineRunning)
                ResetForwardGear();

            if (gear == Position.Drive && engineRunning)
            {
                holdRemaining = Mathf.Max(0f, holdRemaining - seconds);
                shiftRemaining = Mathf.Max(0f, shiftRemaining - seconds);
                if (holdRemaining <= 0f) EvaluateShift(Mathf.Max(0f, drivenWheelRpm), throttle);
            }

            CoupledRpm = DriveDirection == 0 ? 0f : Mathf.Max(0f, drivenWheelRpm * DriveDirection) * Ratio * finalDrive;
        }

        private void EvaluateShift(float wheelRpm, float throttle)
        {
            float shaftRpm = wheelRpm * finalDrive;
            float rpm = shaftRpm * Ratio;
            float upshift = Mathf.Lerp(2700f, 4250f, throttle);
            float downshift = Mathf.Lerp(1250f, 2550f, throttle);
            int next = forwardGear;
            if (forwardGear < 2 && rpm >= upshift)
                next++;
            else if (forwardGear > 0 && rpm <= downshift &&
                     shaftRpm * forwardRatios[forwardGear - 1] < upshift - 225f)
                next--;

            if (next == forwardGear) return;
            forwardGear = next;
            holdRemaining = minimumGearHold;
            shiftRemaining = shiftSeconds;
        }

        private void ResetForwardGear()
        {
            forwardGear = 0;
            holdRemaining = shiftRemaining = CoupledRpm = 0f;
        }
    }
}
