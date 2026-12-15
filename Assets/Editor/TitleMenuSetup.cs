using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class TitleMenuSetup
{
    private const string TitleScenePath = "Assets/Scenes/TitleScene.unity";
    private const string GameScenePath = "Assets/Scenes/Game.unity";
    private const string FontAssetPath = "Assets/Fonts/DungGeunMo SDF.asset";
    private const string SfxPreviewClipPath = "Assets/Audio/SFX/sfx_item_get.wav";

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

    private static bool IsSetupComplete()
    {
        if (!File.Exists(TitleScenePath)) return true;

        string sceneYaml = File.ReadAllText(TitleScenePath);
        bool titleDone = sceneYaml.Contains("TitleMenuController") &&
                         sceneYaml.Contains("ButtonGroup") &&
                         sceneYaml.Contains("gameSceneName: Game") &&
                         sceneYaml.Contains("SettingsPanelUI") &&
                         sceneYaml.Contains("BGMSlider") &&
                         sceneYaml.Contains("SFXSlider");

        if (!titleDone) return false;

        if (File.Exists(GameScenePath))
        {
            string gameYaml = File.ReadAllText(GameScenePath);
            if (!gameYaml.Contains("Assembly-CSharp::BGMManager") &&
                !gameYaml.Contains("Assembly-CSharp::BiomeBGMManager"))
                return false;
        }

        return true;
    }

    [MenuItem("Tools/Setup Title Menu Buttons")]
    public static void RunSetup()
    {
        if (!File.Exists(TitleScenePath))
        {
            Debug.LogError($"[TitleMenuSetup] 씬을 찾을 수 없습니다: {TitleScenePath}");
            return;
        }

        string originalScenePath = SceneManager.GetActiveScene().path;
        Scene titleScene = SceneManager.GetActiveScene();
        if (!titleScene.IsValid() || titleScene.path != TitleScenePath)
        {
            titleScene = EditorSceneManager.OpenScene(TitleScenePath, OpenSceneMode.Single);
        }

        try
        {
            FixWorldSaveManagerGameScene();
            SetupCanvasTitleMenu();

            EditorSceneManager.MarkSceneDirty(titleScene);
            EditorSceneManager.SaveScene(titleScene);

            EnsureGameSceneBgmManager();
            Debug.Log("[TitleMenuSetup] TitleScene 메뉴/설정 UI(SettingsPanelUI) 및 Game 씬 BGMManager 연결 완료.");
        }
        finally
        {
            if (!string.IsNullOrEmpty(originalScenePath) &&
                SceneManager.GetActiveScene().path != originalScenePath &&
                File.Exists(originalScenePath))
            {
                EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);
            }
        }
    }

    private static void FixWorldSaveManagerGameScene()
    {
        WorldSaveManager saveMgr = Object.FindAnyObjectByType<WorldSaveManager>();
        if (saveMgr == null) return;

        SerializedObject so = new SerializedObject(saveMgr);
        so.FindProperty("titleSceneName").stringValue = "TitleScene";
        so.FindProperty("gameSceneName").stringValue = "Game";
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(saveMgr);
    }

    private static void SetupCanvasTitleMenu()
    {
        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("[TitleMenuSetup] TitleScene에서 Canvas를 찾을 수 없습니다.");
            return;
        }

        TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);

        HomeMenuUI homeMenuUI = canvas.GetComponent<HomeMenuUI>();
        if (homeMenuUI != null)
        {
            SerializedObject homeSo = new SerializedObject(homeMenuUI);
            homeSo.FindProperty("playButton").objectReferenceValue = null;
            homeSo.FindProperty("quitButton").objectReferenceValue = null;
            homeSo.ApplyModifiedProperties();
            EditorUtility.SetDirty(homeMenuUI);
        }

        Transform mainMenuTr = canvas.transform.Find("MainMenuPanel");
        if (mainMenuTr == null)
        {
            Debug.LogError("[TitleMenuSetup] Canvas 아래에 MainMenuPanel을 찾을 수 없습니다.");
            return;
        }

        GameObject mainMenuPanel = mainMenuTr.gameObject;
        RectTransform mainRect = mainMenuPanel.GetComponent<RectTransform>();
        mainRect.anchorMin = Vector2.zero;
        mainRect.anchorMax = Vector2.one;
        mainRect.pivot = new Vector2(0.5f, 0.5f);
        mainRect.offsetMin = Vector2.zero;
        mainRect.offsetMax = Vector2.zero;

        Outline mainOutline = mainMenuPanel.GetComponent<Outline>();
        if (mainOutline != null)
        {
            Object.DestroyImmediate(mainOutline);
        }

        Image mainBg = mainMenuPanel.GetComponent<Image>();
        if (mainBg != null)
        {
            mainBg.color = Color.white;
        }

        // 기존 중앙 배치용 텍스트/버튼 정리
        RemoveChildIfExists(mainMenuTr, "GameTitleText");
        RemoveChildIfExists(mainMenuTr, "SubtitleText");
        RemoveChildIfExists(mainMenuTr, "PlayButton");
        RemoveChildIfExists(mainMenuTr, "QuitButton");
        RemoveChildIfExists(mainMenuTr, "ButtonGroup");

        GameObject buttonGroup = new GameObject("ButtonGroup", typeof(RectTransform), typeof(VerticalLayoutGroup));
        buttonGroup.transform.SetParent(mainMenuTr, false);
        buttonGroup.layer = mainMenuPanel.layer;

        RectTransform groupRect = buttonGroup.GetComponent<RectTransform>();
        groupRect.anchorMin = new Vector2(1f, 0f);
        groupRect.anchorMax = new Vector2(1f, 0f);
        groupRect.pivot = new Vector2(0.5f, 0.5f);
        groupRect.anchoredPosition = new Vector2(-260f, 230f);
        groupRect.sizeDelta = new Vector2(360f, 300f);
        groupRect.localScale = Vector3.one;

        VerticalLayoutGroup vlg = buttonGroup.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 14f;
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childControlWidth = false;
        vlg.childControlHeight = false;
        vlg.childForceExpandWidth = false;
        vlg.childForceExpandHeight = false;

        string[] labels = { "새 게임", "이어하기", "설정", "종료" };
        string[] objNames = { "NewGameButton", "ContinueButton", "SettingsButton", "QuitButton" };

        Button[] buttons = new Button[labels.Length];
        Outline[] outlines = new Outline[labels.Length];
        GameObject[] arrows = new GameObject[labels.Length];

        for (int i = 0; i < labels.Length; i++)
        {
            CreateStyledMenuButton(
                buttonGroup.transform,
                objNames[i],
                labels[i],
                fontAsset,
                out buttons[i],
                out outlines[i],
                out arrows[i]
            );
        }

        // SettingsPanel 생성 (설정 버튼 클릭 시 표시)
        GameObject settingsPanel = EnsureSettingsPanel(canvas.transform, fontAsset, out Button closeSettingsBtn);

        // Canvas에 TitleMenuController 부착 및 연결
        TitleMenuController controller = canvas.GetComponent<TitleMenuController>();
        if (controller == null) controller = canvas.gameObject.AddComponent<TitleMenuController>();

        SerializedObject ctrlSo = new SerializedObject(controller);
        SerializedProperty listProp = ctrlSo.FindProperty("menuButtons");
        listProp.ClearArray();
        for (int i = 0; i < labels.Length; i++)
        {
            listProp.InsertArrayElementAtIndex(i);
            SerializedProperty elem = listProp.GetArrayElementAtIndex(i);
            elem.FindPropertyRelative("button").objectReferenceValue = buttons[i];
            elem.FindPropertyRelative("borderOutline").objectReferenceValue = outlines[i];
            elem.FindPropertyRelative("arrowIcon").objectReferenceValue = arrows[i];
        }

        ctrlSo.FindProperty("homeMenuUI").objectReferenceValue = homeMenuUI;
        ctrlSo.FindProperty("settingsPanel").objectReferenceValue = settingsPanel;
        ctrlSo.FindProperty("closeSettingsButton").objectReferenceValue = closeSettingsBtn;
        ctrlSo.ApplyModifiedProperties();

        EditorUtility.SetDirty(controller);
        EditorUtility.SetDirty(mainMenuPanel);
    }

    private static void CreateStyledMenuButton(
        Transform parent,
        string objName,
        string labelText,
        TMP_FontAsset fontAsset,
        out Button button,
        out Outline outline,
        out GameObject arrowObj)
    {
        GameObject btnObj = new GameObject(objName, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
        btnObj.transform.SetParent(parent, false);
        btnObj.layer = parent.gameObject.layer;

        RectTransform rt = btnObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(340f, 62f);
        rt.localScale = Vector3.one;

        Image img = btnObj.GetComponent<Image>();
        img.color = new Color32(25, 30, 56, 245);

        outline = btnObj.GetComponent<Outline>();
        outline.effectDistance = new Vector2(3f, -3f);
        outline.effectColor = new Color32(82, 92, 130, 255);

        button = btnObj.GetComponent<Button>();
        Navigation nav = button.navigation;
        nav.mode = Navigation.Mode.None;
        button.navigation = nav;

        // 버튼 라벨 텍스트
        GameObject textObj = new GameObject("Text (TMP)", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObj.transform.SetParent(btnObj.transform, false);
        textObj.layer = btnObj.layer;
        RectTransform textRt = textObj.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = Vector2.zero;
        textRt.offsetMax = Vector2.zero;

        TMP_Text label = textObj.GetComponent<TMP_Text>();
        if (fontAsset != null) label.font = fontAsset;
        label.text = labelText;
        label.fontSize = 24f;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color32(238, 240, 248, 255);
        label.raycastTarget = false;

        // 좌측 화살표(▶)
        arrowObj = new GameObject("Arrow", typeof(RectTransform), typeof(TextMeshProUGUI));
        arrowObj.transform.SetParent(btnObj.transform, false);
        arrowObj.layer = btnObj.layer;
        RectTransform arrowRt = arrowObj.GetComponent<RectTransform>();
        arrowRt.anchorMin = new Vector2(0.5f, 0.5f);
        arrowRt.anchorMax = new Vector2(0.5f, 0.5f);
        arrowRt.pivot = new Vector2(0.5f, 0.5f);
        arrowRt.anchoredPosition = new Vector2(-135f, 0f);
        arrowRt.sizeDelta = new Vector2(36f, 40f);

        TMP_Text arrowText = arrowObj.GetComponent<TMP_Text>();
        if (fontAsset != null) arrowText.font = fontAsset;
        arrowText.text = "▶";
        arrowText.fontSize = 22f;
        arrowText.alignment = TextAlignmentOptions.Center;
        arrowText.color = new Color32(246, 202, 68, 255);
        arrowText.raycastTarget = false;
    }

    private static void EnsureGameSceneBgmManager()
    {
        if (!File.Exists(GameScenePath)) return;

        Scene gameScene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
        GameObject bgmObj = GameObject.Find("BGMManager");
        if (bgmObj == null)
        {
            foreach (AudioSource src in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (src != null && src.loop)
                {
                    bgmObj = src.gameObject;
                    break;
                }
            }
        }

        if (bgmObj == null)
        {
            Debug.LogWarning("[TitleMenuSetup] Game 씬에서 BGMManager 오브젝트를 찾지 못했습니다.");
            return;
        }

        AudioSource audioSource = bgmObj.GetComponent<AudioSource>();
        if (audioSource == null) audioSource = bgmObj.AddComponent<AudioSource>();

        BGMManager bgmManager = bgmObj.GetComponent<BGMManager>();
        if (bgmManager == null) bgmManager = bgmObj.AddComponent<BGMManager>();

        SerializedObject bgmSo = new SerializedObject(bgmManager);
        bgmSo.FindProperty("bgmSource").objectReferenceValue = audioSource;
        bgmSo.ApplyModifiedProperties();

        EditorUtility.SetDirty(bgmManager);
        EditorSceneManager.MarkSceneDirty(gameScene);
        EditorSceneManager.SaveScene(gameScene);
    }

    private static GameObject EnsureSettingsPanel(Transform canvasTransform, TMP_FontAsset fontAsset, out Button closeButton)
    {
        RemoveChildIfExists(canvasTransform, "SettingsPanel");

        GameObject panel = new GameObject("SettingsPanel", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(SettingsPanelUI));
        panel.transform.SetParent(canvasTransform, false);
        panel.layer = canvasTransform.gameObject.layer;

        RectTransform panelRt = panel.GetComponent<RectTransform>();
        panelRt.anchorMin = new Vector2(0.5f, 0.5f);
        panelRt.anchorMax = new Vector2(0.5f, 0.5f);
        panelRt.pivot = new Vector2(0.5f, 0.5f);
        panelRt.anchoredPosition = Vector2.zero;
        panelRt.sizeDelta = new Vector2(520f, 300f);
        panelRt.localScale = Vector3.one;

        panel.GetComponent<Image>().color = new Color32(22, 26, 46, 248);

        Outline panelOutline = panel.GetComponent<Outline>();
        panelOutline.effectColor = new Color32(246, 202, 68, 255);
        panelOutline.effectDistance = new Vector2(3f, -3f);

        CreateSettingsLabel(
            panel.transform, "TitleText", fontAsset,
            new Vector2(0f, 105f), new Vector2(400f, 44f),
            "설정", 26f, TextAlignmentOptions.Center, new Color32(246, 202, 68, 255)
        );

        CreateSettingsLabel(
            panel.transform, "BGMLabel", fontAsset,
            new Vector2(-165f, 35f), new Vector2(120f, 36f),
            "배경음", 20f, TextAlignmentOptions.Left, new Color32(238, 240, 248, 255)
        );
        Slider bgmSlider = CreateSettingsSlider(panel.transform, "BGMSlider", new Vector2(10f, 35f), new Vector2(210f, 24f));
        TMP_Text bgmValueText = CreateSettingsLabel(
            panel.transform, "BGMValueText", fontAsset,
            new Vector2(165f, 35f), new Vector2(80f, 36f),
            "80%", 18f, TextAlignmentOptions.Right, new Color32(238, 240, 248, 255)
        );

        CreateSettingsLabel(
            panel.transform, "SFXLabel", fontAsset,
            new Vector2(-165f, -25f), new Vector2(120f, 36f),
            "효과음", 20f, TextAlignmentOptions.Left, new Color32(238, 240, 248, 255)
        );
        Slider sfxSlider = CreateSettingsSlider(panel.transform, "SFXSlider", new Vector2(10f, -25f), new Vector2(210f, 24f));
        TMP_Text sfxValueText = CreateSettingsLabel(
            panel.transform, "SFXValueText", fontAsset,
            new Vector2(165f, -25f), new Vector2(80f, 36f),
            "80%", 18f, TextAlignmentOptions.Right, new Color32(238, 240, 248, 255)
        );

        GameObject closeObj = new GameObject("CloseButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
        closeObj.transform.SetParent(panel.transform, false);
        closeObj.layer = panel.layer;

        RectTransform closeRt = closeObj.GetComponent<RectTransform>();
        closeRt.anchorMin = new Vector2(0.5f, 0.5f);
        closeRt.anchorMax = new Vector2(0.5f, 0.5f);
        closeRt.pivot = new Vector2(0.5f, 0.5f);
        closeRt.anchoredPosition = new Vector2(0f, -100f);
        closeRt.sizeDelta = new Vector2(160f, 46f);
        closeObj.GetComponent<Image>().color = new Color32(36, 42, 74, 255);

        Outline closeOutline = closeObj.GetComponent<Outline>();
        closeOutline.effectColor = new Color32(246, 202, 68, 255);
        closeOutline.effectDistance = new Vector2(2f, -2f);

        closeButton = closeObj.GetComponent<Button>();
        Navigation closeNav = closeButton.navigation;
        closeNav.mode = Navigation.Mode.None;
        closeButton.navigation = closeNav;

        GameObject closeTxtObj = new GameObject("Text (TMP)", typeof(RectTransform), typeof(TextMeshProUGUI));
        closeTxtObj.transform.SetParent(closeObj.transform, false);
        closeTxtObj.layer = closeObj.layer;
        RectTransform closeTxtRt = closeTxtObj.GetComponent<RectTransform>();
        closeTxtRt.anchorMin = Vector2.zero;
        closeTxtRt.anchorMax = Vector2.one;
        closeTxtRt.offsetMin = Vector2.zero;
        closeTxtRt.offsetMax = Vector2.zero;

        TMP_Text closeTxt = closeTxtObj.GetComponent<TMP_Text>();
        if (fontAsset != null) closeTxt.font = fontAsset;
        closeTxt.text = "닫기";
        closeTxt.fontSize = 20f;
        closeTxt.alignment = TextAlignmentOptions.Center;
        closeTxt.color = new Color32(238, 240, 248, 255);
        closeTxt.raycastTarget = false;

        AudioSource titleBgmSource = FindTitleBgmSource(panel.transform);

        AudioSource previewSource = panel.AddComponent<AudioSource>();
        previewSource.playOnAwake = false;
        previewSource.loop = false;
        previewSource.spatialBlend = 0f;
        AudioClip previewClip = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxPreviewClipPath);

        SettingsPanelUI settingsUi = panel.GetComponent<SettingsPanelUI>();
        SerializedObject settingsSo = new SerializedObject(settingsUi);
        settingsSo.FindProperty("bgmSlider").objectReferenceValue = bgmSlider;
        settingsSo.FindProperty("sfxSlider").objectReferenceValue = sfxSlider;
        settingsSo.FindProperty("bgmValueText").objectReferenceValue = bgmValueText;
        settingsSo.FindProperty("sfxValueText").objectReferenceValue = sfxValueText;
        settingsSo.FindProperty("closeButton").objectReferenceValue = closeButton;
        settingsSo.FindProperty("titleBgmSource").objectReferenceValue = titleBgmSource;
        settingsSo.FindProperty("sfxPreviewSource").objectReferenceValue = previewSource;
        settingsSo.FindProperty("sfxPreviewClip").objectReferenceValue = previewClip;
        settingsSo.ApplyModifiedProperties();

        EditorUtility.SetDirty(settingsUi);
        panel.SetActive(false);
        return panel;
    }

    private static AudioSource FindTitleBgmSource(Transform excludedRoot)
    {
        AudioSource fallback = null;
        foreach (AudioSource src in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (src == null) continue;
            if (excludedRoot != null && src.transform.IsChildOf(excludedRoot)) continue;

            if (src.name.IndexOf("TitleBGM", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                src.name.IndexOf("BGM", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                src.loop)
                return src;

            if (fallback == null && src.clip != null)
                fallback = src;
        }

        return fallback;
    }

    private static TMP_Text CreateSettingsLabel(
        Transform parent,
        string objName,
        TMP_FontAsset fontAsset,
        Vector2 anchoredPos,
        Vector2 sizeDelta,
        string content,
        float fontSize,
        TextAlignmentOptions alignment,
        Color color)
    {
        GameObject obj = new GameObject(objName, typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        obj.layer = parent.gameObject.layer;

        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;

        TMP_Text text = obj.GetComponent<TMP_Text>();
        if (fontAsset != null) text.font = fontAsset;
        text.text = content;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = color;
        text.raycastTarget = false;
        return text;
    }

    private static Slider CreateSettingsSlider(Transform parent, string objName, Vector2 anchoredPos, Vector2 sizeDelta)
    {
        GameObject sliderObj = new GameObject(objName, typeof(RectTransform), typeof(Slider));
        sliderObj.transform.SetParent(parent, false);
        sliderObj.layer = parent.gameObject.layer;

        RectTransform rt = sliderObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;

        GameObject bgObj = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bgObj.transform.SetParent(sliderObj.transform, false);
        bgObj.layer = sliderObj.layer;
        RectTransform bgRt = bgObj.GetComponent<RectTransform>();
        bgRt.anchorMin = new Vector2(0f, 0.25f);
        bgRt.anchorMax = new Vector2(1f, 0.75f);
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        bgObj.GetComponent<Image>().color = new Color32(18, 21, 38, 255);

        GameObject fillAreaObj = new GameObject("Fill Area", typeof(RectTransform));
        fillAreaObj.transform.SetParent(sliderObj.transform, false);
        fillAreaObj.layer = sliderObj.layer;
        RectTransform fillAreaRt = fillAreaObj.GetComponent<RectTransform>();
        fillAreaRt.anchorMin = new Vector2(0f, 0.25f);
        fillAreaRt.anchorMax = new Vector2(1f, 0.75f);
        fillAreaRt.offsetMin = Vector2.zero;
        fillAreaRt.offsetMax = Vector2.zero;

        GameObject fillObj = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillObj.transform.SetParent(fillAreaObj.transform, false);
        fillObj.layer = sliderObj.layer;
        RectTransform fillRt = fillObj.GetComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = new Vector2(0f, 1f);
        fillRt.sizeDelta = Vector2.zero;
        fillObj.GetComponent<Image>().color = new Color32(246, 202, 68, 255);

        GameObject handleAreaObj = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleAreaObj.transform.SetParent(sliderObj.transform, false);
        handleAreaObj.layer = sliderObj.layer;
        RectTransform handleAreaRt = handleAreaObj.GetComponent<RectTransform>();
        handleAreaRt.anchorMin = Vector2.zero;
        handleAreaRt.anchorMax = Vector2.one;
        handleAreaRt.offsetMin = new Vector2(8f, 0f);
        handleAreaRt.offsetMax = new Vector2(-8f, 0f);

        GameObject handleObj = new GameObject("Handle", typeof(RectTransform), typeof(Image), typeof(Outline));
        handleObj.transform.SetParent(handleAreaObj.transform, false);
        handleObj.layer = sliderObj.layer;
        RectTransform handleRt = handleObj.GetComponent<RectTransform>();
        handleRt.anchorMin = Vector2.zero;
        handleRt.anchorMax = new Vector2(0f, 1f);
        handleRt.sizeDelta = new Vector2(16f, 0f);
        Image handleImg = handleObj.GetComponent<Image>();
        handleImg.color = new Color32(255, 244, 200, 255);
        Outline handleOutline = handleObj.GetComponent<Outline>();
        handleOutline.effectColor = new Color32(18, 21, 38, 255);
        handleOutline.effectDistance = new Vector2(1f, -1f);

        Slider slider = sliderObj.GetComponent<Slider>();
        slider.fillRect = fillRt;
        slider.handleRect = handleRt;
        slider.targetGraphic = handleImg;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        slider.SetValueWithoutNotify(0.8f);

        Navigation nav = slider.navigation;
        nav.mode = Navigation.Mode.None;
        slider.navigation = nav;

        return slider;
    }

    private static void RemoveChildIfExists(Transform parent, string childName)
    {
        Transform child = parent.Find(childName);
        if (child != null)
        {
            Object.DestroyImmediate(child.gameObject);
        }
    }
}
