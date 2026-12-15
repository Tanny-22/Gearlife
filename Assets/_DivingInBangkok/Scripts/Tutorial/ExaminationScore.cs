using System.Collections.Generic;
using UnityEngine;

namespace DivingInBangkok
{
    public sealed class ExaminationScore : MonoBehaviour
    {
        public enum Fault { Collision, Parking, Signal, Traffic }
        [SerializeField, Min(0)] private int maximumMistakes = 3;
        [SerializeField] private bool failOnRedLight = true, failOnPedestrianContact = true;
        [SerializeField] private bool retryAllowed = true;
        private readonly List<string> notes = new();
        public int Attempts { get; private set; }
        public int CompletedStations { get; private set; }
        public int Collisions { get; private set; }
        public int ParkingErrors { get; private set; }
        public int SignalErrors { get; private set; }
        public int TrafficErrors { get; private set; }
        public int Mistakes => notes.Count;
        public bool Failed { get; private set; }
        public bool RetryAllowed => retryAllowed;
        public string Feedback => notes.Count == 0 ? "No mistakes recorded." : string.Join("\n", notes);

        public void Begin()
        {
            Attempts++;
            CompletedStations = Collisions = ParkingErrors = SignalErrors = TrafficErrors = 0;
            notes.Clear();
            Failed = false;
        }

        public void CompleteStation() => CompletedStations++;

        public void Record(Fault fault, string station, string problem, bool redLight = false, bool pedestrian = false)
        {
            switch (fault)
            {
                case Fault.Collision: Collisions++; break;
                case Fault.Parking: ParkingErrors++; break;
                case Fault.Signal: SignalErrors++; break;
                case Fault.Traffic: TrafficErrors++; break;
            }
            notes.Add(station + " · " + problem);
            Failed = (redLight && failOnRedLight) || (pedestrian && failOnPedestrianContact) || Mistakes > maximumMistakes;
        }
    }
}
