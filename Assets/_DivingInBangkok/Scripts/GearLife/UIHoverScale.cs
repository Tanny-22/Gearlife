using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DivingInBangkok
{
    /// <summary>Hover/selected = grow a little (darkening comes from the Selectable color tint).</summary>
    public sealed class UIHoverScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] private float hoverScale = 1.05f;
        [SerializeField] private float speed = 14f;
        private Vector3 baseScale;
        private bool hover, selected;
        private Selectable selectable;

        private void Awake() { baseScale = transform.localScale; selectable = GetComponent<Selectable>(); }
        private void OnDisable() { hover = selected = false; transform.localScale = baseScale; }
        public void OnPointerEnter(PointerEventData e) => hover = true;
        public void OnPointerExit(PointerEventData e) => hover = false;
        public void OnSelect(BaseEventData e) => selected = true;
        public void OnDeselect(BaseEventData e) => selected = false;

        private void Update()
        {
            bool active = (hover || selected) && (!selectable || selectable.IsInteractable());
            Vector3 target = active ? baseScale * hoverScale : baseScale;
            transform.localScale = Vector3.Lerp(transform.localScale, target, 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime));
        }
    }
}
