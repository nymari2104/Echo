using UnityEngine;

namespace Echo.Core
{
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
}
