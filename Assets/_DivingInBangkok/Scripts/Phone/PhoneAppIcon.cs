using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DivingInBangkok
{
    /// <summary>ไอคอนแอปบนหน้าโฮม (ต้นแบบ 1 อัน PhoneManager จะก๊อปให้ครบทุกแอป)</summary>
    [DisallowMultipleComponent]
    public sealed class PhoneAppIcon : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField, Tooltip("พื้นไอคอน (ใช้สีประจำแอป)")] private Image tile;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text label;
        [SerializeField] private GameObject badge;
        [SerializeField] private TMP_Text badgeCount;

        public PhoneApp App { get; private set; }

        public void Bind(PhoneApp app, PhoneManager phone)
        {
            App = app;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => phone.OpenApp(app));
            Refresh();
        }

        public void Refresh()
        {
            if (!App) return;
            if (tile) tile.color = App.Color;
            if (icon)
            {
                icon.sprite = App.Icon;
                icon.enabled = App.Icon;
            }
            if (label && label.text != App.DisplayName) label.text = App.DisplayName;
            bool showBadge = App.Badge > 0;
            if (badge && badge.activeSelf != showBadge) badge.SetActive(showBadge);
            if (showBadge && badgeCount) badgeCount.text = App.Badge > 9 ? "9+" : App.Badge.ToString();
        }
    }
}
