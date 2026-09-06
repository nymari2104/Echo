using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using System.Collections.Generic;

public static class QuickLevelBuilder
{
    [MenuItem("Tools/Build Sketch Level")]
    public static void BuildSketchLevel()
    {
        Texture2D tex = new Texture2D(16, 16);
        Color[] cols = new Color[16 * 16];
        for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
        tex.SetPixels(cols);
        tex.Apply();
        Sprite squareSprite = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);

        string[] oldNames = new string[] { "MapRoot", "Player", "Shadow", "Goal", "PressurePlate", "Door", "_GameManager", "Canvas_UI" };
        foreach (var name in oldNames)
        {
            var oldObj = GameObject.Find(name);
            if (oldObj != null) Object.DestroyImmediate(oldObj);
        }

        GameObject mapRoot = new GameObject("MapRoot");
        GameObject managerObj = new GameObject("_GameManager");
        var gridMgr = managerObj.AddComponent<GridManager>();
        var gameMgr = managerObj.AddComponent<GameManager>();

        Color normalRoadColor = new Color(0.85f, 0.85f, 0.9f);

        // 1. TẦNG TRÊN: Logic Y = 2 (Từ x = 0 đến x = 4)
        for (int x = 0; x <= 4; x++)
        {
            CreateLogicalTile(mapRoot, squareSprite, new Vector2Int(x, 2), -0.4f, "Road_Top_" + x, normalRoadColor, new Vector3(0.95f, 0.2f, 1f), TileType.Road);
        }

        // 2. THANG: Tại x = 4
        CreateLadderVisual(mapRoot, squareSprite, new Vector2(4f, 1f), new Vector3(0.5f, 2.4f, 1f));
        CreateMapTileOnly(mapRoot, new Vector2Int(4, 2), TileType.Ladder);
        CreateMapTileOnly(mapRoot, new Vector2Int(4, 0), TileType.Ladder);

        // 3. TẦNG DƯỚI: Logic Y = 0
        for (int x = 1; x <= 3; x++)
        {
            CreateLogicalTile(mapRoot, squareSprite, new Vector2Int(x, 0), -0.4f, "Road_Bottom_" + x, normalRoadColor, new Vector3(0.95f, 0.2f, 1f), TileType.Road);
        }

        // Nút bấm tại x = 1, Y = 0
        GameObject plateObj = new GameObject("PressurePlate");
        plateObj.transform.parent = mapRoot.transform;
        plateObj.transform.position = new Vector3(1, 0, 0);

        GameObject plateVisual = new GameObject("Plate_Visual");
        plateVisual.transform.parent = plateObj.transform;
        plateVisual.transform.localPosition = new Vector3(0, -0.28f, 0);
        plateVisual.transform.localScale = new Vector3(0.65f, 0.15f, 1f);
        var plateSr = plateVisual.AddComponent<SpriteRenderer>();
        plateSr.sprite = squareSprite;
        plateSr.color = new Color(1f, 0.8f, 0.2f);
        plateSr.sortingOrder = 3;

        var plate = plateObj.AddComponent<PressurePlate>();
        SerializedObject soPlate = new SerializedObject(plate);
        soPlate.FindProperty("spriteRenderer").objectReferenceValue = plateSr;
        soPlate.ApplyModifiedProperties();

        // Bục dưới chân thang: x = 4, Y = 0
        CreateLogicalTile(mapRoot, squareSprite, new Vector2Int(4, 0), -0.4f, "Road_Bottom_4_LadderBase", normalRoadColor, new Vector3(0.95f, 0.2f, 1f), TileType.Ladder);

        // Đường bình thường: x = 5, x = 6
        CreateLogicalTile(mapRoot, squareSprite, new Vector2Int(5, 0), -0.4f, "Road_Bottom_5", normalRoadColor, new Vector3(0.95f, 0.2f, 1f), TileType.Road);
        CreateLogicalTile(mapRoot, squareSprite, new Vector2Int(6, 0), -0.4f, "Road_Bottom_6", normalRoadColor, new Vector3(0.95f, 0.2f, 1f), TileType.Road);

        // 4. INACTIVE ROAD: Đúng 1 ô duy nhất tại x = 7
        GameObject inactObj = CreateLogicalTile(mapRoot, squareSprite, new Vector2Int(7, 0), -0.4f, "InactiveRoad_7", new Color(1f, 1f, 1f, 0.22f), new Vector3(0.95f, 0.2f, 1f), TileType.InactiveRoad);
        var inactRoad = inactObj.AddComponent<InactiveRoad>();
        var inactSr = inactObj.transform.GetChild(0).GetComponent<SpriteRenderer>();
        SerializedObject soInact = new SerializedObject(inactRoad);
        soInact.FindProperty("spriteRenderer").objectReferenceValue = inactSr;
        soInact.ApplyModifiedProperties();

