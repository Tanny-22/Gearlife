using System;
using UnityEngine;

namespace DivingInBangkok
{
    public sealed class VehicleDoorController : MonoBehaviour
    {
        [Serializable]
        public sealed class Door
        {
            public Transform hinge;
            public AnimationClip openClip, closeClip;
            public bool requestedOpen;
            [Range(0, 1)] public float progress;
        }
        [SerializeField] private TaxiPowertrain taxi;
        [Tooltip("Front left, front right, rear left, rear right. Clips contain only the matching door curves.")]
        [SerializeField] private Door[] doors = new Door[4];
        [SerializeField, Range(0, 3)] private int driverDoor = 1;
        [SerializeField, Range(0, 3)] private int passengerDoor = 2;
        [SerializeField, Min(0)] private float stoppedSpeed = .25f;
        private bool wasSeated;
        public bool DriverOpen => doors[driverDoor].progress >= .999f;
        public bool DriverClosed => doors[driverDoor].progress <= .001f;
        public bool PassengerOpen => doors[passengerDoor].progress >= .999f;
        public bool PassengerClosed => doors[passengerDoor].progress <= .001f;
        public bool AnyOpen => Array.Exists(doors, d => d != null && d.progress > .001f);

        private void Awake()
        {
            if (!taxi || doors.Length != 4 || Array.Exists(doors, d => d == null || !d.hinge || !d.openClip || !d.closeClip))
            { Debug.LogError("Vehicle door references are incomplete.", this); enabled = false; return; }
            wasSeated = taxi.IsSeated;
            foreach (var door in doors) { door.progress = 0; door.requestedOpen = false; }
        }
        public bool SetOpen(int index, bool open)
        {
            if (index < 0 || index >= doors.Length || doors[index] == null) return false;
            if (open && taxi && taxi.SpeedMetersPerSecond > stoppedSpeed) return false;
            doors[index].requestedOpen = open;
            return true;
        }
        public void SetPassengerOpen(bool open) => SetOpen(passengerDoor, open);
        public void CloseAll() { foreach (var door in doors) if (door != null) door.requestedOpen = false; }
        [ContextMenu("Doors/Toggle front left")] public void ToggleFrontLeft() => SetOpen(0, !doors[0].requestedOpen);
        [ContextMenu("Doors/Toggle driver front right")] public void ToggleDriver() => SetOpen(1, !doors[1].requestedOpen);
        [ContextMenu("Doors/Toggle passenger rear left")] public void TogglePassenger() => SetOpen(2, !doors[2].requestedOpen);
        [ContextMenu("Doors/Toggle rear right")] public void ToggleRearRight() => SetOpen(3, !doors[3].requestedOpen);
        private void LateUpdate()
        {
            if (taxi.IsSeated != wasSeated) { SetOpen(driverDoor, !taxi.IsSeated); wasSeated = taxi.IsSeated; }
            if (taxi.SpeedMetersPerSecond > stoppedSpeed) CloseAll();
            foreach (var door in doors)
            {
                float target = door.requestedOpen ? 1 : 0;
                var clip = door.requestedOpen ? door.openClip : door.closeClip;
                door.progress = Mathf.MoveTowards(door.progress, target, Time.deltaTime / Mathf.Max(.01f, clip.length));
                // These authored clips only address the matching door, never wheels/body/physics.
                clip.SampleAnimation(gameObject, (door.requestedOpen ? door.progress : 1 - door.progress) * clip.length);
            }
        }
    }
}
