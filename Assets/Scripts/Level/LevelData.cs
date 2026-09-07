using System;
using System.Collections.Generic;
using UnityEngine;

namespace Echo.Level
{
    [Serializable]
    public struct GridPoint
    {
        public int x;
        public int y;

        public GridPoint(int x, int y)
        {
            this.x = x;
            this.y = y;
        }

        public Vector2Int ToVector2Int() => new Vector2Int(x, y);
        public static implicit operator Vector2Int(GridPoint p) => new Vector2Int(p.x, p.y);
        public static implicit operator GridPoint(Vector2Int v) => new GridPoint(v.x, v.y);
    }

    [Serializable]
    public class LevelData
    {
        public int id = 1;
        public string name = "Level 1";
        public int shadowMaxSteps = 8;
        public GridPoint start = new GridPoint(0, 2);
        public GridPoint goal = new GridPoint(8, 0);

        public List<GridPoint> roads = new List<GridPoint>();
        public List<int> ladders = new List<int>();
        public List<GridPoint> pressurePlates = new List<GridPoint>();
        public List<GridPoint> inactiveRoads = new List<GridPoint>();
    }
}
