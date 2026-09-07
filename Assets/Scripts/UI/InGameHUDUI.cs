using UnityEngine;
using UnityEngine.UI;
using Echo.Core;

namespace Echo.UI
{
    public class InGameHUDUI : MonoBehaviour
    {
        [Header("HUD Buttons")]
        [SerializeField] private Button quickRestartButton;
        [SerializeField] private Button burgerMenuButton;

        [Header("Popups")]
        [SerializeField] private PauseMenuPopupUI pausePopup;

        private void Awake()
        {
            Init();
        }

        public void Init()
        {
            if (quickRestartButton != null)
            {
                quickRestartButton.onClick.RemoveAllListeners();
                quickRestartButton.onClick.AddListener(OnQuickRestartClicked);
            }

            if (burgerMenuButton != null)
            {
                burgerMenuButton.onClick.RemoveAllListeners();
                burgerMenuButton.onClick.AddListener(OnBurgerMenuClicked);
            }
        }

        private void OnQuickRestartClicked()
        {
            Debug.Log("<color=yellow>[HUD] Quick Restart Clicked!</color>");
            if (GameManager.Instance != null)
            {
                GameManager.Instance.RestartCurrentLevel();
            }
        }

        private void OnBurgerMenuClicked()
        {
            Debug.Log("<color=yellow>[HUD] Burger Menu Clicked!</color>");
            if (pausePopup != null)
            {
                pausePopup.Open();
            }
            else
            {
                Debug.LogWarning("[HUD] pausePopup reference is missing!");
            }
        }
    }
}
