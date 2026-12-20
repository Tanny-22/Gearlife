using UnityEngine;
using UnityEngine.InputSystem;

namespace DivingInBangkok
{
    public sealed class TaxiInput : MonoBehaviour
    {
        [SerializeField] private TaxiPowertrain powertrain;
        [SerializeField] private AutomaticTaxiTransmission automaticTransmission;
        [SerializeField] private InputAction throttle = Key("Throttle", "w");
        [SerializeField] private InputAction brake = Key("Brake", "s");
        [SerializeField] private InputAction steerLeft = Key("Steer Left", "a");
        [SerializeField] private InputAction steerRight = Key("Steer Right", "d");
        [SerializeField] private InputAction lookLeft = Key("Look Left", "q");
        [SerializeField] private InputAction lookRight = Key("Look Right", "e");
        [SerializeField] private InputAction ignition = Key("Ignition", "i");
        [SerializeField] private InputAction park = Key("Park", "1");
        [SerializeField] private InputAction reverse = Key("Reverse", "2");
        [SerializeField] private InputAction neutral = Key("Neutral", "3");
        [SerializeField] private InputAction drive = Key("Drive", "4");
        [SerializeField] private InputAction parkingBrake = Key("Parking Brake", "space");
        [SerializeField] private InputAction leftSignal = Key("Left Signal", "z");
        [SerializeField] private InputAction rightSignal = Key("Right Signal", "x");
        [SerializeField] private InputAction headlights = Key("Headlights", "h");
        [SerializeField] private InputAction seat = Key("Enter or Exit", "tab");

        [SerializeField] private InputAction mouseLook = new InputAction("Mouse Look", InputActionType.PassThrough, "<Mouse>/delta");
        [SerializeField] private InputAction forwardLock = Key("Forward Lock", "v");
        [SerializeField] private InputAction cockpitInteraction = Key("Cockpit Cursor", "leftAlt");

        [SerializeField] private InputAction highBeam = Key("High Beam", "j");
        [SerializeField] private InputAction hazardLights = Key("Hazard Lights", "b");
        [SerializeField] private UnityEngine.UI.Text drivingHint;
        [SerializeField] private BindingHint[] bindingHints;

        [System.Serializable] private sealed class BindingHint
        {
            public string action;
            public string caption;
            public UnityEngine.UI.Text label;
        }

        [SerializeField] private InputAction serviceInteraction = Key("Service Interaction", "f");
        [SerializeField] private InputAction toggleHud = Key("Toggle HUD", "u");
        [SerializeField] private InputAction toggleDriverInfo = Key("ToggleDriverInfo", "m");
        [SerializeField] private InputAction toggleCenterDisplay = Key("Toggle GPS / Music", "g");
        [SerializeField] private CenterDisplayController centerDisplay;
        public event System.Action DriverInfoRequested;
        public event System.Action HudToggleRequested;
        public event System.Action ServiceRequested;
        public event System.Action WipersRequested;
        [SerializeField] private InputAction horn = Key("Horn", "y");
        [SerializeField] private InputAction wipers = Key("Toggle Wipers", "k");
        [SerializeField] private InputAction dashboard = Key("Look at Dashboard", "p");
        [SerializeField, Tooltip("กดค้างเพื่อหันดูเบาะหลัง")] private InputAction lookBack = Key("Look at Back Seat", "c");
        private bool serviceControlsLocked;
        private bool mobileOwnsInput;
        private bool mobileOwnsSteering;
        private float mobileSteering;
        private float mobileBrakeUntil, mobileFailsafeBrake;
        private int mobileMirror;
        public bool ServiceControlsLocked => serviceControlsLocked;
        public bool MobileCanDrive => CanControl && powertrain && powertrain.IsSeated;
        public bool MobileOwnsInput => mobileOwnsInput;
        public bool MobileOwnsSteering => mobileOwnsSteering;

        public void SetMobileControls(float steer, float gas, float footBrake, int mirror, bool steeringOnly = false)
        {
            if (!MobileCanDrive) return;
            mobileOwnsInput = !steeringOnly;
            mobileOwnsSteering = true;
            mobileSteering = steer;
            mobileBrakeUntil = 0f;
            mobileMirror = steeringOnly ? 0 : mirror;
            if (steeringOnly) ApplyKeyboardAxes(steer);
            else powertrain.SetControls(steer, gas, footBrake);
        }

