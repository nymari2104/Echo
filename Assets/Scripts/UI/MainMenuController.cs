using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using Echo.Core;

namespace Echo.UI
{
    public class MainMenuController : MonoBehaviour
    {
        [Header("Main Buttons")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button levelSelectButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;

        [Header("Popups")]
        [SerializeField] private LevelSelectPopupUI levelSelectPopup;
        [SerializeField] private SettingsPopupUI settingsPopup;

        private void Start()
        {
            if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);
            if (levelSelectButton != null) levelSelectButton.onClick.AddListener(OnLevelSelectClicked);
            if (settingsButton != null) settingsButton.onClick.AddListener(OnSettingsClicked);
            if (quitButton != null) quitButton.onClick.AddListener(OnQuitClicked);

            if (levelSelectPopup != null) levelSelectPopup.Close();
            if (settingsPopup != null) settingsPopup.Close();
        }

        private void OnPlayClicked()
        {
            int currentLevel = PlayerPrefs.GetInt(GameConstants.KEY_UNLOCKED_LEVEL, 0);
            PlayerPrefs.SetInt(GameConstants.KEY_SELECTED_LEVEL, currentLevel);
            PlayerPrefs.Save();
            SceneManager.LoadScene(GameConstants.SCENE_GAME);
        }

        private void OnLevelSelectClicked()
        {
            if (levelSelectPopup != null) levelSelectPopup.Open();
        }

        private void OnSettingsClicked()
        {
            if (settingsPopup != null) settingsPopup.Open();
        }

        private void OnQuitClicked()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
