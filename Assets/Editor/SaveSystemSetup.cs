using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

public static class SaveSystemSetup
{
    private const string TitleScenePath = "Assets/Scenes/TitleScene.unity";
    private const string GameScenePath = "Assets/Scenes/Game.unity";
    private const string WorldSlotPrefabPath = "Assets/Prefabs/UI/WorldSlotPrefab.prefab";
    private const string FontAssetPath = "Assets/Fonts/DungGeunMo SDF.asset";
    private const string InputActionsPath = "Assets/Settings/InputSystem_Actions.inputactions";

    [InitializeOnLoadMethod]
    private static void AutoRunOnLoadIfNeeded()
    {
        if (Application.isBatchMode) return;
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (IsSetupComplete()) return;
            RunSetup();
        };
    }

    private static string ResolveGameScenePath()
    {
        return GameScenePath;
    }

    private static bool IsSetupComplete()
    {
        if (!File.Exists(TitleScenePath)) return false;
        if (AssetDatabase.LoadAssetAtPath<GameObject>(WorldSlotPrefabPath) == null) return false;

        EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
        string gameScenePath = ResolveGameScenePath();
        if (scenes == null || scenes.Length < 2 ||
            scenes[0].path != TitleScenePath ||
            scenes[1].path != gameScenePath)
        {
            return false;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.IsValid() && activeScene.path == gameScenePath)
        {
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            if (canvas == null || canvas.GetComponent<GamePauseUI>() == null || canvas.transform.Find("PausePanel") == null)
                return false;
        }

        return true;
    }

    [MenuItem("Tools/Setup Save System & TitleScene")]
    public static void RunSetup()
    {
        string originalScenePath = SceneManager.GetActiveScene().path;
        string gameScenePath = ResolveGameScenePath();

        EnsureFolder("Assets/Prefabs");
        EnsureFolder("Assets/Scenes");

        TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
        GameObject worldSlotPrefab = CreateOrUpdateWorldSlotPrefab(fontAsset);

        CreateOrUpdateTitleScene(gameScenePath, worldSlotPrefab, fontAsset);
        SetupGamePauseMenuInScene(gameScenePath, fontAsset);
        UpdateBuildSettings(gameScenePath);

        if (!string.IsNullOrEmpty(originalScenePath) &&
            File.Exists(originalScenePath) &&
            SceneManager.GetActiveScene().path != originalScenePath)
        {
            EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"[SaveSystemSetup] TitleScene, WorldSlotPrefab, Build Settings(0: TitleScene, 1: {Path.GetFileNameWithoutExtension(gameScenePath)}) 및 PausePanel 구성 완료.");
    }

    private static GameObject CreateOrUpdateWorldSlotPrefab(TMP_FontAsset fontAsset)
    {
        bool loadedFromPrefab = File.Exists(WorldSlotPrefabPath);
        GameObject root = loadedFromPrefab
            ? PrefabUtility.LoadPrefabContents(WorldSlotPrefabPath)
            : new GameObject("WorldSlotPrefab", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(LayoutElement));

        try
        {
            root.layer = 5;
            RectTransform rt = root.GetComponent<RectTransform>();
            SetCenteredRect(rt, Vector2.zero, new Vector2(680f, 76f));

            Image bg = root.GetComponent<Image>();
            if (bg == null) bg = root.AddComponent<Image>();
            bg.color = new Color32(34, 37, 46, 255);

            Outline outline = root.GetComponent<Outline>();
            if (outline == null) outline = root.AddComponent<Outline>();
            outline.effectColor = new Color32(115, 95, 58, 255);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            LayoutElement le = root.GetComponent<LayoutElement>();
            if (le == null) le = root.AddComponent<LayoutElement>();
            le.minHeight = 76f;
            le.preferredHeight = 76f;

            EnsureTmpText(
                root.transform, "WorldNameText", fontAsset,
                new Vector2(-130f, 14f), new Vector2(360f, 28f),
                20f, TextAlignmentOptions.MidlineLeft, new Color32(245, 225, 165, 255),
                "새로운 지하세계", noWrap: true
            );

            EnsureTmpText(
                root.transform, "WorldInfoText", fontAsset,
                new Vector2(-130f, -15f), new Vector2(360f, 24f),
                14f, TextAlignmentOptions.MidlineLeft, new Color32(175, 190, 210, 255),
                "시드: 12345  |  최근 플레이: -", noWrap: true
            );

            EnsureButton(
                root.transform, "LoadButton", fontAsset,
                new Vector2(155f, 0f), new Vector2(110f, 38f),
                new Color32(88, 68, 34, 255), new Color32(255, 230, 150, 255), 16f,
                "불러오기"
            );

            EnsureButton(
                root.transform, "DeleteButton", fontAsset,
                new Vector2(268f, 0f), new Vector2(86f, 38f),
                new Color32(95, 40, 44, 255), new Color32(255, 200, 200, 255), 16f,
                "삭제"
            );

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, WorldSlotPrefabPath);
            return saved;
        }
        finally
        {
            if (loadedFromPrefab)
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            else if (root != null)
            {
                Object.DestroyImmediate(root);
            }
        }
    }

    private static void CreateOrUpdateTitleScene(string gameScenePath, GameObject worldSlotPrefab, TMP_FontAsset fontAsset)
    {
        if (File.Exists(TitleScenePath))
        {
            string existingYaml = File.ReadAllText(TitleScenePath);
            if (existingYaml.Contains("TitleMenuController") || existingYaml.Contains("ButtonGroup"))
            {
                Scene existingTitle = EditorSceneManager.OpenScene(TitleScenePath, OpenSceneMode.Single);
                WorldSaveManager existingMgr = Object.FindAnyObjectByType<WorldSaveManager>();
                if (existingMgr != null)
                {
                    PopulateWorldSaveManagerRegistries(existingMgr, gameScenePath);
                    EditorSceneManager.MarkSceneDirty(existingTitle);
                    EditorSceneManager.SaveScene(existingTitle, TitleScenePath);
                }
                return;
            }
        }

        Scene titleScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Main Camera
        GameObject camObj = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        camObj.tag = "MainCamera";
        camObj.transform.position = new Vector3(0f, 0f, -10f);
        Camera cam = camObj.GetComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color32(14, 15, 21, 255);

        // EventSystem
        GameObject eventObj = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        InputSystemUIInputModule inputModule = eventObj.GetComponent<InputSystemUIInputModule>();
        InputActionAsset actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
        if (actions != null)
        {
            inputModule.actionsAsset = actions;
        }

        // WorldSaveManager
        GameObject saveMgrObj = new GameObject("WorldSaveManager", typeof(WorldSaveManager));
        WorldSaveManager saveMgr = saveMgrObj.GetComponent<WorldSaveManager>();
        PopulateWorldSaveManagerRegistries(saveMgr, gameScenePath);

        // Canvas + HomeMenuUI
        GameObject canvasObj = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(HomeMenuUI));
        canvasObj.layer = 5;
        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        // 어두운 석판 배경
        GameObject bgObj = CreatePanel(canvasObj.transform, "Background", Vector2.zero, Vector2.zero, new Color32(16, 18, 24, 255), stretch: true);
        bgObj.GetComponent<Image>().raycastTarget = false;

        // 1) MainMenuPanel
        GameObject mainMenuPanel = CreateCardPanel(canvasObj.transform, "MainMenuPanel", Vector2.zero, new Vector2(520f, 380f));
        EnsureTmpText(
            mainMenuPanel.transform, "GameTitleText", fontAsset,
            new Vector2(0f, 115f), new Vector2(460f, 54f),
            36f, TextAlignmentOptions.Center, new Color32(245, 205, 110, 255),
            "고대 심연의 광부", noWrap: true
        );
        EnsureTmpText(
            mainMenuPanel.transform, "SubtitleText", fontAsset,
            new Vector2(0f, 64f), new Vector2(440f, 32f),
            16f, TextAlignmentOptions.Center, new Color32(175, 190, 210, 255),
            "지하 세계를 탐사하고 고대 대지 코어를 깨우세요", noWrap: true
        );
        Button playBtn = EnsureButton(
            mainMenuPanel.transform, "PlayButton", fontAsset,
            new Vector2(0f, -25f), new Vector2(260f, 52f),
            new Color32(88, 68, 34, 255), new Color32(255, 230, 150, 255), 22f,
            "플레이"
        );
        Button quitBtn = EnsureButton(
            mainMenuPanel.transform, "QuitButton", fontAsset,
            new Vector2(0f, -95f), new Vector2(260f, 48f),
            new Color32(45, 48, 58, 255), new Color32(220, 220, 225, 255), 20f,
            "종료"
        );

        // 2) WorldSelectPanel
        GameObject worldSelectPanel = CreateCardPanel(canvasObj.transform, "WorldSelectPanel", Vector2.zero, new Vector2(780f, 560f));
        EnsureTmpText(
            worldSelectPanel.transform, "HeaderText", fontAsset,
            new Vector2(0f, 235f), new Vector2(400f, 40f),
            26f, TextAlignmentOptions.Center, new Color32(245, 205, 110, 255),
            "월드 선택", noWrap: true
        );

        Transform worldListParent = CreateScrollList(worldSelectPanel.transform, new Vector2(0f, 12f), new Vector2(720f, 360f));

        TMP_Text emptyListText = EnsureTmpText(
            worldSelectPanel.transform, "EmptyListText", fontAsset,
            new Vector2(0f, 12f), new Vector2(420f, 40f),
            20f, TextAlignmentOptions.Center, new Color32(160, 168, 180, 255),
            "저장된 월드가 없습니다", noWrap: true
        );

        Button openCreateBtn = EnsureButton(
            worldSelectPanel.transform, "OpenCreatePopupButton", fontAsset,
            new Vector2(-115f, -225f), new Vector2(210f, 46f),
            new Color32(88, 68, 34, 255), new Color32(255, 230, 150, 255), 18f,
            "새 월드 생성"
        );
        Button backToMainBtn = EnsureButton(
            worldSelectPanel.transform, "BackToMainButton", fontAsset,
            new Vector2(135f, -225f), new Vector2(160f, 46f),
            new Color32(45, 48, 58, 255), new Color32(220, 220, 225, 255), 18f,
            "뒤로"
        );

        // 3) CreateWorldPopup
        GameObject createPopup = CreatePanel(canvasObj.transform, "CreateWorldPopup", Vector2.zero, Vector2.zero, new Color(0.02f, 0.02f, 0.04f, 0.78f), stretch: true);
        GameObject popupCard = CreateCardPanel(createPopup.transform, "PopupCard", Vector2.zero, new Vector2(480f, 340f));
        EnsureTmpText(
            popupCard.transform, "PopupTitleText", fontAsset,
            new Vector2(0f, 125f), new Vector2(360f, 36f),
            24f, TextAlignmentOptions.Center, new Color32(245, 205, 110, 255),
            "새 월드 생성", noWrap: true
        );
        TMP_InputField worldNameInput = CreateInputField(
            popupCard.transform, "WorldNameInput", fontAsset,
            new Vector2(0f, 48f), new Vector2(380f, 46f),
            "월드 이름 입력..."
        );
        TMP_InputField seedInput = CreateInputField(
            popupCard.transform, "SeedInput", fontAsset,
            new Vector2(0f, -22f), new Vector2(380f, 46f),
            "시드 입력 (비워두면 랜덤 시드)"
        );
        Button confirmCreateBtn = EnsureButton(
            popupCard.transform, "ConfirmCreateButton", fontAsset,
            new Vector2(-95f, -110f), new Vector2(170f, 44f),
            new Color32(88, 68, 34, 255), new Color32(255, 230, 150, 255), 18f,
            "생성 및 시작"
        );
        Button cancelCreateBtn = EnsureButton(
            popupCard.transform, "CancelCreateButton", fontAsset,
            new Vector2(95f, -110f), new Vector2(140f, 44f),
            new Color32(45, 48, 58, 255), new Color32(220, 220, 225, 255), 18f,
            "취소"
        );

        worldSelectPanel.SetActive(false);
        createPopup.SetActive(false);

        HomeMenuUI homeUI = canvasObj.GetComponent<HomeMenuUI>();
        SerializedObject homeSo = new SerializedObject(homeUI);
        homeSo.FindProperty("mainMenuPanel").objectReferenceValue = mainMenuPanel;
        homeSo.FindProperty("worldSelectPanel").objectReferenceValue = worldSelectPanel;
        homeSo.FindProperty("createWorldPopup").objectReferenceValue = createPopup;
        homeSo.FindProperty("playButton").objectReferenceValue = playBtn;
        homeSo.FindProperty("quitButton").objectReferenceValue = quitBtn;
        homeSo.FindProperty("worldListParent").objectReferenceValue = worldListParent;
        homeSo.FindProperty("worldSlotPrefab").objectReferenceValue = worldSlotPrefab;
        homeSo.FindProperty("emptyListText").objectReferenceValue = emptyListText;
        homeSo.FindProperty("openCreatePopupButton").objectReferenceValue = openCreateBtn;
        homeSo.FindProperty("backToMainButton").objectReferenceValue = backToMainBtn;
        homeSo.FindProperty("worldNameInput").objectReferenceValue = worldNameInput;
        homeSo.FindProperty("seedInput").objectReferenceValue = seedInput;
        homeSo.FindProperty("confirmCreateButton").objectReferenceValue = confirmCreateBtn;
        homeSo.FindProperty("cancelCreateButton").objectReferenceValue = cancelCreateBtn;
        homeSo.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(titleScene);
        EditorSceneManager.SaveScene(titleScene, TitleScenePath);
    }

    private static void PopulateWorldSaveManagerRegistries(WorldSaveManager saveMgr, string gameScenePath)
    {
        List<ItemData> items = new List<ItemData>();
        foreach (string guid in AssetDatabase.FindAssets("t:ItemData"))
        {
            ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(AssetDatabase.GUIDToAssetPath(guid));
            if (item != null && !items.Contains(item)) items.Add(item);
        }

        List<TileBase> tiles = new List<TileBase>();
        foreach (string guid in AssetDatabase.FindAssets("t:TileBase"))
        {
            TileBase tile = AssetDatabase.LoadAssetAtPath<TileBase>(AssetDatabase.GUIDToAssetPath(guid));
            if (tile != null && !tiles.Contains(tile)) tiles.Add(tile);
        }

        List<GameObject> prefabs = new List<GameObject>();
        foreach (ItemData item in items)
        {
            if (item.placeablePrefab != null && !prefabs.Contains(item.placeablePrefab))
            {
                prefabs.Add(item.placeablePrefab);
            }
        }
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }))
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            if (prefab == null) continue;
            if (prefab.GetComponent<PlaceableObject>() != null ||
                prefab.GetComponent<Chest>() != null ||
                prefab.GetComponent<Workbench>() != null ||
                prefab.GetComponent<TorchLight>() != null)
            {
                if (!prefabs.Contains(prefab)) prefabs.Add(prefab);
            }
        }

        SerializedObject so = new SerializedObject(saveMgr);
        so.FindProperty("titleSceneName").stringValue = "TitleScene";
        so.FindProperty("gameSceneName").stringValue = Path.GetFileNameWithoutExtension(gameScenePath);

        WriteObjectList(so.FindProperty("allItems"), items);
        WriteObjectList(so.FindProperty("allPlaceableTiles"), tiles);
        WriteObjectList(so.FindProperty("allPlaceablePrefabs"), prefabs);

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(saveMgr);
    }

    private static void SetupGamePauseMenuInScene(string gameScenePath, TMP_FontAsset fontAsset)
    {
        if (!File.Exists(gameScenePath)) return;

        Scene gameScene = EditorSceneManager.OpenScene(gameScenePath, OpenSceneMode.Single);
        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        Transform existingPanel = canvas.transform.Find("PausePanel");
        GameObject pausePanel = existingPanel != null
            ? existingPanel.gameObject
            : CreatePanel(canvas.transform, "PausePanel", Vector2.zero, Vector2.zero, new Color(0.02f, 0.03f, 0.05f, 0.78f), stretch: true);

        pausePanel.layer = canvas.gameObject.layer;
        pausePanel.GetComponent<Image>().raycastTarget = true;
        pausePanel.transform.SetAsLastSibling();

        Transform cardTr = pausePanel.transform.Find("Card");
        GameObject card = cardTr != null
            ? cardTr.gameObject
            : CreateCardPanel(pausePanel.transform, "Card", Vector2.zero, new Vector2(380f, 340f));

        EnsureTmpText(
            card.transform, "TitleText", fontAsset,
            new Vector2(0f, 120f), new Vector2(300f, 38f),
            26f, TextAlignmentOptions.Center, new Color32(245, 205, 110, 255),
            "일시 정지", noWrap: true
        );

        Button resumeBtn = EnsureButton(
            card.transform, "ResumeButton", fontAsset,
            new Vector2(0f, 45f), new Vector2(240f, 44f),
            new Color32(48, 54, 68, 255), new Color32(235, 235, 240, 255), 18f,
            "계속하기"
        );

        Button saveBtn = EnsureButton(
            card.transform, "SaveButton", fontAsset,
            new Vector2(0f, -15f), new Vector2(240f, 44f),
            new Color32(88, 68, 34, 255), new Color32(255, 230, 150, 255), 18f,
            "월드 저장하기"
        );

        Button saveHomeBtn = EnsureButton(
            card.transform, "SaveAndHomeButton", fontAsset,
            new Vector2(0f, -75f), new Vector2(240f, 44f),
            new Color32(72, 46, 48, 255), new Color32(245, 215, 215, 255), 18f,
            "저장하고 홈으로"
        );

        TMP_Text feedbackText = EnsureTmpText(
            card.transform, "SaveFeedbackText", fontAsset,
            new Vector2(0f, -130f), new Vector2(320f, 28f),
            16f, TextAlignmentOptions.Center, new Color32(130, 225, 150, 255),
            "", noWrap: true
        );

        GamePauseUI pauseUI = canvas.GetComponent<GamePauseUI>();
        if (pauseUI == null) pauseUI = canvas.gameObject.AddComponent<GamePauseUI>();

        SerializedObject so = new SerializedObject(pauseUI);
        so.FindProperty("pausePanel").objectReferenceValue = pausePanel;
        so.FindProperty("resumeButton").objectReferenceValue = resumeBtn;
        so.FindProperty("saveButton").objectReferenceValue = saveBtn;
        so.FindProperty("saveAndHomeButton").objectReferenceValue = saveHomeBtn;
        so.FindProperty("saveFeedbackText").objectReferenceValue = feedbackText;
        so.ApplyModifiedProperties();

        pausePanel.SetActive(false);
        EditorUtility.SetDirty(pauseUI);
        EditorUtility.SetDirty(pausePanel);

        EditorSceneManager.MarkSceneDirty(gameScene);
        EditorSceneManager.SaveScene(gameScene);
    }

    private static void UpdateBuildSettings(string gameScenePath)
    {
        List<EditorBuildSettingsScene> buildScenes = new List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene(TitleScenePath, true),
            new EditorBuildSettingsScene(gameScenePath, true)
        };
        EditorBuildSettings.scenes = buildScenes.ToArray();
    }

    private static GameObject CreatePanel(Transform parent, string name, Vector2 pos, Vector2 size, Color color, bool stretch)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        obj.layer = parent.gameObject.layer;

        RectTransform rt = obj.GetComponent<RectTransform>();
        if (stretch)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
        else
        {
            SetCenteredRect(rt, pos, size);
        }

        obj.GetComponent<Image>().color = color;
        return obj;
    }

    private static GameObject CreateCardPanel(Transform parent, string name, Vector2 pos, Vector2 size)
    {
        GameObject obj = CreatePanel(parent, name, pos, size, new Color32(22, 24, 30, 245), stretch: false);
        Outline outline = obj.AddComponent<Outline>();
        outline.effectColor = new Color32(150, 118, 62, 255);
        outline.effectDistance = new Vector2(2f, -2f);
        return obj;
    }

    private static Transform CreateScrollList(Transform parent, Vector2 pos, Vector2 size)
    {
        GameObject scrollObj = new GameObject("WorldScrollView", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
        scrollObj.transform.SetParent(parent, false);
        scrollObj.layer = parent.gameObject.layer;
        SetCenteredRect(scrollObj.GetComponent<RectTransform>(), pos, size);
        scrollObj.GetComponent<Image>().color = new Color32(15, 17, 22, 220);

        GameObject viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
        viewport.transform.SetParent(scrollObj.transform, false);
        viewport.layer = scrollObj.layer;
        RectTransform vpRect = viewport.GetComponent<RectTransform>();
        vpRect.anchorMin = Vector2.zero;
        vpRect.anchorMax = Vector2.one;
        vpRect.offsetMin = new Vector2(6f, 6f);
        vpRect.offsetMax = new Vector2(-6f, -6f);
        Image vpImg = viewport.GetComponent<Image>();
        vpImg.color = new Color(0f, 0f, 0f, 0f);
        vpImg.raycastTarget = true;

        GameObject content = new GameObject("WorldListParent", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        content.transform.SetParent(viewport.transform, false);
        content.layer = scrollObj.layer;
        RectTransform contentRect = content.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = new Vector2(0f, 0f);

        VerticalLayoutGroup vlg = content.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(8, 8, 8, 8);
        vlg.spacing = 8f;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        ContentSizeFitter fitter = content.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect sr = scrollObj.GetComponent<ScrollRect>();
        sr.viewport = vpRect;
        sr.content = contentRect;
        sr.horizontal = false;
        sr.vertical = true;
        sr.movementType = ScrollRect.MovementType.Clamped;
        sr.scrollSensitivity = 25f;

        return content.transform;
    }

    private static TMP_InputField CreateInputField(
        Transform parent,
        string name,
        TMP_FontAsset fontAsset,
        Vector2 pos,
        Vector2 size,
        string placeholder)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
        obj.transform.SetParent(parent, false);
        obj.layer = parent.gameObject.layer;
        SetCenteredRect(obj.GetComponent<RectTransform>(), pos, size);

        Image bg = obj.GetComponent<Image>();
        bg.color = new Color32(34, 37, 46, 255);

        GameObject textArea = new GameObject("Text Area", typeof(RectTransform), typeof(RectMask2D));
        textArea.transform.SetParent(obj.transform, false);
        textArea.layer = obj.layer;
        RectTransform taRect = textArea.GetComponent<RectTransform>();
        taRect.anchorMin = Vector2.zero;
        taRect.anchorMax = Vector2.one;
        taRect.offsetMin = new Vector2(12f, 6f);
        taRect.offsetMax = new Vector2(-12f, -6f);

        GameObject phObj = new GameObject("Placeholder", typeof(RectTransform), typeof(TextMeshProUGUI));
        phObj.transform.SetParent(textArea.transform, false);
        phObj.layer = obj.layer;
        StretchFull(phObj.GetComponent<RectTransform>());
        TMP_Text phText = phObj.GetComponent<TMP_Text>();
        if (fontAsset != null) phText.font = fontAsset;
        phText.fontSize = 16f;
        phText.alignment = TextAlignmentOptions.MidlineLeft;
        phText.color = new Color32(130, 140, 155, 200);
        phText.text = placeholder;

        GameObject txtObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtObj.transform.SetParent(textArea.transform, false);
        txtObj.layer = obj.layer;
        StretchFull(txtObj.GetComponent<RectTransform>());
        TMP_Text inputText = txtObj.GetComponent<TMP_Text>();
        if (fontAsset != null) inputText.font = fontAsset;
        inputText.fontSize = 17f;
        inputText.alignment = TextAlignmentOptions.MidlineLeft;
        inputText.color = new Color32(238, 234, 222, 255);

        TMP_InputField inputField = obj.GetComponent<TMP_InputField>();
        inputField.targetGraphic = bg;
        inputField.textViewport = taRect;
        inputField.textComponent = inputText;
        inputField.placeholder = phText;
        inputField.fontAsset = fontAsset;

        return inputField;
    }

    private static TMP_Text EnsureTmpText(
        Transform parent,
        string objName,
        TMP_FontAsset fontAsset,
        Vector2 anchoredPos,
        Vector2 sizeDelta,
        float fontSize,
        TextAlignmentOptions alignment,
        Color color,
        string defaultText,
        bool noWrap = false)
    {
        Transform tr = parent.Find(objName);
        GameObject obj = tr != null ? tr.gameObject : new GameObject(objName, typeof(RectTransform), typeof(TextMeshProUGUI));
        if (tr == null) obj.transform.SetParent(parent, false);
        obj.layer = parent.gameObject.layer;

        SetCenteredRect(obj.GetComponent<RectTransform>(), anchoredPos, sizeDelta);
        TMP_Text txt = obj.GetComponent<TMP_Text>();
        if (fontAsset != null) txt.font = fontAsset;
        txt.fontSize = fontSize;
        txt.alignment = alignment;
        txt.color = color;
        txt.textWrappingMode = noWrap ? TextWrappingModes.NoWrap : TextWrappingModes.Normal;
        txt.raycastTarget = false;
        txt.text = defaultText;
        return txt;
    }

    private static Button EnsureButton(
        Transform parent,
        string objName,
        TMP_FontAsset fontAsset,
        Vector2 anchoredPos,
        Vector2 sizeDelta,
        Color bgColor,
        Color textColor,
        float fontSize,
        string label)
    {
        Transform tr = parent.Find(objName);
        GameObject obj = tr != null ? tr.gameObject : new GameObject(objName, typeof(RectTransform), typeof(Image), typeof(Button));
        if (tr == null) obj.transform.SetParent(parent, false);
        obj.layer = parent.gameObject.layer;

        SetCenteredRect(obj.GetComponent<RectTransform>(), anchoredPos, sizeDelta);
        Image img = obj.GetComponent<Image>();
        img.color = bgColor;

        Transform labelTr = obj.transform.Find("Text (TMP)");
        GameObject labelObj = labelTr != null ? labelTr.gameObject : new GameObject("Text (TMP)", typeof(RectTransform), typeof(TextMeshProUGUI));
        if (labelTr == null) labelObj.transform.SetParent(obj.transform, false);
        labelObj.layer = obj.layer;
        StretchFull(labelObj.GetComponent<RectTransform>());

        TMP_Text txt = labelObj.GetComponent<TMP_Text>();
        if (fontAsset != null) txt.font = fontAsset;
        txt.fontSize = fontSize;
        txt.alignment = TextAlignmentOptions.Center;
        txt.color = textColor;
        txt.text = label;
        txt.raycastTarget = false;

        return obj.GetComponent<Button>();
    }

    private static void WriteObjectList<T>(SerializedProperty listProp, List<T> items) where T : Object
    {
        if (listProp == null) return;
        listProp.ClearArray();
        for (int i = 0; i < items.Count; i++)
        {
            listProp.InsertArrayElementAtIndex(i);
            listProp.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }
    }

    private static void SetCenteredRect(RectTransform rect, Vector2 anchoredPos, Vector2 sizeDelta)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = sizeDelta;
        rect.localScale = Vector3.one;
    }

    private static void StretchFull(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void EnsureFolder(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath)) return;

        string[] parts = folderPath.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = $"{current}/{parts[i]}";
            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(current, parts[i]);
            }
            current = next;
        }
    }
}
