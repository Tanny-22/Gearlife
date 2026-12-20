using TMPro;
using UnityEngine;

namespace DivingInBangkok
{
    /// <summary>ข้อความ 2 ภาษา (ไทย/อังกฤษ) ตามภาษาที่เลือกในเกม</summary>
    [RequireComponent(typeof(TMP_Text)), DisallowMultipleComponent]
    public sealed class PhoneLabel : MonoBehaviour
    {
        [SerializeField] private string thai;
        [SerializeField] private string english;

        public void Set(string th, string en)
        {
            thai = th;
            english = en;
            Apply();
        }

        private void OnEnable()
        {
            Loc.Changed += Apply;
            Apply();
        }

        private void OnDisable() => Loc.Changed -= Apply;

        public void Apply()
        {
            var text = GetComponent<TMP_Text>();
            string value = Loc.IsThai || string.IsNullOrEmpty(english) ? thai : english;
            if (text && text.text != value) text.text = value;
        }
    }
}
