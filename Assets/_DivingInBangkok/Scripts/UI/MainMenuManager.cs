using UnityEngine;
using UnityEngine.SceneManagement;

namespace DivingInBangkok
{
    public sealed class MainMenuManager : MonoBehaviour
    {
        [SerializeField] private string gameplayScenePath;
        [SerializeField] private string tutorialScenePath;
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private GameObject settingsPanel;

        public void Play()
        {
            SceneTransition.Load(gameplayScenePath);
        }

        public void OpenTutorial()
        {
            SceneTransition.Load(tutorialScenePath);
        }

        public void OpenSettings()
        {
            mainPanel.SetActive(false);
            settingsPanel.SetActive(true);
        }

        public void CloseSettings()
        {
            settingsPanel.SetActive(false);
            mainPanel.SetActive(true);
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}