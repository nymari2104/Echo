using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using System.Collections.Generic;
using Echo.Core;
using Echo.UI;
using Echo.Level;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

public static class QuickLevelBuilder
{
    [MenuItem("Tools/Build Complete Production Setup")]
    [MenuItem("Tools/Build Sketch Level")]
    public static void BuildProductionSetup()
    {
        string gameScenePath = "Assets/Scenes/Game.unity";
        if (!System.IO.File.Exists(gameScenePath))
        {
            if (System.IO.File.Exists("Assets/Scenes/SampleScene.unity"))
            {
                AssetDatabase.MoveAsset("Assets/Scenes/SampleScene.unity", gameScenePath);
            }
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.path != gameScenePath)
        {
            EditorSceneManager.OpenScene(gameScenePath);
        }

        // Load Sprite chuẩn từ Assets/Resources/Square.png để Prefab lưu giữ GUID bền vững
        string squareAssetPath = "Assets/Resources/Square.png";
        if (!System.IO.File.Exists(squareAssetPath))
        {
            Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            Color[] cols = new Color[16 * 16];
            for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
            tex.SetPixels(cols);
            tex.Apply();
            System.IO.File.WriteAllBytes(squareAssetPath, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(squareAssetPath, ImportAssetOptions.ForceUpdate);

            TextureImporter importer = AssetImporter.GetAtPath(squareAssetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 16;
                importer.filterMode = FilterMode.Point;
                importer.SaveAndReimport();
            }
        }

        Sprite squareSprite = AssetDatabase.LoadAssetAtPath<Sprite>(squareAssetPath);
        if (squareSprite == null) squareSprite = LevelLoader.GetSquareSprite();

        string[] oldNames = new string[] { "MapRoot", "Player", "Shadow", "Goal", "PressurePlate", "Door", "_GameManager", "Canvas_UI", "Level_1", "Level_2", "Level_3", "EventSystem", "LevelContainer" };
        foreach (var name in oldNames)
        {
            var oldObj = GameObject.Find(name);
            if (oldObj != null) Object.DestroyImmediate(oldObj);
        }

        // 1. DATA-DRIVEN: TỰ ĐỘNG TẠO PREFAB CHO TẤT CẢ LEVEL TỪ FILE JSON (Resources/Levels/)
        List<LevelStage> levelPrefabsList = new List<LevelStage>();
        string levelsDir = "Assets/Resources/Levels";

        if (System.IO.Directory.Exists(levelsDir))
        {
            string[] jsonFiles = System.IO.Directory.GetFiles(levelsDir, "*.json");
            System.Array.Sort(jsonFiles);

            foreach (var file in jsonFiles)
            {
                string jsonText = System.IO.File.ReadAllText(file);
                LevelData data = JsonUtility.FromJson<LevelData>(jsonText);
                if (data != null)
                {
                    GameObject stageObj = LevelLoader.BuildLevel(data, squareSprite);
                    string prefabPath = $"Assets/Prefabs/Level_{data.id}.prefab";
                    var prefabAsset = PrefabUtility.SaveAsPrefabAsset(stageObj, prefabPath);
                    levelPrefabsList.Add(prefabAsset.GetComponent<LevelStage>());

                    // Giữ Level 1 trong Scene làm preview, xoá các level khác khỏi scene
                    if (data.id != 1)
                    {
                        Object.DestroyImmediate(stageObj);
                    }
                }
            }
        }

        // 2. PLAYER & SHADOW
        GameObject playerObj = new GameObject("Player");
        playerObj.transform.position = new Vector3(0, 2f, 0);
        playerObj.transform.localScale = new Vector3(0.75f, 0.75f, 1f);
        var playerSr = playerObj.AddComponent<SpriteRenderer>();
        playerSr.sprite = squareSprite;
        playerSr.color = new Color(0f, 0.95f, 1f);
        playerSr.sortingOrder = 5;
        var playerCtrl = playerObj.AddComponent<PlayerController>();

        GameObject shadowObj = new GameObject("Shadow");
        shadowObj.transform.position = new Vector3(0, 2f, 0);
        shadowObj.transform.localScale = new Vector3(0.75f, 0.75f, 1f);
        var shadowSr = shadowObj.AddComponent<SpriteRenderer>();
        shadowSr.sprite = squareSprite;
        shadowSr.color = new Color(0.12f, 0.12f, 0.2f, 0.85f);
        shadowSr.sortingOrder = 4;
        var shadowCtrl = shadowObj.AddComponent<ShadowController>();

        // 3. CANVAS UI
        GameObject canvasObj = new GameObject("Canvas_UI");
        var canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObj.AddComponent<GraphicRaycaster>();

        GameObject esObj = new GameObject("EventSystem");
        esObj.AddComponent<UnityEngine.EventSystems.EventSystem>();
#if ENABLE_INPUT_SYSTEM
        esObj.AddComponent<InputSystemUIInputModule>();
#else
        esObj.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
#endif

        // Nút Home 🏠 góc trên bên trái
        // HUD BUTTONS (Góc trên bên phải): Quick Restart (↻) và Menu Burger (☰)
        Button btnQuickRestart = CreateIconButton(canvasObj, "Btn_QuickRestart",
            new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-155f, -45f), new Vector2(85f, 85f),
            "\u21BB", 44, new Color(0.18f, 0.22f, 0.32f, 0.9f));

        Button btnBurger = CreateIconButton(canvasObj, "Btn_BurgerMenu",
            new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-50f, -45f), new Vector2(85f, 85f),
            "\u2630", 40, new Color(0.18f, 0.22f, 0.32f, 0.9f));

