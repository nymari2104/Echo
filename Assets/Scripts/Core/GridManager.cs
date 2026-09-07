using System.Collections.Generic;
using UnityEngine;

namespace Echo.Core
{
    public class GridManager : MonoBehaviour
    {
        public static GridManager Instance { get; private set; }

        private readonly Dictionary<Vector2Int, TileType> _tileMap = new Dictionary<Vector2Int, TileType>();
        private readonly List<PressurePlate> _plates = new List<PressurePlate>();
        private readonly List<InactiveRoad> _inactiveRoads = new List<InactiveRoad>();
        private readonly HashSet<int> _ladderColumns = new HashSet<int>();

        public bool AreInactiveRoadsActive { get; private set; } = false;

        public const int TOP_FLOOR_Y = 2;
        public const int BOTTOM_FLOOR_Y = 0;
        public const int LADDER_X = 4;

        private void Awake()
        {
            Instance = this;
            ScanSceneTiles();
        }

        public void ScanSceneTiles(Echo.Level.LevelStage specificStage = null)
        {
            _tileMap.Clear();
            _plates.Clear();
            _inactiveRoads.Clear();
            _ladderColumns.Clear();

            MapTile[] allTiles;
            PressurePlate[] allPlates;
            InactiveRoad[] allInactive;

            if (specificStage != null)
            {
                allTiles = specificStage.GetComponentsInChildren<MapTile>(true);
                allPlates = specificStage.GetComponentsInChildren<PressurePlate>(true);
                allInactive = specificStage.GetComponentsInChildren<InactiveRoad>(true);
            }
            else
            {
                allTiles = FindObjectsByType<MapTile>(FindObjectsSortMode.None);
                allPlates = FindObjectsByType<PressurePlate>(FindObjectsSortMode.None);
                allInactive = FindObjectsByType<InactiveRoad>(FindObjectsSortMode.None);
            }

            foreach (var tile in allTiles)
            {
                tile.InitGridPos();
                _tileMap[tile.GridPosition] = tile.tileType;
                if (tile.tileType == TileType.Ladder)
                {
                    _ladderColumns.Add(tile.GridPosition.x);
                }
            }

            _plates.AddRange(allPlates);
            _inactiveRoads.AddRange(allInactive);
        }

        public TileType GetTileType(Vector2Int pos)
        {
            if (_tileMap.TryGetValue(pos, out TileType type))
            {
                return type;
            }
            return TileType.Empty;
        }

        public bool HasLadderAt(int x)
        {
            return _ladderColumns.Contains(x);
        }

        public bool IsLadder(Vector2Int pos)
        {
            return HasLadderAt(pos.x) && (pos.y == TOP_FLOOR_Y || pos.y == BOTTOM_FLOOR_Y);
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
            foreach (var road in _inactiveRoads)
            {
                if (road != null) road.SetActiveState(active);
            }
        }

        public void UpdatePlates(Vector2Int playerPos, Vector2Int? shadowPos)
        {
            foreach (var plate in _plates)
            {
                if (plate != null) plate.CheckOccupant(playerPos, shadowPos);
            }
        }
    }
}
