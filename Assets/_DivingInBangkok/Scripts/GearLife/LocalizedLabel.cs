using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DivingInBangkok
{
    /// <summary>
    /// Translates whatever text the label currently shows (scene text or text set by game code)
    /// into the active language, and re-applies when the language changes.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LocalizedLabel : MonoBehaviour
    {
        private Text legacy;
        private TMP_Text tmp;
        private string source;
        private string applied;

        private string Current
        {
            get => legacy ? legacy.text : tmp ? tmp.text : null;
            set { if (legacy) legacy.text = value; else if (tmp) tmp.text = value; }
        }

        private void Awake()
        {
            legacy = GetComponent<Text>();
            tmp = GetComponent<TMP_Text>();
        }

        private void OnEnable()
        {
            Loc.Changed += Reapply;
            Capture();
        }

        private void OnDisable() => Loc.Changed -= Reapply;

        private void LateUpdate()
        {
            string current = Current;
            if (!ReferenceEquals(current, applied) && current != applied) Capture();
        }

        private void Capture()
        {
            source = Current;
            Reapply();
        }

        private void Reapply()
        {
            if (source == null) source = Current;
            applied = Loc.T(source);
            if (legacy) applied = ThaiShaper.Shape(applied);
            if (Current != applied) Current = applied;
        }
    }
}
