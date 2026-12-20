using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace DivingInBangkok
{
    /// <summary>
    /// แถวต้นแบบ (Row Template) ของรายการในมือถือ เช่น รายการเงิน ข้อความ รีวิว
    /// ปรับหน้าตาแถวต้นแบบใน Prefab แล้วทุกแถวที่สร้างจากมันจะเหมือนกัน ช่องไหนไม่ใช้ปล่อยว่างได้
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PhoneRow : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text subtitle;
        [SerializeField] private TMP_Text value;
        [SerializeField] private Button button;

        public Image Icon => icon;
        public TMP_Text Title => title;
        public TMP_Text Subtitle => subtitle;
        public TMP_Text Value => value;
        public Button Button => button;

        public PhoneRow Set(string titleText, string subtitleText = null, string valueText = null)
        {
            Write(title, titleText);
            Write(subtitle, subtitleText);
            Write(value, valueText);
            return this;
        }

        public PhoneRow SetIcon(Sprite sprite, Color? tint = null)
        {
            if (!icon) return this;
            icon.gameObject.SetActive(sprite);
            if (sprite) icon.sprite = sprite;
            if (tint.HasValue) icon.color = tint.Value;
            return this;
        }

        public PhoneRow OnClick(UnityAction action)
        {
            if (!button) return this;
            button.onClick.RemoveAllListeners();
            button.interactable = action != null;
            if (action != null) button.onClick.AddListener(action);
            return this;
        }

        public PhoneRow ValueStyle(PhoneSkin.TextSlot slot, PhoneSkin skin)
        {
            if (value && value.TryGetComponent(out PhoneSkinText style)) style.SetSlot(slot, skin);
            return this;
        }

        private static void Write(TMP_Text field, string text)
        {
            if (!field) return;
            bool show = !string.IsNullOrEmpty(text);
            if (field.gameObject.activeSelf != show) field.gameObject.SetActive(show);
            if (show && field.text != text) field.text = text;
        }
    }
}
