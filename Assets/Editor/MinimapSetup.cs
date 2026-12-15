using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

public static class MinimapSetup
{
    private const string GameScenePath = "Assets/Scenes/Game.unity";
    private const string FontAssetPath = "Assets/Fonts/DungGeunMo SDF.asset";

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
        if (!File.Exists(GameScenePath)) return true;

        string gameYaml = File.ReadAllText(GameScenePath);
        return gameYaml.Contains("Assembly-CSharp::MinimapController") &&
               gameYaml.Contains("MinimapFrame") &&
               gameYaml.Contains("CornerMinimapImage") &&
               gameYaml.Contains("FullMapPanel") &&
               gameYaml.Contains("FullMapImage");
    }

    [MenuItem("Tools/Setup Game Minimap UI")]
    public static void RunSetup()
    {
        if (!File.Exists(GameScenePath))
        {
            Debug.LogError($"[MinimapSetup] 씬을 찾을 수 없습니다: {GameScenePath}");
            return;
        }

        string originalScenePath = SceneManager.GetActiveScene().path;
        Scene gameScene = SceneManager.GetActiveScene();
        if (!gameScene.IsValid() || gameScene.path != GameScenePath)
        {
            gameScene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
        }

        try
        {
            SetupMinimapInGameScene();

            EditorSceneManager.MarkSceneDirty(gameScene);
            EditorSceneManager.SaveScene(gameScene);
            Debug.Log("[MinimapSetup] Game 씬 실시간 미니맵(MinimapFrame), 전체 지도(FullMapPanel) 및 MinimapController 연결 완료.");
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

    private static void SetupMinimapInGameScene()
    {
        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("[MinimapSetup] Game 씬에서 Canvas를 찾을 수 없습니다.");
            return;
        }

        TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);

        Transform playerTr = FindPlayerTransform();
        EnsureTilemapLayers(out Tilemap groundTilemap, out Tilemap wallTilemap);

        RemoveChildIfExists(canvas.transform, "MinimapFrame");
        RemoveChildIfExists(canvas.transform, "FullMapPanel");

        // 1) 우측 상단 MinimapFrame (190 x 215)
        GameObject minimapFrame = new GameObject("MinimapFrame", typeof(RectTransform), typeof(Image), typeof(Outline));
        minimapFrame.transform.SetParent(canvas.transform, false);
        minimapFrame.layer = canvas.gameObject.layer;

        RectTransform frameRt = minimapFrame.GetComponent<RectTransform>();
        frameRt.anchorMin = new Vector2(1f, 1f);
        frameRt.anchorMax = new Vector2(1f, 1f);
        frameRt.pivot = new Vector2(0.5f, 0.5f);
        frameRt.anchoredPosition = new Vector2(-115f, -115f);
        frameRt.sizeDelta = new Vector2(190f, 215f);
        frameRt.localScale = Vector3.one;

        minimapFrame.GetComponent<Image>().color = new Color32(20, 22, 32, 235);

        Outline frameOutline = minimapFrame.GetComponent<Outline>();
        frameOutline.effectColor = new Color32(150, 118, 62, 255);
        frameOutline.effectDistance = new Vector2(2f, -2f);

        RawImage cornerMinimapImage = CreateRawImage(
            minimapFrame.transform, "CornerMinimapImage",
            new Vector2(0f, 12f), new Vector2(174f, 174f)
        );

        TMP_Text coordText = CreateTmpText(
            minimapFrame.transform, "CoordText", fontAsset,
            new Vector2(-25f, -88f), new Vector2(120f, 24f),
            "X: 0  Y: 0", 13f, TextAlignmentOptions.Left, new Color32(200, 208, 220, 255)
        );

        Button openFullMapButton = CreateButton(
            minimapFrame.transform, "OpenFullMapButton", fontAsset,
            new Vector2(62f, -88f), new Vector2(48f, 22f),
            new Color32(36, 42, 66, 255), new Color32(150, 118, 62, 255), new Vector2(1f, -1f),
            "지도[M]", 11f, new Color32(246, 202, 68, 255)
        );

        // 2) 중앙 FullMapPanel (540 x 580, 기본 비활성화)
        GameObject fullMapPanel = new GameObject("FullMapPanel", typeof(RectTransform), typeof(Image), typeof(Outline));
        fullMapPanel.transform.SetParent(canvas.transform, false);
        fullMapPanel.layer = canvas.gameObject.layer;

        RectTransform fullRt = fullMapPanel.GetComponent<RectTransform>();
        fullRt.anchorMin = new Vector2(0.5f, 0.5f);
        fullRt.anchorMax = new Vector2(0.5f, 0.5f);
        fullRt.pivot = new Vector2(0.5f, 0.5f);
        fullRt.anchoredPosition = Vector2.zero;
        fullRt.sizeDelta = new Vector2(540f, 580f);
        fullRt.localScale = Vector3.one;

        fullMapPanel.GetComponent<Image>().color = new Color32(18, 20, 28, 248);

        Outline fullOutline = fullMapPanel.GetComponent<Outline>();
        fullOutline.effectColor = new Color32(246, 202, 68, 255);
        fullOutline.effectDistance = new Vector2(2f, -2f);

        CreateTmpText(
            fullMapPanel.transform, "FullMapTitle", fontAsset,
            new Vector2(0f, 264f), new Vector2(460f, 32f),
            "탐사 지도 (마우스 휠: 확대/축소)", 18f, TextAlignmentOptions.Center, new Color32(246, 202, 68, 255)
        );

        RawImage fullMapImage = CreateRawImage(
            fullMapPanel.transform, "FullMapImage",
            new Vector2(0f, 4f), new Vector2(480f, 480f)
        );

        Button zoomInButton = CreateButton(
            fullMapPanel.transform, "ZoomInButton", fontAsset,
            new Vector2(-190f, -262f), new Vector2(44f, 34f),
            new Color32(36, 42, 74, 255), new Color32(246, 202, 68, 255), new Vector2(2f, -2f),
            "+", 20f, new Color32(238, 240, 248, 255)
        );

        Button zoomOutButton = CreateButton(
            fullMapPanel.transform, "ZoomOutButton", fontAsset,
            new Vector2(-136f, -262f), new Vector2(44f, 34f),
            new Color32(36, 42, 74, 255), new Color32(246, 202, 68, 255), new Vector2(2f, -2f),
            "-", 20f, new Color32(238, 240, 248, 255)
        );

        Button closeFullMapButton = CreateButton(
            fullMapPanel.transform, "CloseFullMapButton", fontAsset,
            new Vector2(155f, -262f), new Vector2(150f, 34f),
            new Color32(36, 42, 74, 255), new Color32(246, 202, 68, 255), new Vector2(2f, -2f),
            "닫기 [M]", 15f, new Color32(238, 240, 248, 255)
        );

        // 일시정지/엔딩 패널 아래에 배치
        Transform pauseTr = canvas.transform.Find("PausePanel");
        if (pauseTr != null)
        {
            fullMapPanel.transform.SetSiblingIndex(pauseTr.GetSiblingIndex());
        }

        fullMapPanel.SetActive(false);

        // 3) Canvas에 MinimapController 부착 및 참조 연결
        MinimapController minimap = canvas.GetComponent<MinimapController>();
        if (minimap == null) minimap = canvas.gameObject.AddComponent<MinimapController>();

        SerializedObject so = new SerializedObject(minimap);
        so.FindProperty("player").objectReferenceValue = playerTr;
        so.FindProperty("wallTilemap").objectReferenceValue = wallTilemap;
        so.FindProperty("groundTilemap").objectReferenceValue = groundTilemap;
        so.FindProperty("cornerMinimapImage").objectReferenceValue = cornerMinimapImage;
        so.FindProperty("coordText").objectReferenceValue = coordText;
        so.FindProperty("openFullMapButton").objectReferenceValue = openFullMapButton;
        so.FindProperty("fullMapPanel").objectReferenceValue = fullMapPanel;
        so.FindProperty("fullMapImage").objectReferenceValue = fullMapImage;
        so.FindProperty("closeFullMapButton").objectReferenceValue = closeFullMapButton;
        so.FindProperty("zoomInButton").objectReferenceValue = zoomInButton;
        so.FindProperty("zoomOutButton").objectReferenceValue = zoomOutButton;
        so.ApplyModifiedProperties();

        EditorUtility.SetDirty(minimap);
        EditorUtility.SetDirty(canvas.gameObject);
    }

    private static Transform FindPlayerTransform()
    {
        GameObject byTag = GameObject.FindGameObjectWithTag("Player");
        if (byTag != null) return byTag.transform;

        GameObject byName = GameObject.Find("Player");
        return byName != null ? byName.transform : null;
    }

    private static void EnsureTilemapLayers(out Tilemap groundTilemap, out Tilemap wallTilemap)
    {
        Transform gridParent = null;
        ChunkManager cm = Object.FindAnyObjectByType<ChunkManager>();
        if (cm != null)
        {
            SerializedObject cmSo = new SerializedObject(cm);
            gridParent = cmSo.FindProperty("gridParent").objectReferenceValue as Transform;
            if (gridParent == null) gridParent = cm.transform;
        }
        else
        {
            GameObject gridObj = GameObject.Find("Grid");
            if (gridObj != null) gridParent = gridObj.transform;
        }

        if (gridParent == null)
        {
            groundTilemap = null;
            wallTilemap = null;
            return;
        }

        groundTilemap = GetOrCreateLayer(gridParent, "GroundTilemap", 0, 0.5f);
        wallTilemap = GetOrCreateLayer(gridParent, "WallTopTilemap", 5, 0.95f);
    }

    private static Tilemap GetOrCreateLayer(Transform parent, string layerName, int sortingOrder, float anchorY)
    {
        Transform tr = parent.Find(layerName);
        GameObject go = tr != null ? tr.gameObject : new GameObject(layerName);
        if (tr == null) go.transform.SetParent(parent, false);
        go.transform.localPosition = Vector3.zero;

        Tilemap tm = go.GetComponent<Tilemap>();
        if (tm == null) tm = go.AddComponent<Tilemap>();
        tm.tileAnchor = new Vector3(0.5f, anchorY, 0f);

        TilemapRenderer tmr = go.GetComponent<TilemapRenderer>();
        if (tmr == null) tmr = go.AddComponent<TilemapRenderer>();
        tmr.sortingOrder = sortingOrder;
        tmr.mode = sortingOrder == 5 ? TilemapRenderer.Mode.Individual : TilemapRenderer.Mode.Chunk;

        return tm;
    }

    private static RawImage CreateRawImage(Transform parent, string objName, Vector2 anchoredPos, Vector2 sizeDelta)
    {
        GameObject obj = new GameObject(objName, typeof(RectTransform), typeof(RawImage));
        obj.transform.SetParent(parent, false);
        obj.layer = parent.gameObject.layer;

        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;

        RawImage raw = obj.GetComponent<RawImage>();
        raw.color = Color.white;
        raw.raycastTarget = false;
        return raw;
    }

    private static TMP_Text CreateTmpText(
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

    private static Button CreateButton(
        Transform parent,
        string objName,
        TMP_FontAsset fontAsset,
        Vector2 anchoredPos,
        Vector2 sizeDelta,
        Color bgColor,
        Color outlineColor,
        Vector2 outlineDistance,
        string labelText,
        float fontSize,
        Color textColor)
    {
        GameObject btnObj = new GameObject(objName, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
        btnObj.transform.SetParent(parent, false);
        btnObj.layer = parent.gameObject.layer;

        RectTransform rt = btnObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;

        btnObj.GetComponent<Image>().color = bgColor;

        Outline outline = btnObj.GetComponent<Outline>();
        outline.effectColor = outlineColor;
        outline.effectDistance = outlineDistance;

        Button btn = btnObj.GetComponent<Button>();
        Navigation nav = btn.navigation;
        nav.mode = Navigation.Mode.None;
        btn.navigation = nav;

        GameObject txtObj = new GameObject("Text (TMP)", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtObj.transform.SetParent(btnObj.transform, false);
        txtObj.layer = btnObj.layer;
        RectTransform txtRt = txtObj.GetComponent<RectTransform>();
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = Vector2.zero;
        txtRt.offsetMax = Vector2.zero;

        TMP_Text tmp = txtObj.GetComponent<TMP_Text>();
        if (fontAsset != null) tmp.font = fontAsset;
        tmp.text = labelText;
        tmp.fontSize = fontSize;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = textColor;
        tmp.raycastTarget = false;

        return btn;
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
