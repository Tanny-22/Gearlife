using UnityEngine;

namespace DivingInBangkok
{
    public abstract class TaxiTransmission : MonoBehaviour
    {
        public abstract int DriveDirection { get; }
        public abstract bool LocksWheels { get; }
        public abstract bool CanStartEngine { get; }
        public abstract float TorqueFactor { get; }
        public abstract string GearLabel { get; }
        public abstract float SelectorPosition { get; }
        public abstract float CoupledRpm { get; protected set; }

        public abstract void UpdatePowertrain(float seconds, float drivenWheelRpm, float throttle, bool engineRunning);
    }
}
