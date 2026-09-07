using UnityEngine;
using UnityEngine.UI;
using Echo.Core;

namespace Echo.UI
{
    public class EndGamePopupUI : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject victoryPanel;
        [SerializeField] private GameObject defeatPanel;
        [SerializeField] private Text defeatReasonText;

        [Header("Buttons")]
        [SerializeField] private Button nextLevelButton;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button defeatRetryButton;

        private void Awake()
        {
            HideAll();

            if (nextLevelButton != null) nextLevelButton.onClick.AddListener(OnNextLevelClicked);
            if (retryButton != null) retryButton.onClick.AddListener(OnRetryClicked);
            if (defeatRetryButton != null) defeatRetryButton.onClick.AddListener(OnRetryClicked);
        }

        public void HideAll()
        {
            if (victoryPanel != null) victoryPanel.SetActive(false);
            if (defeatPanel != null) defeatPanel.SetActive(false);
        }

        public void ShowVictory(bool isFinalLevel = false)
        {
            HideAll();
            if (victoryPanel != null)
            {
                victoryPanel.SetActive(true);

                Text titleTxt = victoryPanel.transform.Find("TitleText")?.GetComponent<Text>();
                Text subTxt = victoryPanel.transform.Find("SubText")?.GetComponent<Text>();
                Text btnTxt = nextLevelButton?.GetComponentInChildren<Text>();

                if (isFinalLevel)
                {
                    if (titleTxt != null) titleTxt.text = "CONGRATULATIONS!";
                    if (subTxt != null) subTxt.text = "You mastered time and shadow!";
                    if (btnTxt != null) btnTxt.text = "MAIN MENU";

                    if (nextLevelButton != null)
                    {
                        nextLevelButton.onClick.RemoveAllListeners();
                        nextLevelButton.onClick.AddListener(() => {
                            if (GameManager.Instance != null) GameManager.Instance.ReturnToMainMenu();
                        });
                    }
                }
                else
                {
                    if (titleTxt != null) titleTxt.text = "VICTORY!";
                    if (subTxt != null) subTxt.text = "Level Cleared!";
                    if (btnTxt != null) btnTxt.text = "NEXT LEVEL";

                    if (nextLevelButton != null)
                    {
                        nextLevelButton.onClick.RemoveAllListeners();
                        nextLevelButton.onClick.AddListener(OnNextLevelClicked);
                    }
                }
            }
        }

        public void ShowDefeat(string reason)
        {
            HideAll();
            if (defeatReasonText != null) defeatReasonText.text = reason;
            if (defeatPanel != null) defeatPanel.SetActive(true);
        }

        private void OnNextLevelClicked()
        {
            if (GameManager.Instance != null) GameManager.Instance.NextLevel();
        }

        private void OnRetryClicked()
        {
            if (GameManager.Instance != null) GameManager.Instance.RestartCurrentLevel();
        }
    }
}
