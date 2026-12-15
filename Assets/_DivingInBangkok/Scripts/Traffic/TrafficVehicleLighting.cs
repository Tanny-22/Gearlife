using System;
using UnityEngine;

namespace DivingInBangkok
{
    public sealed class TrafficVehicleLighting : MonoBehaviour
    {
        [Serializable] public sealed class LampSurface
        {
            public Renderer renderer;
            public int materialSlot;
        }
        [SerializeField] private TimeOfDayController timeOfDay;
        [SerializeField] private TrafficVehicle traffic;
        [SerializeField] private Light[] headlights = Array.Empty<Light>();
        [SerializeField] private LampSurface[] frontSurfaces = Array.Empty<LampSurface>();
        [SerializeField] private LampSurface[] tailSurfaces = Array.Empty<LampSurface>();
        [SerializeField, Range(0,1)] private float fullLightsBelowDaylight = .25f;
        [SerializeField, Range(0,1)] private float lightsOffAboveDaylight = .75f;
        [SerializeField, Min(0)] private float headlightIntensity = 16;
        [SerializeField, ColorUsage(false,true)] private Color frontEmission = new Color(5,4.7f,3.9f);
        [SerializeField, ColorUsage(false,true)] private Color tailEmission = new Color(1.4f,.015f,.005f);
        [SerializeField, ColorUsage(false,true)] private Color brakeEmission = new Color(4,.035f,.01f);

        private MaterialPropertyBlock block;
        private float previousSpeed;
        public float LightLevel { get; private set; }
        public bool Braking { get; private set; }

        private void Awake()
        {
            // Prefab assets cannot serialize a scene object; resolve its existing clock controller once.
            if (!timeOfDay) timeOfDay = FindFirstObjectByType<TimeOfDayController>();
            if (!traffic) TryGetComponent(out traffic);
            block = new MaterialPropertyBlock();
        }

        private void LateUpdate()
        {
            LightLevel = timeOfDay
                ? 1 - Mathf.SmoothStep(0,1,Mathf.InverseLerp(fullLightsBelowDaylight,lightsOffAboveDaylight,timeOfDay.Daylight))
                : 0;
            if (traffic && Time.deltaTime > 0)
            {
                Braking = traffic.Route && (traffic.Speed < .08f || (traffic.Speed - previousSpeed) / Time.deltaTime < -.5f);
                previousSpeed = traffic.Speed;
            }
            foreach (var light in headlights)
            {
                if (!light) continue;
                light.enabled = LightLevel > .01f;
                light.intensity = headlightIntensity * LightLevel;
            }
            SetEmission(frontSurfaces,frontEmission * LightLevel);
            SetEmission(tailSurfaces,Braking ? brakeEmission : tailEmission * LightLevel);
        }

        private void SetEmission(LampSurface[] surfaces,Color color)
        {
            foreach(var surface in surfaces)
            {
                if (!surface.renderer) continue;
                surface.renderer.GetPropertyBlock(block,surface.materialSlot);
                block.SetColor("_EmissionColor",color);
                surface.renderer.SetPropertyBlock(block,surface.materialSlot);
                block.Clear();
            }
        }
        private void OnDisable()
        {
            foreach(var light in headlights) if(light) light.enabled=false;
            if(block==null)return;
            SetEmission(frontSurfaces,Color.black);
            SetEmission(tailSurfaces,Color.black);
        }
    }
}
