using UnityEngine;

namespace DivingInBangkok
{
    /// <summary>Keeps a title tab background sized/positioned around a title label (drawn behind it).</summary>
    [ExecuteAlways]
    public sealed class TitleTabFollower : MonoBehaviour
    {
        [SerializeField] private RectTransform label;
        [SerializeField] private Vector2 padding = new Vector2(36f, 12f);
        public void Configure(RectTransform target, Vector2 pad) { label = target; padding = pad; LateUpdate(); }

        private void LateUpdate()
        {
            if (!label) return;
            var rt = (RectTransform)transform;
            var text = label.GetComponent<UnityEngine.UI.Text>();
            var tmp = label.GetComponent<TMPro.TMP_Text>();
            float pw = text ? text.preferredWidth : tmp ? tmp.preferredWidth : label.rect.width;
            float ph = text ? text.preferredHeight : tmp ? tmp.preferredHeight : label.rect.height;
            float w = Mathf.Min(pw, label.rect.width);
            float h = Mathf.Min(ph, label.rect.height + 20f);
            rt.position = label.TransformPoint(label.rect.center);
            rt.sizeDelta = new Vector2(w + padding.x * 2f, h + padding.y * 2f);
        }
    }
}
