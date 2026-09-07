using UnityEngine;

namespace Echo.Level
{
    public class LevelStage : MonoBehaviour
    {
        [Header("Level Info")]
        [SerializeField] private int levelNumber = 1;
        [SerializeField] private int shadowMaxSteps = 8;
        [SerializeField] private Vector2Int playerStartGrid = new Vector2Int(0, 2);
        [SerializeField] private Vector2Int goalGrid = new Vector2Int(8, 0);

        public int LevelNumber => levelNumber;
        public int ShadowMaxSteps => shadowMaxSteps;
        public Vector2Int PlayerStartGrid => playerStartGrid;
        public Vector2Int GoalGrid => goalGrid;

        public void Init(int number, int maxSteps, Vector2Int start, Vector2Int goal)
        {
            levelNumber = number;
            shadowMaxSteps = maxSteps;
            playerStartGrid = start;
            goalGrid = goal;
        }
    }
}
