using UnityEngine;

namespace DivingInBangkok
{
    [DefaultExecutionOrder(-40)]
    public sealed class WeatherController : MonoBehaviour
    {
        [SerializeField] private SeasonManager season;
        [SerializeField] private WeatherProfile summer, rainyClear, lightRain, heavyRain;
        [SerializeField] private LightingController lighting;
        [SerializeField] private TaxiPowertrain taxi;
        [SerializeField] private ParticleSystem rainParticles;
        [SerializeField] private AudioSource rainAudio;
        [SerializeField] private Transform[] wiperPivots;
        [SerializeField] private Material dryAsphalt, wetAsphalt;
        [SerializeField] private Renderer[] roadRenderers;
        [SerializeField, Min(.1f)] private float transitionSeconds = 3f;
        [SerializeField, Min(.1f)] private float wettingSeconds = 12f;
        [SerializeField, Min(.1f)] private float dryingSeconds = 35f;
        [SerializeField, Range(.65f, 1f)] private float wetGrip = .76f;
        [SerializeField, Min(1f)] private float maxRainEmission = 620f;

        private Material roadMaterial;
        private float wiperPosition;
        private bool returningWiper;
        private bool? manualWipers;
        private TaxiInput taxiInput;
        public bool HasWipers => wiperPivots != null && wiperPivots.Length > 0;
        public bool WipersActive => manualWipers ?? (RainIntensity > .12f);
        public void ToggleManualWipers() => manualWipers = !WipersActive;
        private bool rainAudioPaused;
        private const float RainThreshold = .015f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int Smoothness = Shader.PropertyToID("_Smoothness");
        private static readonly int Metallic = Shader.PropertyToID("_Metallic");

        public float RainIntensity { get; private set; }
        public float Overcast { get; private set; }
        public float Wetness { get; private set; }

        private void OnEnable()
        {
            taxiInput = taxi ? taxi.GetComponent<TaxiInput>() : null;
            if (taxiInput) taxiInput.WipersRequested += ToggleManualWipers;
            roadMaterial = new Material(dryAsphalt) { name = "Runtime Weather Asphalt" };
            ReplaceRoadMaterial(dryAsphalt, roadMaterial);
        }

        private void Update() => Advance(Time.deltaTime);

        public void Advance(float deltaTime)
        {
            WeatherProfile profile = season.CurrentSeason == SeasonManager.Season.Summer ? summer
                : season.CurrentWeather == SeasonManager.Weather.LightRain ? lightRain
                : season.CurrentWeather == SeasonManager.Weather.HeavyRain ? heavyRain : rainyClear;

            RainIntensity = Mathf.MoveTowards(RainIntensity, profile.rain, deltaTime / transitionSeconds);
            Overcast = Mathf.MoveTowards(Overcast, profile.overcast, deltaTime / transitionSeconds);
            float surfaceSeconds = profile.targetWetness > Wetness ? wettingSeconds : dryingSeconds;
            float wetness = Mathf.MoveTowards(Wetness, profile.targetWetness, deltaTime / surfaceSeconds);
            if (wetness != Wetness)
            {
                Wetness = wetness;
                roadMaterial.SetColor(BaseColor, Color.Lerp(dryAsphalt.GetColor(BaseColor), wetAsphalt.GetColor(BaseColor), wetness));
                roadMaterial.SetFloat(Smoothness, Mathf.Lerp(dryAsphalt.GetFloat(Smoothness), wetAsphalt.GetFloat(Smoothness), wetness));
                roadMaterial.SetFloat(Metallic, Mathf.Lerp(dryAsphalt.GetFloat(Metallic), wetAsphalt.GetFloat(Metallic), wetness));
                taxi.SetRoadGrip(Mathf.Lerp(1f, wetGrip, wetness));
            }

            lighting.SetWeather(Overcast, RainIntensity);
            UpdateRain();
            UpdateWipers(deltaTime);
        }

        private void UpdateRain()
        {
            Transform view = Camera.main ? Camera.main.transform : taxi.transform;
            rainParticles.transform.position = view.position;
            bool raining = RainIntensity > RainThreshold;
            var emission = rainParticles.emission;
            emission.rateOverTime = maxRainEmission * RainIntensity;
            if (raining && !rainParticles.isEmitting) rainParticles.Play();
            if (!raining && rainParticles.isEmitting) rainParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);

            rainAudio.volume = .44f * RainIntensity;
            if (raining && Time.timeScale <= 0f)
            {
                if (rainAudio.isPlaying) { rainAudio.Pause(); rainAudioPaused = true; }
            }
            else if (raining)
            {
                if (rainAudioPaused) { rainAudio.UnPause(); rainAudioPaused = false; }
                else if (!rainAudio.isPlaying) rainAudio.Play();
            }
            else if (rainAudioPaused || rainAudio.isPlaying)
            {
                rainAudio.Stop();
                rainAudioPaused = false;
            }
        }

        private void UpdateWipers(float deltaTime)
        {
            if (WipersActive)
            {
                float speed = Mathf.Lerp(1.35f, 2.7f, RainIntensity);
                wiperPosition = Mathf.MoveTowards(wiperPosition, returningWiper ? 0f : 1f, speed * deltaTime);
                if (wiperPosition >= 1f) returningWiper = true;
                else if (wiperPosition <= 0f) returningWiper = false;
            }
            else
            {
                wiperPosition = Mathf.MoveTowards(wiperPosition, 0f, 2f * deltaTime);
                returningWiper = false;
            }

            float arc = Mathf.SmoothStep(84f, -44f, wiperPosition);
            foreach (Transform pivot in wiperPivots)
                if (pivot) pivot.localRotation = Quaternion.Euler(0f, 0f, arc);
        }

        private void ReplaceRoadMaterial(Material from, Material to)
        {
            foreach (Renderer road in roadRenderers)
            {
                if (!road) continue;
                Material[] materials = road.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                    if (materials[i] == from) materials[i] = to;
                road.sharedMaterials = materials;
            }
        }

        private void OnDisable()
        {
            if (taxiInput) taxiInput.WipersRequested -= ToggleManualWipers;
            if (!roadMaterial) return;
            ReplaceRoadMaterial(roadMaterial, dryAsphalt);
            Destroy(roadMaterial);
            if (rainParticles) rainParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (rainAudio) rainAudio.Stop();
            rainAudioPaused = false;
            wiperPosition = 0f;
            returningWiper = false;
            RainIntensity = Overcast = Wetness = 0f;
            UpdateWipers(0f);
            if (taxi) taxi.SetRoadGrip(1f);
            if (lighting) lighting.SetWeather(0f, 0f);
        }
    }
}