        public void ReleaseMobileControls(float brakeUntil, float failsafeBrake)
        {
            if (mobileOwnsInput && powertrain) powertrain.SetControls(0f, 0f, 0f);
            if (mobileOwnsSteering && !mobileOwnsInput && MobileCanDrive)
                ApplyKeyboardAxes(KeyboardSteering);
            mobileOwnsInput = mobileOwnsSteering = false;
            mobileSteering = 0f;
            mobileMirror = 0;
            mobileBrakeUntil = brakeUntil;
            mobileFailsafeBrake = failsafeBrake;
            if (MobileCanDrive && Time.unscaledTime < mobileBrakeUntil)
                powertrain.SetControls(0f, 0f, mobileFailsafeBrake);
        }

        public string RequestMobileGear(string selector, float footBrake)
        {
            if (!MobileCanDrive || !automaticTransmission) return "Automatic gear selection is unavailable.";
            var target = selector switch
            {
                "P" => AutomaticTaxiTransmission.Position.Park,
                "R" => AutomaticTaxiTransmission.Position.Reverse,
                "N" => AutomaticTaxiTransmission.Position.Neutral,
                _ => AutomaticTaxiTransmission.Position.Drive
            };
            if (target != AutomaticTaxiTransmission.Position.Park && automaticTransmission.LocksWheels && footBrake < .35f)
                return "Hold BRAKE to leave P.";
            return automaticTransmission.TrySelect(target, powertrain.SpeedMetersPerSecond) ? "" : "Stop the taxi before selecting this gear.";
        }
        private bool CanControl => Time.timeScale > 0f && !serviceControlsLocked;

        public void SetServiceControlsLocked(bool locked)
        {
            serviceControlsLocked = locked;
            if (locked)
            {
                ReleaseMobileControls(0f, 0f);
                if (powertrain) powertrain.SetControls(0f, 0f, 0f);
            }
        }

        [System.NonSerialized] private InputAction[] actions;
        public System.Collections.Generic.IReadOnlyList<InputAction> SettingActions => actions == null || actions.Length == 0 ? actions = CreateActions() : actions;

        public InputAction FindSettingAction(string name)
        {
            foreach (var action in SettingActions) if (action.name == name) return action;
            return null;
        }
        public float MirrorLook => mobileOwnsInput ? mobileMirror : Pressed(lookRight) - Pressed(lookLeft);
        public Vector2 MouseLookDelta => mouseLook.ReadValue<Vector2>();
        public bool ForwardLockPressed => !mobileOwnsInput && forwardLock.WasPressedThisFrame();
        public bool CockpitInteractionHeld => cockpitInteraction.IsPressed();
        public bool KeyboardHornHeld => isActiveAndEnabled && MobileCanDrive && !mobileOwnsInput && horn.IsPressed();
        public bool KeyboardDashboardHeld => isActiveAndEnabled && MobileCanDrive && !mobileOwnsInput && dashboard.IsPressed();
        public bool InstrumentZoomPressed => isActiveAndEnabled && MobileCanDrive && dashboard.WasPressedThisFrame();
        public bool LookBackHeld => isActiveAndEnabled && MobileCanDrive && !mobileOwnsInput && lookBack.IsPressed();

        private static InputAction Key(string name, string key) =>
            new InputAction(name, InputActionType.Button, "<Keyboard>/" + key);

        private InputAction[] CreateActions() => new[] { throttle, brake, steerLeft, steerRight, lookLeft, lookRight, ignition,
                park, reverse, neutral, drive, parkingBrake, leftSignal, rightSignal, headlights, seat,
                mouseLook, forwardLock, cockpitInteraction, hazardLights, highBeam, serviceInteraction, toggleHud, toggleDriverInfo, toggleCenterDisplay,
                horn, wipers, dashboard, lookBack };

        private void OnEnable()
        {
            foreach (InputAction action in SettingActions)
            {
                SettingsService.ApplyBinding(action);
                action.Enable();
            }
            RefreshHints();
        }

        private void OnDisable()
        {
            foreach (InputAction action in SettingActions)
                action?.Disable();

            ReleaseMobileControls(0f, 0f);
            if (powertrain)
                powertrain.SetControls(0f, 0f, 0f);
        }

