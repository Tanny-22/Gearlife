using UnityEngine;

namespace DivingInBangkok
{
    public sealed class DriverJobManager : MonoBehaviour
    {
        public enum Job { Taxi, FoodDelivery }
        [SerializeField] private TaxiPowertrain taxi;
        [SerializeField] private TaxiInput input;
        [SerializeField] private MissionManager missions;
        [SerializeField] private DeliveryOrderManager delivery;
        [SerializeField] private bool practiceMode;
        [SerializeField, Min(0f)] private float stoppedSpeed = .15f;

        public Job ActiveJob { get; private set; }

        public void ResetPractice()
        {
            if (!practiceMode) return;
            ActiveJob = Job.Taxi;
            missions.ResetPracticeTrip();
        }
        public bool HasTaxiOffer => ActiveJob == Job.Taxi && missions.CurrentStage == MissionManager.Stage.ToPickup;
        public bool CanRequestTaxi => ActiveJob == Job.Taxi && missions.CurrentStage == MissionManager.Stage.Idle;

        public string SafeStopProblem()
        {
            if (!input.isActiveAndEnabled || input.ServiceControlsLocked || (Time.timeScale <= 0f && !PhoneManager.PausedByPhone))
                return "Finish the current interaction first.";
            if (!taxi.IsSeated) return "Return to the driver seat.";
            if (taxi.SpeedMetersPerSecond > stoppedSpeed ||
                (!taxi.ParkingBrake && !taxi.Transmission.LocksWheels))
                return "Stop safely and select P or apply the parking brake.";
            return null;
        }

        public string SwitchProblem(Job next)
        {
            if (next == ActiveJob) return null;
            string problem = SafeStopProblem();
            if (problem != null) return problem;
            if (delivery && delivery.Busy) return "Finish or explicitly cancel the active delivery before switching.";
            if (missions.CurrentStage == MissionManager.Stage.ToPickup)
                return "Decline the pending taxi pickup before switching.";
            if (!missions.CanLeaveTaxiJob)
                return "Finish the passenger trip before switching.";
            return null;
        }

        public bool TrySelect(Job next, out string message)
        {
            message = SwitchProblem(next);
            if (message != null) return false;
            if (next == ActiveJob) return true;
            if (next == Job.FoodDelivery) missions.ClearFinishedTrip();
            ActiveJob = next;
            if (next == Job.Taxi) missions.RequestTaxiOffer();
            message = next == Job.Taxi ? "Taxi Driver is active." : "Food Delivery is active.";
            return true;
        }

        public bool TryDeclineTaxi(out string message)
        {
            message = SafeStopProblem();
            if (message != null) return false;
            if (!HasTaxiOffer || !missions.DeclineTaxiOffer())
            {
                message = "Only a pickup that has not started boarding can be declined.";
                return false;
            }

            message = "Taxi pickup declined.";
            return true;
        }

        public bool TryRequestTaxi(out string message)
        {
            message = SafeStopProblem();
            if (message != null) return false;
            if (!CanRequestTaxi || !missions.RequestTaxiOffer())
            {
                message = "A new taxi pickup is unavailable.";
                return false;
            }

            message = "Taxi pickup is ready.";
            return true;
        }
    }
}
