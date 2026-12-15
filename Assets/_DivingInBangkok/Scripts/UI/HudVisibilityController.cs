using UnityEngine;

namespace DivingInBangkok
{
    public sealed class HudVisibilityController : MonoBehaviour
    {
        [SerializeField] private TaxiInput input;
        [SerializeField] private CanvasGroup[] groups;

        private void OnEnable()
        {
            input.HudToggleRequested += Toggle;
            SettingsService.BindingsChanged += Sync;
            Sync();
        }

        private void OnDisable()
        {
            input.HudToggleRequested -= Toggle;
            SettingsService.BindingsChanged -= Sync;
        }

        public void Toggle()
        {
            SettingsService.Current.hudHidden = !SettingsService.Current.hudHidden;
            Sync();
            SettingsService.Save(true);
        }

        private void Sync()
        {
            bool visible = !SettingsService.Current.hudHidden;
            foreach (CanvasGroup group in groups)
            {
                group.alpha = visible ? 1f : 0f;
                group.interactable = visible;
                group.blocksRaycasts = visible;
            }
        }
    }
}
