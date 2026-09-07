using UnityEngine;

namespace Echo.Core
{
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
}
