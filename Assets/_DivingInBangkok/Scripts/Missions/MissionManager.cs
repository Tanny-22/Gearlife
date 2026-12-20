using UnityEngine;

namespace DivingInBangkok
{
    public sealed class MissionManager : MonoBehaviour
    {
        public enum Stage { ToPickup, Boarding, ToDropoff, Result, Idle }

        /// <summary>ผลเที่ยวแท็กซี่ที่จบแล้ว (ใช้ให้ดาวลูกค้า)</summary>
        public struct TripReport
        {
            public int tripId, fare, latePenalty, unsafeCost;
            public float damageTaken;
            public string dropoff;
        }

        public event System.Action<TripReport> TripCompleted;
        private float boardingCondition = 1f;

        [System.Serializable]
        private sealed class TripStops
        {
            public PickupPoint pickup;
            public DropoffPoint dropoff;
        }

        [SerializeField] private TaxiMission mission;
        [SerializeField] private TaxiPowertrain taxi;
        [SerializeField] private BoxCollider chassis;
        [SerializeField] private Transform passengerDoor;
        [SerializeField] private VehicleDoorController vehicleDoors;
        private bool boardingWalkStarted, boardingClosing, alightingStarted, doorServiceBusy;
        [SerializeField] private PickupPoint pickup;
        [SerializeField] private DropoffPoint dropoff;
        [SerializeField] private TripStops[] additionalTrips = System.Array.Empty<TripStops>();
        [SerializeField] private PassengerNPC passenger;
        [SerializeField] private Wallet wallet;
        [SerializeField] private CurbSegment[] curbZones;
        [SerializeField] private MissionUI ui;
        [SerializeField] private GpsNavigator navigation;
        [SerializeField, Min(0f)] private float stoppedSpeed = .22f;
        [SerializeField, Min(.1f)] private float resultSeconds = 5f;
        [SerializeField] private WorldTimeManager worldTime;
        [SerializeField, Range(0, 1439)] private int startingMinuteOfDay = 720;
        [SerializeField, Min(.1f)] private float secondsPerGameMinute = 10f;
        [SerializeField] private bool hasRestrictedAreaAccess;

        [SerializeField, Min(0f)] private float unsafeDriftCostPerSecond = 2f;
        [SerializeField, Min(0)] private int maxUnsafeDriftCost = 10;

        private float unsafeDriftSeconds;
        private float stopSeconds;
        private float tripSeconds;
        private float tripMeters;
        private float resultRemaining;
        private float serviceElapsed;
        private Vector3 lastPosition;
        private int tripId;
        [SerializeField] private bool practiceMode;

        public Stage CurrentStage { get; private set; }
        public int LastFare { get; private set; }
        public int TripId => tripId;
        public bool CanLeaveTaxiJob => CurrentStage == Stage.Idle ||
            (CurrentStage == Stage.Result && !passenger.IsWalking && !doorServiceBusy);
        public string Objective => ui.Title;
        public string Instruction => ui.Instruction;
        public PickupPoint ActivePickup { get; private set; }
        public DropoffPoint ActiveDropoff { get; private set; }

        private void Start()
        {
            if (!mission || !taxi || !chassis || !passengerDoor ||
                !pickup || !pickup.PassengerAnchor || !dropoff || !dropoff.PassengerAnchor ||
                !passenger || !wallet || !ui || !navigation)
            {
                Debug.LogError("Taxi mission references are incomplete.", this);
                enabled = false;
                return;
            }

            if (practiceMode)
            {
                CurrentStage = Stage.Idle;
                passenger.Hide();
                ui.SetStatus("PRACTICE", "Follow the tutorial instructions.");
            }
            else StartNextTrip();
        }

        private void Update() => Advance(Time.deltaTime);

