using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace DivingInBangkok
{
    public sealed class LightingController : MonoBehaviour
    {
        [Serializable]
        private struct Profile
        {
            [ColorUsage(false)] public Color sun, ambient, skyTint, horizon, fog;
            [Min(0f)] public float sunIntensity, skyExposure, atmosphere, fogDensity, reflections, streetIntensity;

            public static Profile Blend(Profile a, Profile b, float t) => new Profile
            {
                sun = Color.Lerp(a.sun, b.sun, t),
                ambient = Color.Lerp(a.ambient, b.ambient, t),
                skyTint = Color.Lerp(a.skyTint, b.skyTint, t),
                horizon = Color.Lerp(a.horizon, b.horizon, t),
                fog = Color.Lerp(a.fog, b.fog, t),
                sunIntensity = Mathf.Lerp(a.sunIntensity, b.sunIntensity, t),
                skyExposure = Mathf.Lerp(a.skyExposure, b.skyExposure, t),
                atmosphere = Mathf.Lerp(a.atmosphere, b.atmosphere, t),
                fogDensity = Mathf.Lerp(a.fogDensity, b.fogDensity, t),
                reflections = Mathf.Lerp(a.reflections, b.reflections, t),
                streetIntensity = Mathf.Lerp(a.streetIntensity, b.streetIntensity, t)
            };
        }

        [SerializeField] private Light sun;
        [SerializeField] private Material skyboxTemplate;
        [SerializeField] private Light[] streetLights;
        [SerializeField] private Renderer[] litFixtures;
        [SerializeField] private Material dayFixtureMaterial, nightFixtureMaterial;
        [SerializeField] private Profile dawn = Make(new Color(1f,.76f,.57f), new Color(.39f,.43f,.53f), new Color(.72f,.61f,.57f), new Color(.45f,.37f,.38f), .48f, .9f, 1.15f, .0028f, .5f, 8f);
        [SerializeField] private Profile day = Make(new Color(1f,.96f,.84f), new Color(.58f,.62f,.68f), new Color(.55f,.62f,.72f), new Color(.55f,.59f,.65f), 1f, 1.25f, 1f, .0017f, .9f, 0f);
        [SerializeField] private Profile evening = Make(new Color(1f,.58f,.36f), new Color(.41f,.37f,.48f), new Color(.76f,.55f,.51f), new Color(.47f,.35f,.37f), .55f, .93f, 1.4f, .0033f, .45f, 12f);
        [SerializeField] private Profile night = Make(new Color(.35f,.47f,.73f), new Color(.075f,.091f,.145f), new Color(.18f,.27f,.46f), new Color(.055f,.07f,.12f), 0f, .14f, .65f, .002f, .14f, 24f);

        private Material skybox;
        private Material previousSkybox;
        private bool fixturesLit;
        private float weatherCloud;
        private float weatherRain;
        private static readonly int SkyTint = Shader.PropertyToID("_SkyTint");
        private static readonly int GroundColor = Shader.PropertyToID("_GroundColor");
        private static readonly int Exposure = Shader.PropertyToID("_Exposure");
        private static readonly int Atmosphere = Shader.PropertyToID("_AtmosphereThickness");

        private static Profile Make(Color sun, Color ambient, Color sky, Color horizon,
            float intensity, float exposure, float atmosphere, float fogDensity, float reflections, float streetIntensity) =>
            new Profile
            {
                sun = sun, ambient = ambient, skyTint = sky, horizon = horizon, fog = horizon,
                sunIntensity = intensity, skyExposure = exposure, atmosphere = atmosphere,
                fogDensity = fogDensity, reflections = reflections, streetIntensity = streetIntensity
            };

        private void Awake()
        {
            previousSkybox = RenderSettings.skybox;
            skybox = new Material(skyboxTemplate) { name = "Runtime World Skybox" };
            RenderSettings.skybox = skybox;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fog = true;
        }

        private void OnDestroy()
        {
            if (RenderSettings.skybox == skybox) RenderSettings.skybox = previousSkybox;
            if (skybox) Destroy(skybox);
        }

        public void SetWeather(float overcast, float rain)
        {
            weatherCloud = Mathf.Clamp01(overcast);
            weatherRain = Mathf.Clamp01(rain);
        }

        public void Apply(Quaternion rotation, float dawnWeight, float dayWeight, float eveningWeight, float nightWeight)
        {
            Profile profile = night;
            float total = nightWeight;
            if (dawnWeight > 0f) { total += dawnWeight; profile = Profile.Blend(profile, dawn, dawnWeight / total); }
            if (dayWeight > 0f) { total += dayWeight; profile = Profile.Blend(profile, day, dayWeight / total); }
            if (eveningWeight > 0f) { total += eveningWeight; profile = Profile.Blend(profile, evening, eveningWeight / total); }

            sun.transform.rotation = rotation;
            sun.color = profile.sun;
            sun.intensity = profile.sunIntensity * Mathf.Lerp(1f, .24f, weatherCloud) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((sun.transform.forward.y * -1f + .03f) / .14f));
            Color cloudTint = new Color(.46f, .49f, .55f);
            RenderSettings.ambientLight = profile.ambient * Mathf.Lerp(1f, .7f, weatherCloud);
            RenderSettings.reflectionIntensity = profile.reflections;
            RenderSettings.fogColor = Color.Lerp(profile.fog, cloudTint, weatherRain * (1f - nightWeight) * .5f);
            RenderSettings.fogDensity = profile.fogDensity + .010f * weatherRain;
            skybox.SetColor(SkyTint, Color.Lerp(profile.skyTint, cloudTint, weatherCloud));
            skybox.SetColor(GroundColor, Color.Lerp(profile.horizon, cloudTint, weatherCloud * (1f - nightWeight) * .48f));
            skybox.SetFloat(Exposure, profile.skyExposure * Mathf.Lerp(1f, .63f, weatherCloud));
            skybox.SetFloat(Atmosphere, profile.atmosphere);

            bool lampsOn = profile.streetIntensity > .05f;
            foreach (Light lamp in streetLights)
            {
                if (lamp.enabled != lampsOn) lamp.enabled = lampsOn;
                if (lampsOn && lamp.intensity != profile.streetIntensity) lamp.intensity = profile.streetIntensity;
            }

            bool lightFixtures = profile.streetIntensity > 3f;
            if (fixturesLit == lightFixtures) return;
            fixturesLit = lightFixtures;
            foreach (Renderer fixture in litFixtures)
                fixture.sharedMaterial = fixturesLit ? nightFixtureMaterial : dayFixtureMaterial;
        }
    }
}
