using System;
using UnityEngine;

namespace DivingInBangkok
{
    [DefaultExecutionOrder(-50)]
    public sealed class WorldTimeManager : MonoBehaviour
    {
        [SerializeField, Range(0f, 24f)] private float currentGameTime = 5f;
        [SerializeField, Range(0f, 24f)] private float sunrise = 6f;
        [SerializeField, Range(0f, 24f)] private float sunset = 18f;
        [SerializeField, Range(.25f, 2f)] private float twilightHours = 1f;
        [SerializeField, Min(1f)] private float dawnSeconds = 600f;
        [SerializeField, Min(1f)] private float daySeconds = 600f;
        [SerializeField, Min(1f)] private float eveningSeconds = 600f;
        [SerializeField, Min(1f)] private float nightSeconds = 600f;
        [SerializeField, Min(0f)] private float timeSpeed = 1f;
        [SerializeField] private bool pauseTime;

        private double preciseHour;
        private double cycleElapsed;
        private bool synchronizeSchedule = true;
        private Vector3 appliedHours;
        private Vector4 appliedDurations;
        private float publishedHour;

        public float Hour => currentGameTime;
        public int MinuteOfDay => (int)Math.Floor(preciseHour * 60d + 1e-9d) % 1440;
        public float SunriseHour => Mathf.Repeat(sunrise, 24f);
        public float DaylightHours => Mathf.Clamp(Mathf.Repeat(sunset - sunrise, 24f), 1f, 23f);
        public float TwilightHours => Mathf.Min(twilightHours, Mathf.Min(DaylightHours, 24f - DaylightHours) / 3f);

        private void Awake() => SetHour(currentGameTime);
        private void Update() => Advance(Time.deltaTime);

        public void Advance(float deltaTime)
        {
            if (currentGameTime != publishedHour) SetHour(currentGameTime);
            if (pauseTime || deltaTime <= 0f || timeSpeed <= 0f) return;

            double dawnHours = 2d * TwilightHours;
            double dayHours = DaylightHours - dawnHours;
            double eveningHours = dawnHours;
            double nightHours = 24d - dawnHours - dayHours - eveningHours;
            double start = SunriseHour - TwilightHours;
            double hour;

            double dawn = Math.Max(1d, dawnSeconds);
            double day = Math.Max(1d, daySeconds);
            double evening = Math.Max(1d, eveningSeconds);
            double night = Math.Max(1d, nightSeconds);


            var hours = new Vector3(SunriseHour, DaylightHours, TwilightHours);
            var durations = new Vector4((float)dawn, (float)day, (float)evening, (float)night);
            if (synchronizeSchedule || !hours.Equals(appliedHours) || !durations.Equals(appliedDurations))
            {
                hour = Wrap(preciseHour - start, 24d);
                if (hour < dawnHours)
                    cycleElapsed = hour / dawnHours * dawn;
                else if (hour < dawnHours + dayHours)
                    cycleElapsed = dawn + (hour - dawnHours) / dayHours * day;
                else if (hour < dawnHours + dayHours + eveningHours)
                    cycleElapsed = dawn + day + (hour - dawnHours - dayHours) / eveningHours * evening;
                else
                    cycleElapsed = dawn + day + evening + (hour - dawnHours - dayHours - eveningHours) / nightHours * night;

                appliedHours = hours;
                appliedDurations = durations;
                synchronizeSchedule = false;
            }

            cycleElapsed = Wrap(cycleElapsed + (double)deltaTime * timeSpeed, dawn + day + evening + night);
            double elapsed = cycleElapsed;
            if (elapsed < dawn)
                hour = elapsed / dawn * dawnHours;
            else if (elapsed < dawn + day)
                hour = dawnHours + (elapsed - dawn) / day * dayHours;
            else if (elapsed < dawn + day + evening)
                hour = dawnHours + dayHours + (elapsed - dawn - day) / evening * eveningHours;
            else
                hour = dawnHours + dayHours + eveningHours + (elapsed - dawn - day - evening) / night * nightHours;

            PublishHour(start + hour);
        }

        public void SetHour(float hour)
        {
            synchronizeSchedule = true;
            double nearestMinute = Math.Round(hour * 60d) / 60d;
            PublishHour((float)nearestMinute == hour ? nearestMinute : hour);
        }

        private void PublishHour(double hour)
        {
            preciseHour = Wrap(hour, 24d);
            currentGameTime = publishedHour = Mathf.Min((float)preciseHour, 23.999998f);
        }

        private static double Wrap(double value, double period)
        {
            double remainder = value % period;
            return remainder < 0d ? remainder + period : remainder;
        }
    }
}
