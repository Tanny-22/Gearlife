using UnityEngine;

namespace DivingInBangkok
{
    public sealed class CenterDisplayController : MonoBehaviour
    {
        [SerializeField] private TaxiTransmission transmission;
        [SerializeField] private GameObject gpsDisplay;
        [SerializeField] private GameObject musicDisplay;
        [SerializeField] private GameObject reverseDisplay;
        [SerializeField] private VehicleMirror rearFeed;
        [SerializeField] private GameObject guides;
        [SerializeField] private bool showGuides = true;

        private bool showsMusic;
        public bool ShowsReverse { get; private set; }

        public void ToggleMusicPage()
        {
            if (transmission.DriveDirection < 0 || Time.timeScale <= 0f) return;
            showsMusic = !showsMusic;
            RefreshDisplay();
        }

        private void Awake()
        {
            if (!transmission || !gpsDisplay || !musicDisplay || !reverseDisplay || !rearFeed || !guides)
            {
                Debug.LogError("Taxi center display references are incomplete.", this);
                enabled = false;
                return;
            }

            gpsDisplay.SetActive(true);
            musicDisplay.SetActive(false);
            reverseDisplay.SetActive(false);
        }

        private void LateUpdate() => RefreshDisplay();

        private void RefreshDisplay()
        {
            bool reverse = transmission.DriveDirection < 0;
            if (reverse != ShowsReverse)
            {
                ShowsReverse = reverse;
                rearFeed.SetFeedActive(reverse);
                reverseDisplay.SetActive(reverse);
            }

            bool gps = !reverse && !showsMusic;
            bool music = !reverse && showsMusic;
            if (gpsDisplay.activeSelf != gps) gpsDisplay.SetActive(gps);
            if (musicDisplay.activeSelf != music) musicDisplay.SetActive(music);

            if (guides.activeSelf != showGuides)
                guides.SetActive(showGuides);
        }
    }
}
