using System;
using System.Collections.Generic;
using UnityEngine;
using Echo.Core;

namespace Echo.Level
{
    public static class LevelLoader
    {
        public static Sprite GetSquareSprite()
        {
            Sprite spr = Resources.Load<Sprite>("Square");
#if UNITY_EDITOR
            if (spr == null)
            {
                spr = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Square.png");
            }
#endif
            return spr;
        }

        public static LevelData LoadLevelDataFromResources(int levelId)
        {
            TextAsset asset = Resources.Load<TextAsset>($"Levels/Level_{levelId}");
            if (asset == null)
            {
                Debug.LogError($"[LevelLoader] Could not find Resources/Levels/Level_{levelId}.json!");
                return null;
            }
            return JsonUtility.FromJson<LevelData>(asset.text);
        }

        public static GameObject BuildLevel(LevelData data, Sprite squareSprite = null, Transform parent = null)
        {
            if (data == null) return null;
            if (squareSprite == null) squareSprite = GetSquareSprite();

            GameObject stageObj = new GameObject($"Level_{data.id}");
            if (parent != null) stageObj.transform.SetParent(parent, false);

            var stageComp = stageObj.AddComponent<LevelStage>();
            stageComp.Init(data.id, data.shadowMaxSteps, data.start.ToVector2Int(), data.goal.ToVector2Int());
#if UNITY_EDITOR
            var soStage = new UnityEditor.SerializedObject(stageComp);
            soStage.FindProperty("levelNumber").intValue = data.id;
            soStage.FindProperty("shadowMaxSteps").intValue = data.shadowMaxSteps;
            soStage.FindProperty("playerStartGrid").vector2IntValue = data.start.ToVector2Int();
            soStage.FindProperty("goalGrid").vector2IntValue = data.goal.ToVector2Int();
            soStage.ApplyModifiedProperties();
#endif

            Color normalRoadColor = new Color(0.85f, 0.85f, 0.9f);
            Color startTileColor = new Color(0.2f, 0.7f, 1f);

            // 1. ROADS
            HashSet<Vector2Int> roadSet = new HashSet<Vector2Int>();
            foreach (var pt in data.roads)
            {
                Vector2Int pos = pt.ToVector2Int();
                roadSet.Add(pos);

                Color col = (pos == data.start.ToVector2Int()) ? startTileColor : normalRoadColor;
                string tileName = (pos == data.start.ToVector2Int()) ? "StartTile" : $"Road_{pos.x}_{pos.y}";

                CreateLogicalTile(stageObj, squareSprite, pos, -0.4f, tileName, col, new Vector3(0.95f, 0.2f, 1f), TileType.Road);
            }

            // 2. LADDERS
            foreach (int ladderX in data.ladders)
            {
                CreateLadderVisual(stageObj, squareSprite, new Vector2(ladderX, 1f), new Vector3(0.5f, 2.4f, 1f));
                CreateMapTileOnly(stageObj, new Vector2Int(ladderX, 2), TileType.Ladder);
                CreateMapTileOnly(stageObj, new Vector2Int(ladderX, 0), TileType.Ladder);
            }

            // 3. PRESSURE PLATES
            foreach (var pt in data.pressurePlates)
            {
                Vector2Int pos = pt.ToVector2Int();
                CreatePressurePlate(stageObj, squareSprite, pos);
            }

            // 4. INACTIVE ROADS
            foreach (var pt in data.inactiveRoads)
            {
                Vector2Int pos = pt.ToVector2Int();
                CreateInactiveRoad(stageObj, squareSprite, pos);
            }

            // 5. GOAL
            CreateGoal(stageObj, squareSprite, data.goal.ToVector2Int());

            return stageObj;
        }

        private static GameObject CreateLogicalTile(GameObject parent, Sprite sprite, Vector2Int logicPos, float visualOffsetY, string name, Color color, Vector3 scale, TileType type)
        {
            GameObject tileObj = new GameObject(name);
            tileObj.transform.parent = parent.transform;
            tileObj.transform.position = new Vector3(logicPos.x, logicPos.y, 0f);

            var mapTile = tileObj.AddComponent<MapTile>();
            mapTile.tileType = type;

            GameObject visualObj = new GameObject("Visual");
            visualObj.transform.parent = tileObj.transform;
            visualObj.transform.localPosition = new Vector3(0f, visualOffsetY, 0f);
            visualObj.transform.localScale = scale;

            var sr = visualObj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = 1;

            return tileObj;
        }

