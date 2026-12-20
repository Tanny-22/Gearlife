using UnityEngine;

namespace DivingInBangkok
{
    public sealed class TaxiCameraController : MonoBehaviour
    {
        [SerializeField] private TaxiPowertrain taxi;
        [SerializeField] private TaxiInput input;
        [SerializeField] private Camera driverCamera;
        [SerializeField] private Transform forwardView;
        [SerializeField] private Transform standingView;
        [SerializeField] private Transform leftMirrorTarget;
        [SerializeField] private Transform rightMirrorTarget;
        [SerializeField] private Transform dashboardTarget;
        [SerializeField] private Transform instrumentTarget;
        [SerializeField, Range(12f,45f)] private float instrumentZoomFieldOfView = 18f;
        [SerializeField] private bool startForwardLocked = true;
        [SerializeField, Min(0f)] private float mouseSensitivity = .14f;
        [SerializeField, Min(0f)] private float verticalSensitivity = .12f;
        [SerializeField, Range(0f, 150f)] private float horizontalLimit = 94f;
        [SerializeField, Range(0f, 80f)] private float verticalLimit = 48f;
        [SerializeField, Min(.1f)] private float cameraSmoothing = 14f;
        [SerializeField, Min(.1f)] private float returnSpeed = 10f;
        [SerializeField, Min(.1f)] private float seatTransitionSpeed = 9f;
        [SerializeField, Range(35f, 105f)] private float fieldOfView = 68f;
        [Header("มองเบาะหลัง (กดค้าง C)")]
        [SerializeField, Tooltip("จุดที่หันไปมอง เช่น เบาะผู้โดยสาร (เว้นว่าง = ใช้มุมด้านล่าง)")] private Transform backSeatTarget;
        [SerializeField, Range(-180f, 180f), Tooltip("หันซ้าย(-)/ขวา(+) กี่องศา")] private float lookBackYaw = -150f;
        [SerializeField, Range(-30f, 45f), Tooltip("ก้มลงกี่องศา")] private float lookBackPitch = 14f;
        [SerializeField, Tooltip("ขยับหัวตอนหันหลัง (เมตร, ในรถ)")] private Vector3 lookBackLean = new Vector3(-.12f, .02f, -.05f);
        public bool IsLookingBack { get; private set; }

        private float yaw;
        private float pitch;
        private bool mouseLookWasActive;
        private bool ownsCursor;
        private bool driverInfoOpen, mobileDashboard;
        public bool IsInstrumentZoomed { get; private set; }

        public void ToggleInstrumentZoom()
        {
            if (!taxi || !taxi.IsSeated || !input || !input.MobileCanDrive || driverInfoOpen) return;
            IsInstrumentZoomed = !IsInstrumentZoomed;
        }

        public void SetMobileView(bool dashboard) => mobileDashboard = dashboard;

        public void FaceForward()
        {
            IsInstrumentZoomed = false;
            IsForwardLocked = true;
            yaw = pitch = 0f;
            mouseLookWasActive = false;
        }
        private CursorLockMode previousCursorLock;
        private bool previousCursorVisibility;

        public bool IsForwardLocked { get; private set; }
        public float LookYaw => yaw;

        private void Awake()
        {
            if (!taxi || !input || !driverCamera || !forwardView || !standingView ||
                !leftMirrorTarget || !rightMirrorTarget)
            {
                Debug.LogError("Taxi driver camera references are incomplete.", this);
                enabled = false;
                return;
            }

            IsForwardLocked = startForwardLocked;
            driverCamera.fieldOfView = fieldOfView;
        }

        public void SetDriverInfoOpen(bool open)
        {
            driverInfoOpen = open;
            mouseLookWasActive = false;
            if (open) ReleaseCursor();
        }

        private void LateUpdate() => UpdateView(Time.deltaTime, Application.isFocused);

