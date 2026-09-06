using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

#region 1. Map Tile Definitions
public enum TileType
{
    Empty,        // Khoảng không -> Rơi vực
    Road,         // Đường đi -> Chỉ đi Trái / Phải
    Ladder,       // Thang -> Chuyển tầng 1 bước & Trái / Phải
    InactiveRoad, // Đường ẩn -> Rơi vực nếu chưa kích hoạt, an toàn nếu đã kích hoạt
    Goal          // Đích đến
}

public class MapTile : MonoBehaviour
{
    public TileType tileType = TileType.Road;
    public Vector2Int GridPosition { get; private set; }

    public void InitGridPos()
    {
        GridPosition = new Vector2Int(Mathf.RoundToInt(transform.position.x), Mathf.RoundToInt(transform.position.y));
    }
}
#endregion

#region 2. Pressure Plate (Nút bấm giữ đường ẩn)
public class PressurePlate : MonoBehaviour
{
    [Header("Visuals")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Color normalColor = new Color(1f, 0.8f, 0.2f, 1f);
    [SerializeField] private Color pressedColor = new Color(1f, 0.5f, 0f, 1f);

    public Vector2Int GridPosition { get; private set; }
    public bool IsPressed { get; private set; }

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        GridPosition = new Vector2Int(Mathf.RoundToInt(transform.position.x), Mathf.RoundToInt(transform.position.y));
        UpdateVisual(false);
    }

    public void CheckOccupant(Vector2Int playerPos, Vector2Int? shadowPos)
    {
        bool occupied = (playerPos == GridPosition) || (shadowPos.HasValue && shadowPos.Value == GridPosition);
        if (occupied != IsPressed)
        {
            IsPressed = occupied;
            UpdateVisual(IsPressed);
            if (GridManager.Instance != null)
            {
                GridManager.Instance.SetInactiveRoadsActive(IsPressed);
            }
        }
    }

    private void UpdateVisual(bool pressed)
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.color = pressed ? pressedColor : normalColor;
        }
    }
}
#endregion

#region 3. Inactive Road (Đoạn đường kích hoạt)
public class InactiveRoad : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Color inactiveColor = new Color(1f, 1f, 1f, 0.22f);
    [SerializeField] private Color activeColor = new Color(0.85f, 0.85f, 0.85f, 1f);

    public Vector2Int GridPosition { get; private set; }
    public bool IsActive { get; private set; } = false;

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        GridPosition = new Vector2Int(Mathf.RoundToInt(transform.position.x), Mathf.RoundToInt(transform.position.y));
        SetActiveState(false);
    }

    public void SetActiveState(bool active)
    {
        IsActive = active;
        if (spriteRenderer != null)
        {
            spriteRenderer.color = IsActive ? activeColor : inactiveColor;
        }
    }
}
#endregion

#region 4. Grid Manager
public class GridManager : MonoBehaviour
{
    public static GridManager Instance { get; private set; }

    [SerializeField] private List<PressurePlate> plates = new List<PressurePlate>();
    [SerializeField] private List<InactiveRoad> inactiveRoads = new List<InactiveRoad>();

    private readonly Dictionary<Vector2Int, TileType> _tileMap = new Dictionary<Vector2Int, TileType>();
    public bool AreInactiveRoadsActive { get; private set; } = false;

    public const int TOP_FLOOR_Y = 2;
    public const int BOTTOM_FLOOR_Y = 0;
    public const int LADDER_X = 4;

    private void Awake()
    {
        Instance = this;
        ScanSceneTiles();
    }

    public void ScanSceneTiles()
    {
        _tileMap.Clear();
        plates.Clear();
        inactiveRoads.Clear();

        MapTile[] allTiles = FindObjectsByType<MapTile>(FindObjectsSortMode.None);
        foreach (var tile in allTiles)
        {
            tile.InitGridPos();
            _tileMap[tile.GridPosition] = tile.tileType;
        }

        PressurePlate[] allPlates = FindObjectsByType<PressurePlate>(FindObjectsSortMode.None);
        plates.AddRange(allPlates);

        InactiveRoad[] allInactive = FindObjectsByType<InactiveRoad>(FindObjectsSortMode.None);
        inactiveRoads.AddRange(allInactive);
    }

    public TileType GetTileType(Vector2Int pos)
    {
        if (_tileMap.TryGetValue(pos, out TileType type))
        {
            return type;
        }
        return TileType.Empty;
    }

    public bool IsLadder(Vector2Int pos)
    {
        return pos.x == LADDER_X && (pos.y == TOP_FLOOR_Y || pos.y == BOTTOM_FLOOR_Y);
    }

    public bool IsSafeTile(Vector2Int pos)
    {
        TileType type = GetTileType(pos);
        if (type == TileType.Road || type == TileType.Ladder || type == TileType.Goal) return true;
        if (type == TileType.InactiveRoad && AreInactiveRoadsActive) return true;
        return false;
    }

