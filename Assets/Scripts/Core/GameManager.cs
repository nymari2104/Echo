using System.Collections.Generic;
using UnityEngine;
using Echo.Core;
using Echo.UI;
using Echo.Level;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Echo.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Level Flow")]
        [SerializeField] private List<LevelStage> levelPrefabs = new List<LevelStage>();
        [SerializeField] private Transform levelContainer;
        [SerializeField] private int currentLevelIndex = 0;

        [Header("Core References")]
        [SerializeField] private PlayerController player;
        [SerializeField] private ShadowController shadow;
        [SerializeField] private StepIndicatorUI stepUI;
        [SerializeField] private EndGamePopupUI endGameUI;
        [SerializeField] private VirtualDPadUI dPadUI;

        public bool IsGameOver { get; private set; } = false;
        public bool IsLevelClear { get; private set; } = false;
        public bool IsPaused { get; private set; } = false;

        private int _stepCount = 0;
        private int _currentMaxSteps = 8;
        private Vector2Int _goalPosition;
        private LevelStage _currentLoadedStage;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            if (shadow == null) shadow = FindFirstObjectByType<ShadowController>();
            if (stepUI == null) stepUI = FindFirstObjectByType<StepIndicatorUI>();
            if (endGameUI == null) endGameUI = FindFirstObjectByType<EndGamePopupUI>();
            if (dPadUI == null) dPadUI = FindFirstObjectByType<VirtualDPadUI>();

            currentLevelIndex = PlayerPrefs.GetInt(GameConstants.KEY_SELECTED_LEVEL, 0);

            LoadLevel(currentLevelIndex);
        }

        private void Update()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && kb.rKey.wasPressedThisFrame) RestartCurrentLevel();
            if (kb != null && kb.escapeKey.wasPressedThisFrame) ReturnToMainMenu();
#else
            if (Input.GetKeyDown(KeyCode.R)) RestartCurrentLevel();
            if (Input.GetKeyDown(KeyCode.Escape)) ReturnToMainMenu();
