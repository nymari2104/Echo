using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using System.Collections.Generic;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Echo.Core;
using Echo.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

public static class MainMenuSceneBuilder
{
    [MenuItem("Tools/Build Main Menu Scene")]
    public static void BuildMenuScene()
    {
        string scenePath = "Assets/Scenes/MainMenu.unity";
        Scene menuScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // 1. Main Camera
        GameObject camObj = new GameObject("Main Camera");
        var cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.08f, 0.08f, 0.12f, 1f);
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        camObj.transform.position = new Vector3(0, 0, -10f);

        // 2. Canvas UI
        GameObject canvasObj = new GameObject("Canvas_MainMenu");
        var canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObj.AddComponent<GraphicRaycaster>();

        // 3. EventSystem chuẩn New Input System
        GameObject esObj = new GameObject("EventSystem");
        esObj.AddComponent<UnityEngine.EventSystems.EventSystem>();
#if ENABLE_INPUT_SYSTEM
        esObj.AddComponent<InputSystemUIInputModule>();
#else
        esObj.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
#endif

        // Menu Manager Object
        GameObject menuMgrObj = new GameObject("_MainMenuController");
        var menuCtrl = menuMgrObj.AddComponent<MainMenuController>();

        // Title
        GameObject titleObj = new GameObject("TitleText");
        titleObj.transform.SetParent(canvasObj.transform, false);
        var titleTxt = titleObj.AddComponent<Text>();
        titleTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        titleTxt.text = "YOUR SHADOW\nIS LATE";
        titleTxt.fontSize = 72;
        titleTxt.fontStyle = FontStyle.Bold;
        titleTxt.alignment = TextAnchor.MiddleCenter;
        titleTxt.color = new Color(0f, 0.95f, 1f);
        titleTxt.lineSpacing = 1.1f;
        var titleRect = titleObj.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 0.75f);
        titleRect.anchorMax = new Vector2(0.5f, 0.75f);
        titleRect.sizeDelta = new Vector2(800, 200);

        // Subtitle
        GameObject subObj = new GameObject("SubtitleText");
        subObj.transform.SetParent(canvasObj.transform, false);
        var subTxt = subObj.AddComponent<Text>();
        subTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        subTxt.text = "A Time-Delay Puzzle Game";
        subTxt.fontSize = 32;
        subTxt.alignment = TextAnchor.MiddleCenter;
        subTxt.color = new Color(0.7f, 0.7f, 0.8f);
        var subRect = subObj.GetComponent<RectTransform>();
        subRect.anchorMin = new Vector2(0.5f, 0.65f);
        subRect.anchorMax = new Vector2(0.5f, 0.65f);
        subRect.sizeDelta = new Vector2(600, 60);

        // Buttons Root
        GameObject btnGroup = new GameObject("ButtonsGroup");
        btnGroup.transform.SetParent(canvasObj.transform, false);
        var bgRect = btnGroup.AddComponent<RectTransform>();
        bgRect.anchorMin = new Vector2(0.5f, 0.4f);
        bgRect.anchorMax = new Vector2(0.5f, 0.4f);
        bgRect.sizeDelta = new Vector2(500, 450);

        Button playBtn = CreateMenuButton(btnGroup, "Btn_Play", new Vector2(0, 130), "PLAY GAME", new Color(0f, 0.85f, 0.5f));
        Button levelBtn = CreateMenuButton(btnGroup, "Btn_Levels", new Vector2(0, 30), "LEVEL SELECT", new Color(0.2f, 0.6f, 0.95f));
        Button settingsBtn = CreateMenuButton(btnGroup, "Btn_Settings", new Vector2(0, -70), "SETTINGS", new Color(0.35f, 0.4f, 0.5f));
        Button quitBtn = CreateMenuButton(btnGroup, "Btn_Quit", new Vector2(0, -170), "QUIT", new Color(0.85f, 0.25f, 0.3f));

        // 4. POPUP LEVEL SELECT
        GameObject levelPopupObj = CreatePopupRoot(canvasObj, "Popup_LevelSelect");
        var levelSelectComp = levelPopupObj.AddComponent<LevelSelectPopupUI>();
        
        GameObject levelGridObj = new GameObject("LevelGrid");
        levelGridObj.transform.SetParent(levelPopupObj.transform, false);
        var gridLayout = levelGridObj.AddComponent<GridLayoutGroup>();
        gridLayout.cellSize = new Vector2(120, 120);
        gridLayout.spacing = new Vector2(25, 25);
        gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        gridLayout.constraintCount = 4;
        gridLayout.childAlignment = TextAnchor.MiddleCenter;
        var gridRect = levelGridObj.GetComponent<RectTransform>();
        gridRect.sizeDelta = new Vector2(600, 350);
        gridRect.anchoredPosition = new Vector2(0, 30);

        List<Button> levelBtns = new List<Button>();
        for (int i = 0; i < 8; i++)
        {
            Button lBtn = CreateGridLevelButton(levelGridObj, "LevelBtn_" + (i + 1), (i + 1).ToString());
            levelBtns.Add(lBtn);
        }

        Button closeLevelBtn = CreateMenuButton(levelPopupObj, "CloseBtn", new Vector2(0, -220), "CLOSE", new Color(0.4f, 0.4f, 0.45f));

        SerializedObject soLevelSelect = new SerializedObject(levelSelectComp);
        soLevelSelect.FindProperty("closeButton").objectReferenceValue = closeLevelBtn;
        var btnListProp = soLevelSelect.FindProperty("levelButtons");
        btnListProp.ClearArray();
        for (int i = 0; i < levelBtns.Count; i++)
        {
            btnListProp.InsertArrayElementAtIndex(i);
            btnListProp.GetArrayElementAtIndex(i).objectReferenceValue = levelBtns[i];
        }
        soLevelSelect.ApplyModifiedProperties();
        levelSelectComp.Close();

        // 5. POPUP SETTINGS
        GameObject settingsPopupObj = CreatePopupRoot(canvasObj, "Popup_Settings");
        var settingsComp = settingsPopupObj.AddComponent<SettingsPopupUI>();

        Toggle sfxTgl = CreateToggle(settingsPopupObj, "Toggle_SFX", new Vector2(0, 60), "Sound FX");
        Toggle bgmTgl = CreateToggle(settingsPopupObj, "Toggle_BGM", new Vector2(0, -20), "Music / BGM");
        Button closeSettingsBtn = CreateMenuButton(settingsPopupObj, "CloseSettingsBtn", new Vector2(0, -140), "SAVE & CLOSE", new Color(0.2f, 0.7f, 0.9f));

        SerializedObject soSettings = new SerializedObject(settingsComp);
        soSettings.FindProperty("sfxToggle").objectReferenceValue = sfxTgl;
        soSettings.FindProperty("bgmToggle").objectReferenceValue = bgmTgl;
        soSettings.FindProperty("closeButton").objectReferenceValue = closeSettingsBtn;
        soSettings.ApplyModifiedProperties();
        settingsComp.Close();

        // 6. Gán Menu Controller references
        SerializedObject soMenu = new SerializedObject(menuCtrl);
        soMenu.FindProperty("playButton").objectReferenceValue = playBtn;
        soMenu.FindProperty("levelSelectButton").objectReferenceValue = levelBtn;
        soMenu.FindProperty("settingsButton").objectReferenceValue = settingsBtn;
        soMenu.FindProperty("quitButton").objectReferenceValue = quitBtn;
        soMenu.FindProperty("levelSelectPopup").objectReferenceValue = levelSelectComp;
        soMenu.FindProperty("settingsPopup").objectReferenceValue = settingsComp;
        soMenu.ApplyModifiedProperties();

        EditorSceneManager.SaveScene(menuScene, scenePath);

        if (System.IO.File.Exists("Assets/Scenes/SampleScene.unity") && !System.IO.File.Exists("Assets/Scenes/Game.unity"))
        {
            AssetDatabase.MoveAsset("Assets/Scenes/SampleScene.unity", "Assets/Scenes/Game.unity");
        }

        List<EditorBuildSettingsScene> buildScenes = new List<EditorBuildSettingsScene>();
        buildScenes.Add(new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity", true));
        buildScenes.Add(new EditorBuildSettingsScene("Assets/Scenes/Game.unity", true));
        EditorBuildSettings.scenes = buildScenes.ToArray();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("<color=#00FF99><b>[SUCCESS]</b> Đã fix InputSystemUIInputModule! Giờ bạn có thể click mọi nút bình thường.</color>");
    }

    private static Button CreateMenuButton(GameObject parent, string name, Vector2 pos, string label, Color color)
    {
        GameObject btnObj = new GameObject(name);
        btnObj.transform.SetParent(parent.transform, false);
        var rect = btnObj.AddComponent<RectTransform>();
        rect.anchoredPosition = pos;
        rect.sizeDelta = new Vector2(460f, 85f);

        var img = btnObj.AddComponent<Image>();
        img.color = color;

        var btn = btnObj.AddComponent<Button>();

        GameObject txtObj = new GameObject("Text");
        txtObj.transform.SetParent(btnObj.transform, false);
        var txt = txtObj.AddComponent<Text>();
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.text = label;
        txt.fontSize = 32;
        txt.fontStyle = FontStyle.Bold;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = Color.white;
        txt.rectTransform.sizeDelta = rect.sizeDelta;

        return btn;
    }

    private static GameObject CreatePopupRoot(GameObject parent, string name)
    {
        GameObject popup = new GameObject(name);
        popup.transform.SetParent(parent.transform, false);
        var rect = popup.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(750f, 600f);

        var img = popup.AddComponent<Image>();
        img.color = new Color(0.12f, 0.12f, 0.18f, 0.98f);
        return popup;
    }

    private static Button CreateGridLevelButton(GameObject parent, string name, string levelNum)
    {
        GameObject btnObj = new GameObject(name);
        btnObj.transform.SetParent(parent.transform, false);
        var rect = btnObj.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(120f, 120f);

        var img = btnObj.AddComponent<Image>();
        img.color = new Color(0.2f, 0.8f, 0.4f);

        var btn = btnObj.AddComponent<Button>();

        GameObject txtObj = new GameObject("Text");
        txtObj.transform.SetParent(btnObj.transform, false);
        var txt = txtObj.AddComponent<Text>();
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.text = levelNum;
        txt.fontSize = 42;
        txt.fontStyle = FontStyle.Bold;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.color = Color.white;
        txt.rectTransform.sizeDelta = rect.sizeDelta;

        return btn;
    }

    private static Toggle CreateToggle(GameObject parent, string name, Vector2 pos, string label)
    {
        GameObject toggleObj = new GameObject(name);
        toggleObj.transform.SetParent(parent.transform, false);
        var rect = toggleObj.AddComponent<RectTransform>();
        rect.anchoredPosition = pos;
        rect.sizeDelta = new Vector2(400f, 60f);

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

        GameObject labelObj = new GameObject("Label");
        labelObj.transform.SetParent(toggleObj.transform, false);
        var labelRect = labelObj.AddComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0f, 0.5f);
        labelRect.anchorMax = new Vector2(0f, 0.5f);
        labelRect.anchoredPosition = new Vector2(120f, 0f);
        labelRect.sizeDelta = new Vector2(250f, 50f);
        var labelTxt = labelObj.AddComponent<Text>();
        labelTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        labelTxt.text = label;
        labelTxt.fontSize = 28;
        labelTxt.alignment = TextAnchor.MiddleLeft;
        labelTxt.color = Color.white;

        toggle.targetGraphic = bgImg;
        toggle.graphic = checkImg;

        return toggle;
    }
}
