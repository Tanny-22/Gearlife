using System;
using UnityEngine;
using UnityEngine.UI;

namespace DivingInBangkok
{
    public sealed class InstrumentCluster : MonoBehaviour
    {
        [Serializable]
        private sealed class Needle
        {
            public RectTransform pivot;
            public float startAngle = 125f;
            public float endAngle = -125f;

            public void Show(float normalized)
            {
                pivot.localRotation = Quaternion.Euler(0f, 0f,
                    Mathf.Lerp(startAngle, endAngle, Mathf.Clamp01(normalized)));
            }
        }

        [SerializeField] private TaxiPowertrain taxi;
        [SerializeField] private TaxiCockpit cockpit;
        [SerializeField] private VehicleFuel fuel;
        [SerializeField] private TaxiTelemetry telemetry;
        [SerializeField] private Needle speed, rpm, fuelGauge, temperature;
        [SerializeField, Min(1f)] private float maximumDisplaySpeed = 100f;
        [SerializeField, Min(1f)] private float maximumRpm = 6000f;
        [SerializeField] private float coldTemperature = 20f;
        [SerializeField] private float maximumTemperature = 125f;
        [SerializeField, Range(0f, 1f)] private float lowFuelFraction = .04f;
        [SerializeField] private float temperatureWarning = 109f;
        [SerializeField, Range(0f, 1f)] private float engineWarningCondition = .55f;
        [SerializeField, Range(0, 3)] private int odometerDecimals = 2;
        [SerializeField] private Text digitalGear, digitalDistance;
        [SerializeField] private Canvas instrumentCanvas;
        [SerializeField] private Image left, right, hazards, highBeam, parkingBrake, fuelWarning, engineWarning;

        private void Awake()
        {
            if (!instrumentCanvas) instrumentCanvas = GetComponent<Canvas>();
            if (instrumentCanvas) instrumentCanvas.enabled = taxi && taxi.EngineRunning;
        }
        private void LateUpdate() => Refresh();

        public void Refresh()
        {
            if (instrumentCanvas) instrumentCanvas.enabled = taxi.EngineRunning;
            if (!taxi.EngineRunning) return;
            float fuelFraction = fuel.CurrentLiters / Mathf.Max(.1f, fuel.CapacityLiters);
            speed.Show(taxi.SpeedKph / maximumDisplaySpeed);
            rpm.Show(telemetry.EngineRpm / maximumRpm);
            fuelGauge.Show(fuelFraction);
            temperature.Show(Mathf.InverseLerp(coldTemperature, maximumTemperature, telemetry.TemperatureC));
            bool blink = cockpit.SignalFlashOn;
            var signal = taxi.TurnSignal;
            left.enabled = blink && (signal == TaxiPowertrain.Signal.Left || signal == TaxiPowertrain.Signal.Hazard);
            right.enabled = blink && (signal == TaxiPowertrain.Signal.Right || signal == TaxiPowertrain.Signal.Hazard);
            hazards.enabled = blink && signal == TaxiPowertrain.Signal.Hazard;
            highBeam.enabled = taxi.HighBeam;
            parkingBrake.enabled = taxi.ParkingBrake;
            fuelWarning.enabled = fuelFraction <= lowFuelFraction;
            engineWarning.enabled = telemetry.TemperatureC >= temperatureWarning ||
                (taxi.Damage && taxi.Damage.Condition <= engineWarningCondition);

            string gear = taxi.Transmission.GearLabel;
            SetText(digitalGear, string.IsNullOrEmpty(gear) ? "" : gear.Substring(0, 1));
            string format = "F" + odometerDecimals;
            SetText(digitalDistance, (telemetry.OdometerMeters / 1000d).ToString(format) + " km  |  TRIP " +
                (telemetry.TripMeters / 1000d).ToString(format));
        }

        private static void SetText(Text label, string value)
        {
            if (label.text != value) label.text = value;
        }
    }
}