    public void SetInactiveRoadsActive(bool active)
    {
        AreInactiveRoadsActive = active;
        foreach (var road in inactiveRoads)
        {
            if (road != null) road.SetActiveState(active);
        }
    }

    public void UpdatePlates(Vector2Int playerPos, Vector2Int? shadowPos)
    {
        foreach (var plate in plates)
        {
            if (plate != null) plate.CheckOccupant(playerPos, shadowPos);
        }
    }
}
#endregion

#region 5. Shadow Controller (8 bước, tự động bắt đầu từ bước 9)
public class ShadowController : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;

    private readonly List<Vector2Int> _recordedPositions = new List<Vector2Int>();
    public const int MAX_STEPS = 8;
    private int _playbackIndex = 0;

    public Vector2Int? CurrentGridPos { get; private set; } = null;
    public bool IsActive { get; private set; } = false;
    public int PlaybackIndex => _playbackIndex;

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        SetVisible(false);
    }

    public void Init(Vector2Int startPos)
    {
        _recordedPositions.Clear();
        _recordedPositions.Add(startPos); // Vị trí gốc ban đầu (bước 0)
        _playbackIndex = 0;
        CurrentGridPos = null;
        IsActive = false;
        SetVisible(false);
    }

    public void RecordStep(Vector2Int newPlayerPos)
    {
        // Ghi lại lộ trình 8 bước đầu
        if (_recordedPositions.Count <= MAX_STEPS)
        {
            _recordedPositions.Add(newPlayerPos);
        }
    }

    public void AdvanceShadow(int currentStepCount)
    {
        // Khi người chơi đạt từ bước thứ 9 trở đi
        if (currentStepCount > MAX_STEPS)
        {
            if (!IsActive)
            {
                IsActive = true;
                SetVisible(true);
            }

            if (_playbackIndex < _recordedPositions.Count)
            {
                CurrentGridPos = _recordedPositions[_playbackIndex];
                transform.position = new Vector3(CurrentGridPos.Value.x, CurrentGridPos.Value.y, 0f);
                _playbackIndex++;
            }
        }
    }

    public void SetVisible(bool visible)
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null) spriteRenderer.enabled = visible;
    }
}
#endregion

#region 6. UI Step Indicator (Tự động tìm 8 ô tròn nếu bị thiếu ref)
public class StepIndicatorUI : MonoBehaviour
{
    [SerializeField] private List<Image> stepCircles = new List<Image>();
    [SerializeField] private Color emptyColor = new Color(0.2f, 0.2f, 0.3f, 0.8f);
    [SerializeField] private Color recordedColor = new Color(0f, 0.95f, 1f, 1f); // Cyan
    [SerializeField] private Color activeShadowColor = new Color(1f, 0.3f, 0.3f, 1f); // Đỏ khi shadow bước

    private void Awake()
    {
        if (stepCircles == null || stepCircles.Count == 0)
        {
            // Tự động tìm tất cả Image trong các GameObject con
            stepCircles = new List<Image>(GetComponentsInChildren<Image>());
        }
    }

    public void UpdateIndicators(int playerStepCount, int shadowPlaybackIndex)
    {
        if (stepCircles == null || stepCircles.Count == 0)
        {
            stepCircles = new List<Image>(GetComponentsInChildren<Image>());
        }

        for (int i = 0; i < stepCircles.Count; i++)
        {
            if (stepCircles[i] == null) continue;

            if (playerStepCount <= ShadowController.MAX_STEPS)
            {
                // Giai đoạn ghi nhận bước
                stepCircles[i].color = (i < playerStepCount) ? recordedColor : emptyColor;
            }
            else
            {
                // Giai đoạn shadow bước theo
                if (i < shadowPlaybackIndex - 1)
                {
                    stepCircles[i].color = activeShadowColor;
                }
                else
                {
                    stepCircles[i].color = recordedColor;
                }
            }
        }
    }
}
#endregion

#region 7. Player Controller
public class PlayerController : MonoBehaviour
{
    public Vector2Int GridPos { get; private set; }

    private void Awake()
    {
        GridPos = new Vector2Int(Mathf.RoundToInt(transform.position.x), Mathf.RoundToInt(transform.position.y));
    }

    private void Start()
    {
        GridPos = new Vector2Int(Mathf.RoundToInt(transform.position.x), Mathf.RoundToInt(transform.position.y));
        transform.position = new Vector3(GridPos.x, GridPos.y, 0f);
    }

    private void Update()
    {
        if (GameManager.Instance == null || GameManager.Instance.IsGameOver || GameManager.Instance.IsLevelClear) return;

        Vector2Int dir = Vector2Int.zero;

#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame) dir = Vector2Int.up;
            else if (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame) dir = Vector2Int.down;
            else if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) dir = Vector2Int.left;
            else if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) dir = Vector2Int.right;
        }
