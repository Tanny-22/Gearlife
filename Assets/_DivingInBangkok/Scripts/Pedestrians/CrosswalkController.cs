using System.Collections.Generic;
using UnityEngine;

namespace DivingInBangkok
{
    public sealed class CrosswalkController : MonoBehaviour
    {
        [SerializeField] private Transform nearCurb, farCurb;
        [SerializeField] private GameObject walkSignal, waitSignal;
        [SerializeField] private Vector3 clearance = new Vector3(1f, .85f, 6.2f);
        private readonly List<PedestrianWalker> waiting = new List<PedestrianWalker>();
        private readonly Collider[] vehicles = new Collider[16];
        private PedestrianWalker crossing;
        private bool servedThisWindow;

        public bool Occupied => crossing && crossing.isActiveAndEnabled && crossing.IsCrossing;
        public Vector3 Curb(bool farSide) => (farSide ? farCurb : nearCurb).position;

        public void Request(PedestrianWalker person)
        {
            if (!waiting.Contains(person)) waiting.Add(person);
        }

        private void LateUpdate()
        {
            walkSignal.SetActive(Occupied);
            waitSignal.SetActive(!Occupied);
        }

        public void OpenWindow() => servedThisWindow = false;

        public bool HoldAllRed()
        {
            if (Occupied) return true;
            crossing = null;
            if (servedThisWindow) return false;
            while (waiting.Count > 0 && (!waiting[0] || !waiting[0].isActiveAndEnabled || !waiting[0].IsWaiting))
                waiting.RemoveAt(0);
            if (waiting.Count == 0 || VehicleOnCrosswalk()) return false;
            crossing = waiting[0];
            waiting.RemoveAt(0);
            servedThisWindow = true;
            crossing.BeginCrossing();
            return true;
        }

        private bool VehicleOnCrosswalk()
        {
            int count = Physics.OverlapBoxNonAlloc(transform.position + Vector3.up * .75f, clearance, vehicles,
                transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Rigidbody body = vehicles[i].attachedRigidbody;
                if (body && (body.TryGetComponent<TaxiPowertrain>(out _) || body.TryGetComponent<TrafficVehicle>(out _) ||
                    body.TryGetComponent<PursuitAI>(out _))) return true;
            }
            return count == vehicles.Length;
        }
    }
}
