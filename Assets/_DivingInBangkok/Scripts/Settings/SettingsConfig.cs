using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;

namespace DivingInBangkok
{
    [CreateAssetMenu(menuName = "Diving in Bangkok/Settings Config")]
    public sealed class SettingsConfig : ScriptableObject
    {
        [SerializeField] private TaxiInput taxiTemplate;
        [SerializeField] private InputAction pauseTemplate =
            new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape");
        [SerializeField] private AudioMixer mixer;
        [SerializeField] private AudioClip uiPreview;

        public AudioMixer Mixer => mixer;
        public AudioClip UiPreview => uiPreview;

        public InputAction FindAction(string name) =>
            name == pauseTemplate.name ? pauseTemplate : taxiTemplate.FindSettingAction(name);

        public System.Collections.Generic.IEnumerable<InputAction> Actions()
        {
            foreach (var action in taxiTemplate.SettingActions) yield return action;
            yield return pauseTemplate;
        }
    }
}