        private void UpdateView(float deltaTime, bool hasFocus)
        {
            if (deltaTime <= 0f || driverInfoOpen || !input.isActiveAndEnabled || input.ServiceControlsLocked)
            {
                mouseLookWasActive = false;
                ReleaseCursor();
                return;
            }

            bool seated = taxi.IsSeated;
            if (!seated) IsInstrumentZoomed = false;
            if (input.InstrumentZoomPressed) ToggleInstrumentZoom();
            if (seated && input.ForwardLockPressed)
            {
                IsForwardLocked = !IsForwardLocked;
                yaw = pitch = 0f;
                mouseLookWasActive = false;
            }

            bool mouseLookActive = seated && !IsInstrumentZoomed && !IsForwardLocked && !input.MobileOwnsInput &&
                !input.CockpitInteractionHeld && hasFocus;
            if (mouseLookActive)
                CaptureCursor();
            else
                ReleaseCursor();

            if (mouseLookActive && mouseLookWasActive)
            {
                Vector2 delta = input.MouseLookDelta * Mathf.Clamp(SettingsService.Current.mouse, .35f, 2.25f);
                yaw = Mathf.Clamp(yaw + delta.x * mouseSensitivity, -horizontalLimit, horizontalLimit);
                pitch = Mathf.Clamp(pitch - delta.y * verticalSensitivity, -verticalLimit, verticalLimit);
            }
            mouseLookWasActive = mouseLookActive;

            Transform anchor = seated ? forwardView : standingView;
            Quaternion rotation = anchor.localRotation;
            float response = returnSpeed;
            bool zooming = seated && IsInstrumentZoomed && instrumentTarget;
            bool showingDashboard = dashboardTarget && mobileDashboard;
            IsLookingBack = seated && !zooming && input.LookBackHeld;
            if (IsLookingBack)
            {
                if (backSeatTarget)
                {
                    Vector3 direction = transform.InverseTransformDirection(backSeatTarget.position - driverCamera.transform.position);
                    rotation = direction.sqrMagnitude > .0001f ? Quaternion.LookRotation(direction, Vector3.up) : rotation;
                }
                else
                    rotation = Quaternion.AngleAxis(lookBackYaw, Vector3.up) * anchor.localRotation * Quaternion.AngleAxis(lookBackPitch, Vector3.right);
                response = cameraSmoothing;
            }
            else if (seated && (zooming || showingDashboard || ((IsForwardLocked || input.MobileOwnsInput) && input.MirrorLook != 0f)))
            {
                Transform target = zooming ? instrumentTarget : showingDashboard ? dashboardTarget : input.MirrorLook < 0f ? leftMirrorTarget : rightMirrorTarget;
                Vector3 direction = transform.InverseTransformDirection(target.position - forwardView.position);
                if (direction.sqrMagnitude > .0001f)
                    rotation = Quaternion.LookRotation(direction, Vector3.up);
                response = cameraSmoothing;
            }
            else if (seated && !IsForwardLocked)
            {
                rotation = Quaternion.AngleAxis(yaw, Vector3.up) * anchor.localRotation *
                           Quaternion.AngleAxis(pitch, Vector3.right);
                response = cameraSmoothing;
            }

            driverCamera.fieldOfView = Mathf.Lerp(driverCamera.fieldOfView, zooming ? instrumentZoomFieldOfView : fieldOfView, Blend(cameraSmoothing, deltaTime));
            Transform view = driverCamera.transform;
            view.localPosition = Vector3.Lerp(view.localPosition, anchor.localPosition + (IsLookingBack ? lookBackLean : Vector3.zero),Blend(seatTransitionSpeed, deltaTime));
            view.localRotation = Quaternion.Slerp(view.localRotation, rotation, Blend(response / Mathf.Clamp(SettingsService.Current.smoothing, .4f, 2.5f), deltaTime));
        }

        private static float Blend(float response, float deltaTime) => 1f - Mathf.Exp(-response * deltaTime);

        private void CaptureCursor()
        {
            if (ownsCursor)
                return;

            previousCursorLock = Cursor.lockState;
            previousCursorVisibility = Cursor.visible;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            ownsCursor = true;
        }

        private void ReleaseCursor()
        {
            if (!ownsCursor)
                return;

            Cursor.lockState = previousCursorLock;
            Cursor.visible = previousCursorVisibility;
            ownsCursor = false;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus) return;
            mouseLookWasActive = false;
            ReleaseCursor();
        }

        private void OnDisable() => ReleaseCursor();
    }
}
