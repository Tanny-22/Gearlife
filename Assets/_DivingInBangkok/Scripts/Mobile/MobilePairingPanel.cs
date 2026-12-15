using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using QRCoder;

namespace DivingInBangkok
{
    public sealed class MobilePairingPanel : MonoBehaviour
    {
        [SerializeField] private MobileControllerManager managerPrefab;
        [SerializeField] private Toggle enableController;
        [SerializeField] private Dropdown network, controlMode;
        [SerializeField] private TMP_Text status, device, latency, address, diagnostics;
        [SerializeField] private TMP_Text pairingDigits, expiration;
        [SerializeField] private RawImage qr;
        [SerializeField] private GameObject approval;
        [SerializeField] private Button start, approve, deny, regenerate, disconnect;
        [Header("PC connection setup (authored in prefab)")]
        [SerializeField] private Dropdown transport, authorizedPcs;
        [SerializeField] private GameObject setupPage;
        [SerializeField] private Button openSetup, closeSetup, issueSetup, redeemSetup, listPcs, revokePc, copySetup, copyDiagnostics;
        [SerializeField] private TMP_InputField setupInput;
        [SerializeField] private TMP_Text setupMessage, setupCodeText, connectionDetails;
        private string[] displayedPcs = Array.Empty<string>();
        private const string TransportKey = "mobileController.transport";
        private const string EnabledKey = "mobileController.enabled";
        private string shownUrl;
        private Texture2D texture;
        private string[] choices = Array.Empty<string>();
        private double nextRefresh;

        private void Awake()
        {
            start.onClick.AddListener(BeginPairing);
            transport.onValueChanged.AddListener(value =>
            {
                PlayerPrefs.SetInt(TransportKey, value);
                EnsureManager().SetConnectionMethod((MobileConnectionMethod)value);
                Refresh();
            });
            openSetup.onClick.AddListener(() => { EnsureManager().InspectCredential(); setupPage.SetActive(true); gameObject.SetActive(false); Refresh(); });
            closeSetup.onClick.AddListener(() => { setupInput.text = ""; setupPage.SetActive(false); gameObject.SetActive(true); });
            issueSetup.onClick.AddListener(() => EnsureManager().IssuePcSetupCode());
            redeemSetup.onClick.AddListener(() => { string code = setupInput.text; setupInput.text = ""; EnsureManager().AuthorizeThisPc(code); });
            listPcs.onClick.AddListener(() => EnsureManager().RefreshAuthorizedPcs());
            revokePc.onClick.AddListener(() =>
            {
                if (displayedPcs.Length > 0) EnsureManager().RevokePc(displayedPcs[Mathf.Clamp(authorizedPcs.value, 0, displayedPcs.Length - 1)]);
            });
            copySetup.onClick.AddListener(() =>
            {
                var manager = EnsureManager();
                if (manager.SetupCodeExpires > Time.realtimeSinceStartup) GUIUtility.systemCopyBuffer = manager.SetupCode ?? "";
            });
            copyDiagnostics.onClick.AddListener(() => GUIUtility.systemCopyBuffer = EnsureManager().ConnectionDiagnostics());
            regenerate.onClick.AddListener(BeginPairing);
            disconnect.onClick.AddListener(() => MobileControllerManager.Current?.StopPairing());
            approve.onClick.AddListener(() => MobileControllerManager.Current?.Decide(true));
            deny.onClick.AddListener(() => MobileControllerManager.Current?.Decide(false));
            controlMode.onValueChanged.AddListener(mode => MobileControllerManager.Current?.SelectMobile(mode == 1));
            enableController.onValueChanged.AddListener(enabled =>
            {
                PlayerPrefs.SetInt(EnabledKey, enabled ? 1 : 0);
                if (!enabled) MobileControllerManager.Current?.StopPairing();
                Refresh();
            });
        }

        public void RefreshSetup() => Refresh();

        private MobileControllerManager EnsureManager()
        {
            var manager = MobileControllerManager.Current;
            if (!manager) { manager = Instantiate(managerPrefab); manager.SetConnectionMethod((MobileConnectionMethod)transport.value); }
            return manager;
        }

        private void OnEnable()
        {
            transport.SetValueWithoutNotify(MobileControllerManager.Current ? (int)MobileControllerManager.Current.ConnectionMethod : PlayerPrefs.GetInt(TransportKey, managerPrefab.RelayConfigured ? 0 : 1));
            enableController.SetIsOnWithoutNotify(PlayerPrefs.GetInt(EnabledKey, 0) != 0);
            try
            {
                var values = new List<string>(MobileControllerManager.Addresses());
#if UNITY_EDITOR
                values.Add("127.0.0.1");
#endif
                choices = values.ToArray();
            }
            catch (Exception)
            {
                choices = Array.Empty<string>();
            }
            network.ClearOptions();
            network.AddOptions(new List<string>(choices.Length > 0 ? choices : new[] { "No private LAN address" }));
            Refresh();
        }