        private static void CreateMapTileOnly(GameObject parent, Vector2Int pos, TileType type)
        {
            GameObject tileObj = new GameObject($"Tile_{pos.x}_{pos.y}");
            tileObj.transform.parent = parent.transform;
            tileObj.transform.position = new Vector3(pos.x, pos.y, 0f);
            var mapTile = tileObj.AddComponent<MapTile>();
            mapTile.tileType = type;
        }

        private static void CreateLadderVisual(GameObject parent, Sprite sprite, Vector2 pos, Vector3 scale)
        {
            GameObject ladder = new GameObject("Ladder_Visual");
            ladder.transform.parent = parent.transform;
            ladder.transform.position = new Vector3(pos.x, pos.y, 0f);
            ladder.transform.localScale = scale;

            var sr = ladder.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = new Color(0.5f, 0.32f, 0.15f, 0.95f);
            sr.sortingOrder = 2;
        }

        private static GameObject CreatePressurePlate(GameObject parent, Sprite squareSprite, Vector2Int pos)
        {
            GameObject plateObj = new GameObject("PressurePlate");
            plateObj.transform.parent = parent.transform;
            plateObj.transform.position = new Vector3(pos.x, pos.y, 0);

            GameObject plateVisual = new GameObject("Plate_Visual");
            plateVisual.transform.parent = plateObj.transform;
            plateVisual.transform.localPosition = new Vector3(0, -0.28f, 0);
            plateVisual.transform.localScale = new Vector3(0.65f, 0.15f, 1f);
            var plateSr = plateVisual.AddComponent<SpriteRenderer>();
            plateSr.sprite = squareSprite;
            plateSr.color = new Color(1f, 0.8f, 0.2f);
            plateSr.sortingOrder = 3;

            var plate = plateObj.AddComponent<PressurePlate>();
#if UNITY_EDITOR
            var soPlate = new UnityEditor.SerializedObject(plate);
            soPlate.FindProperty("spriteRenderer").objectReferenceValue = plateSr;
            soPlate.ApplyModifiedProperties();
#endif
            return plateObj;
        }

        private static GameObject CreateInactiveRoad(GameObject parent, Sprite squareSprite, Vector2Int pos)
        {
            GameObject inactObj = CreateLogicalTile(parent, squareSprite, pos, -0.4f, $"InactiveRoad_{pos.x}_{pos.y}", new Color(1f, 1f, 1f, 0.22f), new Vector3(0.95f, 0.2f, 1f), TileType.InactiveRoad);
            var inactRoad = inactObj.AddComponent<InactiveRoad>();
            var inactSr = inactObj.transform.GetChild(0).GetComponent<SpriteRenderer>();
#if UNITY_EDITOR
            var soInact = new UnityEditor.SerializedObject(inactRoad);
            soInact.FindProperty("spriteRenderer").objectReferenceValue = inactSr;
            soInact.ApplyModifiedProperties();
#endif
            return inactObj;
        }

        private static GameObject CreateGoal(GameObject parent, Sprite squareSprite, Vector2Int pos)
        {
            GameObject goalObj = new GameObject("Goal");
            goalObj.transform.parent = parent.transform;
            goalObj.transform.position = new Vector3(pos.x, pos.y, 0);

            GameObject goalVisual = new GameObject("Goal_Visual");
            goalVisual.transform.parent = goalObj.transform;
            goalVisual.transform.localPosition = new Vector3(0, 0.1f, 0);
            goalVisual.transform.localScale = new Vector3(0.35f, 0.8f, 1f);
            var goalSr = goalVisual.AddComponent<SpriteRenderer>();
            goalSr.sprite = squareSprite;
            goalSr.color = new Color(0.1f, 0.9f, 0.4f);
            goalSr.sortingOrder = 4;

            var goalMapTile = goalObj.AddComponent<MapTile>();
            goalMapTile.tileType = TileType.Goal;
            return goalObj;
        }
    }
}
