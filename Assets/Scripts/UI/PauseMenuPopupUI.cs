using UnityEngine;
using UnityEngine.UI;
using Echo.Core;

namespace Echo.UI
{
    public class PauseMenuPopupUI : MonoBehaviour
    {
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private SettingsPopupUI settingsPopup;

        private bool _isInitialized = false;

        private void Awake()
        {
            InitListeners();
        }

        public void InitListeners()
        {
            if (_isInitialized) return;
            _isInitialized = true;

            if (resumeButton != null)
            {
                resumeButton.onClick.RemoveAllListeners();
                resumeButton.onClick.AddListener(Close);
            }

            if (restartButton != null)
            {
                restartButton.onClick.RemoveAllListeners();
                restartButton.onClick.AddListener(OnRestartClicked);
            }

            if (settingsButton != null)
            {
                settingsButton.onClick.RemoveAllListeners();
                settingsButton.onClick.AddListener(OnSettingsClicked);
            }

            if (mainMenuButton != null)
            {
                mainMenuButton.onClick.RemoveAllListeners();
                mainMenuButton.onClick.AddListener(OnMainMenuClicked);
            }
        }

        public void Open()
        {
            InitListeners();
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            if (GameManager.Instance != null)
            {
                GameManager.Instance.PauseGame();
            }
        }

        public void Close()
        {
            gameObject.SetActive(false);
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ResumeGame();
            }
        }

        private void OnRestartClicked()
        {
            Close();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.RestartCurrentLevel();
            }
        }

        private void OnSettingsClicked()
        {
            if (settingsPopup != null)
            {
                // Tạm ẩn Pause Menu để mở Settings Popup rõ ràng, không bị đè lên nhau
                gameObject.SetActive(false);
                settingsPopup.Open(onClose: () =>
                {
                    // Khi đóng Settings thì mở lại Pause Menu
                    Open();
                });
            }
        }

        private void OnMainMenuClicked()
        {
            Close();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ReturnToMainMenu();
            }
        }
    }
}