        private void Update()
        {
            if (!powertrain || !CanControl) return;
            if (toggleHud.WasPressedThisFrame()) HudToggleRequested?.Invoke();
            if (serviceInteraction.WasPressedThisFrame())
            {
                ServiceRequested?.Invoke();
                if (!CanControl) return;
            }

            if (toggleCenterDisplay.WasPressedThisFrame() && centerDisplay) centerDisplay.ToggleMusicPage();
            if (toggleDriverInfo.WasPressedThisFrame()) DriverInfoRequested?.Invoke();
            // Tab (Enter or Exit) disabled for now: the driver stays seated.
            if (mobileOwnsInput) return;
            if (Time.unscaledTime < mobileBrakeUntil)
            {
                powertrain.SetControls(0f, 0f, Mathf.Max(Pressed(brake), mobileFailsafeBrake));
                return;
            }
            if (ignition.WasPressedThisFrame()) ToggleIgnition();
            if (park.WasPressedThisFrame()) SelectPark();
            if (reverse.WasPressedThisFrame()) SelectReverse();
            if (neutral.WasPressedThisFrame()) SelectNeutral();
            if (drive.WasPressedThisFrame()) SelectDrive();
            if (parkingBrake.WasPressedThisFrame()) ToggleParkingBrake();
            if (leftSignal.WasPressedThisFrame()) ToggleLeftSignal();
            if (rightSignal.WasPressedThisFrame()) ToggleRightSignal();
            if (headlights.WasPressedThisFrame()) ToggleHeadlights();
            if (hazardLights.WasPressedThisFrame()) ToggleHazards();
            if (highBeam.WasPressedThisFrame()) ToggleHighBeam();
            if (wipers.WasPressedThisFrame() && powertrain.IsSeated) WipersRequested?.Invoke();

            ApplyKeyboardAxes(mobileOwnsSteering ? mobileSteering : KeyboardSteering);
        }

        private float KeyboardSteering => Pressed(steerRight) - Pressed(steerLeft);

        private void ApplyKeyboardAxes(float steer) =>
            powertrain.SetControls(steer, Pressed(throttle), Pressed(brake));

        private void RefreshHints()
        {
            if (bindingHints != null)
                foreach (var hint in bindingHints)
                    if (hint.label && FindSettingAction(hint.action) is InputAction action)
                        hint.label.text = $"{hint.caption} [{SettingsService.KeyLabel(action).ToUpperInvariant()}]";
            if (drivingHint)
            {
                drivingHint.gameObject.SetActive(SettingsService.Current.drivingHints);
                drivingHint.text = $"{KeyLabel(throttle)}/{KeyLabel(steerLeft)}/{KeyLabel(brake)}/{KeyLabel(steerRight)} Drive   {KeyLabel(forwardLock)} View   {KeyLabel(lookLeft)}/{KeyLabel(lookRight)} Mirrors   {KeyLabel(cockpitInteraction)} Cursor   {KeyLabel(highBeam)} High beam   {KeyLabel(toggleHud)} HUD   {KeyLabel(toggleCenterDisplay)} GPS/Music   {KeyLabel(dashboard)} Instruments";
            }
        }

        private static string KeyLabel(InputAction action) => SettingsService.KeyLabel(action).ToUpperInvariant();

        private static float Pressed(InputAction action) => action.IsPressed() ? 1f : 0f;

        public void SelectPark() => Select(AutomaticTaxiTransmission.Position.Park);
        public void SelectReverse() => Select(AutomaticTaxiTransmission.Position.Reverse);
        public void SelectNeutral() => Select(AutomaticTaxiTransmission.Position.Neutral);
        public void SelectDrive() => Select(AutomaticTaxiTransmission.Position.Drive);

        private void Select(AutomaticTaxiTransmission.Position position)
        {
            if (CanControl && powertrain && powertrain.IsSeated && automaticTransmission)
                automaticTransmission.TrySelect(position, powertrain.SpeedMetersPerSecond);
        }

        public void ToggleIgnition() { if (CanControl && powertrain) powertrain.ToggleIgnition(); }
        public void ToggleParkingBrake() { if (CanControl && powertrain) powertrain.ToggleParkingBrake(); }
        public void ToggleLeftSignal() { if (CanControl && powertrain) powertrain.ToggleLeftSignal(); }
        public void ToggleRightSignal() { if (CanControl && powertrain) powertrain.ToggleRightSignal(); }
        public void ToggleHeadlights() { if (CanControl && powertrain) powertrain.ToggleHeadlights(); }
        public void ToggleHighBeam() { if (CanControl && powertrain) powertrain.ToggleHighBeam(); }
        public void ToggleHazards() { if (CanControl && powertrain) powertrain.ToggleHazards(); }
        public void ToggleSeat() { if (!CanControl || !powertrain)return; var driver=UnityEngine.Object.FindFirstObjectByType<VehicleDriverAnimation>(); if(driver && driver.taxi==powertrain && driver.RequestSeatToggle())return; powertrain.ToggleSeat(); }
    }
}
