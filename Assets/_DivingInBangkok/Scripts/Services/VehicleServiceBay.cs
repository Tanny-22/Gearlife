using UnityEngine;

namespace DivingInBangkok
{
    public sealed class VehicleServiceBay : MonoBehaviour
    {
        [SerializeField] private BoxCollider zone;
        [SerializeField, Min(0f)] private float stoppedSpeed = .16f;

        public bool IsNearby(BoxCollider chassis) =>
            Contains(chassis.transform.TransformPoint(chassis.center));

        public string StopProblem(TaxiPowertrain taxi, BoxCollider chassis)
        {
            Vector3 half = chassis.size * .5f;
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                if (!Contains(chassis.transform.TransformPoint(chassis.center + new Vector3(x * half.x, 0, z * half.z))))
                    return "Park the whole taxi inside the bay.";

            if (!taxi.IsSeated) return "Return to the driver seat.";
            if (taxi.SpeedMetersPerSecond > stoppedSpeed) return "Stop the taxi.";
            if (!taxi.Transmission.LocksWheels) return "Select gear P.";
            if (!taxi.ParkingBrake) return "Set the parking brake.";
            if (taxi.EngineRunning) return "Switch off the engine.";
            return null;
        }

        private bool Contains(Vector3 world)
        {
            Vector3 offset = zone.transform.InverseTransformPoint(world) - zone.center;
            Vector3 half = zone.size * .5f;
            return Mathf.Abs(offset.x) <= half.x && Mathf.Abs(offset.y) <= half.y && Mathf.Abs(offset.z) <= half.z;
        }
    }
}
