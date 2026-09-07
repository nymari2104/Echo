using System.Collections;
using UnityEngine;
using Echo.Core;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Echo.Core
{
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;

        public Vector2Int GridPos { get; private set; }
        public bool IsMoving { get; private set; } = false;

        private Coroutine _moveCoroutine;

        private void Awake()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        public void InitPosition(Vector2Int startGridPos)
        {
            if (_moveCoroutine != null)
            {
                StopCoroutine(_moveCoroutine);
                _moveCoroutine = null;
            }
            IsMoving = false;
            GridPos = startGridPos;
            transform.position = new Vector3(GridPos.x, GridPos.y, 0f);
            transform.localScale = new Vector3(0.75f, 0.75f, 1f);

            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer != null)
            {
                Color c = spriteRenderer.color;
                c.a = 1f;
                spriteRenderer.color = c;
            }
        }

        private void Start()
        {
            GridPos = new Vector2Int(Mathf.RoundToInt(transform.position.x), Mathf.RoundToInt(transform.position.y));
            transform.position = new Vector3(GridPos.x, GridPos.y, 0f);
        }

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.IsGameOver || GameManager.Instance.IsLevelClear || GameManager.Instance.IsPaused || IsMoving) return;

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
                MoveInDirection(dir);
            }
        }

        public void MoveInDirection(Vector2Int dir)
        {
            if (GameManager.Instance == null || GameManager.Instance.IsGameOver || GameManager.Instance.IsLevelClear || GameManager.Instance.IsPaused || IsMoving) return;

            Vector2Int oldPos = GridPos;
            Vector2Int targetPos = GridPos + dir;

            // 1. LEO THANG (Chỉ cho phép leo khi thực sự có thang)
            if (dir == Vector2Int.down)
            {
                if (GridManager.Instance != null && GridManager.Instance.HasLadderAt(GridPos.x) && GridPos.y == GridManager.TOP_FLOOR_Y)
                {
                    targetPos = new Vector2Int(GridPos.x, GridManager.BOTTOM_FLOOR_Y);
                }
                else
                {
                    return; // Không có thang -> Bấm xuống không làm gì cả
                }
            }
            else if (dir == Vector2Int.up)
            {
                if (GridManager.Instance != null && GridManager.Instance.HasLadderAt(GridPos.x) && GridPos.y == GridManager.BOTTOM_FLOOR_Y)
                {
                    targetPos = new Vector2Int(GridPos.x, GridManager.TOP_FLOOR_Y);
                }
                else
                {
                    return; // Không có thang -> Bấm lên không làm gì cả
                }
            }

            // 2. DI CHUYỂN NGANG & RƠI VỰC
            if (dir == Vector2Int.left || dir == Vector2Int.right)
            {
                if (GridPos.y == GridManager.TOP_FLOOR_Y)
                {
                    TileType topType = GridManager.Instance != null ? GridManager.Instance.GetTileType(targetPos) : TileType.Empty;

                    // Chỉ khi tầng trên là khoảng không hoàn toàn (Empty), mới xét rơi tầng
                    if (topType == TileType.Empty)
                    {
                        Vector2Int belowPos = new Vector2Int(targetPos.x, GridManager.BOTTOM_FLOOR_Y);
                        TileType belowType = GridManager.Instance != null ? GridManager.Instance.GetTileType(belowPos) : TileType.Empty;

                        if (belowType != TileType.Empty)
                        {
                            targetPos = belowPos; // Rơi từ gờ tầng trên xuống mặt đường tầng dưới
                        }
                        else
                        {
                            targetPos = new Vector2Int(targetPos.x, -1); // Rơi thẳng xuống vực thẳm
                        }
                    }
                    // Nếu tầng trên có gạch (kể cả InactiveRoad), bước tới ô đó để xét cùng nhịp với Shadow
                }
                else if (GridPos.y == GridManager.BOTTOM_FLOOR_Y)
                {
                    TileType bottomType = GridManager.Instance != null ? GridManager.Instance.GetTileType(targetPos) : TileType.Empty;
                    if (bottomType == TileType.Empty)
                    {
                        targetPos = new Vector2Int(targetPos.x, -1); // Bước hụt mép đường tầng dưới rơi thẳng xuống vực
                    }
                }
            }

            GridPos = targetPos;

            // Bắt đầu hiệu ứng lướt mượt mà (Smooth Slide)
            Vector3 startWorld = transform.position;
            Vector3 targetWorld = new Vector3(GridPos.x, GridPos.y, 0f);

            if (_moveCoroutine != null) StopCoroutine(_moveCoroutine);
            _moveCoroutine = StartCoroutine(SlideRoutine(startWorld, targetWorld, 0.12f));

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnPlayerMoved(oldPos, GridPos);
            }
        }

        private IEnumerator SlideRoutine(Vector3 start, Vector3 end, float duration)
        {
            IsMoving = true;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float smoothT = Mathf.SmoothStep(0f, 1f, t);
                transform.position = Vector3.Lerp(start, end, smoothT);
                yield return null;
            }
            transform.position = end;
            IsMoving = false;
            _moveCoroutine = null;
        }

        public void PlayFallAnimation(float targetX, float startY, System.Action onComplete)
        {
            if (_moveCoroutine != null) StopCoroutine(_moveCoroutine);
            _moveCoroutine = StartCoroutine(FallRoutine(targetX, startY, onComplete));
        }

        private IEnumerator FallRoutine(float targetX, float startY, System.Action onComplete)
        {
            IsMoving = true;
            float elapsed = 0f;
            float duration = 0.35f;
            Vector3 startPos = transform.position;
            float targetY = -2.5f;

            // Giữ nguyên kích thước 100% (không thu nhỏ)
            transform.localScale = new Vector3(0.75f, 0.75f, 1f);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                // Bước ngang ra đúng khu vực khoảng trống (targetX) trong 0.08s đầu
                float xT = Mathf.Clamp01(elapsed / 0.08f);
                float curX = Mathf.Lerp(startPos.x, targetX, xT);

                // Rơi tự do xuống đáy vực sâu theo gia tốc trọng trường (t * t)
                float yQuad = t * t;
                float curY = Mathf.Lerp(startY, targetY, yQuad);

                transform.position = new Vector3(curX, curY, 0f);

                yield return null;
            }

            transform.position = new Vector3(targetX, targetY, 0f);
            IsMoving = false;
            _moveCoroutine = null;
            onComplete?.Invoke();
        }
    }
}
