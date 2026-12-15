using UnityEngine;
using UnityEngine.UI;

namespace DivingInBangkok
{
    public sealed class GpsDisplay : MonoBehaviour
    {
        [SerializeField] private GpsMapGraphic map;
        [SerializeField] private Text destinationLabel;
        [SerializeField] private Text turnIcon;
        [SerializeField] private Text instruction;
        [SerializeField] private Text nextDistance;
        [SerializeField] private Text remainingDistance;
        [SerializeField] private Text roadName;

        public GpsMapGraphic Map => map;

        public void Show(string target, string maneuver, string symbol, int next, int remaining, float etaSeconds = -1f, string road = null)
        {
            Set(destinationLabel, target);
            bool fullGuidance = SettingsService.Current.turnInstructions;
            Set(turnIcon, fullGuidance ? symbol : "");
            Set(instruction, fullGuidance || next < 0 ? maneuver : "");
            Set(nextDistance, fullGuidance ? DistanceLabel(next) : "");
            if (roadName) Set(roadName, road ?? string.Empty);
            string minutes = etaSeconds > 0f ? (etaSeconds < 60f ? "  |  <1 min" : "  |  " + Mathf.CeilToInt(etaSeconds / 60f) + " min") : "";
            Set(remainingDistance, remaining >= 0 ? DistanceLabel(remaining) + " LEFT" + minutes : "");
        }

        private static string DistanceLabel(int meters) => meters < 0 ? "" :
            meters < 1000 ? meters + " m" : (meters / 1000f).ToString("0.0") + " km";

        private static void Set(Text element, string value)
        {
            if (element.text != value) element.text = value;
        }
    }
}
