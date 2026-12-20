using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DivingInBangkok
{
    public sealed class PauseMenuManager : MonoBehaviour
    {
        [SerializeField] private TaxiInput taxiInput;
        [SerializeField] private DriverInfoMenuController driverInfo;
        [SerializeField, Tooltip("มือถือใหม่ (เว้นว่าง = หาเอง)")] private PhoneManager phone;
        [SerializeField] private EventSystem eventSystem;
        [SerializeField] private GameObject pauseOverlay;
        [SerializeField] private GameObject menuPanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private Button pauseButton;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button backButton;
        [SerializeField] private string mainMenuScenePath;
        [SerializeField] private InputAction pauseAction =
            new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape");

        private float previousTimeScale;
        private bool wasTaxiInputEnabled;
        private GameObject previousSelection;
        private bool sceneChangeRequested;

        public bool IsPaused { get; private set; }

        private void Awake()
        {
            if (!taxiInput || !eventSystem || !pauseOverlay || !menuPanel || !settingsPanel ||
                !pauseButton || !resumeButton || !settingsButton || !backButton ||
                string.IsNullOrWhiteSpace(mainMenuScenePath))
            {
                Debug.LogError("Pause menu references are incomplete.", this);
                enabled = false;
            }
        }

        private void OnEnable()
        {
            pauseAction.performed += OnPausePressed;
            SettingsService.BindingsChanged += RefreshPauseBinding;
            RefreshPauseBinding();
        }

        private void OnDisable()
        {
            SettingsService.BindingsChanged -= RefreshPauseBinding;
            pauseAction.performed -= OnPausePressed;
            pauseAction.Disable();
            if (IsPaused)
                RestoreGameplay(!sceneChangeRequested);
        }

        private void RefreshPauseBinding()
        {
            pauseAction.Disable();
            SettingsService.ApplyBinding(pauseAction);
            pauseAction.Enable();
            var label = pauseButton.GetComponentInChildren<Text>(true);
            if (label) label.text = $"PAUSE [{SettingsService.KeyLabel(pauseAction).ToUpperInvariant()}]";
        }

        private void OnPausePressed(InputAction.CallbackContext context)
        {
            if (SettingsPanel.SuppressPauseShortcut) return;
            if (!phone) phone = PhoneManager.Instance;
            if (!IsPaused && phone && phone.IsOpen)
            {
                phone.Close();
                return;
            }

            if (IsPaused && settingsPanel.activeSelf)
                settingsPanel.GetComponentInChildren<SettingsPanel>(true).Close();
            else if (IsPaused)
                Resume();
            else
                Pause();
        }

        public void Pause()
        {
            if (IsPaused || sceneChangeRequested)
                return;

            if (driverInfo) driverInfo.Close();
            if (!phone) phone = PhoneManager.Instance;
            if (phone) phone.Close();
            previousSelection = eventSystem.currentSelectedGameObject;
            previousTimeScale = Time.timeScale;
            wasTaxiInputEnabled = taxiInput.enabled;
            IsPaused = true;
            taxiInput.enabled = false;
            Time.timeScale = 0f;
            pauseButton.gameObject.SetActive(false);
            settingsPanel.SetActive(false);
            menuPanel.SetActive(true);
            pauseOverlay.SetActive(true);
            eventSystem.SetSelectedGameObject(resumeButton.gameObject);
        }

        public void Resume()
        {
            if (IsPaused && !sceneChangeRequested)
                RestoreGameplay(true);
        }

        public void OpenSettings()
        {
            if (!IsPaused || sceneChangeRequested)
                return;

            menuPanel.SetActive(false);
            settingsPanel.SetActive(true);
            eventSystem.SetSelectedGameObject(backButton.gameObject);
        }

        public void CloseSettings()
        {
            if (!IsPaused || sceneChangeRequested)
                return;

            settingsPanel.SetActive(false);
            menuPanel.SetActive(true);
            eventSystem.SetSelectedGameObject(settingsButton.gameObject);
        }

        public void Restart() => LoadScene(gameObject.scene.path);
        public void MainMenu() => LoadScene(mainMenuScenePath);

        public void Quit()
        {
            if (!PrepareToLeave())
                return;

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void LoadScene(string scenePath)
        {
            if (PrepareToLeave())
                SceneTransition.Load(scenePath);
        }

        private bool PrepareToLeave()
        {
            if (!IsPaused || sceneChangeRequested)
                return false;

            sceneChangeRequested = true;
            RestoreGameplay(false);
            return true;
        }

        private void RestoreGameplay(bool restoreInput)
        {
            IsPaused = false;
            Time.timeScale = previousTimeScale;
            if (pauseOverlay)
                pauseOverlay.SetActive(false);
            if (pauseButton)
                pauseButton.gameObject.SetActive(true);
            if (restoreInput && taxiInput)
                taxiInput.enabled = wasTaxiInputEnabled;

            if (eventSystem)
                eventSystem.SetSelectedGameObject(restoreInput && previousSelection &&
                    previousSelection.activeInHierarchy ? previousSelection : null);
            previousSelection = null;
        }
    }
}