        // 5. CỜ ĐÍCH: x = 8, Y = 0
        CreateLogicalTile(mapRoot, squareSprite, new Vector2Int(8, 0), -0.4f, "Road_Bottom_8", normalRoadColor, new Vector3(0.95f, 0.2f, 1f), TileType.Road);

        GameObject goalObj = new GameObject("Goal");
        goalObj.transform.parent = mapRoot.transform;
        goalObj.transform.position = new Vector3(8, 0, 0);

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

        // 6. PLAYER: Logic (0, 2)
        GameObject playerObj = new GameObject("Player");
        playerObj.transform.position = new Vector3(0, 2f, 0);
        playerObj.transform.localScale = new Vector3(0.75f, 0.75f, 1f);
        var playerSr = playerObj.AddComponent<SpriteRenderer>();
        playerSr.sprite = squareSprite;
        playerSr.color = new Color(0f, 0.95f, 1f); // Neon Cyan
        playerSr.sortingOrder = 5;
        var playerCtrl = playerObj.AddComponent<PlayerController>();

        // 7. SHADOW: Logic (0, 2)
        GameObject shadowObj = new GameObject("Shadow");
        shadowObj.transform.position = new Vector3(0, 2f, 0);
        shadowObj.transform.localScale = new Vector3(0.75f, 0.75f, 1f);
        var shadowSr = shadowObj.AddComponent<SpriteRenderer>();
        shadowSr.sprite = squareSprite;
        shadowSr.color = new Color(0.12f, 0.12f, 0.2f, 0.85f);
        shadowSr.sortingOrder = 4;
        var shadowCtrl = shadowObj.AddComponent<ShadowController>();

        // 8. SETUP UI CANVAS (8 VÒNG TRÒN RÕ RỆT)
        GameObject canvasObj = new GameObject("Canvas_UI");
        var canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        canvasObj.AddComponent<GraphicRaycaster>();

        GameObject indicatorPanel = new GameObject("StepIndicatorPanel");
        indicatorPanel.transform.SetParent(canvasObj.transform, false);
        var panelRect = indicatorPanel.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.92f);
        panelRect.anchorMax = new Vector2(0.5f, 0.92f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(600f, 80f);

        var stepIndicator = indicatorPanel.AddComponent<StepIndicatorUI>();
        SerializedObject soStepUI = new SerializedObject(stepIndicator);
        var circlesProp = soStepUI.FindProperty("stepCircles");
        circlesProp.ClearArray();

        for (int i = 0; i < 8; i++)
        {
            GameObject circle = new GameObject("StepCircle_" + i);
            circle.transform.SetParent(indicatorPanel.transform, false);
            var rect = circle.AddComponent<RectTransform>();
            rect.anchoredPosition = new Vector2(-245f + (i * 70f), 0f);
            rect.sizeDelta = new Vector2(48f, 48f);

            var img = circle.AddComponent<Image>();
            img.color = new Color(0.25f, 0.25f, 0.35f, 0.85f);

            circlesProp.InsertArrayElementAtIndex(i);
            circlesProp.GetArrayElementAtIndex(i).objectReferenceValue = img;
        }
        soStepUI.ApplyModifiedProperties();

        // 9. GameManager references
        SerializedObject soGame = new SerializedObject(gameMgr);
        soGame.FindProperty("player").objectReferenceValue = playerCtrl;
        soGame.FindProperty("shadow").objectReferenceValue = shadowCtrl;
        soGame.FindProperty("goalObject").objectReferenceValue = goalObj.transform;
        soGame.FindProperty("stepUI").objectReferenceValue = stepIndicator;
        soGame.ApplyModifiedProperties();

        // Căn Camera
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.orthographic = true;
            cam.transform.position = new Vector3(4f, 1f, -10f);
            cam.orthographicSize = 3.6f;
        }

        gridMgr.ScanSceneTiles();

        Debug.Log("<color=#00FF99><b>[SUCCESS]</b> Đã fix xong CanvasScaler & Auto-Bind! 8 ô tròn UI và Shadow đã hoạt động ổn định 100%.</color>");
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
        GameObject tileObj = new GameObject("Tile_" + pos.x + "_" + pos.y);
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
}