        public void Advance(float deltaTime)
        {
            if (!enabled || deltaTime <= 0f)
                return;

            serviceElapsed += deltaTime;
            if (CurrentStage == Stage.Idle) return;
            if (CurrentStage == Stage.Result)
            {
                if (vehicleDoors && doorServiceBusy)
                {
                    if (!alightingStarted && taxi.SpeedMetersPerSecond <= stoppedSpeed)
                        vehicleDoors.SetPassengerOpen(true);
                    if (!alightingStarted && vehicleDoors.PassengerOpen)
                    {
                        passenger.WaitAt(passengerDoor.position);
                        passenger.WalkTo(ActiveDropoff.PassengerAnchor.position, false);
                        alightingStarted = true;
                    }
                    if (alightingStarted)
                    {
                        passenger.Advance(deltaTime);
                        if (!passenger.IsWalking)
                        {
                            vehicleDoors.SetPassengerOpen(false);
                            if (vehicleDoors.PassengerClosed) doorServiceBusy = false;
                        }
                    }
                }
                else passenger.Advance(deltaTime);
                resultRemaining -= deltaTime;
                if (!practiceMode && resultRemaining <= 0f && !passenger.IsWalking && !doorServiceBusy)
                    StartNextTrip();
                return;
            }

            bool delivering = CurrentStage == Stage.ToDropoff;
            MissionTrigger point = delivering ? (MissionTrigger)ActiveDropoff : ActivePickup;
            if (delivering)
            {
                Vector3 position = taxi.transform.position;
                tripMeters += Vector3.ProjectOnPlane(position - lastPosition, Vector3.up).magnitude;
                lastPosition = position;
                tripSeconds += deltaTime;
                if (taxi.IsDrifting) unsafeDriftSeconds += deltaTime;
            }

            string problem = GetStopProblem(point);
            if (problem != null)
            {
                if (CurrentStage == Stage.Boarding)
                {
                    passenger.WaitAt(ActivePickup.PassengerAnchor.position);
                    CurrentStage = Stage.ToPickup;
                    vehicleDoors?.SetPassengerOpen(false);
                    boardingWalkStarted = boardingClosing = false;
                }

                stopSeconds = 0f;
                ui.SetStatus(delivering ? "DROP OFF PASSENGER" : "PICK UP PASSENGER", problem);
                return;
            }

            if (CurrentStage == Stage.Boarding)
            {
                if (!boardingWalkStarted)
                {
                    vehicleDoors?.SetPassengerOpen(true);
                    if (vehicleDoors && !vehicleDoors.PassengerOpen) return;
                    passenger.WalkTo(passengerDoor.position, true);
                    boardingWalkStarted = true;
                }
                passenger.Advance(deltaTime);
                if (!passenger.IsWalking)
                {
                    if (!boardingClosing) { vehicleDoors?.SetPassengerOpen(false); boardingClosing = true; }
                    if (vehicleDoors && !vehicleDoors.PassengerClosed) return;
                    CurrentStage = Stage.ToDropoff;
                    unsafeDriftSeconds = tripSeconds = tripMeters = stopSeconds = 0f;
                    boardingCondition = taxi.Damage ? taxi.Damage.Condition : 1f;
                    lastPosition = taxi.transform.position;
                    ui.SetStatus("DROP OFF PASSENGER", "Follow the dashboard GPS to drop-off.");
                    navigation.SetDestination(ActiveDropoff.transform, "DROP-OFF");
                }
                return;
            }

            stopSeconds += deltaTime;
            ui.SetStatus(delivering ? "DROP OFF PASSENGER" : "PICK UP PASSENGER", "Hold the taxi stopped in the bay.");
            if (stopSeconds < mission.stopHoldSeconds)
                return;

            if (delivering)
            {
                CompleteTrip();
                return;
            }

            CurrentStage = Stage.Boarding;
            ui.SetStatus("PICK UP PASSENGER", "Passenger boarding. Keep the taxi stopped.");
            boardingWalkStarted = boardingClosing = false;
            vehicleDoors?.SetPassengerOpen(true);
        }

        private string GetStopProblem(MissionTrigger point)
        {
            if (taxi.Damage && taxi.Damage.IsSeverelyDamaged)
                return "Taxi damage is too severe for passenger service.";

            int minute = worldTime ? worldTime.MinuteOfDay
                : (startingMinuteOfDay + Mathf.FloorToInt(serviceElapsed / secondsPerGameMinute)) % 1440;
            if (!point.ContainsTaxi(chassis))
            {
                if (taxi.SpeedMetersPerSecond <= stoppedSpeed)
                    foreach (CurbSegment curb in curbZones)
                        if (curb && curb.Contains(chassis.transform.TransformPoint(chassis.center)))
                            return curb.AllowsPickupDropoff(minute, hasRestrictedAreaAccess)
                                ? "This bay is for a different stop."
                                : "Passenger service is prohibited in this bay.";

                Vector3 offset = Vector3.ProjectOnPlane(taxi.transform.position - point.transform.position, Vector3.up);
                return offset.sqrMagnitude < 16f
                    ? "Move the whole taxi inside the marked bay."
                    : "Follow the dashboard GPS to the bay.";
            }

            if (!taxi.IsSeated) return "Return to the driver seat.";
            if (taxi.SpeedMetersPerSecond > stoppedSpeed) return "Stop the taxi completely.";
            if (!point.AllowsService(minute, hasRestrictedAreaAccess))
                return "Pickup and drop-off are restricted here at this time.";
            if (!point.CanReachDoor(passengerDoor.position))
                return "Move closer to the curb so the passenger can reach the door.";

            return null;
        }

