using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace DivingInBangkok
{
    public sealed class DeliveryOrderManager : MonoBehaviour
    {
        public enum State { Idle, Available, ToPickup, Collecting, ToDropoff, HandingOff, Completed, Failed, Cancelled }

        /// <summary>ผลออเดอร์ที่จบแล้ว (ใช้ให้ดาวลูกค้า)</summary>
        public struct DeliveryReport
        {
            public int orderId, reward;
            public State result;
            public float lateRatio, damageTaken;
            public string customer;
        }

        public event System.Action<DeliveryReport> OrderFinished;

        [System.Serializable] private sealed class Route
        {
            public string restaurant, pickupLabel, customer;
            public MissionTrigger pickup, dropoff;
            [Min(1)] public int baseReward = 60;
            [Min(0f)] public float bahtPerKilometer = 25f;
            [Min(20f)] public float minimumTime = 90f;
        }

        [SerializeField] private Route[] routes;
        [SerializeField] private DriverJobManager jobs;
        [SerializeField] private TaxiInput input;
        [SerializeField] private TaxiPowertrain taxi;
        [SerializeField] private BoxCollider chassis;
        [SerializeField] private WorldTimeManager clock;
        [SerializeField] private RoadGraph graph;
        [SerializeField] private GpsNavigator gps;
        [SerializeField] private Wallet wallet;
        [SerializeField] private DeliveryHandoff handoff;
        [SerializeField] private TMP_Text curbPrompt;
        [SerializeField, Min(1f)] private float offerDelay = 3f;
        [SerializeField] private bool practiceMode;
        private readonly List<Vector3> routeBuffer = new();
        private Route route;
        private float meters, targetSeconds, elapsed, nextOffer;
        private float startingCondition, lowestCondition;
        private int sequence, estimate, lastReward;
        private string summary = "No deliveries yet.";
        private readonly List<string> history = new();
        private string lastFailure;

        public State CurrentState { get; private set; }
        public bool Busy => CurrentState is State.ToPickup or State.Collecting or State.ToDropoff or State.HandingOff;
        public bool CanCancel => CurrentState is State.ToPickup or State.ToDropoff;
        public int OrderId => sequence;
        public string Restaurant => route?.restaurant;
        public string Pickup => route?.pickupLabel;
        public string Customer => route?.customer;
        public float RouteMeters => meters;
        public float TargetSeconds => targetSeconds;
        public int EstimatedReward => estimate;
        public int CompletedCount { get; private set; }
        public int FailedCount { get; private set; }
        public string History => history.Count == 0 ? "No deliveries yet." : string.Join("\n", history);
        public string Instruction => CurrentState switch
        {
            State.Available => "Accept an order from the phone.",
            State.ToPickup => "Park at the restaurant bay and use the interaction key.",
            State.Collecting => "Collecting the bag.",
            State.ToDropoff => "Park at the customer bay and use the interaction key.",
            State.HandingOff => "Handing the bag to the customer.",
            State.Completed => summary,
            State.Failed => lastFailure,
            State.Cancelled => "Order cancelled. No reward paid.",
            _ => "Waiting for an available order."
        };

        private void OnEnable() => input.ServiceRequested += TryInteract;
        private void OnDisable()
        {
            if (input) input.ServiceRequested -= TryInteract;
            if (handoff && handoff.Playing) FinishHandoff();
        }

        private void Update() => Advance(Time.deltaTime);

        public void Advance(float seconds)
        {
            if (seconds <= 0f) return;
            if (jobs.ActiveJob != DriverJobManager.Job.FoodDelivery)
            {
                if (!Busy) CurrentState = State.Idle;
                ShowPrompt("");
                return;
            }

            if (CurrentState != State.Available && !Busy)
            {
                nextOffer -= seconds;
                if (nextOffer <= 0f) CreateOffer();
            }

            bool carrying = CurrentState is State.ToDropoff or State.HandingOff;
            if (carrying)
            {
                lowestCondition = Mathf.Min(lowestCondition, taxi.Damage.Condition);
                elapsed += seconds;
                if (elapsed > targetSeconds * 3f)
                {
                    FailedCount++;
                    lastFailure = "Order expired. Select another delivery.";
                    summary = $"#{OrderId:000} · Expired · 0 THB";
                    End(State.Failed);
                    return;
                }
            }

            bool playing = CurrentState is State.Collecting or State.HandingOff;
            if (playing)
            {
                bool collecting = CurrentState == State.Collecting;
                if (StopProblem(collecting ? route.pickup : route.dropoff, true) != null)
                {
                    FinishHandoff();
                    CurrentState = collecting ? State.ToPickup : State.ToDropoff;
                }
                else if (handoff.Advance(seconds))
                {
                    FinishHandoff();
                    if (collecting)
                    {
                        CurrentState = State.ToDropoff;
                        startingCondition = lowestCondition = taxi.Damage.Condition;
                        elapsed = 0f;
                        gps.SetDestination(route.dropoff.transform, route.customer);
                    }
                    else
                    {
                        int reward = lastReward = CalculateReward();
                        if (wallet.CreditDelivery(OrderId, reward)) CompletedCount++;
                        summary = $"#{OrderId:000} · Delivered · {reward} THB";
                        End(State.Completed);
                    }
                }

                ShowPrompt("");
                return;
            }

            if (CurrentState is State.ToPickup or State.ToDropoff)
            {
                bool pickup = CurrentState == State.ToPickup;
                var point = pickup ? route.pickup : route.dropoff;
                if ((taxi.transform.position - point.transform.position).sqrMagnitude < 144f)
                {
                    string problem = StopProblem(point, false);
                    var action = input.FindSettingAction("Service Interaction");
                    ShowPrompt(problem ?? $"[{SettingsService.KeyLabel(action).ToUpperInvariant()}] {(pickup ? "Collect order" : "Hand off order")}");
                    return;
                }
            }
            ShowPrompt("");
        }

        private void CreateOffer()
        {
            for (int i = 0; i < routes.Length; i++)
            {
                var candidate = routes[(sequence + i) % routes.Length];
                if (candidate == null || !candidate.pickup || !candidate.dropoff ||
                    !candidate.pickup.AllowsService(clock.MinuteOfDay, false) ||
                    !candidate.dropoff.AllowsService(clock.MinuteOfDay, false) ||
                    !graph.TryMeasureRoute(candidate.pickup.transform, candidate.dropoff.transform, routeBuffer, out meters))
                    continue;

                route = candidate;
                sequence++;
                estimate = Mathf.Max(1, route.baseReward + Mathf.RoundToInt(meters / 1000f * route.bahtPerKilometer));
                targetSeconds = Mathf.Max(route.minimumTime, meters / (24f / 3.6f) + 45f);
                CurrentState = State.Available;
                return;
            }

            nextOffer = offerDelay;
        }

        public void ResetPractice()
        {
            if (!practiceMode) return;
            if (handoff.Playing) FinishHandoff();
            CurrentState = State.Idle;
            nextOffer = 0f;
            gps.SetDestination(null);
            ShowPrompt("");
        }

        public bool Accept()
        {
            if (jobs.ActiveJob != DriverJobManager.Job.FoodDelivery || CurrentState != State.Available ||
                jobs.SafeStopProblem() != null) return false;
            CurrentState = State.ToPickup;
            gps.SetDestination(route.pickup.transform, route.restaurant);
            return true;
        }

        public void Decline()
        {
            if (CurrentState != State.Available) return;
            CurrentState = State.Idle;
            nextOffer = offerDelay;
        }

        public bool Cancel()
        {
            if (!CanCancel || jobs.SafeStopProblem() != null) return false;
            summary = $"#{OrderId:000} · Cancelled · 0 THB";
            End(State.Cancelled);
            return true;
        }

        public void TryInteract()
        {
            bool collecting = CurrentState == State.ToPickup;
            if (!collecting && CurrentState != State.ToDropoff) return;
            if (StopProblem(collecting ? route.pickup : route.dropoff, false) != null) return;
            input.SetServiceControlsLocked(true);
            handoff.Begin(collecting);
            CurrentState = collecting ? State.Collecting : State.HandingOff;
        }

        private string StopProblem(MissionTrigger point, bool duringHandoff)
        {
            if (!point.ContainsTaxi(chassis)) return "Park the whole taxi inside the delivery bay.";
            if (!point.AllowsService(clock.MinuteOfDay, false)) return "Stopping is restricted at this time.";
            if (!duringHandoff) return jobs.SafeStopProblem();
            if (!taxi.IsSeated || taxi.SpeedMetersPerSecond > .15f ||
                (!taxi.ParkingBrake && !taxi.Transmission.LocksWheels)) return "Stop safely.";
            return null;
        }

        private int CalculateReward()
        {
            float late = Mathf.Min(.30f, Mathf.Max(0f, elapsed / targetSeconds - 1f) * .25f);
            float damage = Mathf.Min(.25f, Mathf.Max(0f, startingCondition - lowestCondition) * .65f);
            return Mathf.Max(1, Mathf.RoundToInt(estimate * (1f - late - damage)));
        }

        private void End(State result)
        {
            if (handoff.Playing) FinishHandoff();
            CurrentState = result;
            bool carried = result == State.Completed || result == State.Failed;
            OrderFinished?.Invoke(new DeliveryReport
            {
                orderId = OrderId, result = result, reward = result == State.Completed ? lastReward : 0,
                lateRatio = targetSeconds > 0f ? elapsed / targetSeconds : 0f,
                damageTaken = carried ? Mathf.Max(0f, startingCondition - lowestCondition) : 0f,
                customer = route?.customer
            });
            history.Insert(0, summary);
            if (history.Count > 3) history.RemoveAt(3);
            nextOffer = offerDelay;
            gps.SetDestination(null);
            ShowPrompt("");
        }

        private void FinishHandoff()
        {
            handoff.End();
            if (input) input.SetServiceControlsLocked(false);
        }

        private void ShowPrompt(string value)
        {
            if (curbPrompt.text != value) curbPrompt.text = value;
            if (curbPrompt.gameObject.activeSelf != (value.Length > 0)) curbPrompt.gameObject.SetActive(value.Length > 0);
        }
    }
}
