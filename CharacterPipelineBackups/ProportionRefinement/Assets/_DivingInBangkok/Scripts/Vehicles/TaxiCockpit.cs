using UnityEngine;

namespace DivingInBangkok
{
    public sealed class TaxiCockpit : MonoBehaviour
    {
        [SerializeField] private TaxiPowertrain taxi;
        [SerializeField] private Transform steeringWheel;
        [Tooltip("Optional separate selector mesh. Input/transmission work without a visual actuator.")]
        [SerializeField] private Transform gearLever;
        [Tooltip("Optional separate ignition mesh. Ignition input is independent of this visual.")]
        [SerializeField] private Transform ignitionSwitch;
        [SerializeField] private WheelCollider[] wheelColliders;
        [SerializeField] private Transform[] wheelMeshes;
        [SerializeField] private GameObject[] leftIndicators;
        [SerializeField] private GameObject[] rightIndicators;
        [SerializeField] private Light[] headlights;
        [SerializeField] private Canvas cockpitCanvas;
        [SerializeField, Min(0.1f)] private float actuatorResponse = 9f;
        [SerializeField, Min(0.1f)] private float signalHalfPeriod = 0.36f;
        [SerializeField] private float steeringWheelRatio = 4f;
        [SerializeField] private Vector3 steeringAxis = Vector3.forward;
        [Tooltip("Rotation center in the steering mesh local coordinates; preserves an imported mesh with an offset origin.")]
        [SerializeField] private Vector3 steeringPivot;
        [SerializeField] private float selectorTravel = 0.15f;

        [SerializeField, Min(1f)] private float highBeamIntensity = 1.7f;
        [SerializeField, Min(1f)] private float highBeamRange = 1.6f;
        private Vector2[] lowBeamSettings;
        public bool SignalFlashOn => Mathf.Repeat(Time.time, 2f * signalHalfPeriod) < signalHalfPeriod;

        private Quaternion steeringRest;
        private Vector3 steeringRestPosition;
        private Quaternion ignitionRest;
        private Vector3 leverRest;

        private void Awake()
        {
            if (!taxi ||
                !steeringWheel || !cockpitCanvas ||
                wheelColliders.Length != wheelMeshes.Length)
            {
                Debug.LogError("Taxi cockpit references are incomplete.", this);
                enabled = false;
                return;
            }

            lowBeamSettings = new Vector2[headlights.Length];
            for (int i = 0; i < headlights.Length; i++)
                lowBeamSettings[i] = new Vector2(headlights[i].intensity, headlights[i].range);
            steeringRest = steeringWheel.localRotation;
            steeringRestPosition = steeringWheel.localPosition;
            if (ignitionSwitch) ignitionRest = ignitionSwitch.localRotation;
            if (gearLever) leverRest = gearLever.localPosition;
            if (cockpitCanvas && cockpitCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
                cockpitCanvas.transform.SetParent(null, false);
        }

        private void OnEnable()
        {
            if (cockpitCanvas) cockpitCanvas.enabled = true;
        }

        private void OnDisable()
        {
            if (cockpitCanvas) cockpitCanvas.enabled = false;
        }

        private void OnDestroy()
        {
            if (cockpitCanvas && !cockpitCanvas.transform.parent)
                Destroy(cockpitCanvas.gameObject);
        }

        private void LateUpdate() => RefreshView(Time.deltaTime);

        public void RefreshView(float deltaTime)
        {
            float blend = 1f - Mathf.Exp(-actuatorResponse * deltaTime);
            Quaternion steeringTurn = Quaternion.AngleAxis(-taxi.SteeringDegrees * steeringWheelRatio, steeringAxis.normalized);
            steeringWheel.localRotation = steeringRest * steeringTurn;
            Vector3 pivotOffset = Vector3.Scale(steeringPivot, steeringWheel.localScale);
            steeringWheel.localPosition = steeringRestPosition + steeringRest * (pivotOffset - steeringTurn * pivotOffset);
            Vector3 selectedGear = leverRest + Vector3.back * (taxi.Transmission.SelectorPosition * selectorTravel);
            if (gearLever) gearLever.localPosition = Vector3.Lerp(gearLever.localPosition, selectedGear, blend);
            Quaternion selectedIgnition = ignitionRest * Quaternion.Euler(0f, 0f, taxi.EngineRunning ? -45f : 0f);
            if (ignitionSwitch) ignitionSwitch.localRotation = Quaternion.Slerp(ignitionSwitch.localRotation, selectedIgnition, blend);

            for (int i = 0; i < wheelColliders.Length; i++)
            {
                wheelColliders[i].GetWorldPose(out Vector3 position, out Quaternion rotation);
                wheelMeshes[i].SetPositionAndRotation(position, rotation);
            }

            bool flash = SignalFlashOn;
            SetIndicators(leftIndicators, flash && (taxi.TurnSignal == TaxiPowertrain.Signal.Left || taxi.TurnSignal == TaxiPowertrain.Signal.Hazard));
            SetIndicators(rightIndicators, flash && (taxi.TurnSignal == TaxiPowertrain.Signal.Right || taxi.TurnSignal == TaxiPowertrain.Signal.Hazard));
            for (int i = 0; i < headlights.Length; i++)
            {
                headlights[i].enabled = taxi.Headlights;
                headlights[i].intensity = lowBeamSettings[i].x * (taxi.HighBeam ? highBeamIntensity : 1f);
                headlights[i].range = lowBeamSettings[i].y * (taxi.HighBeam ? highBeamRange : 1f);
            }
        }

        private static void SetIndicators(GameObject[] lamps, bool visible)
        {
            foreach (GameObject lamp in lamps)
                if (lamp.activeSelf != visible)
                    lamp.SetActive(visible);
        }
    }
}
