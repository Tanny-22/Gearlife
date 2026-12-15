using UnityEngine;

namespace DivingInBangkok
{
    public sealed class TaxiVehicleAudio : MonoBehaviour
    {
        [SerializeField] private TaxiPowertrain taxi;
        [SerializeField] private AudioSource engine;
        [SerializeField, Min(801f)] private float fullPitchRpm = 5200f;
        [SerializeField] private Vector2 pitchRange = new Vector2(.82f, 1.5f);

        private void Update()
        {
            if (!taxi.EngineRunning)
            {
                if (engine.isPlaying) engine.Stop();
                return;
            }

            if (!engine.isPlaying) engine.Play();
            engine.pitch = Mathf.Lerp(pitchRange.x, pitchRange.y, Mathf.InverseLerp(taxi.IdleRpm, fullPitchRpm, taxi.EngineRpm));
        }
    }
}
