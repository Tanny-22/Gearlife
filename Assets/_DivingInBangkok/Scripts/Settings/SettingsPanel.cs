using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DivingInBangkok
{
    public sealed class SettingsPanel : MonoBehaviour
    {
        public enum Category { Video, Graphics, Audio, Controls, Gameplay }
        public enum Option { Resolution, WindowMode, VSync, Fps, Quality, Shadows, Texture, RenderScale,
            AmbientOcclusion, Master, Music, Vehicle, Environment, Ui, Mouse, Steering, Smoothing, Hud, Guidance, Hints }

        [Serializable] private sealed class OptionRow
        {
            public Option option;
            public Slider slider;
            public Dropdown dropdown;
            public Toggle toggle;
            public TMP_Text value;
        }

        [Serializable] private sealed class BindingRow
        {
            public string action;
            public Button button;
            public TMP_Text key;
        }

        [SerializeField] private SettingsConfig config;
        [SerializeField] private Button[] tabs;
        [SerializeField] private GameObject[] pages;
        [SerializeField] private TMP_Text[] categoryLabels;
        [SerializeField] private GameObject[] selectedMarkers;
        [SerializeField] private TMP_Text message, dialogText;
        [SerializeField] private GameObject confirmDialog;
        [SerializeField] private CanvasGroup categoryContent;
        [SerializeField] private Button apply, reset, back, cancel, dialogApply, dialogDiscard, dialogCancel;
        [SerializeField] private AudioSource uiAudio;
        [SerializeField] private OptionRow[] options;
        [SerializeField] private BindingRow[] rows;
        [SerializeField] private UnityEvent onBack;

        private SettingsService.Data pending;
        private Category selected;
        private readonly List<Vector2Int> resolutions = new();
        private static readonly int[] FrameLimits = { 30, 60, 120, -1 };
        private InputActionRebindingExtensions.RebindingOperation capture;
        private InputAction captureAction;
        private string capturedPath;
        private enum ResetScope { Category, Bindings, Sensitivity }
        private ResetScope resetScope;
        private bool resetDialog;
        private bool previewingAudio;
        private static int captureCount;
        private static int lastCaptureFrame = -1;

        public static bool SuppressPauseShortcut => captureCount > 0 || Time.frameCount == lastCaptureFrame;
        private bool IsDirty => JsonUtility.ToJson(pending) != JsonUtility.ToJson(SettingsService.Current);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCaptureState()
        {
            captureCount = 0;
            lastCaptureFrame = -1;
        }

        private void Awake()
        {
            for (int i = 0; i < tabs.Length; i++)
            {
                var category = (Category)i;
                tabs[i].onClick.AddListener(() => SelectCategory(category));
            }

            foreach (var row in options)
            {
                if (row.slider) row.slider.onValueChanged.AddListener(value => Change(row.option, value));
                if (row.dropdown) row.dropdown.onValueChanged.AddListener(value => Change(row.option, value));
                if (row.toggle) row.toggle.onValueChanged.AddListener(value => Change(row.option, value ? 1f : 0f));
            }

            foreach (var row in rows) row.button.onClick.AddListener(() => BeginRebind(row.action));
            apply.onClick.AddListener(Apply);
            reset.onClick.AddListener(ResetToDefault);
            back.onClick.AddListener(Close);
            cancel.onClick.AddListener(CancelRebind);
            dialogApply.onClick.AddListener(ConfirmDialog);
            dialogDiscard.onClick.AddListener(DiscardAndClose);
            dialogCancel.onClick.AddListener(HideDialog);
        }

        private void OnEnable()
        {
            pending = SettingsService.CopyCurrent();
            BuildDisplayOptions();
            SetCaptureUi(false);
            HideDialog();
            SelectCategory(Category.Video);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(tabs[0].gameObject);
            message.text = "";
        }

        private void OnDisable()
        {
            CancelRebind();
            if (previewingAudio) SettingsService.ApplyMixer(config.Mixer);
            previewingAudio = false;
        }

        public void SelectCategory(Category category)
        {
            if (capture != null || confirmDialog.activeSelf) return;
            selected = category;
            for (int i = 0; i < pages.Length; i++)
            {
                bool active = (Category)i == selected;
                pages[i].SetActive(active);
                selectedMarkers[i].SetActive(active);
                categoryLabels[i].fontStyle = active ? FontStyles.Bold : FontStyles.Normal;
                categoryLabels[i].color = active ? new Color(1f, 1f, 1f) : new Color(.89f, .93f, .77f);
            }
            Refresh();
        }

        public void Apply()
        {
            if (capture != null || !IsDirty) return;
            DisplaySettingsApplier.Apply(pending);
            SettingsService.ApplyMixer(config.Mixer, pending);
            SettingsService.Commit(pending);
            pending = SettingsService.CopyCurrent();
            previewingAudio = false;
            Refresh();
            message.text = "Settings applied.";
        }

        public void Close()
        {
            if (capture != null) { CancelRebind(); return; }
            if (confirmDialog.activeSelf) { HideDialog(); return; }
            if (!IsDirty) { onBack.Invoke(); return; }
            resetDialog = false;
            ShowDialog("Apply your changes before going back?");
        }

        public void ResetToDefault()
        {
            if (capture != null) return;
            resetDialog = true;
            resetScope = ResetScope.Category;
            ShowDialog($"Reset {selected} to defaults? Changes take effect after Apply.");
        }

        public void ResetBindings() => ShowControlsReset(ResetScope.Bindings, "Reset key bindings?");
        public void ResetSensitivity() => ShowControlsReset(ResetScope.Sensitivity, "Restore default sensitivity?");

        private void ShowControlsReset(ResetScope scope, string title)
        {
            if (capture != null) return;
            resetDialog = true;
            resetScope = scope;
            ShowDialog(title + " Changes take effect after Apply.");
        }

        private void ShowDialog(string title)
        {
            dialogText.text = title;
            dialogDiscard.gameObject.SetActive(!resetDialog);
            dialogApply.GetComponentInChildren<TMP_Text>().text = resetDialog ? "Reset" : "Apply";
            categoryContent.interactable = false;
            confirmDialog.SetActive(true);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(dialogCancel.gameObject);
        }

        private void HideDialog()
        {
            bool wasOpen = confirmDialog.activeSelf;
            confirmDialog.SetActive(false);
            categoryContent.interactable = true;
            if (wasOpen && EventSystem.current) EventSystem.current.SetSelectedGameObject(back.gameObject);
        }

        private void ConfirmDialog()
        {
            HideDialog();
            if (!resetDialog) { Apply(); onBack.Invoke(); return; }
            var defaults = new SettingsService.Data();
            if (resetScope != ResetScope.Category)
            {
                if (resetScope == ResetScope.Bindings) pending.bindings.Clear();
                else
                {
                    pending.mouse = defaults.mouse;
                    pending.steering = defaults.steering;
                    pending.smoothing = defaults.smoothing;
                }
                Refresh();
                message.text = "Control defaults ready to apply.";
                return;
            }
            switch (selected)
            {
                case Category.Video:
                    pending.width = pending.height = 0; pending.windowMode = defaults.windowMode;
                    pending.vSync = defaults.vSync; pending.fps = defaults.fps;
                    break;
                case Category.Graphics:
                    pending.quality = defaults.quality; pending.pcPreset = defaults.pcPreset; pending.ambientOcclusion = defaults.ambientOcclusion;
                    pending.renderScale = defaults.renderScale; pending.shadowDistance = defaults.shadowDistance;
                    pending.textureLimit = defaults.textureLimit;
                    break;
                case Category.Audio:
                    pending.master = defaults.master; pending.music = defaults.music; pending.vehicle = defaults.vehicle;
                    pending.environment = defaults.environment; pending.ui = defaults.ui; pending.musicMuted = defaults.musicMuted;
                    PreviewAudio();
                    break;
                case Category.Controls:
                    pending.bindings.Clear(); pending.mouse = defaults.mouse; pending.steering = defaults.steering;
                    pending.smoothing = defaults.smoothing;
                    break;
                case Category.Gameplay:
                    pending.hudHidden = defaults.hudHidden; pending.turnInstructions = defaults.turnInstructions;
                    pending.drivingHints = defaults.drivingHints;
                    break;
            }
            Refresh();
            message.text = $"{selected} defaults ready to apply.";
        }

        private void DiscardAndClose()
        {
            HideDialog();
            if (previewingAudio) SettingsService.ApplyMixer(config.Mixer);
            previewingAudio = false;
            pending = SettingsService.CopyCurrent();
            onBack.Invoke();
        }

        public void PreviewUi()
        {
            if (uiAudio && config.UiPreview) uiAudio.PlayOneShot(config.UiPreview);
        }

        public void BeginRebind(string actionName)
        {
            if (capture != null || confirmDialog.activeSelf) return;
            var source = config.FindAction(actionName);
            if (source == null) return;
            message.text = $"Press a new key for {actionName}. Right-click to cancel.";
            SetCaptureUi(true);
            captureCount++;
            capturedPath = null;
            captureAction = new InputAction("Capture Settings Key", InputActionType.Button,
                SettingsService.EffectivePath(source, pending));
            capture = captureAction.PerformInteractiveRebinding(0)
                .WithExpectedControlType("Button")
                .WithControlsHavingToMatchPath("<Keyboard>")
                .OnMatchWaitForAnother(0f)
                .WithCancelingThrough("<Mouse>/rightButton")
                .WithMatchingEventsBeingSuppressed()
                .OnApplyBinding((operation, path) => capturedPath = path)
                .OnCancel(operation => FinishCapture("Binding canceled."))
                .OnComplete(operation =>
                {
                    SettingsService.TryRebind(pending, config, actionName, capturedPath, out string status);
                    FinishCapture(status);
                });
            capture.Start();
        }

        public void CancelRebind() => capture?.Cancel();

        private void FinishCapture(string status)
        {
            capture.Dispose();
            capture = null;
            captureAction.Dispose();
            captureAction = null;
            captureCount--;
            lastCaptureFrame = Time.frameCount;
            SetCaptureUi(false);
            Refresh();
            message.text = status;
        }

        private void SetCaptureUi(bool active)
        {
            cancel.gameObject.SetActive(active);
            foreach (var row in rows) row.button.interactable = !active;
            foreach (var tab in tabs) tab.interactable = !active;
            apply.interactable = !active;
            reset.interactable = !active;
        }

        private void BuildDisplayOptions()
        {
            resolutions.Clear();
            foreach (var size in Screen.resolutions)
            {
                var dimensions = new Vector2Int(size.width, size.height);
                if (!resolutions.Contains(dimensions)) resolutions.Add(dimensions);
            }

            var labels = new List<string> { "System default" };
            foreach (var size in resolutions) labels.Add($"{size.x} × {size.y}");
            foreach (var row in options)
            {
                if (row.option != Option.Resolution && row.option != Option.Quality) continue;
                row.dropdown.ClearOptions();
                row.dropdown.AddOptions(row.option == Option.Resolution ? labels : SingleQuality
                    ? new List<string> { "Performance", "Standard", "High", "Custom" } : new List<string>(QualitySettings.names));
            }
        }

        private static bool SingleQuality => QualitySettings.names.Length == 1;
        private int Quality => pending.quality < 0 ? DisplaySettingsApplier.DefaultQuality :
            Mathf.Clamp(pending.quality, 0, QualitySettings.names.Length - 1);

        private void Change(Option option, float value)
        {
            switch (option)
            {
                case Option.Resolution:
                    var size = value > 0 ? resolutions[(int)value - 1] : Vector2Int.zero;
                    pending.width = size.x; pending.height = size.y; break;
                case Option.WindowMode: pending.windowMode = (int)value - 1; break;
                case Option.VSync: pending.vSync = value > 0; break;
                case Option.Fps: pending.fps = FrameLimits[(int)value]; break;
                case Option.Quality:
                    if (SingleQuality) SetPcPreset((int)value);
                    else { pending.quality = (int)value; pending.renderScale = -1; pending.shadowDistance = -1; }
                    break;
                case Option.Shadows: pending.shadowDistance = value; if (SingleQuality) pending.pcPreset = 3; break;
                case Option.Texture: pending.textureLimit = (int)value; if (SingleQuality) pending.pcPreset = 3; break;
                case Option.RenderScale: pending.renderScale = value; if (SingleQuality) pending.pcPreset = 3; break;
                case Option.AmbientOcclusion: pending.ambientOcclusion = value > 0; if (SingleQuality) pending.pcPreset = 3; break;
                case Option.Master: pending.master = value; PreviewAudio(); break;
                case Option.Music: pending.music = value; PreviewAudio(); break;
                case Option.Vehicle: pending.vehicle = value; PreviewAudio(); break;
                case Option.Environment: pending.environment = value; PreviewAudio(); break;
                case Option.Ui: pending.ui = value; PreviewAudio(); break;
                case Option.Mouse: pending.mouse = value; break;
                case Option.Steering: pending.steering = value; break;
                case Option.Smoothing: pending.smoothing = value; break;
                case Option.Hud: pending.hudHidden = value <= 0; break;
                case Option.Guidance: pending.turnInstructions = value > 0; break;
                case Option.Hints: pending.drivingHints = value > 0; break;
            }
            Refresh();
        }

        private void SetPcPreset(int preset)
        {
            pending.pcPreset = preset;
            if (preset == 3) return;
            pending.renderScale = preset == 0 ? .75f : preset == 2 ? 1.1f : -1f;
            pending.shadowDistance = preset == 0 ? 25f : preset == 2 ? 75f : -1f;
            pending.textureLimit = preset == 0 ? 1 : 0;
            pending.ambientOcclusion = preset != 0;
        }

        private float Read(Option option)
        {
            var pipeline = DisplaySettingsApplier.BasePipeline(Quality) as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
            return option switch
            {
                Option.Resolution => resolutions.IndexOf(new Vector2Int(pending.width, pending.height)) + 1,
                Option.WindowMode => pending.windowMode + 1,
                Option.VSync => pending.vSync ? 1 : 0,
                Option.Fps => Mathf.Max(0, Array.IndexOf(FrameLimits, pending.fps)),
                Option.Quality => SingleQuality ? Mathf.Clamp(pending.pcPreset, 0, 3) : Quality,
                Option.Shadows => pending.shadowDistance >= 0 ? pending.shadowDistance : pipeline ? pipeline.shadowDistance : 50f,
                Option.Texture => pending.textureLimit,
                Option.RenderScale => pending.renderScale > 0 ? pending.renderScale : pipeline ? pipeline.renderScale : 1f,
                Option.AmbientOcclusion => pending.ambientOcclusion ? 1 : 0,
                Option.Master => pending.master, Option.Music => pending.music, Option.Vehicle => pending.vehicle,
                Option.Environment => pending.environment, Option.Ui => pending.ui, Option.Mouse => pending.mouse,
                Option.Steering => pending.steering, Option.Smoothing => pending.smoothing,
                Option.Hud => pending.hudHidden ? 0 : 1, Option.Guidance => pending.turnInstructions ? 1 : 0,
                Option.Hints => pending.drivingHints ? 1 : 0,
                _ => 0f
            };
        }

        private void PreviewAudio()
        {
            previewingAudio = true;
            SettingsService.ApplyMixer(config.Mixer, pending);
        }

        private void Refresh()
        {
            if (pending == null) return;
            foreach (var row in options)
            {
                float value = Read(row.option);
                if (row.slider) row.slider.SetValueWithoutNotify(value);
                if (row.dropdown) row.dropdown.SetValueWithoutNotify((int)value);
                if (row.toggle) row.toggle.SetIsOnWithoutNotify(value > 0f);
                if (row.option == Option.Fps) row.dropdown.interactable = !pending.vSync;
                if (row.option == Option.AmbientOcclusion)
                    row.toggle.transform.parent.gameObject.SetActive(DisplaySettingsApplier.SupportsAmbientOcclusion(Quality));
                if (row.value)
                    row.value.text = row.option == Option.Shadows ? $"{value:0} m"
                        : row.option == Option.RenderScale || row.option is Option.Master or Option.Music or
                            Option.Vehicle or Option.Environment or Option.Ui ? $"{value:P0}" : $"{value:0.00}×";
            }
            foreach (var row in rows) row.key.text = SettingsService.KeyLabel(config.FindAction(row.action), pending);
            apply.interactable = capture == null && IsDirty;
        }
    }
}
