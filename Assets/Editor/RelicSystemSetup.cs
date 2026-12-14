using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class RelicSystemSetup
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";
    private const string RelicSpriteFolder = "Assets/Sprite/Relics";
    private const string RelicItemFolder = "Assets/Data/Items";
    private const string ChestPrefabPath = "Assets/Prefab/ChestPrefab.prefab";
    private const string TorchItemPath = "Assets/Item/기타/Item_Torch.asset";

    private struct RelicSpec
    {
        public string SpriteFile;
        public string AssetName;
        public string DisplayName;
        public float VisionBonus;
        public float MiningSpeedBonus;
        public float MoveSpeedBonus;
        public string Description;

        public RelicSpec(
            string spriteFile,
            string assetName,
            string displayName,
            float visionBonus,
            float miningSpeedBonus,
            float moveSpeedBonus,
            string description)
        {
            SpriteFile = spriteFile;
            AssetName = assetName;
            DisplayName = displayName;
            VisionBonus = visionBonus;
            MiningSpeedBonus = miningSpeedBonus;
            MoveSpeedBonus = moveSpeedBonus;
            Description = description;
        }
    }

    private struct IngotTierSpec
    {
        public string AssetPath;
        public float MinDistance;
        public float MaxDistance;

        public IngotTierSpec(string assetPath, float minDistance, float maxDistance)
        {
            AssetPath = assetPath;
            MinDistance = minDistance;
            MaxDistance = maxDistance;
        }
    }

    private static readonly RelicSpec[] RelicSpecs =
    {
        new RelicSpec(
            "07_lantern.png",
            "Item_Relic_Lantern",
            "랜턴",
            4.5f, 0f, 0f,
            "어두운 심연을 환하게 밝히는 고대 황동 랜턴."
        ),
        new RelicSpec(
            "06_spellbook.png",
            "Item_Relic_TornTome",
            "찢어진 고서",
            1.8f, 0f, 0f,
            "희미한 빛의 주문이 적힌 낡은 양피지 고서."
        ),
        new RelicSpec(
            "02_necklace.png",
            "Item_Relic_Pendant",
            "팬던트",
            -1.6f, 0.60f, 0f,
            "시야를 좁히는 대신 채광 본능을 극한으로 끌어올리는 부적."
        ),
        new RelicSpec(
            "03_statue.png",
            "Item_Relic_Statue",
            "석상",
            0f, 0f, 0.22f,
            "발걸음을 가볍게 만들어주는 작은 돌조각상."
        ),
        new RelicSpec(
            "04_crown.png",
            "Item_Relic_Crown",
            "왕관",
            0f, 0.25f, 0f,
            "고대 광부 왕이 쓰던 금관. 곡괭이질이 한결 빨라진다."
        ),
        new RelicSpec(
            "05_crystal_ball.png",
            "Item_Relic_Orb",
            "보주",
            0f, 0f, 0.45f,
            "바람의 기운이 응축된 신비한 수정 보주."
        ),
    };

    private static readonly IngotTierSpec[] IngotSpecs =
    {
        new IngotTierSpec("Assets/Item/광석/Item_CopperIngot.asset",    0f,   45f),
        new IngotTierSpec("Assets/Item/광석/Item_IronIngot.asset",      20f,  75f),
        new IngotTierSpec("Assets/Item/광석/Item_PearlIngot.asset",     24f,  110f),
        new IngotTierSpec("Assets/Item/광석/Item_MoonstoneIngot.asset", 34f,  150f),
        new IngotTierSpec("Assets/Item/광석/Item_TopazIngot.asset",     45f,  190f),
        new IngotTierSpec("Assets/Item/광석/Item_GoldIngot.asset",      50f,  120f),
        new IngotTierSpec("Assets/Item/광석/Item_EmeraldIngot.asset",   57f,  230f),
        new IngotTierSpec("Assets/Item/광석/Item_SapphireIngot.asset",  70f,  290f),
        new IngotTierSpec("Assets/Item/광석/Item_RubyIngot.asset",      84f,  355f),
        new IngotTierSpec("Assets/Item/광석/Item_DiamondIngot.asset",   100f, 0f),
    };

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
        foreach (RelicSpec spec in RelicSpecs)
        {
            if (AssetDatabase.LoadAssetAtPath<ItemData>($"{RelicItemFolder}/{spec.AssetName}.asset") == null)
                return false;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        if (!activeScene.IsValid() || activeScene.path != ScenePath)
            return false;

        PlayerMovement player = Object.FindAnyObjectByType<PlayerMovement>();
        if (player == null || player.GetComponent<PlayerEquipmentStats>() == null)
            return false;

        ChunkManager cm = Object.FindAnyObjectByType<ChunkManager>();
        if (cm == null || cm.GetComponent<WorldBiomeGenerator>() == null)
            return false;

        SerializedObject cmSo = new SerializedObject(cm);
        SerializedProperty relicPoolProp = cmSo.FindProperty("relicPool");
        SerializedProperty chestProp = cmSo.FindProperty("chestPrefab");
        if (relicPoolProp == null || relicPoolProp.arraySize < RelicSpecs.Length || chestProp == null || chestProp.objectReferenceValue == null)
            return false;

        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null) return false;
        Transform backPanel = canvas.transform.Find("BackPanel");
        if (backPanel == null || backPanel.Find("AccessoryPanel/AccessorySlot_2") == null)
            return false;

        return true;
    }

    [MenuItem("Tools/Setup Relic & Accessory System")]
    public static void RunSetup()
    {
        EnsureFolder(RelicItemFolder);

        List<ItemData> createdRelics = new List<ItemData>(RelicSpecs.Length);
        foreach (RelicSpec spec in RelicSpecs)
        {
            string spritePath = $"{RelicSpriteFolder}/{spec.SpriteFile}";
            ConfigureRelicTextureImporter(spritePath);

            Sprite sprite = LoadFirstSprite(spritePath);
            if (sprite == null)
            {
                Debug.LogError($"[RelicSystemSetup] 스프라이트 로드 실패: {spritePath}");
                continue;
            }

            ItemData item = CreateOrUpdateAsset<ItemData>($"{RelicItemFolder}/{spec.AssetName}.asset", data =>
            {
                data.itemName = spec.DisplayName;
                data.icon = sprite;
                data.description = spec.Description;
                data.itemType = ItemType.Accessory;
                data.isStackable = false;
                data.maxStack = 1;
                data.miningPower = 0;
                data.mineInterval = 0f;
                data.hammerAreaType = HammerAreaType.None;
                data.visionBonus = spec.VisionBonus;
                data.miningSpeedBonus = spec.MiningSpeedBonus;
                data.moveSpeedBonus = spec.MoveSpeedBonus;
                data.placeablePrefab = null;
            });

            createdRelics.Add(item);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        UpdateSampleScene(createdRelics);
        Debug.Log("[RelicSystemSetup] 고대 유물 6종, 장신구 3슬롯 UI, 월드 유물 방/상자 생성 설정 완료.");
    }

    private static void ConfigureRelicTextureImporter(string assetPath)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError($"[RelicSystemSetup] TextureImporter를 찾을 수 없습니다: {assetPath}");
            return;
        }

        bool changed = false;
        if (importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            changed = true;
        }
        if (!Mathf.Approximately(importer.spritePixelsPerUnit, 64f))
        {
            importer.spritePixelsPerUnit = 64f;
            changed = true;
        }
        if (importer.filterMode != FilterMode.Point)
        {
            importer.filterMode = FilterMode.Point;
            changed = true;
        }
        if (importer.textureCompression != TextureImporterCompression.Uncompressed)
        {
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            changed = true;
        }

        TextureImporterPlatformSettings standalone = importer.GetPlatformTextureSettings("Standalone");
        if (standalone.overridden || standalone.textureCompression != TextureImporterCompression.Uncompressed)
        {
            standalone.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SetPlatformTextureSettings(standalone);
            changed = true;
        }

        if (changed)
        {
            EditorUtility.SetDirty(importer);
            importer.SaveAndReimport();
        }
    }

    private static Sprite LoadFirstSprite(string assetPath)
    {
        return AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().FirstOrDefault();
    }

    private static T CreateOrUpdateAsset<T>(string assetPath, System.Action<T> configure) where T : ScriptableObject
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(assetPath);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<T>();
            configure(asset);
            AssetDatabase.CreateAsset(asset, assetPath);
        }
        else
        {
            configure(asset);
            EditorUtility.SetDirty(asset);
        }
        return asset;
    }

    private static void UpdateSampleScene(List<ItemData> relics)
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || scene.path != ScenePath)
        {
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        SetupPlayerStats();
        SetupAccessoryUI();
        SetupChunkAndBiomeGenerator(relics);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void SetupPlayerStats()
    {
        PlayerMovement movement = Object.FindAnyObjectByType<PlayerMovement>();
        if (movement == null) return;

        PlayerEquipmentStats stats = movement.GetComponent<PlayerEquipmentStats>();
        if (stats == null)
        {
            stats = movement.gameObject.AddComponent<PlayerEquipmentStats>();
        }

        Light2D light2D = movement.GetComponentInChildren<Light2D>(true);
        SerializedObject so = new SerializedObject(stats);
        so.FindProperty("playerMovement").objectReferenceValue = movement;
        so.FindProperty("visionLight").objectReferenceValue = light2D;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(stats);
    }

    private static void SetupAccessoryUI()
    {
        Canvas canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        Transform backPanel = canvas.transform.Find("BackPanel");
        if (backPanel == null) return;

        Transform accPanelTr = backPanel.Find("AccessoryPanel");
        GameObject accPanel;
        if (accPanelTr == null)
        {
            accPanel = new GameObject("AccessoryPanel", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup));
            accPanel.transform.SetParent(backPanel, false);
        }
        else
        {
            accPanel = accPanelTr.gameObject;
        }

        accPanel.layer = backPanel.gameObject.layer;

        RectTransform panelRect = accPanel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = new Vector2(-172f, -142f);
        panelRect.sizeDelta = new Vector2(224f, 76f);

        Image panelImage = accPanel.GetComponent<Image>();
        if (panelImage == null) panelImage = accPanel.AddComponent<Image>();
        panelImage.color = new Color(0.09803922f, 0.09803922f, 0.11764706f, 0.92156863f);
        panelImage.raycastTarget = true;

        HorizontalLayoutGroup layout = accPanel.GetComponent<HorizontalLayoutGroup>();
        if (layout == null) layout = accPanel.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(8, 8, 6, 6);
        layout.spacing = 6f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        for (int i = 0; i < 3; i++)
        {
            CreateOrUpdateAccessorySlot(accPanel.transform, i);
        }

        EditorUtility.SetDirty(accPanel);
    }

    private static void CreateOrUpdateAccessorySlot(Transform parent, int index)
    {
        string slotName = $"AccessorySlot_{index}";
        Transform existing = parent.Find(slotName);
        GameObject slotObj;
        if (existing == null)
        {
            slotObj = new GameObject(slotName, typeof(RectTransform), typeof(Image), typeof(AccessorySlotUI), typeof(ItemTooltipTrigger));
            slotObj.transform.SetParent(parent, false);
        }
        else
        {
            slotObj = existing.gameObject;
        }

        slotObj.layer = parent.gameObject.layer;

        RectTransform rect = slotObj.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(64f, 64f);
        rect.localScale = Vector3.one;

        Image bgImage = slotObj.GetComponent<Image>();
        if (bgImage == null) bgImage = slotObj.AddComponent<Image>();
        bgImage.color = new Color(0.25490198f, 0.18431373f, 0.08235294f, 1f);
        bgImage.raycastTarget = true;

        EnsureSlotBorder(slotObj.transform, new Color(0.62f, 0.50f, 0.24f, 1f));

        Transform iconTr = slotObj.transform.Find("Icon");
        GameObject iconObj;
        if (iconTr == null)
        {
            iconObj = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconObj.transform.SetParent(slotObj.transform, false);
        }
        else
        {
            iconObj = iconTr.gameObject;
        }

        iconObj.layer = slotObj.layer;
        RectTransform iconRect = iconObj.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.pivot = new Vector2(0.5f, 0.5f);
        iconRect.anchoredPosition = Vector2.zero;
        iconRect.sizeDelta = new Vector2(48f, 48f);

        Image iconImage = iconObj.GetComponent<Image>();
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;
        iconImage.enabled = false;

        ItemTooltipTrigger trigger = slotObj.GetComponent<ItemTooltipTrigger>();
        if (trigger == null) trigger = slotObj.AddComponent<ItemTooltipTrigger>();
        SerializedObject triggerSo = new SerializedObject(trigger);
        triggerSo.FindProperty("autoDetectInventoryIndex").boolValue = false;
        triggerSo.FindProperty("manualSlotIndex").intValue = -1;
        triggerSo.ApplyModifiedProperties();

        AccessorySlotUI slotUI = slotObj.GetComponent<AccessorySlotUI>();
        if (slotUI == null) slotUI = slotObj.AddComponent<AccessorySlotUI>();
        SerializedObject slotSo = new SerializedObject(slotUI);
        slotSo.FindProperty("accessoryIndex").intValue = index;
        slotSo.FindProperty("iconImage").objectReferenceValue = iconImage;
        slotSo.FindProperty("tooltipTrigger").objectReferenceValue = trigger;
        slotSo.ApplyModifiedProperties();

        EditorUtility.SetDirty(slotObj);
    }

    private static void EnsureSlotBorder(Transform slotTransform, Color borderColor)
    {
        Transform borderTr = slotTransform.Find("DefaultBorder");
        GameObject borderObj = borderTr != null
            ? borderTr.gameObject
            : new GameObject("DefaultBorder", typeof(RectTransform));

        if (borderTr == null) borderObj.transform.SetParent(slotTransform, false);
        borderObj.layer = slotTransform.gameObject.layer;

        RectTransform borderRect = borderObj.GetComponent<RectTransform>();
        borderRect.anchorMin = Vector2.zero;
        borderRect.anchorMax = Vector2.one;
        borderRect.offsetMin = Vector2.zero;
        borderRect.offsetMax = Vector2.zero;

        EnsureBorderEdge(borderObj.transform, "Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 3f), borderColor);
        EnsureBorderEdge(borderObj.transform, "Bottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 3f), borderColor);
        EnsureBorderEdge(borderObj.transform, "Left", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(3f, 0f), borderColor);
        EnsureBorderEdge(borderObj.transform, "Right", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(3f, 0f), borderColor);
    }

    private static void EnsureBorderEdge(
        Transform parent,
        string edgeName,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 sizeDelta,
        Color color)
    {
        Transform tr = parent.Find(edgeName);
        GameObject obj = tr != null ? tr.gameObject : new GameObject(edgeName, typeof(RectTransform), typeof(Image));
        if (tr == null) obj.transform.SetParent(parent, false);
        obj.layer = parent.gameObject.layer;

        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = sizeDelta;

        Image img = obj.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
    }

    private static void SetupChunkAndBiomeGenerator(List<ItemData> relics)
    {
        ChunkManager cm = Object.FindAnyObjectByType<ChunkManager>();
        if (cm == null) return;

        WorldBiomeGenerator biomeGen = cm.GetComponent<WorldBiomeGenerator>();
        if (biomeGen == null)
        {
            biomeGen = cm.gameObject.AddComponent<WorldBiomeGenerator>();
        }

        SerializedObject cmSo = new SerializedObject(cm);
        cmSo.FindProperty("biomeGenerator").objectReferenceValue = biomeGen;

        GameObject chestPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChestPrefabPath);
        if (chestPrefab != null)
        {
            cmSo.FindProperty("chestPrefab").objectReferenceValue = chestPrefab;
        }

        SerializedProperty relicPoolProp = cmSo.FindProperty("relicPool");
        if (relicPoolProp != null)
        {
            relicPoolProp.ClearArray();
            for (int i = 0; i < relics.Count; i++)
            {
                relicPoolProp.InsertArrayElementAtIndex(i);
                relicPoolProp.GetArrayElementAtIndex(i).objectReferenceValue = relics[i];
            }
        }

        ItemData torchItem = AssetDatabase.LoadAssetAtPath<ItemData>(TorchItemPath);
        if (torchItem != null)
        {
            cmSo.FindProperty("torchItem").objectReferenceValue = torchItem;
        }

        SerializedProperty ingotsProp = cmSo.FindProperty("stratumIngots");
        if (ingotsProp != null)
        {
            ingotsProp.ClearArray();
            int idx = 0;
            foreach (IngotTierSpec spec in IngotSpecs)
            {
                ItemData ingot = AssetDatabase.LoadAssetAtPath<ItemData>(spec.AssetPath);
                if (ingot == null) continue;

                ingotsProp.InsertArrayElementAtIndex(idx);
                SerializedProperty elem = ingotsProp.GetArrayElementAtIndex(idx);
                elem.FindPropertyRelative("minDistanceFromOrigin").floatValue = spec.MinDistance;
                elem.FindPropertyRelative("maxDistanceFromOrigin").floatValue = spec.MaxDistance;
                elem.FindPropertyRelative("ingotItem").objectReferenceValue = ingot;
                idx++;
            }
        }

        cmSo.ApplyModifiedProperties();
        EditorUtility.SetDirty(biomeGen);
        EditorUtility.SetDirty(cm);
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
