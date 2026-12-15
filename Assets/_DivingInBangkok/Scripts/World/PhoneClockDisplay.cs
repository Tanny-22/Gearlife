using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DivingInBangkok
{
    public sealed class PhoneClockDisplay : MonoBehaviour
    {
        public enum ClockFormat { TwelveHour, TwentyFourHour }
        public enum RefreshMode { WhileVisible, OnOpen }

        [SerializeField] private WorldTimeManager clock;
        [SerializeField] private TMP_Text clockText;
        [SerializeField] private Text legacyClockText;
        [SerializeField] private ClockFormat displayFormat;
        [SerializeField] private bool showAmPm = true;
        [SerializeField] private RefreshMode updateBehavior;

        private int lastMinute = -1;

        private void OnEnable()
        {
            lastMinute = -1;
            Refresh();
        }

        private void LateUpdate()
        {
            if (updateBehavior == RefreshMode.WhileVisible) Refresh();
        }

        public void Refresh()
        {
            if (!clock) return;
            int minute = clock.MinuteOfDay;
            if (minute == lastMinute) return;
            lastMinute = minute;
            string value = FormatTime(minute, displayFormat, showAmPm);
            if (clockText) clockText.text = value;
            else if (legacyClockText) legacyClockText.text = value;
        }

        public static string FormatTime(int minuteOfDay, ClockFormat format, bool showAmPm)
        {
            int hour = minuteOfDay / 60;
            int minute = minuteOfDay % 60;
            if (format == ClockFormat.TwentyFourHour) return $"{hour:00}:{minute:00}";
            int hour12 = (hour + 11) % 12 + 1;
            string suffix = showAmPm ? hour < 12 ? " AM" : " PM" : "";
            return $"{hour12:00}:{minute:00}{suffix}";
        }
    }
}
