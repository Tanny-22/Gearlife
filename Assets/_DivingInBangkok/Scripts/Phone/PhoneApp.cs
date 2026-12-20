using UnityEngine;

namespace DivingInBangkok
{
    /// <summary>
    /// ฐานของทุกแอปในมือถือ ตัวสคริปต์แอปอยู่บน GameObject ที่เปิดตลอด (ทำงานเบื้องหลังได้ เช่น แจ้งเตือน)
    /// ส่วนหน้าจอของแอปคือ Page ที่ PhoneManager เปิด/ปิดให้
    /// </summary>
    public abstract class PhoneApp : MonoBehaviour
    {
        [Header("ข้อมูลแอป")]
        [SerializeField] private string nameThai = "แอป";
        [SerializeField] private string nameEnglish = "App";
        [SerializeField, Tooltip("รูปไอคอน PNG")] private Sprite icon;
        [SerializeField, Tooltip("สีพื้นไอคอนและหัวแอป")] private Color color = Color.white;
        [SerializeField, Tooltip("แสดงบนหน้าโฮมไหม")] private bool showOnHome = true;
        [SerializeField, Tooltip("หน้าจอของแอปนี้ (อยู่ใต้ Screen/AppArea)")] private GameObject page;

        public string DisplayName => Loc.IsThai || string.IsNullOrEmpty(nameEnglish) ? nameThai : nameEnglish;
        public Sprite Icon => icon;
        public Color Color => color;
        public bool ShowOnHome => showOnHome;
        public GameObject Page => page;
        public int Badge { get; protected set; }
        public bool IsVisible => Phone && Phone.IsOpen && Phone.CurrentApp == this;
        protected PhoneManager Phone { get; private set; }

        internal void Bind(PhoneManager phone)
        {
            Phone = phone;
            if (page) page.SetActive(false);
            OnBound();
        }

        /// <summary>ถูกเรียกครั้งเดียวตอนมือถือเริ่ม ใช้ผูกปุ่ม</summary>
        protected virtual void OnBound() { }

        /// <summary>ตอนเปิดแอป</summary>
        public virtual void OnOpened()
        {
            Badge = 0;
            Refresh();
        }

        /// <summary>ตอนออกจากแอป</summary>
        public virtual void OnClosed() { }

        /// <summary>อัปเดตข้อมูลบนจอ (เรียกซ้ำทุก ๆ ไม่กี่เสี้ยววินาทีตอนแอปเปิดอยู่)</summary>
        public virtual void Refresh() { }

        /// <summary>กดย้อนกลับ: คืน true ถ้าแอปจัดการเอง (เช่น ออกจากห้องแชตกลับไปหน้ารายชื่อ)</summary>
        public virtual bool Back() => false;

        protected void Notify(string title, string body, bool countBadge = true)
        {
            if (!Phone) return;
            if (countBadge && !IsVisible) Badge++;
            Phone.Notify(this, title, body);
        }

        protected static string L(string thai, string english) => Loc.IsThai ? thai : english;

        protected static string Money(int amount) => Loc.IsThai ? $"{amount:N0} บาท" : $"{amount:N0} THB";

        protected static string Clock(int minuteOfDay) => $"{minuteOfDay / 60 % 24:00}:{minuteOfDay % 60:00}";
    }
}