        // Step Indicator Panel (trên đỉnh)
        GameObject indicatorPanel = new GameObject("StepIndicatorPanel");
        indicatorPanel.transform.SetParent(canvasObj.transform, false);
        var panelRect = indicatorPanel.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.93f);
        panelRect.anchorMax = new Vector2(0.5f, 0.93f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(650f, 90f);

        var stepIndicator = indicatorPanel.AddComponent<StepIndicatorUI>();
        SerializedObject soStepUI = new SerializedObject(stepIndicator);
        var circlesProp = soStepUI.FindProperty("stepCircles");
        circlesProp.ClearArray();

        for (int i = 0; i < 8; i++)
        {
            GameObject circle = new GameObject("StepCircle_" + i);
            circle.transform.SetParent(indicatorPanel.transform, false);
            var rect = circle.AddComponent<RectTransform>();
            rect.anchoredPosition = new Vector2(-260f + (i * 74f), 0f);
            rect.sizeDelta = new Vector2(54f, 54f);

            var img = circle.AddComponent<Image>();
            img.color = new Color(0.2f, 0.2f, 0.3f, 0.7f);

            circlesProp.InsertArrayElementAtIndex(i);
            circlesProp.GetArrayElementAtIndex(i).objectReferenceValue = img;
        }
        soStepUI.ApplyModifiedProperties();

        // ==========================================
        // VIRTUAL D-PAD: NẰM GỌN TRONG KHUNG GÓC TRÁI DƯỚI
        // ==========================================
        GameObject dPadObj = new GameObject("VirtualDPad");
        dPadObj.transform.SetParent(canvasObj.transform, false);
        var dPadRect = dPadObj.AddComponent<RectTransform>();
        dPadRect.anchorMin = new Vector2(0f, 0f);
        dPadRect.anchorMax = new Vector2(0f, 0f);
        dPadRect.pivot = new Vector2(0f, 0f);
        dPadRect.anchoredPosition = new Vector2(70f, 70f);
        dPadRect.sizeDelta = new Vector2(320f, 320f);

        Button btnUp = CreateDPadBtn(dPadObj, "Btn_Up", new Vector2(0, 100), "\u25B2");
        Button btnDown = CreateDPadBtn(dPadObj, "Btn_Down", new Vector2(0, -100), "\u25BC");
        Button btnLeft = CreateDPadBtn(dPadObj, "Btn_Left", new Vector2(-100, 0), "\u25C0");
        Button btnRight = CreateDPadBtn(dPadObj, "Btn_Right", new Vector2(100, 0), "\u25B6");

        var dPadComp = dPadObj.AddComponent<VirtualDPadUI>();
        SerializedObject soDPad = new SerializedObject(dPadComp);
        soDPad.FindProperty("upButton").objectReferenceValue = btnUp;
        soDPad.FindProperty("downButton").objectReferenceValue = btnDown;
        soDPad.FindProperty("leftButton").objectReferenceValue = btnLeft;
        soDPad.FindProperty("rightButton").objectReferenceValue = btnRight;
        soDPad.ApplyModifiedProperties();

        // ==========================================
        // POPUP PAUSE MENU (BURGER MENU POPUP)
        // ==========================================
        GameObject pausePopupRoot = new GameObject("PauseMenuPopup");
        pausePopupRoot.transform.SetParent(canvasObj.transform, false);
        var pausePopupRect = pausePopupRoot.AddComponent<RectTransform>();
        pausePopupRect.anchorMin = Vector2.zero;
        pausePopupRect.anchorMax = Vector2.one;
        pausePopupRect.sizeDelta = Vector2.zero;

        var pauseBg = pausePopupRoot.AddComponent<Image>();
        pauseBg.color = new Color(0.04f, 0.06f, 0.1f, 0.75f);

        GameObject pausePanel = new GameObject("PausePanel");
        pausePanel.transform.SetParent(pausePopupRoot.transform, false);
        var pausePanelRect = pausePanel.AddComponent<RectTransform>();
        pausePanelRect.anchorMin = new Vector2(0.5f, 0.5f);
        pausePanelRect.anchorMax = new Vector2(0.5f, 0.5f);
        pausePanelRect.pivot = new Vector2(0.5f, 0.5f);
        pausePanelRect.sizeDelta = new Vector2(560f, 620f);
        var pausePanelImg = pausePanel.AddComponent<Image>();
        pausePanelImg.color = new Color(0.12f, 0.15f, 0.22f, 0.98f);

        CreateText(pausePanel, "Title", "TẠM DỪNG", new Vector2(0, 225), new Vector2(500, 60), 46, FontStyle.Bold, new Color(1f, 0.85f, 0.3f));

        Button resumeBtn = CreateButton(pausePanel, "ResumeBtn", new Vector2(0, 110), "TIẾP TỤC", new Color(0.15f, 0.75f, 0.4f), new Vector2(440f, 80f));
        Button restartBtn = CreateButton(pausePanel, "RestartBtn", new Vector2(0, 20), "CHƠI LẠI", new Color(0.85f, 0.55f, 0.15f), new Vector2(440f, 80f));
        Button settingsBtn = CreateButton(pausePanel, "SettingsBtn", new Vector2(0, -70), "CÀI ĐẶT", new Color(0.2f, 0.55f, 0.85f), new Vector2(440f, 80f));
        Button menuBtn = CreateButton(pausePanel, "MenuBtn", new Vector2(0, -160), "VỀ MENU", new Color(0.75f, 0.25f, 0.25f), new Vector2(440f, 80f));

        var pausePopupComp = pausePopupRoot.AddComponent<PauseMenuPopupUI>();

        // ==========================================
        // POPUP SETTINGS (CÀI ĐẶT ÂM THANH)
        // Tạo sau PauseMenuPopup để nằm đè lên trên trong Hierarchy
        // ==========================================
        GameObject settingsPopupRoot = new GameObject("SettingsPopup");
        settingsPopupRoot.transform.SetParent(canvasObj.transform, false);
        var setPopupRect = settingsPopupRoot.AddComponent<RectTransform>();
        setPopupRect.anchorMin = Vector2.zero;
        setPopupRect.anchorMax = Vector2.one;
        setPopupRect.sizeDelta = Vector2.zero;

        var setBg = settingsPopupRoot.AddComponent<Image>();
        setBg.color = new Color(0.04f, 0.06f, 0.1f, 0.85f);

        GameObject setPanel = new GameObject("SettingsPanel");
        setPanel.transform.SetParent(settingsPopupRoot.transform, false);
        var setPanelRect = setPanel.AddComponent<RectTransform>();
        setPanelRect.anchorMin = new Vector2(0.5f, 0.5f);
        setPanelRect.anchorMax = new Vector2(0.5f, 0.5f);
        setPanelRect.pivot = new Vector2(0.5f, 0.5f);
        setPanelRect.sizeDelta = new Vector2(600f, 480f);
        var setPanelImg = setPanel.AddComponent<Image>();
        setPanelImg.color = new Color(0.14f, 0.17f, 0.25f, 0.98f);

        CreateText(setPanel, "Title", "CÀI ĐẶT", new Vector2(0, 160), new Vector2(500, 60), 44, FontStyle.Bold, Color.white);
        Toggle sfxTgl = CreateToggle(setPanel, "Toggle_SFX", new Vector2(0, 50), "Âm thanh (SFX)");
        Toggle bgmTgl = CreateToggle(setPanel, "Toggle_BGM", new Vector2(0, -30), "Nhạc nền (BGM)");
        Button closeSettingsBtn = CreateButton(setPanel, "CloseSettingsBtn", new Vector2(0, -145), "ĐÓNG", new Color(0.3f, 0.35f, 0.45f), new Vector2(380f, 75f));

        var settingsComp = settingsPopupRoot.AddComponent<SettingsPopupUI>();
        SerializedObject soSettings = new SerializedObject(settingsComp);
        soSettings.FindProperty("sfxToggle").objectReferenceValue = sfxTgl;
        soSettings.FindProperty("bgmToggle").objectReferenceValue = bgmTgl;
        soSettings.FindProperty("closeButton").objectReferenceValue = closeSettingsBtn;
        soSettings.ApplyModifiedProperties();
        settingsPopupRoot.SetActive(false);

        // Gán tham chiếu cho PauseMenuPopup
        SerializedObject soPause = new SerializedObject(pausePopupComp);
        soPause.FindProperty("resumeButton").objectReferenceValue = resumeBtn;
        soPause.FindProperty("restartButton").objectReferenceValue = restartBtn;
        soPause.FindProperty("settingsButton").objectReferenceValue = settingsBtn;
        soPause.FindProperty("mainMenuButton").objectReferenceValue = menuBtn;
        soPause.FindProperty("settingsPopup").objectReferenceValue = settingsComp;
        soPause.ApplyModifiedProperties();
        pausePopupRoot.SetActive(false);

        // Runtime InGameHUDUI Component gắn trực tiếp vào Canvas_UI:
        var hudComp = canvasObj.AddComponent<InGameHUDUI>();
        SerializedObject soHud = new SerializedObject(hudComp);
        soHud.FindProperty("quickRestartButton").objectReferenceValue = btnQuickRestart;
        soHud.FindProperty("burgerMenuButton").objectReferenceValue = btnBurger;
        soHud.FindProperty("pausePopup").objectReferenceValue = pausePopupComp;
        soHud.ApplyModifiedProperties();

        // End Game Popup
        GameObject popupRoot = new GameObject("EndGamePopup");
        popupRoot.transform.SetParent(canvasObj.transform, false);
        var popupRect = popupRoot.AddComponent<RectTransform>();
        popupRect.anchorMin = Vector2.zero;
        popupRect.anchorMax = Vector2.one;
        popupRect.sizeDelta = Vector2.zero;

        GameObject victoryPanel = CreatePopupBox(popupRoot, "VictoryPanel", new Color(0.05f, 0.2f, 0.1f, 0.96f), "VICTORY!", "Level Cleared!");
        Button nextBtn = CreateButton(victoryPanel, "NextLevelBtn", new Vector2(0, -70), "NEXT LEVEL", new Color(0.1f, 0.8f, 0.4f));

        GameObject defeatPanel = CreatePopupBox(popupRoot, "DefeatPanel", new Color(0.2f, 0.05f, 0.05f, 0.96f), "GAME OVER", "You fell into the void!");
        Text reasonTxt = defeatPanel.transform.Find("SubText").GetComponent<Text>();
        Button retryBtn = CreateButton(defeatPanel, "RetryBtn", new Vector2(0, -70), "TRY AGAIN", new Color(0.9f, 0.25f, 0.25f));

        var endPopupComp = popupRoot.AddComponent<EndGamePopupUI>();
        SerializedObject soPopup = new SerializedObject(endPopupComp);
        soPopup.FindProperty("victoryPanel").objectReferenceValue = victoryPanel;
        soPopup.FindProperty("defeatPanel").objectReferenceValue = defeatPanel;
        soPopup.FindProperty("defeatReasonText").objectReferenceValue = reasonTxt;
        soPopup.FindProperty("nextLevelButton").objectReferenceValue = nextBtn;
        soPopup.FindProperty("defeatRetryButton").objectReferenceValue = retryBtn;
        soPopup.ApplyModifiedProperties();
        endPopupComp.HideAll();

        // 4. LEVEL CONTAINER & GAME MANAGER
        GameObject levelContainerObj = new GameObject("LevelContainer");
        levelContainerObj.transform.position = Vector3.zero;

        // Di chuyển Level 1 preview vào LevelContainer
        GameObject previewLevel1 = GameObject.Find("Level_1");
        if (previewLevel1 != null)
        {
            previewLevel1.transform.SetParent(levelContainerObj.transform, false);
        }

        GameObject managerObj = new GameObject("_GameManager");
        var gridMgr = managerObj.AddComponent<GridManager>();
        var gameMgr = managerObj.AddComponent<GameManager>();

        SerializedObject soGame = new SerializedObject(gameMgr);
        soGame.FindProperty("player").objectReferenceValue = playerCtrl;
        soGame.FindProperty("shadow").objectReferenceValue = shadowCtrl;
        soGame.FindProperty("stepUI").objectReferenceValue = stepIndicator;
        soGame.FindProperty("endGameUI").objectReferenceValue = endPopupComp;
        soGame.FindProperty("dPadUI").objectReferenceValue = dPadComp;
        soGame.FindProperty("levelContainer").objectReferenceValue = levelContainerObj.transform;

        var levelPrefabsProp = soGame.FindProperty("levelPrefabs");
        levelPrefabsProp.ClearArray();
        for (int i = 0; i < levelPrefabsList.Count; i++)
        {
            levelPrefabsProp.InsertArrayElementAtIndex(i);
            levelPrefabsProp.GetArrayElementAtIndex(i).objectReferenceValue = levelPrefabsList[i];
        }

        soGame.ApplyModifiedProperties();

        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.orthographic = true;
            cam.transform.position = new Vector3(4.5f, 1f, -10f);
            cam.orthographicSize = 4.5f;
        }

        gridMgr.ScanSceneTiles();
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), gameScenePath);

        Debug.Log("<color=#00FF99><b>[SUCCESS]</b> Đã sửa tâm D-Pad: 4 nút con nằm gọn gàng 100% bên trong khung viền VirtualDPad!</color>");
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

    private static Button CreateDPadBtn(GameObject parent, string name, Vector2 pos, string label)
    {
        GameObject btnObj = new GameObject(name);
        btnObj.transform.SetParent(parent.transform, false);
        var rect = btnObj.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = pos;
        rect.sizeDelta = new Vector2(90f, 90f);

        var img = btnObj.AddComponent<Image>();
        img.color = new Color(0.2f, 0.25f, 0.35f, 0.85f);

        var btn = btnObj.AddComponent<Button>();

        GameObject txtObj = new GameObject("Text");
        txtObj.transform.SetParent(btnObj.transform, false);
        var txt = txtObj.AddComponent<Text>();
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.text = label;
        txt.fontSize = 36;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = Color.white;
        txt.rectTransform.sizeDelta = rect.sizeDelta;

        return btn;
    }

    private static GameObject CreatePopupBox(GameObject parent, string name, Color bgColor, string title, string sub)
    {
        GameObject panel = new GameObject(name);
        panel.transform.SetParent(parent.transform, false);
        var rect = panel.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(650f, 420f);

        var img = panel.AddComponent<Image>();
        img.color = bgColor;

        GameObject titleObj = new GameObject("TitleText");
        titleObj.transform.SetParent(panel.transform, false);
        var titleTxt = titleObj.AddComponent<Text>();
        titleTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        titleTxt.text = title;
        titleTxt.fontSize = 48;
        titleTxt.fontStyle = FontStyle.Bold;
        titleTxt.alignment = TextAnchor.MiddleCenter;
        titleTxt.color = Color.white;
        titleTxt.rectTransform.anchoredPosition = new Vector2(0, 110);
        titleTxt.rectTransform.sizeDelta = new Vector2(550, 70);

        GameObject subObj = new GameObject("SubText");
        subObj.transform.SetParent(panel.transform, false);
        var subTxt = subObj.AddComponent<Text>();
        subTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        subTxt.text = sub;
        subTxt.fontSize = 26;
        subTxt.alignment = TextAnchor.MiddleCenter;
        subTxt.color = new Color(0.9f, 0.9f, 0.9f);
        subTxt.rectTransform.anchoredPosition = new Vector2(0, 30);
        subTxt.rectTransform.sizeDelta = new Vector2(550, 50);

        return panel;
    }

    private static Button CreateIconButton(GameObject parent, string name, Vector2 anchorMinMax, Vector2 pivot, Vector2 anchoredPos, Vector2 size, string icon, int fontSize, Color bgColor)
    {
        GameObject btnObj = new GameObject(name);
        btnObj.transform.SetParent(parent.transform, false);
        var rect = btnObj.AddComponent<RectTransform>();
        rect.anchorMin = anchorMinMax;
        rect.anchorMax = anchorMinMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = size;

        var img = btnObj.AddComponent<Image>();
        img.color = bgColor;
        img.raycastTarget = true;

        var btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = img;

        GameObject txtObj = new GameObject("Icon");
        txtObj.transform.SetParent(btnObj.transform, false);
        var txt = txtObj.AddComponent<Text>();
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.text = icon;
        txt.fontSize = fontSize;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = Color.white;
        txt.raycastTarget = false;
        txt.rectTransform.sizeDelta = rect.sizeDelta;

        return btn;
    }

    private static Text CreateText(GameObject parent, string name, string content, Vector2 pos, Vector2 size, int fontSize, FontStyle style, Color color)
    {
        GameObject txtObj = new GameObject(name);
        txtObj.transform.SetParent(parent.transform, false);
        var txt = txtObj.AddComponent<Text>();
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.text = content;
        txt.fontSize = fontSize;
        txt.fontStyle = style;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = color;
        txt.rectTransform.anchoredPosition = pos;
        txt.rectTransform.sizeDelta = size;
        return txt;
    }

    private static Toggle CreateToggle(GameObject parent, string name, Vector2 pos, string label)
    {
        GameObject toggleObj = new GameObject(name);
        toggleObj.transform.SetParent(parent.transform, false);
        var rect = toggleObj.AddComponent<RectTransform>();
        rect.anchoredPosition = pos;
        rect.sizeDelta = new Vector2(460f, 60f);

        var toggle = toggleObj.AddComponent<Toggle>();

        GameObject bgObj = new GameObject("Background");
        bgObj.transform.SetParent(toggleObj.transform, false);
        var bgRect = bgObj.AddComponent<RectTransform>();
        bgRect.anchorMin = new Vector2(1f, 0.5f);
        bgRect.anchorMax = new Vector2(1f, 0.5f);
        bgRect.anchoredPosition = new Vector2(-40f, 0f);
        bgRect.sizeDelta = new Vector2(50f, 50f);
        var bgImg = bgObj.AddComponent<Image>();
        bgImg.color = new Color(0.25f, 0.25f, 0.35f);

        GameObject checkObj = new GameObject("Checkmark");
        checkObj.transform.SetParent(bgObj.transform, false);
        var checkRect = checkObj.AddComponent<RectTransform>();
        checkRect.sizeDelta = new Vector2(35f, 35f);
        var checkImg = checkObj.AddComponent<Image>();
        checkImg.color = new Color(0f, 0.95f, 1f);

        toggle.targetGraphic = bgImg;
        toggle.graphic = checkImg;

        GameObject lblObj = new GameObject("Label");
        lblObj.transform.SetParent(toggleObj.transform, false);
        var lbl = lblObj.AddComponent<Text>();
        lbl.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        lbl.text = label;
        lbl.fontSize = 26;
        lbl.alignment = TextAnchor.MiddleLeft;
        lbl.color = Color.white;
        var lblRect = lbl.GetComponent<RectTransform>();
        lblRect.anchorMin = new Vector2(0f, 0f);
        lblRect.anchorMax = new Vector2(0.75f, 1f);
        lblRect.offsetMin = new Vector2(10f, 0f);
        lblRect.offsetMax = Vector2.zero;

        return toggle;
    }

    private static Button CreateButton(GameObject parent, string name, Vector2 pos, string label, Color btnColor, Vector2? customSize = null)
    {
        GameObject btnObj = new GameObject(name);
        btnObj.transform.SetParent(parent.transform, false);
        var rect = btnObj.AddComponent<RectTransform>();
        rect.anchoredPosition = pos;
        rect.sizeDelta = customSize.HasValue ? customSize.Value : new Vector2(280f, 75f);

        var img = btnObj.AddComponent<Image>();
        img.color = btnColor;
        img.raycastTarget = true;

        var btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = img;

        GameObject txtObj = new GameObject("Text");
        txtObj.transform.SetParent(btnObj.transform, false);
        var txt = txtObj.AddComponent<Text>();
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.text = label;
        txt.fontSize = 28;
        txt.fontStyle = FontStyle.Bold;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = Color.white;
        txt.raycastTarget = false;
        txt.rectTransform.sizeDelta = rect.sizeDelta;

        return btn;
    }
}
