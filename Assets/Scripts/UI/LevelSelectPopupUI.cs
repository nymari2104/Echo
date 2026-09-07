using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using Echo.Core;

namespace Echo.UI
{
    public class LevelSelectPopupUI : MonoBehaviour
    {
        [SerializeField] private Button closeButton;
        [SerializeField] private List<Button> levelButtons = new List<Button>();
        [SerializeField] private Color unlockedColor = new Color(0.1f, 0.8f, 0.4f);
        [SerializeField] private Color lockedColor = new Color(0.3f, 0.3f, 0.35f, 0.6f);

        private void Awake()
        {
            if (closeButton != null) closeButton.onClick.AddListener(Close);
        }

        public void Open()
        {
            gameObject.SetActive(true);
            RefreshLevelGrid();
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }

        public void RefreshLevelGrid()
        {
            int unlockedLevel = PlayerPrefs.GetInt(GameConstants.KEY_UNLOCKED_LEVEL, 0);

            for (int i = 0; i < levelButtons.Count; i++)
            {
                int levelIndex = i;
                Button btn = levelButtons[i];
                if (btn == null) continue;

                bool isUnlocked = (levelIndex <= unlockedLevel);
                btn.interactable = isUnlocked;

                var img = btn.GetComponent<Image>();
                if (img != null)
                {
                    img.color = isUnlocked ? unlockedColor : new Color(0.18f, 0.22f, 0.3f, 0.95f);
                }

                var txt = btn.GetComponentInChildren<Text>();
                if (txt != null)
                {
                    txt.text = (levelIndex + 1).ToString();
                    txt.color = isUnlocked ? Color.white : new Color(0.5f, 0.55f, 0.65f, 0.8f);
                }

                btn.onClick.RemoveAllListeners();
                if (isUnlocked)
                {
                    btn.onClick.AddListener(() => OnSelectLevel(levelIndex));
                }
            }
        }

        private void OnSelectLevel(int index)
        {
            PlayerPrefs.SetInt(GameConstants.KEY_SELECTED_LEVEL, index);
            PlayerPrefs.Save();
            SceneManager.LoadScene(GameConstants.SCENE_GAME);
        }
    }
}
