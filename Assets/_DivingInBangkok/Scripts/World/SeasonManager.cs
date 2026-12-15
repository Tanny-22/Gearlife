using UnityEngine;

namespace DivingInBangkok
{
    [DefaultExecutionOrder(-60)]
    public sealed class SeasonManager : MonoBehaviour
    {
        public enum Season { Summer, Rainy }
        public enum RainMode { Automatic, Clear, LightRain, HeavyRain }
        public enum Weather { Clear, LightRain, HeavyRain }

        [SerializeField] private Season season;
        [SerializeField] private RainMode rainMode;
        [SerializeField] private Vector2 clearDurationSeconds = new Vector2(45f, 90f);
        [SerializeField] private Vector2 lightRainDurationSeconds = new Vector2(20f, 45f);
        [SerializeField] private Vector2 heavyRainDurationSeconds = new Vector2(15f, 30f);
        [SerializeField, Range(0f, 1f)] private float heavyRainChance = .35f;

        private Season lastSeason;
        private RainMode lastMode;
        private float remaining;
        public Season CurrentSeason => season;
        public Weather CurrentWeather { get; private set; }

        private void OnEnable() => ResetSchedule();
        private void Update() => Advance(Time.deltaTime);

        public void Advance(float deltaTime)
        {
            if (season != lastSeason || rainMode != lastMode) ResetSchedule();
            if (season != Season.Rainy || rainMode != RainMode.Automatic || deltaTime <= 0f) return;

            remaining -= deltaTime;
            while (remaining <= 0f)
            {
                CurrentWeather = CurrentWeather == Weather.Clear ? Weather.LightRain
                    : CurrentWeather == Weather.LightRain && Random.value < heavyRainChance ? Weather.HeavyRain
                    : Weather.Clear;
                remaining += Duration(CurrentWeather);
            }
        }

        private void ResetSchedule()
        {
            lastSeason = season;
            lastMode = rainMode;
            CurrentWeather = season != Season.Rainy ? Weather.Clear
                : rainMode == RainMode.HeavyRain ? Weather.HeavyRain
                : rainMode == RainMode.LightRain ? Weather.LightRain
                : Weather.Clear;
            remaining = season == Season.Rainy && rainMode == RainMode.Automatic ? Duration(CurrentWeather) : 0f;
        }

        private float Duration(Weather weather)
        {
            Vector2 bounds = weather == Weather.LightRain ? lightRainDurationSeconds
                : weather == Weather.HeavyRain ? heavyRainDurationSeconds : clearDurationSeconds;
            float low = Mathf.Max(1f, Mathf.Min(bounds.x, bounds.y));
            return Random.Range(low, Mathf.Max(low, Mathf.Max(bounds.x, bounds.y)));
        }
    }
}
