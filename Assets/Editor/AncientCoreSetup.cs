using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class AncientCoreSetup
{
    private const string ScenePath = "Assets/Scenes/Game.unity";
    private const string SocketRowPrefabPath = "Assets/Prefabs/UI/SocketRow.prefab";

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
        GameObject prefabRoot = AssetDatabase.LoadAssetAtPath<GameObject>(SocketRowPrefabPath);
        if (prefabRoot == null) return false;
        RectTransform prefabRect = prefabRoot.GetComponent<RectTransform>();
        if (prefabRect == null ||
            !Mathf.Approximately(prefabRect.sizeDelta.x, 294f) ||
            !Mathf.Approximately(prefabRect.sizeDelta.y, 40f) ||
            prefabRoot.GetComponent<HorizontalLayoutGroup>() != null)
        {
            return false;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (!activeScene.IsValid() || activeScene.path != ScenePath)
            return false;

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null) return false;

        Transform corePanel = canvas.transform.Find("AncientCorePanel");
        if (corePanel == null) return false;

        RectTransform panelRect = corePanel.GetComponent<RectTransform>();
        if (!Mathf.Approximately(panelRect.sizeDelta.x, 640f) ||
            !Mathf.Approximately(panelRect.sizeDelta.y, 360f) ||
            !Mathf.Approximately(panelRect.anchoredPosition.y, -35f) ||
            corePanel.GetComponent<Outline>() == null)
        {
            return false;
        }

        Transform listParent = corePanel.Find("SocketListParent");
        if (listParent == null || listParent.GetComponent<GridLayoutGroup>() == null)
            return false;

        return true;
    }

    [MenuItem("Tools/Setup Ancient Core UI & Layout")]
    public static void RunSetup()
    {
        ConfigureSocketRowPrefab();
        ConfigureScene();
        Debug.Log("[AncientCoreSetup] AncientCorePanel, SocketListParent 및 SocketRow 프리팹 레이아웃 구성을 완료했습니다.");
    }

    private static void ConfigureSocketRowPrefab()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(SocketRowPrefabPath);
        if (root == null)
        {
            Debug.LogError($"[AncientCoreSetup] 프리팹을 찾을 수 없습니다: {SocketRowPrefabPath}");
            return;
        }

        try
        {
            HorizontalLayoutGroup oldHlg = root.GetComponent<HorizontalLayoutGroup>();
            if (oldHlg != null)
            {
                Object.DestroyImmediate(oldHlg, true);
            }

            RectTransform rootRect = root.GetComponent<RectTransform>();
            SetCenteredRect(rootRect, Vector2.zero, new Vector2(294f, 40f));

            Image rootImg = root.GetComponent<Image>();
            if (rootImg != null)
            {
                rootImg.color = new Color32(36, 39, 48, 255);
            }

            Transform iconTr = root.transform.Find("Icon");
            if (iconTr != null)
            {
                SetCenteredRect(iconTr.GetComponent<RectTransform>(), new Vector2(-122f, 0f), new Vector2(28f, 28f));
                Image img = iconTr.GetComponent<Image>();
                if (img != null)
                {
                    img.preserveAspect = true;
                    img.raycastTarget = false;
                }
            }

            Transform labelTr = root.transform.Find("LabelText");
            if (labelTr != null)
            {
                SetCenteredRect(labelTr.GetComponent<RectTransform>(), new Vector2(-48f, 0f), new Vector2(105f, 32f));
                TMP_Text txt = labelTr.GetComponent<TMP_Text>();
                if (txt != null)
                {
                    txt.fontSize = 15f;
                    txt.alignment = TextAlignmentOptions.MidlineLeft;
                    txt.textWrappingMode = TextWrappingModes.NoWrap;
                    txt.color = new Color32(235, 230, 218, 255);
                    txt.raycastTarget = false;
                }
            }

            Transform statusTr = root.transform.Find("StatusText");
            if (statusTr != null)
            {
                SetCenteredRect(statusTr.GetComponent<RectTransform>(), new Vector2(40f, 0f), new Vector2(60f, 32f));
                TMP_Text txt = statusTr.GetComponent<TMP_Text>();
                if (txt != null)
                {
                    txt.fontSize = 14f;
                    txt.alignment = TextAlignmentOptions.MidlineRight;
                    txt.textWrappingMode = TextWrappingModes.NoWrap;
                    txt.raycastTarget = false;
                }
            }

            Transform btnTr = root.transform.Find("DepositButton");
            if (btnTr != null)
            {
                SetCenteredRect(btnTr.GetComponent<RectTransform>(), new Vector2(108f, 0f), new Vector2(58f, 28f));
                Image btnImg = btnTr.GetComponent<Image>();
                if (btnImg != null)
                {
                    btnImg.color = new Color32(68, 58, 40, 255);
                }

                TMP_Text btnText = btnTr.GetComponentInChildren<TMP_Text>(true);
                if (btnText != null)
                {
                    btnText.fontSize = 14f;
                    btnText.alignment = TextAlignmentOptions.Center;
                    btnText.color = new Color32(245, 215, 130, 255);
                    if (string.IsNullOrWhiteSpace(btnText.text)) btnText.text = "투입";
                }
            }

            PrefabUtility.SaveAsPrefabAsset(root, SocketRowPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void ConfigureScene()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || scene.path != ScenePath)
        {
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas != null)
        {
            ConfigureAncientCorePanel(canvas);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void ConfigureAncientCorePanel(Canvas canvas)
    {
        Transform panelTr = canvas.transform.Find("AncientCorePanel");
        if (panelTr == null)
        {
            Debug.LogError("[AncientCoreSetup] Canvas 아래에 AncientCorePanel을 찾을 수 없습니다.");
            return;
        }

        GameObject panel = panelTr.gameObject;
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        SetCenteredRect(panelRect, new Vector2(0f, -35f), new Vector2(640f, 360f));

        Image panelImage = panel.GetComponent<Image>();
        if (panelImage != null)
        {
            panelImage.color = new Color32(22, 24, 30, 245);
        }

        Outline outline = panel.GetComponent<Outline>();
        if (outline == null) outline = panel.AddComponent<Outline>();
        outline.effectColor = new Color32(150, 118, 62, 255);
        outline.effectDistance = new Vector2(2f, -2f);

        Transform titleTr = panelTr.Find("TitleText");
        if (titleTr != null)
        {
            SetCenteredRect(titleTr.GetComponent<RectTransform>(), new Vector2(-145f, 148f), new Vector2(300f, 36f));
            TMP_Text txt = titleTr.GetComponent<TMP_Text>();
            if (txt != null)
            {
                txt.fontSize = 22f;
                txt.alignment = TextAlignmentOptions.MidlineLeft;
                txt.textWrappingMode = TextWrappingModes.NoWrap;
                txt.color = new Color32(245, 205, 110, 255);
            }
        }

        Transform progressTr = panelTr.Find("ProgressText");
        if (progressTr != null)
        {
            SetCenteredRect(progressTr.GetComponent<RectTransform>(), new Vector2(155f, 148f), new Vector2(270f, 36f));
            TMP_Text txt = progressTr.GetComponent<TMP_Text>();
            if (txt != null)
            {
                txt.fontSize = 18f;
                txt.alignment = TextAlignmentOptions.MidlineRight;
                txt.textWrappingMode = TextWrappingModes.NoWrap;
                txt.color = new Color32(185, 215, 245, 255);
            }
        }

        Transform depositAllTr = panelTr.Find("DepositAllButton");
        if (depositAllTr != null)
        {
            SetCenteredRect(depositAllTr.GetComponent<RectTransform>(), new Vector2(-85f, -145f), new Vector2(150f, 36f));
            Image img = depositAllTr.GetComponent<Image>();
            if (img != null) img.color = new Color32(88, 68, 34, 255);

            TMP_Text txt = depositAllTr.GetComponentInChildren<TMP_Text>(true);
            if (txt != null)
            {
                txt.color = new Color32(255, 230, 150, 255);
                txt.alignment = TextAlignmentOptions.Center;
            }
        }

        Transform closeTr = panelTr.Find("CloseButton");
        if (closeTr != null)
        {
            SetCenteredRect(closeTr.GetComponent<RectTransform>(), new Vector2(85f, -145f), new Vector2(150f, 36f));
            Image img = closeTr.GetComponent<Image>();
            if (img != null) img.color = new Color32(45, 48, 58, 255);

            TMP_Text txt = closeTr.GetComponentInChildren<TMP_Text>(true);
            if (txt != null)
            {
                txt.color = new Color32(220, 220, 225, 255);
                txt.alignment = TextAlignmentOptions.Center;
            }
        }

        Transform listTr = panelTr.Find("SocketListParent");
        if (listTr != null)
        {
            SetCenteredRect(listTr.GetComponent<RectTransform>(), new Vector2(0f, 6f), new Vector2(600f, 230f));

            VerticalLayoutGroup oldVlg = listTr.GetComponent<VerticalLayoutGroup>();
            if (oldVlg != null)
            {
                Object.DestroyImmediate(oldVlg);
            }

            GridLayoutGroup grid = listTr.GetComponent<GridLayoutGroup>();
            if (grid == null) grid = listTr.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(294f, 40f);
            grid.spacing = new Vector2(12f, 6f);
            grid.childAlignment = TextAnchor.MiddleCenter;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;

            EditorUtility.SetDirty(listTr.gameObject);
        }

        EditorUtility.SetDirty(panel);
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
}
