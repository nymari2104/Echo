using UnityEngine;

namespace Echo.Core
{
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
}
