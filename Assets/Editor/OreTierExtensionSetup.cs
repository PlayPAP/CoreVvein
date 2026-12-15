using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public static class OreTierExtensionSetup
{
    private const string ScenePath = "Assets/Scenes/Game.unity";
    private const string TileFolder = "Assets/Item/타일/TileAsset";
    private const string TileDataFolder = "Assets/Item/Tile";
    private const string OreItemFolder = "Assets/Item/광석";
    private const string PickaxeFolder = "Assets/Item/곡괭이";
    private const string RecipeFolder = "Assets/Item/레시피";
    private const string GoldPickaxePath = "Assets/Item/곡괭이/Gold_Pickaxe.asset";

    private struct TierSpec
    {
        public string KoreanName;
        public string EnglishName;
        public string LowerName;
        public int BlockMaxHealth;
        public int BlockRequiredPower;
        public int PickaxePower;
        public float MinDistance;
        public float NoiseThreshold;
        public float NoiseOffset;
        public Color32 SpeckColor;

        public TierSpec(
            string koreanName,
            string englishName,
            int blockMaxHealth,
            int blockRequiredPower,
            int pickaxePower,
            float minDistance,
            float noiseThreshold,
            float noiseOffset,
            Color32 speckColor)
        {
            KoreanName = koreanName;
            EnglishName = englishName;
            LowerName = englishName.ToLowerInvariant();
            BlockMaxHealth = blockMaxHealth;
            BlockRequiredPower = blockRequiredPower;
            PickaxePower = pickaxePower;
            MinDistance = minDistance;
            NoiseThreshold = noiseThreshold;
            NoiseOffset = noiseOffset;
            SpeckColor = speckColor;
        }
    }

    private static readonly TierSpec[] Tiers =
    {
        new TierSpec("진주",     "Pearl",     51,  17,  26,  24f,  0.70f, 3600f,  new Color32(240, 235, 245, 255)),
        new TierSpec("문스톤",   "Moonstone", 78,  26,  39,  34f,  0.71f, 4800f,  new Color32(165, 210, 255, 255)),
        new TierSpec("토파즈",   "Topaz",     117, 39,  59,  45f,  0.72f, 6000f,  new Color32(255, 195, 65,  255)),
        new TierSpec("에메랄드", "Emerald",   177, 59,  89,  57f,  0.73f, 7200f,  new Color32(65,  220, 120, 255)),
        new TierSpec("사파이어", "Sapphire",  267, 89,  134, 70f,  0.74f, 8400f,  new Color32(65,  125, 245, 255)),
        new TierSpec("루비",     "Ruby",      402, 134, 201, 84f,  0.75f, 9600f,  new Color32(235, 55,  75,  255)),
        new TierSpec("다이아",   "Diamond",   603, 201, 302, 100f, 0.76f, 10800f, new Color32(110, 245, 255, 255)),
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
        if (AssetDatabase.LoadAssetAtPath<TileData>($"{TileDataFolder}/DiamondData.asset") == null)
            return false;
        if (AssetDatabase.LoadAssetAtPath<CraftingRecipe>($"{RecipeFolder}/DiamondPickaxeRecipe.asset") == null)
            return false;

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.IsValid() && activeScene.path == ScenePath)
        {
            ChunkManager cm = Object.FindAnyObjectByType<ChunkManager>();
            CraftingUI cui = Object.FindAnyObjectByType<CraftingUI>();
            if (cm == null || cui == null) return false;

            SerializedObject cmSo = new SerializedObject(cm);
            SerializedProperty oreEntriesProp = cmSo.FindProperty("oreEntries");
            bool hasDiamondOre = false;
            if (oreEntriesProp != null)
            {
                for (int i = 0; i < oreEntriesProp.arraySize; i++)
                {
                    SerializedProperty nameProp = oreEntriesProp.GetArrayElementAtIndex(i).FindPropertyRelative("oreName");
                    if (nameProp != null && nameProp.stringValue == "다이아")
                    {
                        hasDiamondOre = true;
                        break;
                    }
                }
            }
            return hasDiamondOre;
        }

        return false;
    }

    [MenuItem("Tools/Setup 7 Ore Tiers")]
    public static void RunSetup()
    {
        EnsureFolder(TileFolder);
        EnsureFolder(TileDataFolder);
        EnsureFolder(OreItemFolder);
        EnsureFolder(PickaxeFolder);
        EnsureFolder(RecipeFolder);

        // 기존 금 곡괭이 채광력을 17로 맞춰 진주(요구 채광력 17) 채광 가능하도록 보정
        ItemData goldPickaxe = AssetDatabase.LoadAssetAtPath<ItemData>(GoldPickaxePath);
        if (goldPickaxe != null && goldPickaxe.miningPower != 17)
        {
            goldPickaxe.miningPower = 17;
            EditorUtility.SetDirty(goldPickaxe);
        }

        List<Tile> createdTiles = new List<Tile>(Tiers.Length);
        List<TileData> createdTileData = new List<TileData>(Tiers.Length);
        List<CraftingRecipe> createdIngotRecipes = new List<CraftingRecipe>(Tiers.Length);
        List<CraftingRecipe> createdPickaxeRecipes = new List<CraftingRecipe>(Tiers.Length);

        foreach (TierSpec tier in Tiers)
        {
            string blockTexPath = $"Assets/Sprite/Blocks/block_{tier.LowerName}_x4.png";
            string ingotTexPath = $"Assets/Sprite/ingots/ingot_{tier.LowerName}_x4.png";
            string pickaxeTexPath = $"Assets/Sprite/2/sprites/pickaxe_{tier.LowerName}_x4.png";

            ConfigureBlockTextureImporter(blockTexPath);

            Sprite blockSprite = LoadFirstSprite(blockTexPath);
            Sprite ingotSprite = LoadFirstSprite(ingotTexPath);
            Sprite pickaxeSprite = LoadFirstSprite(pickaxeTexPath);

            if (blockSprite == null || ingotSprite == null || pickaxeSprite == null)
            {
                Debug.LogError($"[OreTierExtensionSetup] 스프라이트 로드 실패 ({tier.EnglishName}): block={blockSprite}, ingot={ingotSprite}, pickaxe={pickaxeSprite}");
                continue;
            }

            // 1. Tile 에셋 (UnityEngine.Tilemaps.Tile)
            Tile oreTile = CreateOrUpdateAsset<Tile>($"{TileFolder}/Ore{tier.EnglishName}Tile.asset", tile =>
            {
                tile.sprite = blockSprite;
                tile.color = Color.white;
                tile.colliderType = Tile.ColliderType.Grid;
            });
            createdTiles.Add(oreTile);

            // 2. ItemData 에셋 3종 (광석, 주괴, 곡괭이)
            ItemData oreItem = CreateOrUpdateAsset<ItemData>($"{OreItemFolder}/{tier.EnglishName}.asset", item =>
            {
                item.itemName = $"{tier.KoreanName} 광석";
                item.icon = blockSprite;
                item.itemType = ItemType.Resource;
                item.isStackable = true;
                item.maxStack = 99;
                item.miningPower = 1;
                item.placeablePrefab = null;
            });

            ItemData ingotItem = CreateOrUpdateAsset<ItemData>($"{OreItemFolder}/Item_{tier.EnglishName}Ingot.asset", item =>
            {
                item.itemName = $"{tier.KoreanName} 주괴";
                item.icon = ingotSprite;
                item.itemType = ItemType.Resource;
                item.isStackable = true;
                item.maxStack = 99;
                item.miningPower = 0;
                item.placeablePrefab = null;
            });

            ItemData pickaxeItem = CreateOrUpdateAsset<ItemData>($"{PickaxeFolder}/{tier.EnglishName}_Pickaxe.asset", item =>
            {
                item.itemName = $"{tier.KoreanName} 곡괭이";
                item.icon = pickaxeSprite;
                item.itemType = ItemType.Pickaxe;
                item.isStackable = false;
                item.maxStack = 1;
                item.miningPower = tier.PickaxePower;
                item.placeablePrefab = null;
            });

            // 3. TileData 에셋
            TileData tileData = CreateOrUpdateAsset<TileData>($"{TileDataFolder}/{tier.EnglishName}Data.asset", td =>
            {
                td.tileAsset = oreTile;
                td.maxHealth = tier.BlockMaxHealth;
                td.requiredMiningPower = tier.BlockRequiredPower;
                td.dropItem = oreItem;
                td.dropAmount = 1;
            });
            createdTileData.Add(tileData);

            // 4. CraftingRecipe 에셋 2종 (주괴, 곡괭이)
            CraftingRecipe ingotRecipe = CreateOrUpdateAsset<CraftingRecipe>($"{RecipeFolder}/{tier.EnglishName}IngotRecipe.asset", r =>
            {
                r.recipeName = $"{tier.KoreanName} 주괴";
                r.ingredients = new List<CraftingRecipe.Ingredient>
                {
                    new CraftingRecipe.Ingredient { item = oreItem, amount = 3 }
                };
                r.resultItem = ingotItem;
                r.resultAmount = 1;
            });
            createdIngotRecipes.Add(ingotRecipe);

            CraftingRecipe pickaxeRecipe = CreateOrUpdateAsset<CraftingRecipe>($"{RecipeFolder}/{tier.EnglishName}PickaxeRecipe.asset", r =>
            {
                r.recipeName = $"{tier.KoreanName} 곡괭이";
                r.ingredients = new List<CraftingRecipe.Ingredient>
                {
                    new CraftingRecipe.Ingredient { item = ingotItem, amount = 4 }
                };
                r.resultItem = pickaxeItem;
                r.resultAmount = 1;
            });
            createdPickaxeRecipes.Add(pickaxeRecipe);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        UpdateSampleScene(createdTiles, createdTileData, createdIngotRecipes, createdPickaxeRecipes);
        Debug.Log("[OreTierExtensionSetup] 7종 신규 광물·주괴·곡괭이 티어(진주 ~ 다이아) 에셋 생성 및 Game 씬 등록 완료.");
    }

    private static void ConfigureBlockTextureImporter(string assetPath)
    {
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
        {
            Debug.LogError($"[OreTierExtensionSetup] TextureImporter를 찾을 수 없습니다: {assetPath}");
            return;
        }

        bool changed = false;
        if (!importer.isReadable)
        {
            importer.isReadable = true;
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

    private static void UpdateSampleScene(
        List<Tile> tiles,
        List<TileData> tileDataList,
        List<CraftingRecipe> ingotRecipes,
        List<CraftingRecipe> pickaxeRecipes)
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || scene.path != ScenePath)
        {
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        ChunkManager chunkManager = Object.FindAnyObjectByType<ChunkManager>();
        if (chunkManager != null)
        {
            SerializedObject cmSo = new SerializedObject(chunkManager);
            SerializedProperty oreEntriesProp = cmSo.FindProperty("oreEntries");
            if (oreEntriesProp != null)
            {
                for (int i = 0; i < Tiers.Length && i < tiles.Count; i++)
                {
                    TierSpec tier = Tiers[i];
                    int existingIdx = FindOreEntryIndex(oreEntriesProp, tier.KoreanName);
                    if (existingIdx < 0)
                    {
                        existingIdx = oreEntriesProp.arraySize;
                        oreEntriesProp.InsertArrayElementAtIndex(existingIdx);
                    }

                    SerializedProperty entryProp = oreEntriesProp.GetArrayElementAtIndex(existingIdx);
                    entryProp.FindPropertyRelative("oreName").stringValue = tier.KoreanName;
                    entryProp.FindPropertyRelative("oreTopTile").objectReferenceValue = tiles[i];
                    entryProp.FindPropertyRelative("oreFrontTile").objectReferenceValue = null;
                    entryProp.FindPropertyRelative("oreSpeckColor").colorValue = tier.SpeckColor;
                    entryProp.FindPropertyRelative("noiseThreshold").floatValue = tier.NoiseThreshold;
                    entryProp.FindPropertyRelative("noiseOffset").floatValue = tier.NoiseOffset;
                    entryProp.FindPropertyRelative("minDistanceFromOrigin").floatValue = tier.MinDistance;
                }
            }

            SerializedProperty mineableListProp = cmSo.FindProperty("mineableTileList");
            if (mineableListProp != null)
            {
                foreach (TileData td in tileDataList)
                {
                    AddObjectReferenceIfMissing(mineableListProp, td);
                }
            }

            cmSo.ApplyModifiedProperties();
            EditorUtility.SetDirty(chunkManager);
        }

        CraftingUI craftingUI = Object.FindAnyObjectByType<CraftingUI>();
        if (craftingUI != null)
        {
            SerializedObject cuiSo = new SerializedObject(craftingUI);
            SerializedProperty workbenchRecipesProp = cuiSo.FindProperty("workbenchRecipes");
            if (workbenchRecipesProp != null)
            {
                foreach (CraftingRecipe recipe in ingotRecipes)
                {
                    AddObjectReferenceIfMissing(workbenchRecipesProp, recipe);
                }
                foreach (CraftingRecipe recipe in pickaxeRecipes)
                {
                    AddObjectReferenceIfMissing(workbenchRecipesProp, recipe);
                }
            }

            cuiSo.ApplyModifiedProperties();
            EditorUtility.SetDirty(craftingUI);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static int FindOreEntryIndex(SerializedProperty oreEntriesProp, string oreName)
    {
        for (int i = 0; i < oreEntriesProp.arraySize; i++)
        {
            SerializedProperty nameProp = oreEntriesProp.GetArrayElementAtIndex(i).FindPropertyRelative("oreName");
            if (nameProp != null && nameProp.stringValue == oreName)
                return i;
        }
        return -1;
    }

    private static void AddObjectReferenceIfMissing(SerializedProperty listProp, Object obj)
    {
        if (obj == null) return;
        for (int i = 0; i < listProp.arraySize; i++)
        {
            if (listProp.GetArrayElementAtIndex(i).objectReferenceValue == obj)
                return;
        }
        int idx = listProp.arraySize;
        listProp.InsertArrayElementAtIndex(idx);
        listProp.GetArrayElementAtIndex(idx).objectReferenceValue = obj;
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
