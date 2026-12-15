using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace DivingInBangkok
{
    public sealed class TutorialUIController : MonoBehaviour
    {
        [SerializeField] private TMP_Text lesson, instruction, progress, keyHint;
        [SerializeField] private GameObject restartButton, skipButton;

        public void Show(string title, string text, string step, string[] actions, TaxiInput input)
        {
            lesson.transform.parent.gameObject.SetActive(true);
            lesson.text = title;
            instruction.text = text;
            progress.text = step;
            var hints = new List<string>();
            foreach (string action in actions)
            {
                var binding = input.FindSettingAction(action);
                if (binding != null) hints.Add($"[{SettingsService.KeyLabel(binding).ToUpperInvariant()}]");
            }
            keyHint.text = string.Join("    ", hints);
        }

        public void SetControlButtons(bool restart, bool skip)
        {
            restartButton.SetActive(restart);
            skipButton.SetActive(skip);
        }

        public void Complete(string message)
        {
            lesson.transform.parent.gameObject.SetActive(message.Length > 0);
            lesson.text = message;
            instruction.text = message.Length == 0 ? "" : "Return to Main Menu when ready.";
            progress.text = keyHint.text = "";
            restartButton.SetActive(false);
            skipButton.SetActive(false);
        }
    }
}
