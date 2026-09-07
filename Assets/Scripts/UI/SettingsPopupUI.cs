using System;
using UnityEngine;
using UnityEngine.UI;

namespace Echo.UI
{
    public class SettingsPopupUI : MonoBehaviour
    {
        [SerializeField] private Toggle sfxToggle;
        [SerializeField] private Toggle bgmToggle;
        [SerializeField] private Button closeButton;

        private bool _isInitialized = false;
        private Action _onCloseCallback;

        private void Awake()
        {
            Init();
        }

        public void Init()
        {
            if (_isInitialized) return;
            _isInitialized = true;

            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Close);
            }

            if (sfxToggle != null)
            {
                sfxToggle.onValueChanged.RemoveAllListeners();
                sfxToggle.isOn = PlayerPrefs.GetInt(Echo.Core.GameConstants.KEY_SOUND_SFX, 1) == 1;
                sfxToggle.onValueChanged.AddListener(OnSfxChanged);
            }

            if (bgmToggle != null)
            {
                bgmToggle.onValueChanged.RemoveAllListeners();
                bgmToggle.isOn = PlayerPrefs.GetInt(Echo.Core.GameConstants.KEY_SOUND_BGM, 1) == 1;
                bgmToggle.onValueChanged.AddListener(OnBgmChanged);
            }
        }

        public void Open(Action onClose = null)
        {
            _onCloseCallback = onClose;
            Init();
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
        }

        public void Close()
        {
            gameObject.SetActive(false);
            Action callback = _onCloseCallback;
            _onCloseCallback = null;
            callback?.Invoke();
        }

        private void OnSfxChanged(bool isOn)
        {
            PlayerPrefs.SetInt(Echo.Core.GameConstants.KEY_SOUND_SFX, isOn ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void OnBgmChanged(bool isOn)
        {
            PlayerPrefs.SetInt(Echo.Core.GameConstants.KEY_SOUND_BGM, isOn ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
