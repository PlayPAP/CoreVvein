using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public static class AssetOrganizerSetup
{
    private const string TitleScenePath = "Assets/Scenes/TitleScene.unity";

    [InitializeOnLoadMethod]
    private static void AutoRunOnLoadIfNeeded()
    {
        if (Application.isBatchMode) return;
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (IsAlreadyOrganized()) return;
            RunOrganize();
        };
    }

    private static bool IsAlreadyOrganized()
    {
        return File.Exists("Assets/Audio/BGM/bgm_home_title.mp3") &&
               File.Exists("Assets/Audio/SFX/sfx_item_get.wav") &&
               File.Exists("Assets/Prefabs/UI/SlotPrefab.prefab") &&
               File.Exists("Assets/Prefabs/World/ChestPrefab.prefab") &&
               File.Exists("Assets/Script/World/ChunkManager.cs") &&
               File.Exists("Assets/Sprite/UI/core_vvein_home_1920x1080.png") &&
               !Directory.Exists("Assets/Data/Items") &&
               !Directory.Exists("Assets/Item/Recipe");
    }

    [MenuItem("Tools/Organize Project Assets")]
    public static void RunOrganize()
    {
        int movedCount = 0;

        // 1) Audio -> BGM / SFX
        movedCount += MoveFiles("Assets/Audio", "Assets/Audio/BGM", new[]
        {
            "bgm_abyss_zone.mp3",
            "bgm_crystal_cave.mp3",
            "bgm_home_title.mp3",
            "bgm_limestone_zone.mp3",
            "cave_explorer_theme.mp3"
        });

        movedCount += MoveFiles("Assets/Audio", "Assets/Audio/SFX", new[]
        {
            "sfx_craft_1.wav",
            "sfx_item_get.wav",
            "sfx_ore_mine_1.wav",
            "sfx_ore_mine_2.wav",
            "sfx_place_1.wav",
            "sfx_stone_mine_1.wav"
        });

        // 2) Prefabs -> UI / World
        movedCount += MoveFiles("Assets/Prefabs", "Assets/Prefabs/UI", new[]
        {
            "SlotPrefab.prefab",
            "ChestSlotPrefab.prefab",
            "RecipeButtonPrefab.prefab",
            "SocketRow.prefab",
            "WorldSlotPrefab.prefab"
        });

        movedCount += MoveFiles("Assets/Prefabs", "Assets/Prefabs/World", new[]
        {
            "ChestPrefab.prefab",
            "ChunkPrefab.prefab",
            "DroppedItem.prefab",
            "TorchPrefab.prefab",
            "WorkbenchPrefab.prefab",
            "GoldWorkbenchPrefab.prefab",
            "EmeraldWorkbenchPrefab.prefab",
            "RubyWorkbenchPrefab.prefab"
        });

        // 3) Sprite 루트에 흩어진 파일 정리
        movedCount += MoveFiles("Assets/Sprite", "Assets/Sprite/UI", new[] { "core_vvein_home_1920x1080.png" });
        movedCount += MoveFiles("Assets/Sprite", "Assets/Sprite/Props", new[] { "ancient_altar_v2_x4.png" });
        movedCount += MoveFiles("Assets/Sprite", "Assets/Sprite/Tools", new[] { "genesis_prism_pickaxe_64.png" });
        movedCount += MoveFiles("Assets/Sprite", "Assets/Sprite/Atlas", new[] { "atlas_16px.png", "atlas_index.txt" });

        // 4) Script -> 기능별 폴더 정리
        movedCount += MoveFiles("Assets/Script", "Assets/Script/Audio", new[]
        {
            "BGMManager.cs",
            "SFXManager.cs"
        });

        movedCount += MoveFiles("Assets/Script", "Assets/Script/Core", new[]
        {
            "AncientCore.cs",
            "AncientCoreUI.cs"
        });

        movedCount += MoveFiles("Assets/Script", "Assets/Script/Inventory", new[]
        {
            "AccessorySlotUI.cs",
            "Chest.cs",
            "ChestSlotUI.cs",
            "ChestUI.cs",
            "CraftingRecipe.cs",
            "CraftingUI.cs",
            "DroppedItem.cs",
            "InventoryManager.cs",
            "InventorySlotUI.cs",
            "InventoryTrashSlot.cs",
            "InventoryUI.cs",
            "ItemData.cs",
            "ItemTooltipTrigger.cs",
            "ItemTooltipUI.cs"
        });

        movedCount += MoveFiles("Assets/Script", "Assets/Script/Player", new[]
        {
            "HeldItemController.cs",
            "PlayerAnimationController.cs",
            "PlayerEquipmentStats.cs",
            "PlayerMining.cs",
            "PlayerMovement.cs",
            "PlayerPlacer.cs"
        });

        movedCount += MoveFiles("Assets/Script", "Assets/Script/UI", new[]
        {
            "MinimapController.cs",
            "SettingsPanelUI.cs"
        });

        movedCount += MoveFiles("Assets/Script", "Assets/Script/VFX", new[]
        {
            "PrismaticPickaxeEffect.cs",
            "PrismaticStrikeLight.cs",
            "TorchLight.cs"
        });

        movedCount += MoveFiles("Assets/Script", "Assets/Script/World", new[]
        {
            "BiomeDecorGenerator.cs",
            "ChunkManager.cs",
            "PlaceableObject.cs",
            "TileData.cs",
            "Workbench.cs",
            "WorldBiomeGenerator.cs"
        });

        // 5) 중복/미사용 에셋 정리 (실제 씬에서 참조 중인 GUID를 보존)
        // 5-1) Assets/Data/Items (활성 유물 6종) -> Assets/Item/장신구/ 로 통합 (미사용 복제본 제거 후 이동)
        string[] relicAssets =
        {
            "Item_Relic_Crown.asset",
            "Item_Relic_Lantern.asset",
            "Item_Relic_Orb.asset",
            "Item_Relic_Pendant.asset",
            "Item_Relic_Statue.asset",
            "Item_Relic_TornTome.asset"
        };
        if (Directory.Exists("Assets/Data/Items"))
        {
            EnsureFolder("Assets/Item/장신구");
            foreach (string file in relicAssets)
            {
                string src = $"Assets/Data/Items/{file}";
                string dst = $"Assets/Item/장신구/{file}";
                if (File.Exists(src))
                {
                    if (File.Exists(dst)) AssetDatabase.DeleteAsset(dst);
                    if (string.IsNullOrEmpty(AssetDatabase.MoveAsset(src, dst))) movedCount++;
                }
            }
            DeleteFolderIfEmpty("Assets/Data/Items");
            DeleteFolderIfEmpty("Assets/Data");
        }

        // 5-2) Assets/Item/Recipe (씬·프리팹 미참조 중복 14종 제거)
        if (Directory.Exists("Assets/Item/Recipe"))
        {
            AssetDatabase.DeleteAsset("Assets/Item/Recipe");
        }

        // 5-3) Assets/Item/Tile/TileAsset (활성 광석 타일 7종) -> Assets/Item/타일/TileAsset/ 로 통합
        string[] oreTileAssets =
        {
            "OrePearlTile.asset",
            "OreMoonstoneTile.asset",
            "OreTopazTile.asset",
            "OreEmeraldTile.asset",
            "OreSapphireTile.asset",
            "OreRubyTile.asset",
            "OreDiamondTile.asset"
        };
        if (Directory.Exists("Assets/Item/Tile/TileAsset"))
        {
            EnsureFolder("Assets/Item/타일/TileAsset");
            foreach (string file in oreTileAssets)
            {
                string src = $"Assets/Item/Tile/TileAsset/{file}";
                string dst = $"Assets/Item/타일/TileAsset/{file}";
                if (File.Exists(src))
                {
                    if (File.Exists(dst)) AssetDatabase.DeleteAsset(dst);
                    if (string.IsNullOrEmpty(AssetDatabase.MoveAsset(src, dst))) movedCount++;
                }
            }
            DeleteFolderIfEmpty("Assets/Item/Tile/TileAsset");
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // 6) TitleScene의 WorldSaveManager 레지스트리에서 제거된 중복 항목 정리
        RefreshTitleSceneSaveManager();

        Debug.Log($"[AssetOrganizerSetup] 프로젝트 에셋 폴더 정리 완료 (이동: {movedCount}개, 미사용 중복 정리 및 WorldSaveManager 갱신 포함).");
    }

    private static int MoveFiles(string srcDir, string dstDir, string[] fileNames)
    {
        int count = 0;
        EnsureFolder(dstDir);
        foreach (string name in fileNames)
        {
            string src = $"{srcDir}/{name}";
            string dst = $"{dstDir}/{name}";
            if (!File.Exists(src) || File.Exists(dst)) continue;

            string err = AssetDatabase.MoveAsset(src, dst);
            if (string.IsNullOrEmpty(err))
            {
                count++;
            }
            else
            {
                Debug.LogWarning($"[AssetOrganizerSetup] 이동 실패 ({src} -> {dst}): {err}");
            }
        }
        return count;
    }

    private static void EnsureFolder(string assetPath)
    {
        if (AssetDatabase.IsValidFolder(assetPath)) return;
        string parent = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
        string folderName = Path.GetFileName(assetPath);
        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
        {
            EnsureFolder(parent);
        }
        AssetDatabase.CreateFolder(parent, folderName);
    }

    private static void DeleteFolderIfEmpty(string folderPath)
    {
        if (!Directory.Exists(folderPath)) return;
        string[] entries = Directory.GetFileSystemEntries(folderPath);
        bool hasNonMeta = false;
        for (int i = 0; i < entries.Length; i++)
        {
            if (!entries[i].EndsWith(".meta"))
            {
                hasNonMeta = true;
                break;
            }
        }

        if (!hasNonMeta)
        {
            AssetDatabase.DeleteAsset(folderPath);
        }
    }

    private static void RefreshTitleSceneSaveManager()
    {
        if (!File.Exists(TitleScenePath)) return;

        string originalScenePath = SceneManager.GetActiveScene().path;
        Scene titleScene = SceneManager.GetActiveScene();
        if (!titleScene.IsValid() || titleScene.path != TitleScenePath)
        {
            titleScene = EditorSceneManager.OpenScene(TitleScenePath, OpenSceneMode.Single);
        }

        try
        {
            WorldSaveManager saveMgr = Object.FindAnyObjectByType<WorldSaveManager>();
            if (saveMgr == null) return;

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
                    prefabs.Add(item.placeablePrefab);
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
            AssignObjectList(so.FindProperty("allItems"), items);
            AssignObjectList(so.FindProperty("allPlaceableTiles"), tiles);
            AssignObjectList(so.FindProperty("allPlaceablePrefabs"), prefabs);
            so.ApplyModifiedProperties();

            EditorUtility.SetDirty(saveMgr);
            EditorSceneManager.MarkSceneDirty(titleScene);
            EditorSceneManager.SaveScene(titleScene);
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

    private static void AssignObjectList<T>(SerializedProperty listProp, List<T> values) where T : Object
    {
        if (listProp == null) return;
        listProp.ClearArray();
        for (int i = 0; i < values.Count; i++)
        {
            listProp.InsertArrayElementAtIndex(i);
            listProp.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
