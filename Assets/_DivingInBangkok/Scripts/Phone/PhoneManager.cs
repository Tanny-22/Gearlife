using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DivingInBangkok
{
    /// <summary>
    /// ตัวจัดการมือถือ 2D: เปิด/ปิด, หยุดเวลา, หน้าโฮม, รายการแอป, แจ้งเตือน, Skin
    /// ปรับทุกอย่างได้ใน Inspector ช่อง "อ้างอิงเกม" ปล่อยว่างได้ ระบบจะหาให้เองตอนเริ่มเกม
    /// </summary>
    [DisallowMultipleComponent, DefaultExecutionOrder(-20)]
    public sealed class PhoneManager : MonoBehaviour
    {
        public static PhoneManager Instance { get; private set; }
        /// <summary>true ตอนเวลาหยุดเพราะเปิดมือถือ (ไม่ใช่หยุดเกมจากเมนู Pause)</summary>
        public static bool PausedByPhone { get; private set; }

        [Header("หน้าตา")]
        [SerializeField, Tooltip("ชุดหน้าตา เปลี่ยนไฟล์นี้ = เปลี่ยนรูปทั้งเครื่อง")] private PhoneSkin skin;

        [Header("ปุ่ม")]
        [SerializeField, Tooltip("ชื่อปุ่มในหน้าตั้งค่าควบคุมของเกม (เปลี่ยนปุ่มได้ในเมนูตั้งค่า)")] private string toggleSettingName = "ToggleDriverInfo";
        [SerializeField, Tooltip("ใช้เมื่อหาปุ่มจากตั้งค่าไม่เจอ")] private InputAction fallbackToggle = new InputAction("Phone", InputActionType.Button, "<Keyboard>/m");
        [SerializeField, Tooltip("ปุ่มย้อนกลับในมือถือ")] private InputAction backKey = new InputAction("Phone Back", InputActionType.Button, "<Keyboard>/backspace");

        [Header("การทำงาน")]
        [SerializeField, Tooltip("เปิดมือถือแล้วเวลาในเกมหยุด")] private bool pauseTimeWhenOpen = true;
        [SerializeField, Range(0f, 1f), Tooltip("ความมืดของฉากด้านหลังตอนเปิดมือถือ")] private float dimAmount = .35f;

        [Header("ตำแหน่งและการเคลื่อนไหว")]
        [SerializeField, Tooltip("ตัวเครื่อง")] private RectTransform body;
        [SerializeField, Tooltip("ตำแหน่งตอนเปิด (เทียบจุดยึดของตัวเครื่อง)")] private Vector2 shownPosition = new Vector2(-170f, 0f);
        [SerializeField, Tooltip("ระยะที่ซ่อนลงไปด้านล่าง")] private float hiddenDrop = 1150f;
        [SerializeField, Range(.4f, 2f), Tooltip("ขนาดเครื่อง")] private float scale = 1f;
        [SerializeField, Min(.05f)] private float openSeconds = .28f;
        [SerializeField, Min(.05f)] private float closeSeconds = .22f;

        [Header("ชิ้นส่วน UI")]
        [SerializeField] private CanvasGroup phoneGroup;
        [SerializeField] private Image dim;
        [SerializeField] private GameObject homePage;
        [SerializeField] private GameObject appHeader;
        [SerializeField, Tooltip("พื้นหลังตอนเปิดแอป (บังวอลเปเปอร์ ให้อ่านง่าย)")] private GameObject appBackground;
        [SerializeField] private TMP_Text appTitle;
        [SerializeField] private Image appHeaderImage;
        [SerializeField] private RectTransform iconGrid;
        [SerializeField] private PhoneAppIcon iconTemplate;
        [SerializeField] private TMP_Text statusClock;
        [SerializeField] private TMP_Text homeClock;
        [SerializeField] private TMP_Text homeSubtitle;
        [SerializeField] private Button backButton, homeButton, closeButton;
        [SerializeField] private PhoneNotificationBanner banner;

        [Header("แอป (ลากเรียงลำดับได้ = ลำดับบนหน้าโฮม)")]
        [SerializeField] private List<PhoneApp> apps = new List<PhoneApp>();

        [Header("เสียง (ไม่ใส่ก็ได้)")]
        [SerializeField] private AudioSource sound;
        [SerializeField] private AudioClip openClip, closeClip, notifyClip;

        [Header("อ้างอิงเกม (เว้นว่าง = หาเอง)")]
        [SerializeField] private TaxiInput input;
        [SerializeField] private TaxiPowertrain taxi;
        [SerializeField] private DriverOnFootCharacter onFoot;
        [SerializeField] private TaxiCameraController driverCamera;
        [SerializeField] private WorldTimeManager clock;
        [SerializeField] private Wallet wallet;
        [SerializeField] private EventSystem events;

        private readonly List<PhoneAppIcon> icons = new List<PhoneAppIcon>();
        private float progress;
        private float refreshAt;
        private float previousTimeScale = 1f;
        private CursorLockMode priorLock;
        private bool priorVisible;
        private InputAction toggle;

        public bool IsOpen { get; private set; }
        public PhoneApp CurrentApp { get; private set; }
        public PhoneSkin Skin => skin;
        public IReadOnlyList<PhoneApp> Apps => apps;
        public WorldTimeManager WorldClock => clock;
        public Wallet Wallet => wallet;
        public TaxiPowertrain Taxi => taxi;
        public TaxiInput Input => input;
        /// <summary>ตำแหน่งผู้เล่นตอนนี้ (ตัวคนถ้าเดินอยู่ ไม่งั้นคือรถ)</summary>
        public Transform Player => onFoot && onFoot.IsOnFoot ? onFoot.transform : taxi ? taxi.transform : null;

        private void Awake()
        {
            Instance = this;
            FindMissing();
            ApplySkin();
            foreach (var app in apps) if (app) app.Bind(this);
            BuildHome();
            if (backButton) backButton.onClick.AddListener(Back);
            if (homeButton) homeButton.onClick.AddListener(GoHome);
            if (closeButton) closeButton.onClick.AddListener(Close);
            if (banner) banner.Bind(this);
            progress = 0f;
            ApplyMotion();
            if (body) body.gameObject.SetActive(false);
            if (dim) dim.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            Loc.Changed += RefreshTexts;
            fallbackToggle.Enable();
            backKey.Enable();
        }

        private void OnDisable()
        {
            Loc.Changed -= RefreshTexts;
            fallbackToggle.Disable();
            backKey.Disable();
            if (IsOpen) Close();
            if (PausedByPhone) RestoreTime();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void FindMissing()
        {
            if (!input) input = FindFirstObjectByType<TaxiInput>(FindObjectsInactive.Include);
            if (!taxi) taxi = FindFirstObjectByType<TaxiPowertrain>();
            if (!onFoot) onFoot = FindFirstObjectByType<DriverOnFootCharacter>(FindObjectsInactive.Include);
            if (!driverCamera) driverCamera = FindFirstObjectByType<TaxiCameraController>();
            if (!clock) clock = FindFirstObjectByType<WorldTimeManager>();
            if (!wallet) wallet = FindFirstObjectByType<Wallet>();
            if (!events) events = FindFirstObjectByType<EventSystem>();
        }

        // ---------------- เปิด / ปิด ----------------

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        /// <summary>เหตุผลที่เปิดมือถือไม่ได้ตอนนี้ (null = เปิดได้)</summary>
        public string OpenProblem()
        {
            if (Time.timeScale <= 0f && !PausedByPhone) return "Game is paused";
            if (input && (!input.isActiveAndEnabled || input.ServiceControlsLocked)) return "Busy";
            return null;
        }

        public void Open()
        {
            if (IsOpen || OpenProblem() != null) return;
            IsOpen = true;
            priorLock = Cursor.lockState;
            priorVisible = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (driverCamera) driverCamera.SetDriverInfoOpen(true);
            if (pauseTimeWhenOpen)
            {
                previousTimeScale = Time.timeScale;
                Time.timeScale = 0f;
                PausedByPhone = true;
            }
            if (body) body.gameObject.SetActive(true);
            if (dim) dim.gameObject.SetActive(true);
            if (phoneGroup) phoneGroup.blocksRaycasts = phoneGroup.interactable = true;
            if (!CurrentApp) GoHome();
            else CurrentApp.OnOpened();
            Play(openClip);
            Refresh();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            if (CurrentApp) CurrentApp.OnClosed();
            if (events && body && events.currentSelectedGameObject &&
                events.currentSelectedGameObject.transform.IsChildOf(body)) events.SetSelectedGameObject(null);
            if (phoneGroup) phoneGroup.blocksRaycasts = phoneGroup.interactable = false;
            RestoreTime();
            Cursor.lockState = priorLock;
            Cursor.visible = priorVisible;
            if (driverCamera) driverCamera.SetDriverInfoOpen(false);
            Play(closeClip);
        }

        private void RestoreTime()
        {
            if (!PausedByPhone) return;
            PausedByPhone = false;
            Time.timeScale = previousTimeScale > 0f ? previousTimeScale : 1f;
        }

        // ---------------- หน้าโฮม / แอป ----------------

        public void GoHome()
        {
            if (CurrentApp)
            {
                CurrentApp.OnClosed();
                if (CurrentApp.Page) CurrentApp.Page.SetActive(false);
            }
            CurrentApp = null;
            if (homePage) homePage.SetActive(true);
            if (appHeader) appHeader.SetActive(false);
            if (appBackground) appBackground.SetActive(false);
            if (backButton) backButton.interactable = false;
            RefreshIcons();
        }

        public void OpenApp(PhoneApp app)
        {
            if (!app) return;
            if (!IsOpen) Open();
            if (!IsOpen) return;
            if (CurrentApp && CurrentApp != app)
            {
                CurrentApp.OnClosed();
                if (CurrentApp.Page) CurrentApp.Page.SetActive(false);
            }
            CurrentApp = app;
            if (homePage) homePage.SetActive(false);
            if (app.Page) app.Page.SetActive(true);
            if (appHeader) appHeader.SetActive(true);
            if (appBackground) appBackground.SetActive(true);
            if (appHeaderImage) appHeaderImage.color = app.Color;
            if (appTitle) appTitle.text = app.DisplayName;
            if (backButton) backButton.interactable = true;
            app.OnOpened();
            RefreshIcons();
        }

        public void Back()
        {
            if (!IsOpen) return;
            if (CurrentApp && CurrentApp.Back()) return;
            if (CurrentApp) GoHome();
            else Close();
        }

        /// <summary>ส่งแจ้งเตือนขึ้นจอ (แอปเรียกผ่าน PhoneApp.Notify)</summary>
        public void Notify(PhoneApp app, string title, string body)
        {
            if (IsOpen && CurrentApp == app) return;
            if (banner) banner.Push(app, title, body);
            Play(notifyClip);
            RefreshIcons();
        }

        private void BuildHome()
        {
            if (!iconGrid || !iconTemplate) return;
            iconTemplate.gameObject.SetActive(false);
            foreach (var app in apps)
            {
                if (!app || !app.ShowOnHome) continue;
                var icon = Instantiate(iconTemplate, iconGrid);
                icon.name = "Icon " + app.name;
                icon.gameObject.SetActive(true);
                icon.Bind(app, this);
                icons.Add(icon);
            }
        }

        private void RefreshIcons()
        {
            foreach (var icon in icons) if (icon) icon.Refresh();
        }

        private void RefreshTexts()
        {
            RefreshIcons();
            if (CurrentApp && appTitle) appTitle.text = CurrentApp.DisplayName;
            if (IsOpen && CurrentApp) CurrentApp.Refresh();
        }

        // ---------------- ทุกเฟรม ----------------

        private void Update()
        {
            if (TogglePressed())
            {
                if (IsOpen) Close();
                else Open();
            }
            else if (IsOpen && backKey.WasPressedThisFrame()) Back();

            if (IsOpen && !PausedByPhone && pauseTimeWhenOpen) Close(); // มีระบบอื่นมาแก้เวลา
            if (IsOpen && input && (!input.isActiveAndEnabled || input.ServiceControlsLocked)) Close();

            float duration = IsOpen ? openSeconds : closeSeconds;
            float target = IsOpen ? 1f : 0f;
            if (!Mathf.Approximately(progress, target))
            {
                progress = Mathf.MoveTowards(progress, target, Time.unscaledDeltaTime / duration);
                ApplyMotion();
                if (!IsOpen && progress <= 0f)
                {
                    if (body) body.gameObject.SetActive(false);
                    if (dim) dim.gameObject.SetActive(false);
                }
            }

            if (IsOpen && Time.unscaledTime >= refreshAt) Refresh();
        }

        private bool TogglePressed()
        {
            if (toggle == null && input) toggle = input.FindSettingAction(toggleSettingName);
            if (toggle != null) return toggle.enabled && toggle.WasPressedThisFrame();
            return fallbackToggle.WasPressedThisFrame();
        }

        private void Refresh()
        {
            refreshAt = Time.unscaledTime + .25f;
            string time = clock ? $"{clock.MinuteOfDay / 60:00}:{clock.MinuteOfDay % 60:00}" : "--:--";
            if (statusClock && statusClock.text != time) statusClock.text = time;
            if (!CurrentApp)
            {
                if (homeClock && homeClock.text != time) homeClock.text = time;
                if (homeSubtitle)
                {
                    string money = wallet ? (Loc.IsThai ? $"ยอดเงิน {wallet.Balance:N0} บาท" : $"Balance {wallet.Balance:N0} THB") : "";
                    if (homeSubtitle.text != money) homeSubtitle.text = money;
                }
                RefreshIcons();
            }
            else CurrentApp.Refresh();
        }

        private void ApplyMotion()
        {
            float eased = Mathf.SmoothStep(0f, 1f, progress);
            if (body)
            {
                body.anchoredPosition = shownPosition + Vector2.down * (hiddenDrop * (1f - eased));
                body.localScale = Vector3.one * scale;
            }
            if (dim)
            {
                var c = dim.color;
                c.a = dimAmount * eased;
                dim.color = c;
            }
        }

        private void Play(AudioClip clip)
        {
            if (sound && clip) sound.PlayOneShot(clip);
        }

        // ---------------- Skin ----------------

        /// <summary>ใส่รูป/สี/ฟอนต์จาก Skin ให้ทุกชิ้นในมือถือ</summary>
        public void ApplySkin()
        {
            if (!skin) return;
            foreach (var part in GetComponentsInChildren<PhoneSkinImage>(true)) part.Apply(skin);
            foreach (var part in GetComponentsInChildren<PhoneSkinText>(true)) part.Apply(skin);
            foreach (var app in apps)
            {
                if (!app || !app.Page || app.Page.transform.IsChildOf(transform)) continue;
                foreach (var part in app.Page.GetComponentsInChildren<PhoneSkinImage>(true)) part.Apply(skin);
                foreach (var part in app.Page.GetComponentsInChildren<PhoneSkinText>(true)) part.Apply(skin);
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (Application.isPlaying) return;
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (this) ApplySkin();
            };
            if (body) body.localScale = Vector3.one * scale;
        }
#endif
    }
}
