using UnityEngine;
using UnityEngine.UI;

namespace DivingInBangkok
{
    /// <summary>Hides a prompt's background (and shadow) while its child text is empty.</summary>
    public sealed class HideWhenTextEmpty : MonoBehaviour
    {
        private Graphic background;
        private Text text;
        private TMPro.TMP_Text tmp;

        private void Awake()
        {
            background = GetComponent<Graphic>();
            text = GetComponentInChildren<Text>(true);
            tmp = GetComponentInChildren<TMPro.TMP_Text>(true);
        }

        private void LateUpdate()
        {
            string s = text ? text.text : tmp ? tmp.text : null;
            bool show = !string.IsNullOrWhiteSpace(s) && (text ? text.isActiveAndEnabled : tmp && tmp.isActiveAndEnabled);
            if (background && background.enabled != show) background.enabled = show;
        }
    }
}
