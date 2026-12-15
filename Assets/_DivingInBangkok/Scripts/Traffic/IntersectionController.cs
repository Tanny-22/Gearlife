using System.Collections.Generic;
using UnityEngine;

namespace DivingInBangkok
{
    public sealed class IntersectionController : MonoBehaviour
    {
        public enum Axis { NorthSouth, EastWest }
        private enum Phase { Green, Yellow, AllRed }

        [SerializeField] private TrafficLight[] signals;
        [SerializeField] private Transform conflictArea;
        [SerializeField] private Vector3 conflictHalfSize = new Vector3(5.8f, 1f, 5.8f);
        [SerializeField] private Axis initialGreen = Axis.NorthSouth;
        [SerializeField, Min(.1f)] private float greenSeconds = 10f;
        [SerializeField, Min(.1f)] private float yellowSeconds = 2f;
        [SerializeField, Min(.1f)] private float clearanceSeconds = 1f;

        [SerializeField] private CrosswalkController crosswalk;

        private readonly HashSet<TrafficVehicle> crossing = new HashSet<TrafficVehicle>();
        private readonly Collider[] occupancy = new Collider[24];
        private Phase phase;
        private Axis active;
        private float remaining;

        public bool IsRed(Axis axis) => phase == Phase.AllRed || active != axis;

        public bool CanEnter(Axis axis) => phase == Phase.Green && active == axis;

        private void Awake()
        {
            active = initialGreen;
            phase = Phase.Green;
            remaining = greenSeconds;
            RefreshSignals();
        }

        private void FixedUpdate() => Advance(Time.fixedDeltaTime);

        public void Advance(float deltaTime)
        {
            remaining -= deltaTime;
            if (remaining > 0f)
                return;

            switch (phase)
            {
                case Phase.Green:
                    phase = Phase.Yellow;
                    remaining = yellowSeconds;
                    break;
                case Phase.Yellow:
                    phase = Phase.AllRed;
                    if (crosswalk) crosswalk.OpenWindow();
                    remaining = clearanceSeconds;
                    break;
                default:
                    if (crossing.Count != 0 || PlayerOccupiesIntersection() || (crosswalk && crosswalk.HoldAllRed()))
                        return;
                    active = active == Axis.NorthSouth ? Axis.EastWest : Axis.NorthSouth;
                    phase = Phase.Green;
                    remaining = greenSeconds;
                    break;
            }

            RefreshSignals();
        }

        public bool CanReserve(Axis axis) => CanEnter(axis) && crossing.Count == 0 && !PlayerOccupiesIntersection();

        public bool TryEnter(TrafficVehicle vehicle, Axis axis)
        {
            if (!CanReserve(axis))
                return false;

            crossing.Add(vehicle);
            return true;
        }

        public void Leave(TrafficVehicle vehicle) => crossing.Remove(vehicle);

        private bool PlayerOccupiesIntersection()
        {
            if (!conflictArea)
                return false;

            int count = Physics.OverlapBoxNonAlloc(conflictArea.position, conflictHalfSize, occupancy,
                conflictArea.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Rigidbody attachedBody = occupancy[i].attachedRigidbody;
                if (attachedBody && attachedBody.TryGetComponent<TaxiPowertrain>(out _))
                    return true;
            }
            return false;
        }

        private void RefreshSignals()
        {
            foreach (TrafficLight light in signals)
            {
                if (!light) continue;
                TrafficLight.Aspect aspect = TrafficLight.Aspect.Red;
                if (light.Approach == active && phase != Phase.AllRed)
                    aspect = phase == Phase.Green ? TrafficLight.Aspect.Green : TrafficLight.Aspect.Yellow;
                light.Show(aspect);
            }
        }
    }
}