#endif
        }

        public void LoadLevel(int index)
        {
            IsGameOver = false;
            IsLevelClear = false;
            _stepCount = 0;

            if (endGameUI != null) endGameUI.HideAll();

            // Điểm xuất phát mặc định chuẩn: (0, 2)
            Vector2Int startGrid = new Vector2Int(0, 2);

            if (levelPrefabs != null && levelPrefabs.Count > 0)
            {
                if (index >= levelPrefabs.Count) index = 0;
                currentLevelIndex = index;

                if (_currentLoadedStage != null)
                {
                    DestroyImmediate(_currentLoadedStage.gameObject);
                    _currentLoadedStage = null;
                }
                var existingStage = FindAnyObjectByType<LevelStage>();
                if (existingStage != null) DestroyImmediate(existingStage.gameObject);

                if (levelContainer == null)
                {
                    var containerObj = GameObject.Find("LevelContainer");
                    if (containerObj == null) containerObj = new GameObject("LevelContainer");
                    levelContainer = containerObj.transform;
                }
                _currentLoadedStage = Instantiate(levelPrefabs[currentLevelIndex], levelContainer);
                _currentMaxSteps = _currentLoadedStage.ShadowMaxSteps;
                startGrid = _currentLoadedStage.PlayerStartGrid;
            }
            else
            {
                _currentMaxSteps = 8;
                if (shadow != null) _currentMaxSteps = shadow.MaxSteps;
            }

            // 1. CỐ ĐỊNH VỊ TRÍ START CHO PLAYER & SHADOW
            if (player != null)
            {
                player.InitPosition(startGrid);
            }

            if (shadow != null)
            {
                shadow.Init(startGrid, _currentMaxSteps);
            }

            // 2. Quét lại toàn bộ Tiles (quét cô lập trong _currentLoadedStage)
            if (GridManager.Instance != null)
            {
                GridManager.Instance.ScanSceneTiles(_currentLoadedStage);
                GridManager.Instance.UpdatePlates(startGrid, shadow != null ? shadow.CurrentGridPos : null);
            }

            // 3. Lấy vị trí đích trực tiếp từ Stage (hoặc tìm Goal Tile)
            if (_currentLoadedStage != null)
            {
                _goalPosition = _currentLoadedStage.GoalGrid;
            }
            else
            {
                GameObject goalObj = GameObject.Find("Goal");
                if (goalObj != null)
                {
                    _goalPosition = new Vector2Int(Mathf.RoundToInt(goalObj.transform.position.x), Mathf.RoundToInt(goalObj.transform.position.y));
                }
            }

            if (stepUI != null)
            {
                stepUI.Setup(_currentMaxSteps);
                stepUI.UpdateIndicators(0, 0, _currentMaxSteps);
            }

            if (dPadUI != null && player != null)
            {
                dPadUI.BindPlayer(player);
            }
        }

        public void OnPlayerMoved(Vector2Int playerOldPos, Vector2Int newPlayerPos)
        {
            _stepCount++;

            Vector2Int? shadowOldPos = (shadow != null && shadow.IsActive) ? shadow.CurrentGridPos : null;

            // 1. Shadow ghi nhận và bước đi
            if (shadow != null)
            {
                shadow.RecordStep(newPlayerPos);
                shadow.AdvanceShadow(_stepCount);
            }

            Vector2Int? shadowNewPos = (shadow != null && shadow.IsActive) ? shadow.CurrentGridPos : null;

            // 2. Cập nhật nút bấm
            if (GridManager.Instance != null)
            {
                GridManager.Instance.UpdatePlates(newPlayerPos, shadowNewPos);
            }

            // 3. Cập nhật UI Vòng tròn
            if (stepUI != null && shadow != null)
            {
                stepUI.UpdateIndicators(_stepCount, shadow.PlaybackIndex, _currentMaxSteps);
            }

            // 4. KIỂM TRA RƠI VỰC (Phát hiệu ứng rơi trực quan trước khi hiện Popup)
            if (GridManager.Instance != null && !GridManager.Instance.IsSafeTile(newPlayerPos))
            {
                if (player != null)
                {
                    player.PlayFallAnimation(newPlayerPos.x, playerOldPos.y, () => {
                        TriggerGameOver("Bạn đã bước hụt và rơi xuống vực thẳm!");
                    });
                }
                else
                {
                    TriggerGameOver("Bạn đã bước hụt và rơi xuống vực thẳm!");
                }
                return;
            }

            // 5. KIỂM TRA NGHỊCH LÝ THỜI GIAN (Bao gồm cả VA CHẠM TRỰC TIẾP và HOÁN ĐỔI VỊ TRÍ)
            if (shadow != null && shadow.IsActive && shadowNewPos.HasValue)
            {
                // Va chạm trực tiếp: Cùng đứng trên 1 ô sau lượt đi
                bool directCollision = (newPlayerPos == shadowNewPos.Value);

                // Va chạm hoán đổi (Swap / Passing collision): Đi xuyên qua nhau
                bool swapCollision = shadowOldPos.HasValue && (playerOldPos == shadowNewPos.Value && newPlayerPos == shadowOldPos.Value);

                if (directCollision || swapCollision)
                {
                    TriggerGameOver("Bóng đã chạm vào bạn! Nghịch lý thời gian.");
                    return;
                }
            }

            // 6. KIỂM TRA VỀ ĐÍCH
            if (newPlayerPos == _goalPosition)
            {
                TriggerWin();
            }
        }

        private void TriggerGameOver(string message)
        {
            IsGameOver = true;
            Debug.Log($"<color=red><b>[THUA RỒI!]</b> {message}</color>");
            if (endGameUI != null)
            {
                endGameUI.ShowDefeat(message);
            }
        }

        private void TriggerWin()
        {
            IsLevelClear = true;
            Debug.Log("<color=#00FF66><b>[CHIẾN THẮNG!]</b> Bạn đã cắm cờ về đích thành công!</color>");

            int unlocked = PlayerPrefs.GetInt(GameConstants.KEY_UNLOCKED_LEVEL, 0);
            if (currentLevelIndex + 1 > unlocked)
            {
                PlayerPrefs.SetInt(GameConstants.KEY_UNLOCKED_LEVEL, currentLevelIndex + 1);
                PlayerPrefs.Save();
            }

            if (endGameUI != null)
            {
                bool isFinal = (levelPrefabs != null && currentLevelIndex >= levelPrefabs.Count - 1);
                endGameUI.ShowVictory(isFinal);
            }
        }

        public void PauseGame()
        {
            IsPaused = true;
            Time.timeScale = 0f;
        }

        public void ResumeGame()
        {
            IsPaused = false;
            Time.timeScale = 1f;
        }

        public void RestartCurrentLevel()
        {
            ResumeGame();
            if (levelPrefabs != null && levelPrefabs.Count > 0)
            {
                LoadLevel(currentLevelIndex);
            }
            else
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
        }

        public void NextLevel()
        {
            ResumeGame();
            currentLevelIndex++;
            if (levelPrefabs != null && currentLevelIndex >= levelPrefabs.Count)
            {
                ReturnToMainMenu();
                return;
            }
            LoadLevel(currentLevelIndex);
        }

        public void ReturnToMainMenu()
        {
            ResumeGame();
            SceneManager.LoadScene(GameConstants.SCENE_MAIN_MENU);
        }
    }
}
