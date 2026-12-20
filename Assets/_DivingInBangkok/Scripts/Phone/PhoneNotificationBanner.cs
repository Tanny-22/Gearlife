using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DivingInBangkok
{
    /// <summary>แถบแจ้งเตือน (Notification) ที่เลื่อนลงมาจากด้านบนจอ กดแล้วเปิดแอปนั้น</summary>
    [DisallowMultipleComponent]
    public sealed class PhoneNotificationBanner : MonoBehaviour
    {
        [SerializeField] private RectTransform panel;
        [SerializeField] private Button button;
        [SerializeField] private Image appTile;
        [SerializeField] private Image appIcon;
        [SerializeField] private TMP_Text appName;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text body;
        [Header("จังหวะ")]
        [SerializeField, Min(.5f), Tooltip("ค้างบนจอกี่วินาที")] private float showSeconds = 4f;
        [SerializeField, Min(.05f)] private float slideSeconds = .25f;
        [SerializeField, Tooltip("ระยะเลื่อนลงจากขอบบน")] private float hiddenOffset = 220f;
        [SerializeField, Min(1)] private int maxQueue = 5;

        private struct Item { public PhoneApp app; public string title, body; }
        private readonly Queue<Item> queue = new Queue<Item>();
        private PhoneManager phone;
        private Item current;
        private float timer;
        private float progress;
        private bool showing;
        private Vector2 shownPosition;

        public void Bind(PhoneManager owner)
        {
            phone = owner;
            shownPosition = panel.anchoredPosition;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(Clicked);
            progress = 0f;
            Apply();
            panel.gameObject.SetActive(false);
        }

        public void Push(PhoneApp app, string titleText, string bodyText)
        {
            if (queue.Count >= maxQueue) queue.Dequeue();
            queue.Enqueue(new Item { app = app, title = titleText, body = bodyText });
        }

        private void Clicked()
        {
            if (current.app && phone) phone.OpenApp(current.app);
            timer = 0f;
        }

        private void Update()
        {
            if (!panel) return;
            float dt = Time.unscaledDeltaTime;
            if (!showing && queue.Count > 0)
            {
                current = queue.Dequeue();
                Fill();
                showing = true;
                timer = showSeconds;
                panel.gameObject.SetActive(true);
            }

            if (showing)
            {
                timer -= dt;
                progress = Mathf.MoveTowards(progress, timer > 0f ? 1f : 0f, dt / slideSeconds);
                if (timer <= 0f && progress <= 0f)
                {
                    showing = false;
                    panel.gameObject.SetActive(false);
                }
                Apply();
            }
        }

        private void Fill()
        {
            var app = current.app;
            if (appTile) appTile.color = app ? app.Color : Color.white;
            if (appIcon)
            {
                appIcon.sprite = app ? app.Icon : null;
                appIcon.enabled = appIcon.sprite;
            }
            if (appName) appName.text = app ? app.DisplayName : "";
            if (title) title.text = current.title;
            if (body) body.text = current.body;
        }

        private void Apply()
        {
            float eased = Mathf.SmoothStep(0f, 1f, progress);
            panel.anchoredPosition = shownPosition + Vector2.up * (hiddenOffset * (1f - eased));
        }
    }
}