#else
        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) dir = Vector2Int.up;
        else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) dir = Vector2Int.down;
        else if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) dir = Vector2Int.left;
        else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) dir = Vector2Int.right;
#endif

        if (dir != Vector2Int.zero)
        {
            TryMove(dir);
        }
    }

    private void TryMove(Vector2Int dir)
    {
        Vector2Int targetPos = GridPos + dir;

        // Xử lý thang 1 bước
        if (dir == Vector2Int.down)
        {
            if (GridPos.x == GridManager.LADDER_X && GridPos.y == GridManager.TOP_FLOOR_Y)
            {
                targetPos = new Vector2Int(GridManager.LADDER_X, GridManager.BOTTOM_FLOOR_Y);
            }
            else
            {
                return;
            }
        }
        else if (dir == Vector2Int.up)
        {
            if (GridPos.x == GridManager.LADDER_X && GridPos.y == GridManager.BOTTOM_FLOOR_Y)
            {
                targetPos = new Vector2Int(GridManager.LADDER_X, GridManager.TOP_FLOOR_Y);
            }
            else
            {
                return;
            }
        }

        GridPos = targetPos;
        transform.position = new Vector3(GridPos.x, GridPos.y, 0f);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPlayerMoved(GridPos);
        }
    }
}
#endregion

#region 8. Game Manager
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("References")]
    [SerializeField] private PlayerController player;
    [SerializeField] private ShadowController shadow;
    [SerializeField] private Transform goalObject;
    [SerializeField] private StepIndicatorUI stepUI;

    public bool IsGameOver { get; private set; } = false;
    public bool IsLevelClear { get; private set; } = false;
    public Vector2Int GoalPosition { get; private set; }

    private int _stepCount = 0;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        if (shadow == null) shadow = FindFirstObjectByType<ShadowController>();
        if (stepUI == null) stepUI = FindFirstObjectByType<StepIndicatorUI>();

        GameObject goalObj = GameObject.Find("Goal");
        if (goalObj != null)
        {
            goalObject = goalObj.transform;
            GoalPosition = new Vector2Int(Mathf.RoundToInt(goalObject.position.x), Mathf.RoundToInt(goalObject.position.y));
        }

        if (player != null && shadow != null)
        {
            Vector2Int startPos = new Vector2Int(Mathf.RoundToInt(player.transform.position.x), Mathf.RoundToInt(player.transform.position.y));
            shadow.Init(startPos);
            if (GridManager.Instance != null)
            {
                GridManager.Instance.UpdatePlates(startPos, shadow.CurrentGridPos);
            }
        }

        if (stepUI != null)
        {
            stepUI.UpdateIndicators(0, 0);
        }
    }

    private void Update()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null && kb.rKey.wasPressedThisFrame) RestartLevel();
#else
        if (Input.GetKeyDown(KeyCode.R)) RestartLevel();
#endif
    }

    public void OnPlayerMoved(Vector2Int newPlayerPos)
    {
        _stepCount++;

        // 1. Ghi nhận và di chuyển bóng
        if (shadow != null)
        {
            shadow.RecordStep(newPlayerPos);
            shadow.AdvanceShadow(_stepCount);
        }

        // 2. Cập nhật trạng thái nút bấm
        if (GridManager.Instance != null)
        {
            GridManager.Instance.UpdatePlates(newPlayerPos, shadow != null ? shadow.CurrentGridPos : null);
        }

        // 3. Cập nhật UI Vòng tròn
        if (stepUI != null && shadow != null)
        {
            stepUI.UpdateIndicators(_stepCount, shadow.PlaybackIndex);
        }

        // 4. KIỂM TRA RƠI VỰC
        if (GridManager.Instance != null && !GridManager.Instance.IsSafeTile(newPlayerPos))
        {
            TriggerGameOver("Bạn đã bước hụt và rơi xuống vực thẳm!");
            return;
        }

        // 5. KIỂM TRA NGHỊCH LÝ THỜI GIAN
        if (shadow != null && shadow.IsActive && shadow.CurrentGridPos.HasValue && shadow.CurrentGridPos.Value == newPlayerPos)
        {
            TriggerGameOver("Bóng đã chạm vào bạn! Nghịch lý thời gian.");
            return;
        }

        // 6. KIỂM TRA VỀ ĐÍCH
        if (newPlayerPos == GoalPosition)
        {
            TriggerWin();
        }
    }

    private void TriggerGameOver(string message)
    {
        IsGameOver = true;
        Debug.Log($"<color=red><b>[THUA RỒI!]</b> {message}</color> Bấm phím 'R' để thử lại.");
    }

    private void TriggerWin()
    {
        IsLevelClear = true;
        Debug.Log("<color=#00FF66><b>[CHIẾN THẮNG!]</b> Bạn đã cắm cờ về đích thành công!</color>");
    }

    public void RestartLevel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
#endregion
