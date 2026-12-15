using UnityEngine;

namespace DivingInBangkok
{
    public sealed class MobileTaxiHorn : MonoBehaviour
    {
        [SerializeField] private AudioSource source;
        private TaxiInput input;
        private bool mobileHeld;
        public AudioSource Source => source;

        private void Awake() => input = GetComponentInParent<TaxiInput>();

        public void SetMobileHeld(bool held) => mobileHeld = held;

        private void LateUpdate()
        {
            if (!source || !input) return;
            bool held = (input.MobileOwnsInput && mobileHeld) || input.KeyboardHornHeld;
            if (held && !source.isPlaying) source.Play();
            else if (!held && source.isPlaying) source.Stop();
        }

        private void OnDisable()
        {
            mobileHeld = false;
            if (source) source.Stop();
        }
    }
}

