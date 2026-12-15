using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public static class BiomeWallAndBgmSetup
{
    private const string TitleScenePath = "Assets/Scenes/TitleScene.unity";
    private const string GameScenePath = "Assets/Scenes/Game.unity";
    private const string TilesFolder = "Assets/Tiles";

    private const string LimestoneSpritePath = "Assets/Sprite/2/sprites/wall_limestone_new_x4.png";
    private const string CrystalSpritePath = "Assets/Sprite/2/sprites/wall_crystal_cave_new_x4.png";
    private const string AbyssSpritePath = "Assets/Sprite/2/sprites/wall_abyss_new_x4.png";

    private const string LimestoneTilePath = "Assets/Tiles/LimestoneWallTile.asset";
    private const string CrystalTilePath = "Assets/Tiles/CrystalCaveWallTile.asset";
    private const string AbyssTilePath = "Assets/Tiles/AbyssWallTile.asset";

    private const string BgmHomeTitlePath = "Assets/Audio/BGM/bgm_home_title.mp3";
    private const string BgmLimestonePath = "Assets/Audio/BGM/bgm_limestone_zone.mp3";
    private const string BgmCrystalPath = "Assets/Audio/BGM/bgm_crystal_cave.mp3";
    private const string BgmAbyssPath = "Assets/Audio/BGM/bgm_abyss_zone.mp3";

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
        if (!File.Exists(LimestoneTilePath) || !File.Exists(CrystalTilePath) || !File.Exists(AbyssTilePath))
            return false;

        if (!TileReferencesSprite(LimestoneTilePath, LimestoneSpritePath) ||
            !TileReferencesSprite(CrystalTilePath, CrystalSpritePath) ||
            !TileReferencesSprite(AbyssTilePath, AbyssSpritePath))
            return false;

        if (!File.Exists(TitleScenePath) || !File.Exists(GameScenePath))
            return true;

        string titleYaml = File.ReadAllText(TitleScenePath);
        if (!titleYaml.Contains("TitleBGMPlayer")) return false;

        string gameYaml = File.ReadAllText(GameScenePath);
        if (!gameYaml.Contains("Assembly-CSharp::BiomeBGMManager")) return false;

        string limestoneGuid = ExtractGuidFromMeta(LimestoneTilePath + ".meta");
        if (!string.IsNullOrEmpty(limestoneGuid))
        {
            if (!gameYaml.Contains(limestoneGuid) || !titleYaml.Contains(limestoneGuid))
                return false;
        }

        return true;
    }

    private static bool TileReferencesSprite(string tilePath, string spritePath)
    {
        string spriteGuid = ExtractGuidFromMeta(spritePath + ".meta");
        if (string.IsNullOrEmpty(spriteGuid)) return false;
        if (!File.Exists(tilePath)) return false;

        string tileYaml = File.ReadAllText(tilePath);
        return tileYaml.Contains(spriteGuid);
    }

    private static string ExtractGuidFromMeta(string metaPath)
    {
        if (!File.Exists(metaPath)) return null;
        foreach (string line in File.ReadLines(metaPath))
        {
            string trimmed = line.Trim();
            if (trimmed.StartsWith("guid:", System.StringComparison.Ordinal))
                return trimmed.Substring(5).Trim();
        }
        return null;
    }

    [MenuItem("Tools/Setup Biome Walls & BGM")]
    public static void RunSetup()
    {
        EnsureFolder(TilesFolder);

        Tile limestoneTile = ConfigureSpriteAndCreateTile(LimestoneSpritePath, LimestoneTilePath);
        Tile crystalTile = ConfigureSpriteAndCreateTile(CrystalSpritePath, CrystalTilePath);
        Tile abyssTile = ConfigureSpriteAndCreateTile(AbyssSpritePath, AbyssTilePath);

        AssetDatabase.SaveAssets();

        string originalScenePath = SceneManager.GetActiveScene().path;

        try
        {
            SetupTitleScene(limestoneTile, crystalTile, abyssTile);
            SetupGameScene(limestoneTile, crystalTile, abyssTile);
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

        AssetDatabase.SaveAssets();
        Debug.Log("[BiomeWallAndBgmSetup] 바이옴 벽 타일 3종, TitleBGMPlayer, BiomeBGMManager 연동 완료.");
    }

    private static Tile ConfigureSpriteAndCreateTile(string spritePath, string tilePath)
    {
        if (AssetImporter.GetAtPath(spritePath) is TextureImporter importer)
        {
            bool dirty = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                dirty = true;
            }
            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                dirty = true;
            }
            if (!Mathf.Approximately(importer.spritePixelsPerUnit, 64f))
            {
                importer.spritePixelsPerUnit = 64f;
                dirty = true;
            }
            if (importer.filterMode != FilterMode.Point)
            {
                importer.filterMode = FilterMode.Point;
                dirty = true;
            }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                dirty = true;
            }
            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                dirty = true;
            }

            if (dirty)
            {
                importer.SaveAndReimport();
            }
        }
        else
        {
            Debug.LogWarning($"[BiomeWallAndBgmSetup] 스프라이트를 찾을 수 없습니다: {spritePath}");
        }

        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
        Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
        if (tile == null)
        {
            tile = ScriptableObject.CreateInstance<Tile>();
            AssetDatabase.CreateAsset(tile, tilePath);
        }

        tile.sprite = sprite;
        tile.color = Color.white;
        tile.colliderType = Tile.ColliderType.Sprite;
        EditorUtility.SetDirty(tile);
        return tile;
    }

    private static void SetupTitleScene(Tile limestoneTile, Tile crystalTile, Tile abyssTile)
    {
        if (!File.Exists(TitleScenePath)) return;

        Scene titleScene = EditorSceneManager.OpenScene(TitleScenePath, OpenSceneMode.Single);

        // 1) TitleBGMPlayer 생성 및 BGM 클립/볼륨 연동
        AudioClip homeBgmClip = AssetDatabase.LoadAssetAtPath<AudioClip>(BgmHomeTitlePath);
        GameObject bgmPlayerObj = GameObject.Find("TitleBGMPlayer");
        if (bgmPlayerObj == null)
        {
            bgmPlayerObj = new GameObject("TitleBGMPlayer");
        }

        AudioSource bgmSource = bgmPlayerObj.GetComponent<AudioSource>();
        if (bgmSource == null) bgmSource = bgmPlayerObj.AddComponent<AudioSource>();
        bgmSource.clip = homeBgmClip;
        bgmSource.loop = true;
        bgmSource.playOnAwake = true;
        bgmSource.spatialBlend = 0f;
        EditorUtility.SetDirty(bgmSource);

        BGMManager bgmMgr = bgmPlayerObj.GetComponent<BGMManager>();
        if (bgmMgr == null) bgmMgr = bgmPlayerObj.AddComponent<BGMManager>();
        SerializedObject bgmSo = new SerializedObject(bgmMgr);
        bgmSo.FindProperty("bgmSource").objectReferenceValue = bgmSource;
        bgmSo.ApplyModifiedProperties();
        EditorUtility.SetDirty(bgmMgr);

        // SettingsPanelUI.titleBgmSource 연결 (비활성 오브젝트 포함 탐색)
        SettingsPanelUI[] settingsPanels = Object.FindObjectsByType<SettingsPanelUI>(FindObjectsInactive.Include);
        foreach (SettingsPanelUI settingsUi in settingsPanels)
        {
            if (settingsUi == null) continue;
            SerializedObject settingsSo = new SerializedObject(settingsUi);
            settingsSo.FindProperty("titleBgmSource").objectReferenceValue = bgmSource;
            settingsSo.ApplyModifiedProperties();
            EditorUtility.SetDirty(settingsUi);
        }

        // 2) WorldSaveManager.allPlaceableTiles 에 바이옴 벽 타일 3종 등록
        WorldSaveManager saveMgr = Object.FindAnyObjectByType<WorldSaveManager>();
        if (saveMgr != null)
        {
            SerializedObject saveSo = new SerializedObject(saveMgr);
            SerializedProperty tilesProp = saveSo.FindProperty("allPlaceableTiles");

            AddTileIfMissing(tilesProp, limestoneTile);
            AddTileIfMissing(tilesProp, crystalTile);
            AddTileIfMissing(tilesProp, abyssTile);

            saveSo.ApplyModifiedProperties();
            EditorUtility.SetDirty(saveMgr);
        }

        EditorSceneManager.MarkSceneDirty(titleScene);
        EditorSceneManager.SaveScene(titleScene);
    }

    private static void SetupGameScene(Tile limestoneTile, Tile crystalTile, Tile abyssTile)
    {
        if (!File.Exists(GameScenePath)) return;

        Scene gameScene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);

        // 1) WorldBiomeGenerator에 석회암/수정/심연 벽 타일 연결 (흙 동굴은 유지)
        WorldBiomeGenerator biomeGen = Object.FindAnyObjectByType<WorldBiomeGenerator>();
        if (biomeGen != null && biomeGen.biomes != null)
        {
            for (int i = 0; i < biomeGen.biomes.Count; i++)
            {
                BiomeDefinition biome = biomeGen.biomes[i];
                if (biome == null) continue;

                switch (biome.biomeName)
                {
                    case "석회암 지대":
                        biome.overrideWallTile = limestoneTile;
                        break;
                    case "수정 동굴":
                        biome.overrideWallTile = crystalTile;
                        break;
                    case "심연 지대":
                        biome.overrideWallTile = abyssTile;
                        break;
                }
            }
            EditorUtility.SetDirty(biomeGen);
        }

        // 기존 단일 BGMManager가 중복 재생되지 않도록 비활성화
        GameObject oldBgm = GameObject.Find("BGMManager");
        if (oldBgm != null)
        {
            AudioSource oldSrc = oldBgm.GetComponent<AudioSource>();
            if (oldSrc != null)
            {
                oldSrc.playOnAwake = false;
                oldSrc.enabled = false;
                EditorUtility.SetDirty(oldSrc);
            }
            oldBgm.SetActive(false);
            EditorUtility.SetDirty(oldBgm);
        }

        // 2) BiomeBGMManager 생성 및 바이옴별 BGM 4종 연결
        BiomeBGMManager biomeBgm = Object.FindAnyObjectByType<BiomeBGMManager>();
        if (biomeBgm == null)
        {
            GameObject go = new GameObject("BiomeBGMManager");
            biomeBgm = go.AddComponent<BiomeBGMManager>();
        }

        Transform playerTr = null;
        GameObject pByTag = GameObject.FindGameObjectWithTag("Player");
        if (pByTag != null) playerTr = pByTag.transform;
        else
        {
            GameObject pByName = GameObject.Find("Player");
            if (pByName != null) playerTr = pByName.transform;
        }

        AudioClip limestoneClip = AssetDatabase.LoadAssetAtPath<AudioClip>(BgmLimestonePath);
        AudioClip crystalClip = AssetDatabase.LoadAssetAtPath<AudioClip>(BgmCrystalPath);
        AudioClip abyssClip = AssetDatabase.LoadAssetAtPath<AudioClip>(BgmAbyssPath);

        SerializedObject bgmSo = new SerializedObject(biomeBgm);
        bgmSo.FindProperty("biomeGenerator").objectReferenceValue = biomeGen;
        bgmSo.FindProperty("player").objectReferenceValue = playerTr;
        bgmSo.FindProperty("fallbackBgm").objectReferenceValue = limestoneClip;

        SerializedProperty musicsProp = bgmSo.FindProperty("biomeMusics");
        musicsProp.ClearArray();

        AddBiomeMusicEntry(musicsProp, 0, "흙 동굴", limestoneClip, 1f);
        AddBiomeMusicEntry(musicsProp, 1, "석회암 지대", limestoneClip, 1f);
        AddBiomeMusicEntry(musicsProp, 2, "수정 동굴", crystalClip, 1f);
        AddBiomeMusicEntry(musicsProp, 3, "심연 지대", abyssClip, 1f);

        bgmSo.ApplyModifiedProperties();
        EditorUtility.SetDirty(biomeBgm);

        EditorSceneManager.MarkSceneDirty(gameScene);
        EditorSceneManager.SaveScene(gameScene);
    }

    private static void AddBiomeMusicEntry(SerializedProperty arrayProp, int index, string biomeName, AudioClip clip, float gain)
    {
        arrayProp.InsertArrayElementAtIndex(index);
        SerializedProperty elem = arrayProp.GetArrayElementAtIndex(index);
        elem.FindPropertyRelative("biomeName").stringValue = biomeName;
        elem.FindPropertyRelative("bgmClip").objectReferenceValue = clip;
        elem.FindPropertyRelative("trackGain").floatValue = gain;
    }

    private static void AddTileIfMissing(SerializedProperty arrayProp, TileBase tile)
    {
        if (tile == null || arrayProp == null) return;

        for (int i = 0; i < arrayProp.arraySize; i++)
        {
            if (arrayProp.GetArrayElementAtIndex(i).objectReferenceValue == tile)
                return;
        }

        int idx = arrayProp.arraySize;
        arrayProp.InsertArrayElementAtIndex(idx);
        arrayProp.GetArrayElementAtIndex(idx).objectReferenceValue = tile;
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
}
