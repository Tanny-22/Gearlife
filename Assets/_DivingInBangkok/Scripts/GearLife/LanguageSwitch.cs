using UnityEngine;
using UnityEngine.UI;

namespace DivingInBangkok
{
    /// <summary>Two-segment ไทย | EN switch. Highlights the active language.</summary>
    public sealed class LanguageSwitch : MonoBehaviour
    {
        [SerializeField] private Button thaiButton;
        [SerializeField] private Button englishButton;
        [SerializeField] private Color activeColor = new Color32(0x71, 0x95, 0x1E, 0xFF);
        [SerializeField] private Color activeText = new Color32(0xFF, 0xFF, 0xFF, 0xFF);
        [SerializeField] private Color idleText = new Color32(0x11, 0x11, 0x11, 0xFF);

        public void Configure(Button thai, Button english) { thaiButton = thai; englishButton = english; Wire(); Refresh(); }

        private void Awake() => Wire();
        private void OnEnable() { Loc.Changed += Refresh; Refresh(); }
        private void OnDisable() => Loc.Changed -= Refresh;

        private bool wired;
        private void Wire()
        {
            if (wired || !thaiButton || !englishButton) return;
            wired = true;
            thaiButton.onClick.AddListener(() => Loc.Set(Loc.Language.Thai));
            englishButton.onClick.AddListener(() => Loc.Set(Loc.Language.English));
        }

        private void Refresh()
        {
            Paint(thaiButton, Loc.IsThai);
            Paint(englishButton, !Loc.IsThai);
        }

        private void Paint(Button b, bool on)
        {
            if (!b) return;
            if (b.targetGraphic) b.targetGraphic.color = on ? activeColor : new Color(1, 1, 1, 0);
            var label = b.GetComponentInChildren<Text>(true);
            if (label) label.color = on ? activeText : idleText;
        }
    }
}
