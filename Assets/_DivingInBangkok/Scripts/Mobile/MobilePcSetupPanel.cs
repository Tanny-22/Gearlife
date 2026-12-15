using UnityEngine;

namespace DivingInBangkok
{
    // The setup page is authored alongside the pairing page in SettingsPanel.prefab.
    public sealed class MobilePcSetupPanel : MonoBehaviour
    {
        [SerializeField] private MobilePairingPanel pairingPanel;
        private float nextRefresh;
        private void Update()
        {
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + .15f;
            pairingPanel.RefreshSetup();
        }
        private void OnDisable()
        {
            // A parent menu closing must not strand the next visit on the setup page.
            if (pairingPanel) pairingPanel.gameObject.SetActive(true);
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }
    }
}
