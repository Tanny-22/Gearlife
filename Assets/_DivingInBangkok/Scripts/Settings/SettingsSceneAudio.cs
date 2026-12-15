using UnityEngine;

namespace DivingInBangkok
{
    public sealed class SettingsSceneAudio : MonoBehaviour
    {
        [SerializeField] private SettingsConfig config;

        private void Start()
        {
            SettingsService.ApplyMixer(config.Mixer);
            DisplaySettingsApplier.Apply(SettingsService.Current);
        }
    }
}
