using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DivingInBangkok
{
    public enum MobileConnectionMethod { SecureRelay, DirectLan }

    public sealed class MobileControllerManager : MonoBehaviour
    {
        [SerializeField, Range(1024, 65535)] private int port = 18765;
        [SerializeField, Range(.15f, 2f)] private float inputTimeout = .45f;
        [SerializeField, Range(0f, .8f)] private float disconnectBrake = .36f;
        [SerializeField, Range(0f, 3f)] private float disconnectBrakeSeconds = 1.1f;
        public static MobileControllerManager Current { get; private set; }
        [SerializeField, Range(5, 600)] private int pairingDurationSeconds = 120;
        [Tooltip("Optional trusted HTTPS origin served by a LAN reverse proxy to 127.0.0.1 on the service port.")]
        [SerializeField] private string secureControllerOrigin;
        [Tooltip("Optional HTTPS relay origin for pairing across Wi-Fi networks. Keep blank for LAN.")]
        [SerializeField] private string relayOrigin;
        [SerializeField] private MobileConnectionMethod connectionMethod;
        public MobileConnectionMethod ConnectionMethod => connectionMethod;
        public void SetConnectionMethod(MobileConnectionMethod value)
        {
            PlayerPrefs.SetInt("mobileController.transport", (int)value);
            if (connectionMethod == value) return;
            StopPairing();
            connectionMethod = value;
        }
        public string CredentialStatus { get; private set; } = "Not checked";
        public string SetupMessage { get; private set; } = "New PC: enter a one-use setup code from the owner PC. Phone pairing uses the QR on the previous page.";
        public string SetupCode { get; private set; }
        public float SetupCodeExpires { get; private set; }
        public bool SetupBusy { get; private set; }
        public string[] AuthorizedPcs { get; private set; } = Array.Empty<string>();
        private readonly System.Threading.CancellationTokenSource setupCancellation = new();
        private string selectedAddress;
        public bool RelayConfigured => !string.IsNullOrWhiteSpace(relayOrigin);
        public string PairingUrl { get; private set; }
        public string ControllerUrl { get; private set; }
        private string localPairingCode;
        public string PairingCode { get => relay?.Code ?? localPairingCode; private set => localPairingCode = value; }
        public int PairingSeconds => relay != null && !relay.Ready ? 0 : session?.PairingSeconds() ?? 0;
        private string previousPairingCode;
        public string Diagnostic { get; private set; }
        public bool Running => server != null || relay != null;
        public bool MobileMode { get; private set; } = true;
        public int DisplayLatency { get; private set; }

        private MobileWebServer server;
        private MobileRelay relay;
        private MobileSession session;
        private TaxiInput input;
        private TaxiPowertrain car;
        private TaxiCameraController cameraView;
        private WeatherController weather;
        private MobileTaxiHorn horn;
        private bool priorBackground, hadControl, needNeutral = true;
        private MobileControlMode activeControlMode;
        private double nextTelemetry;
        private readonly List<MobileFrame> actions = new();
        private readonly MobileVehicleState status = new();
        private static readonly string[] Selectors = { "P", "R", "N", "D" };

        private void Awake()
        {
            if (Current && Current != this) { Destroy(gameObject); return; }
            Current = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += RefreshVehicle;
            RefreshVehicle(gameObject.scene, LoadSceneMode.Single);
        }

        private void OnDestroy()
        {
            if (Current != this) return;
            setupCancellation.Cancel();
            setupCancellation.Dispose();
            SceneManager.sceneLoaded -= RefreshVehicle;
            StopPairing();
            Current = null;
        }

        private void RefreshVehicle(Scene scene, LoadSceneMode mode)
        {
            ReleaseControls(false);
            input = FindFirstObjectByType<TaxiInput>(FindObjectsInactive.Include);
            car = input ? input.GetComponent<TaxiPowertrain>() : null;
            cameraView = input ? input.GetComponentInChildren<TaxiCameraController>(true) : null;
            weather = FindFirstObjectByType<WeatherController>();
            horn = input ? input.GetComponentInChildren<MobileTaxiHorn>(true) : null;
            needNeutral = true;
        }

        public static string[] Addresses()
        {
            var addresses = new List<(bool gateway, string address)>();
            foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (nic.OperationalStatus != OperationalStatus.Up || nic.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                var props = nic.GetIPProperties();
                var gateway = props.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork);
                foreach (var item in props.UnicastAddresses)
                {
                    if (item.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                    byte[] bytes = item.Address.GetAddressBytes();
                    bool local = bytes[0] == 10 || bytes[0] == 192 && bytes[1] == 168 ||
                        bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31;
                    if (local) addresses.Add((gateway, item.Address.ToString()));
                }
            }
            return addresses.OrderByDescending(a => a.gateway).Select(a => a.address).Distinct().ToArray();
        }

        public bool StartPairing(string address)
        {
            if (connectionMethod == MobileConnectionMethod.SecureRelay) return StartRelay();
            StopPairing();
            var selected = address?.Trim();
            if (string.IsNullOrEmpty(selected)) { Diagnostic = "No private LAN address found."; return false; }
            string[] availableAddresses;
            try { availableAddresses = Addresses(); }
            catch (NetworkInformationException)
            { Diagnostic = "Unable to inspect local network adapters. Check Windows network configuration."; return false; }
            if (!availableAddresses.Contains(selected)
#if UNITY_EDITOR
                && selected != "127.0.0.1"
#endif
                )
            {
                Diagnostic = "Select a private LAN address assigned to this PC.";
                return false;
            }
            StopPairing();
            try
            {
                session = new MobileSession(inputTimeout);
                string secureOrigin = GetSecureOrigin();
                string bindAddress = secureOrigin == null ? selected : IPAddress.Loopback.ToString();
                selectedAddress = bindAddress;
                server = new MobileWebServer(bindAddress, port, Path.Combine(Application.streamingAssetsPath, "MobileController"), session, secureOrigin);
                priorBackground = Application.runInBackground;
                Application.runInBackground = true;
                ControllerUrl = (secureOrigin ?? $"http://{selected}:{port}") + "/";
                var token = session.NewPairing(Mathf.Clamp(pairingDurationSeconds, 5, 600), previousPairingCode, out var code);
                PairingCode = previousPairingCode = code;
                PairingUrl = $"{ControllerUrl}#pair={token}";
                Diagnostic = secureOrigin == null
                    ? "Direct LAN / HTTP: Classic Touch only. Motion needs trusted HTTPS. Devices must be able to reach each other on this network."
                    : "Direct LAN / HTTPS: approve the phone on this PC. The browser must trust the HTTPS certificate.";
                return true;
            }
            catch (Exception error)
            {
                server?.Dispose();
                server = null;
                session = null;
                Diagnostic = error is HttpListenerException
                    ? "Controller could not listen on the selected address/port. Check port use, Windows permissions and network policy."
                    : "Unable to start controller server. Check that the controller web assets are included.";
                if (Debug.isDebugBuild) Debug.LogWarning("Mobile controller startup: " + error.GetType().Name +
                    (error is HttpListenerException listenerError ? " / native code " + listenerError.NativeErrorCode : ""));
                return false;
            }
        }

        private bool StartRelay()
        {
            StopPairing();

            if (!Uri.TryCreate(relayOrigin?.Trim(), UriKind.Absolute, out var origin) ||
                (origin.Scheme != Uri.UriSchemeHttps
#if UNITY_EDITOR
                 && !(origin.Scheme == Uri.UriSchemeHttp && origin.IsLoopback)
#endif
                ) || origin.AbsolutePath != "/" || origin.Query.Length != 0 ||
                origin.Fragment.Length != 0 || origin.UserInfo.Length != 0)
            {
                Diagnostic = "Enter a trusted HTTPS relay origin in the controller service Inspector.";
                return false;
            }

            string hostCredential = MobileRelayCredential.Read(origin, out var credentialStatus);
            CredentialStatus = credentialStatus;
            if (string.IsNullOrWhiteSpace(hostCredential) || hostCredential.Length < 32)
            {
                Diagnostic = "The secure relay is not configured on this PC. " + CredentialStatus;
                return false;
            }

            session = new MobileSession(inputTimeout);
            var token = session.NewPairing(Mathf.Clamp(pairingDurationSeconds, 5, 600), null, out _);
            relay = new MobileRelay(origin, hostCredential, session);
            priorBackground = Application.runInBackground;
            Application.runInBackground = true;
            ControllerUrl = origin.GetLeftPart(UriPartial.Authority) + "/";
            PairingUrl = $"{ControllerUrl}#room={relay.Room}&relay={relay.Secret}&pair={token}";
            Diagnostic = "Scan QR, or open the URL and enter the six-digit code. Approve the device on this PC.";
            return true;
        }

        public void InspectCredential()
        {
            if (!TrySetupOrigin(out var origin)) { CredentialStatus = "Valid HTTPS relay address required."; return; }
            MobileRelayCredential.Read(origin, out var result);
            CredentialStatus = result;
        }

        private bool TrySetupOrigin(out Uri origin)
        {
            return Uri.TryCreate(relayOrigin?.Trim(), UriKind.Absolute, out origin) &&
                origin.Scheme == Uri.UriSchemeHttps && origin.AbsolutePath == "/" &&
                origin.Query.Length == 0 && origin.Fragment.Length == 0 && origin.UserInfo.Length == 0;
        }

        public async void IssuePcSetupCode() => await SetupRequest("issue", null);
        public async void AuthorizeThisPc(string code) => await SetupRequest("claim", code?.Trim());
        public async void RefreshAuthorizedPcs() => await SetupRequest("list", null);
        public async void RevokePc(string id) => await SetupRequest("revoke", id);

        private async System.Threading.Tasks.Task SetupRequest(string operation, string value)
        {
            if (SetupBusy) return;
            if (!TrySetupOrigin(out var origin)) { SetupMessage = "Configure a trusted HTTPS relay address first."; return; }
            if (operation == "claim" && (value == null || !System.Text.RegularExpressions.Regex.IsMatch(value, "^[A-Za-z0-9_-]{16}$")))
            { SetupMessage = "Enter the 16-character PC setup code, not the six-digit phone code."; return; }
            SetupBusy = true;
            SetupMessage = "Contacting secure relay...";
            try
            {
                var credential = operation == "claim" ? null : MobileRelayCredential.Read(origin);
                if (operation != "claim" && string.IsNullOrEmpty(credential))
                    throw new InvalidOperationException("Use the original authorized owner PC for this action.");
                // Stage protected storage before claim; preserve the existing working credential on failed setup.
                string newCredential = null;
                if (operation == "claim")
                {
                    var existing = MobileRelayCredential.Read(origin);
                    if (!string.IsNullOrEmpty(existing) && !existing.StartsWith("dib1.", StringComparison.Ordinal))
                        throw new InvalidOperationException("This is the owner PC. Use setup codes on the new PC instead.");
                    newCredential = MobileRelayEnrollment.NewCredential();
                    MobileRelayCredential.Write(origin, newCredential, true);
                }
                var result = await MobileRelayEnrollment.Send(origin, operation, credential,
                    new MobileRelayEnrollment.Body { code = operation == "claim" ? value : null,
                        credential = newCredential, id = operation == "revoke" ? value : null }, setupCancellation.Token);
                if (!this) return;
                if (operation == "issue")
                {
                    if (result.status != "issued" || result.code == null || result.code.Length != 16)
                        throw new InvalidOperationException("Invalid relay setup response.");
                    SetupCode = result.code;
                    SetupCodeExpires = Time.realtimeSinceStartup + result.seconds;
                    SetupMessage = "On the NEW PC: PC Connection Setup > enter this one-use code > Authorize This PC. Expires in 5 minutes. Keep this code private.";
                }
                else if (operation == "claim")
                {
                    if (result.status != "enrolled") throw new InvalidOperationException("PC authorization did not complete.");
                    MobileRelayCredential.CommitPending();
                    StopPairing();
                    SetConnectionMethod(MobileConnectionMethod.SecureRelay);
                    InspectCredential();
                    SetupMessage = "This PC is authorized. Return and Start Pairing, scan QR, then approve the phone.";
                }
                else if (operation == "list")
                {
                    AuthorizedPcs = result.devices == null ? Array.Empty<string>() : Array.ConvertAll(result.devices, x => x.id);
                    SetupMessage = "Authorized PCs: " + AuthorizedPcs.Length + ". Select a PC ID to revoke. The owner PC is not in this list.";
                }
                else
                {
                    AuthorizedPcs = AuthorizedPcs.Where(x => x != value).ToArray();
                    SetupMessage = "PC authorization revoked. Its current relay sessions are closed.";
                }
            }
            catch (OperationCanceledException) { if (this) SetupMessage = "Setup cancelled or timed out. Request a fresh code if needed."; }
            catch (InvalidOperationException error) { if (this) SetupMessage = error.Message; }
            catch (Exception error)
            {
                if (this) SetupMessage = "PC setup could not complete. Check internet access and Windows storage permissions. No TLS bypass was used.";
                if (Debug.isDebugBuild) Debug.LogWarning("Mobile PC setup: " + error.GetType().Name);
            }
            finally { if (this) { SetupBusy = false; InspectCredential(); } }
        }

        public string ConnectionDiagnostics()
        {
            string relayAddress = TrySetupOrigin(out var origin) ? origin.GetLeftPart(UriPartial.Authority) : "Not configured";
            string secure = connectionMethod == MobileConnectionMethod.SecureRelay
                ? "Trusted HTTPS required" : string.IsNullOrWhiteSpace(secureControllerOrigin) ? "HTTP / touch only" : "HTTPS proxy / browser trust required";
            string connection = Connection(out _, out _);
            string service = server != null ? "LAN listener running" : relay == null ? "Stopped"
                : relay.Ready ? "Relay connected" : relay.Failed ? "Relay stopped" : "Relay connecting";
            return "Method: " + connectionMethod + " | Status: " + connection +
                " | Service: " + service +
                "\nLocal bind: " + (selectedAddress ?? "Not listening") + " | LAN port: " + port +
                "\nRelay: " + relayAddress + "\nCredential: " + CredentialStatus +
                "\nSecure context: " + secure + "\nPairing: " + (PairingSeconds > 0 ? "Open" : "Closed") +
                "\nLast status: " + (Diagnostic ?? "Not started");
        }

        private string GetSecureOrigin()
        {
            if (string.IsNullOrWhiteSpace(secureControllerOrigin)) return null;
            if (!Uri.TryCreate(secureControllerOrigin.Trim(), UriKind.Absolute, out var uri) ||
                uri.Scheme != Uri.UriSchemeHttps || uri.AbsolutePath != "/" ||
                uri.Query.Length != 0 || uri.Fragment.Length != 0 || uri.UserInfo.Length != 0)
                throw new ArgumentException("Enter an HTTPS origin with no path in the controller service Inspector.");

            return uri.GetLeftPart(UriPartial.Authority);
        }

        public void StopPairing()
        {
            if (Running)
            {
                session.Reset();
                server?.Dispose();
                relay?.Dispose();
                server = null;
                relay = null;
                session = null;
                Application.runInBackground = priorBackground;
            }
            selectedAddress = null;
            PairingUrl = ControllerUrl = PairingCode = null;
            ReleaseControls(hadControl);
            Diagnostic = "Disconnected.";
        }

        public void Decide(bool approve)
        {
            session?.Decide(approve);
            if (approve && PairingSeconds == 0) PairingUrl = PairingCode = null;
        }

        public void SelectMobile(bool value)
        {
            MobileMode = value;
            if (!value) ReleaseControls(false);
        }

        public string Connection(out string device, out bool pending)
        {
            if (relay == null || relay.Ready)
                if (session != null) return session.Status(out device, out pending);
            device = null;
            pending = false;
            return relay == null ? "Disconnected" : relay.Failed ? "Relay unavailable" : "Connecting to relay";
        }

        private void LateUpdate()
        {
            if (session == null) return;
            if (relay != null && relay.Failed)
            {
                session.Reset();
                if (hadControl) ReleaseControls(true);
                Diagnostic = "Secure relay unavailable. Check internet access and PC authorization, then regenerate QR. " + relay.FailureDetail;
                return;
            }
            bool available = MobileMode && input && input.isActiveAndEnabled && input.MobileCanDrive;
            bool live = session.Consume(available, actions, out var frame, out int ack);
            if (!live)
            {
                DisplayLatency = 0;
                if (hadControl) ReleaseControls(true);
            }
            else if (!available)
            {
                if (hadControl) ReleaseControls(false);
                needNeutral = true;
            }
            else if (frame != null)
            {
                DisplayLatency = frame.rtt;
                ApplyFrame(frame);
            }

            status.ack = ack;
            if (Time.unscaledTimeAsDouble < nextTelemetry) return;
            nextTelemetry = Time.unscaledTimeAsDouble + .04;
            status.speed = car ? car.SpeedKph : 0;
            status.gear = car ? car.Transmission.GearLabel : "-";
            status.automatic = car && car.Transmission is AutomaticTaxiTransmission;
            status.selector = status.automatic ? Selectors[Mathf.RoundToInt(car.Transmission.SelectorPosition * 3f)] : "-";
            status.signal = car ? car.TurnSignal.ToString().ToLowerInvariant() : "off";
            status.engine = car && car.EngineRunning;
            status.parkingBrake = car && car.ParkingBrake;
            status.headlights = car && car.Headlights;
            status.wiperAvailable = weather && weather.HasWipers;
            status.wipers = status.wiperAvailable && weather.WipersActive;
            status.hornAvailable = horn;
            status.driving = available;
            status.mode = MobileMode ? "Mobile" : "Keyboard";
            status.connection = live ? "connected" : "waiting";
            status.feedback = session.Feedback();
            session.Publish(JsonUtility.ToJson(status));
        }

        private void ApplyFrame(MobileFrame frame)
        {
            if (frame.blocked || frame.controlMode != activeControlMode)
            {
                ReleaseControls(false);
                activeControlMode = frame.controlMode;
                if (frame.blocked) return;
            }

            bool hybrid = activeControlMode == MobileControlMode.Hybrid;
            if (needNeutral)
            {
                if (Mathf.Abs(frame.steer) > .01f || (!hybrid && !IsNeutral(frame))) return;
                needNeutral = false;
                actions.Clear();
            }
            hadControl = true;
            if (!hybrid)
            {
                foreach (var command in actions)
                    if (command.controlMode == activeControlMode) Execute(command);
                cameraView?.SetMobileView(frame.dashboard);
                SetHorn(frame.horn);
            }
            input.SetMobileControls(frame.steer, frame.gas, frame.brake, frame.mirror, hybrid);
        }

        private static bool IsNeutral(MobileFrame frame) => frame.gas <= .01f && frame.brake <= .01f &&
            Mathf.Abs(frame.steer) <= .01f && !frame.horn && frame.mirror == 0 && !frame.dashboard;

        private void ReleaseControls(bool applyBrake)
        {
            hadControl = false;
            needNeutral = true;
            bool fullMobile = activeControlMode != MobileControlMode.Hybrid;
            float brakeUntil = applyBrake && fullMobile ? Time.unscaledTime + disconnectBrakeSeconds : 0f;
            if (input) input.ReleaseMobileControls(brakeUntil, disconnectBrake);
            cameraView?.SetMobileView(false);
            SetHorn(false);
            if (applyBrake) Diagnostic = "Controller disconnected. Keyboard is available.";
        }

        private void SetHorn(bool held)
        {
            if (horn) horn.SetMobileHeld(held);
        }

        private void Execute(MobileFrame frame)
        {
            var action = frame.action;
            string feedback = "";
            switch (action)
            {
                case "P": case "R": case "N": case "D":
                    feedback = input.RequestMobileGear(action, frame.brake);
                    break;
                case "engine":
                    bool prior = car.EngineRunning;
                    input.ToggleIgnition();
                    if (prior == car.EngineRunning) feedback = "Engine start refused. Select P or N and check fuel.";
                    break;
                case "parking": input.ToggleParkingBrake(); break;
                case "left": input.ToggleLeftSignal(); break;
                case "right": input.ToggleRightSignal(); break;
                case "hazard": input.ToggleHazards(); break;
                case "lights": input.ToggleHeadlights(); break;
                case "wipers":
                    if (weather && weather.HasWipers) weather.ToggleManualWipers();
                    break;
                case "forward": cameraView?.FaceForward(); break;
            }
            session.Feedback(feedback);
        }
    }
}