        private void Update()
        {
            if (Time.unscaledTimeAsDouble < nextRefresh) return;
            nextRefresh = Time.unscaledTimeAsDouble + .15;
            Refresh();
        }

        public void BeginPairing()
        {
            if (!enableController.isOn) return;
            var manager = MobileControllerManager.Current;
            if (!manager) manager = Instantiate(managerPrefab);
            manager.SetConnectionMethod((MobileConnectionMethod)transport.value);
            manager.StartPairing(choices.Length == 0 ? null : choices[Mathf.Clamp(network.value, 0, choices.Length - 1)]);
            manager.SelectMobile(controlMode.value == 1);
            Refresh();
        }

        private void Refresh()
        {
            var manager = MobileControllerManager.Current;
            string label = null;
            bool pending = false;
            string connection = manager ? manager.Connection(out label, out pending) : "Disconnected";
            status.text = connection;
            device.text = string.IsNullOrEmpty(label) ? "—" : label;
            latency.text = manager && manager.DisplayLatency > 0 ? $"{manager.DisplayLatency} ms" : "—";
            diagnostics.text = manager
                ? manager.Diagnostic
                : "Connect the phone to the same network as this PC.";
            approval.SetActive(pending);
            bool secureRelay = transport.value == 0;
            network.interactable = !secureRelay && !(manager && manager.Running);
            transport.interactable = !(manager && manager.SetupBusy);
            bool canPair = secureRelay || choices.Length > 0;
            start.interactable = enableController.isOn && canPair && !(manager && manager.Running);
            regenerate.interactable = enableController.isOn && canPair && manager && manager.Running;
            disconnect.interactable = manager && manager.Running;
            if (manager) controlMode.SetValueWithoutNotify(manager.MobileMode ? 1 : 0);
            int seconds = manager ? manager.PairingSeconds : 0;
            var url = seconds > 0 ? manager.PairingUrl : null;
            address.text = manager ? manager.ControllerUrl ?? "" : "";
            if (pairingDigits) pairingDigits.text = seconds > 0 && manager.PairingCode != null
                ? $"Code  {manager.PairingCode}" : "—";
            if (expiration) expiration.text = seconds > 0 ? $"Expires in {seconds / 60}:{seconds % 60:00}"
                : manager && manager.Running && connection == "Disconnected" ? "Generate a new code" : "";
            if (url != shownUrl) ShowQr(url);
            if (manager)
            {
                setupMessage.text = manager.SetupMessage;
                bool codeLive = manager.SetupCodeExpires > Time.realtimeSinceStartup && !string.IsNullOrEmpty(manager.SetupCode);
                setupCodeText.text = codeLive ? manager.SetupCode + "  (" + Mathf.CeilToInt(manager.SetupCodeExpires - Time.realtimeSinceStartup) + "s)" : "No active PC setup code";
                copySetup.interactable = codeLive;
                issueSetup.interactable = redeemSetup.interactable = listPcs.interactable = !manager.SetupBusy;
                revokePc.interactable = !manager.SetupBusy && manager.AuthorizedPcs.Length > 0;
                connectionDetails.text = manager.ConnectionDiagnostics();
                if (!System.Linq.Enumerable.SequenceEqual(displayedPcs, manager.AuthorizedPcs))
                {
                    displayedPcs = manager.AuthorizedPcs;
                    authorizedPcs.ClearOptions();
                    authorizedPcs.AddOptions(new List<string>(displayedPcs.Length > 0 ? displayedPcs : new[] { "No authorized PCs listed" }));
                }
            }
        }

        private void ShowQr(string url)
        {
            shownUrl = url;
            if (texture) Destroy(texture);
            qr.texture = null;
            qr.gameObject.SetActive(false);
            if (url == null) return;
            using var code = QRCodeGenerator.GenerateQrCode(url, QRCodeGenerator.ECCLevel.M);
            int side = code.ModuleMatrix.Count;
            var pixels = new Color32[side * side];
            for (int y = 0; y < side; y++)
                for (int x = 0; x < side; x++)
                    pixels[(side - y - 1) * side + x] = code.ModuleMatrix[y][x] ? new Color32(10, 13, 20, 255) : new Color32(255, 255, 255, 255);
            texture = new Texture2D(side, side, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            qr.texture = texture;
            qr.gameObject.SetActive(true);
        }

        private void OnDestroy()
        {
            if (texture) Destroy(texture);
        }
    }
}

