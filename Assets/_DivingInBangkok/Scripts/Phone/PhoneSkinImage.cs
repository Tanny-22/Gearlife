using UnityEngine;
using UnityEngine.UI;

namespace DivingInBangkok
{
    /// <summary>บอกว่า Image นี้ใช้รูปช่องไหนจาก PhoneSkin (เปลี่ยน Skin แล้วรูปเปลี่ยนตาม)</summary>
    [RequireComponent(typeof(Image)), DisallowMultipleComponent]
    public sealed class PhoneSkinImage : MonoBehaviour
    {
        [SerializeField] private PhoneSkin.Slot slot;
        [SerializeField, Tooltip("ใช้สีที่ตั้งใน Image เอง ไม่เอาสีจาก Skin")] private bool keepOwnColor;

        public PhoneSkin.Slot Slot => slot;

        public void SetSlot(PhoneSkin.Slot value, PhoneSkin skin)
        {
            slot = value;
            Apply(skin);
        }

        public void Apply(PhoneSkin skin)
        {
            if (skin) skin.Apply(GetComponent<Image>(), slot, keepOwnColor);
        }
    }
}
