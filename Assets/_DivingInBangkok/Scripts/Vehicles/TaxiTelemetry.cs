using UnityEngine;

namespace DivingInBangkok
{
    public sealed class TaxiTelemetry : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float idleRpm = 800f;
        [SerializeField, Min(0f)] private float loadedRpm = 5200f;
        [SerializeField, Min(0f)] private float unloadedRpm = 3900f;
        [SerializeField, Min(0f)] private float rpmResponse = 6500f;
        [SerializeField, Min(0f)] private float converterStallRpm = 1750f;
        [SerializeField] private float ambientTemperature = 28f;
        [SerializeField] private float warmedTemperature = 87f;
        [SerializeField, Min(0f)] private float maximumDamageHeat = 36f;
        [SerializeField, Min(.01f)] private float warmingResponse = .045f;
        [SerializeField, Min(.01f)] private float coolingResponse = .020f;

        public float IdleRpm => idleRpm;
        public float EngineRpm { get; private set; }
        public float TemperatureC { get; private set; }
        public double OdometerMeters { get; private set; }
        private double tripOrigin;
        public double TripMeters => OdometerMeters - tripOrigin;

        private void Awake() => TemperatureC = ambientTemperature;

        public void Step(float seconds, float speed, float throttle, int driveDirection,
            bool engineRunning, float condition, float coupledRpm)
        {
            OdometerMeters += speed * seconds;
            float converterRpm = Mathf.Lerp(idleRpm, converterStallRpm, throttle);
            float rpmDemand = driveDirection == 0
                ? Mathf.Lerp(idleRpm, unloadedRpm, throttle)
                : Mathf.Clamp(Mathf.Max(coupledRpm, converterRpm), idleRpm, loadedRpm);
            EngineRpm = engineRunning ? Mathf.MoveTowards(EngineRpm, rpmDemand, rpmResponse * seconds) : 0f;
            float goal = engineRunning
                ? warmedTemperature + (1f - condition) * maximumDamageHeat * (.45f + throttle * .55f)
                : ambientTemperature;
            float rate = engineRunning ? warmingResponse * (1f + throttle) : coolingResponse;
            TemperatureC = Mathf.Lerp(TemperatureC, goal, 1f - Mathf.Exp(-rate * seconds));
        }

        public void ResetTrip() => tripOrigin = OdometerMeters;
    }
}
