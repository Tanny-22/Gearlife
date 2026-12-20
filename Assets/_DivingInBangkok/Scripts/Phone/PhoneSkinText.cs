using TMPro;
using UnityEngine;

namespace DivingInBangkok
{
    /// <summary>บอกว่าตัวหนังสือนี้ใช้ฟอนต์/สี/ขนาดแบบไหนจาก PhoneSkin</summary>
    [RequireComponent(typeof(TMP_Text)), DisallowMultipleComponent]
    public sealed class PhoneSkinText : MonoBehaviour
    {
        [SerializeField] private PhoneSkin.TextSlot slot = PhoneSkin.TextSlot.Body;
        [SerializeField, Tooltip("ใช้ขนาดตัวหนังสือที่ตั้งเอง ไม่เอาจาก Skin")] private bool keepOwnSize;

        public PhoneSkin.TextSlot Slot => slot;

        public void SetSlot(PhoneSkin.TextSlot value, PhoneSkin skin)
        {
            slot = value;
            Apply(skin);
        }

        public void Apply(PhoneSkin skin)
        {
            if (skin) skin.Apply(GetComponent<TMP_Text>(), slot, keepOwnSize);
        }
    }
}