        public bool TryGetTripFare(out int fare, out bool estimated)
        {
            estimated = CurrentStage == Stage.ToDropoff;
            fare = estimated ? CalculateTripFare(out _, out _) : LastFare;
            return estimated || CurrentStage == Stage.Result;
        }

        private int CalculateTripFare(out int penalty, out int safetyCost)
        {
            int fare = FareCalculator.Calculate(mission, tripMeters, tripSeconds, out penalty);
            safetyCost = Mathf.Min(fare, Mathf.Min(maxUnsafeDriftCost,
                Mathf.RoundToInt(unsafeDriftSeconds * unsafeDriftCostPerSecond)));
            return fare - safetyCost;
        }

        private void CompleteTrip()
        {
            CurrentStage = Stage.Result;
            LastFare = CalculateTripFare(out int penalty, out int safetyCost);
            wallet.CreditFare(tripId, LastFare);
            resultRemaining = resultSeconds;
            doorServiceBusy = vehicleDoors;
            alightingStarted = false;
            if (vehicleDoors) vehicleDoors.SetPassengerOpen(true);
            else
            {
                passenger.WaitAt(passengerDoor.position);
                passenger.WalkTo(ActiveDropoff.PassengerAnchor.position, false);
            }
            string lateNote = penalty > 0 ? $"  |  LATE -{penalty} THB" : "";
            string safetyNote = safetyCost > 0 ? $"  |  UNSAFE -{safetyCost} THB" : "";
            ui.SetStatus("TRIP COMPLETE", $"FARE  {LastFare} THB{lateNote}{safetyNote}");
            TripCompleted?.Invoke(new TripReport
            {
                tripId = tripId, fare = LastFare, latePenalty = penalty, unsafeCost = safetyCost,
                damageTaken = Mathf.Max(0f, boardingCondition - (taxi.Damage ? taxi.Damage.Condition : 1f)),
                dropoff = ActiveDropoff ? ActiveDropoff.name : ""
            });
            navigation.SetDestination(null);
        }

        public void BeginPracticeTrip()
        {
            if (!practiceMode) return;
            ClearTaxiWork();
            StartNextTrip();
        }

        public void ResetPracticeTrip()
        {
            if (practiceMode) ClearTaxiWork();
        }

        public bool DeclineTaxiOffer()
        {
            if (CurrentStage != Stage.ToPickup) return false;
            ClearTaxiWork();
            return true;
        }

        public void ClearFinishedTrip()
        {
            if (CurrentStage == Stage.Result && !passenger.IsWalking && !doorServiceBusy) ClearTaxiWork();
        }

        public bool RequestTaxiOffer()
        {
            if (CurrentStage != Stage.Idle) return false;
            StartNextTrip();
            return true;
        }

        private void ClearTaxiWork()
        {
            vehicleDoors?.CloseAll();
            boardingWalkStarted = boardingClosing = alightingStarted = doorServiceBusy = false;
            CurrentStage = Stage.Idle;
            stopSeconds = 0f;
            ActivePickup = null;
            ActiveDropoff = null;
            passenger.Hide();
            navigation.SetDestination(null);
            ui.SetStatus("NO TAXI PICKUP", "Request a pickup from Driver Jobs.");
        }

        private void StartNextTrip()
        {
            tripId++;
            ActivePickup = pickup;
            ActiveDropoff = dropoff;
            int route = (tripId - 1) % (additionalTrips.Length + 1);
            if (route > 0)
            {
                TripStops stops = additionalTrips[route - 1];
                if (stops != null && stops.pickup && stops.pickup.PassengerAnchor &&
                    stops.dropoff && stops.dropoff.PassengerAnchor)
                {
                    ActivePickup = stops.pickup;
                    ActiveDropoff = stops.dropoff;
                }
            }
            CurrentStage = Stage.ToPickup;
            stopSeconds = 0f;
            passenger.WaitAt(ActivePickup.PassengerAnchor.position);
            ui.SetStatus("PICK UP PASSENGER", "Follow the dashboard GPS to pickup.");
            navigation.SetDestination(ActivePickup.transform, "PICKUP");
        }
    }
}
