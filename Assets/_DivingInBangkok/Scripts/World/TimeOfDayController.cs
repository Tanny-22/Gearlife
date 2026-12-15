using UnityEngine;

namespace DivingInBangkok
{
    [DefaultExecutionOrder(-50)]
    public sealed class TimeOfDayController : MonoBehaviour
    {
        public enum Period { Dawn, Day, Evening, Night }

        [SerializeField] private WorldTimeManager clock;
        [SerializeField] private LightingController lighting;
        [SerializeField, Range(0f, 360f)] private float sunriseAzimuth = 240f;

        public Period CurrentPeriod { get; private set; }
        public float Daylight { get; private set; }

        private void LateUpdate() => Refresh();

        public void Refresh()
        {
            float dayLength = clock.DaylightHours;
            float twilight = clock.TwilightHours;
            float sinceSunrise = Mathf.Repeat(clock.Hour - clock.SunriseHour, 24f);
            float offset = sinceSunrise >= 24f - twilight ? sinceSunrise - 24f : sinceSunrise;
            float solarPhase = sinceSunrise <= dayLength
                ? sinceSunrise / dayLength * Mathf.PI
                : Mathf.PI + (sinceSunrise - dayLength) / (24f - dayLength) * Mathf.PI;
            float elevation = 65f * Mathf.Sin(solarPhase);
            float azimuth = sunriseAzimuth + solarPhase * Mathf.Rad2Deg;
            float dawn = Ease(-twilight, 0f, offset);
            float morning = Ease(0f, twilight, offset);
            float evening = Ease(dayLength - twilight, dayLength, offset);
            float night = Ease(dayLength, dayLength + twilight, offset);

            CurrentPeriod = offset < twilight ? Period.Dawn
                : offset < dayLength - twilight ? Period.Day
                : offset < dayLength + twilight ? Period.Evening
                : Period.Night;

            float dayWeight = morning * (1f - evening);
            float dawnWeight = dawn * (1f - morning);
            float eveningWeight = evening * (1f - night);
            float nightWeight = 1f - dayWeight - dawnWeight - eveningWeight;
            Daylight = dayWeight + .35f * (dawnWeight + eveningWeight);
            lighting.Apply(Quaternion.Euler(elevation, azimuth, 0f), dawnWeight, dayWeight, eveningWeight, nightWeight);
        }

        private static float Ease(float start, float end, float hour) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, hour));
    }
}
