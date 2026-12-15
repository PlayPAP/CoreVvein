using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public static class BiomeDecorSetup
{
    private const string GameScenePath = "Assets/Scenes/Game.unity";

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
        return gameYaml.Contains("Assembly-CSharp::BiomeDecorGenerator");
    }

    [MenuItem("Tools/Setup Biome Decor Generator")]
    public static void RunSetup()
    {
        if (!File.Exists(GameScenePath))
        {
            Debug.LogError($"[BiomeDecorSetup] 씬을 찾을 수 없습니다: {GameScenePath}");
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
            WorldBiomeGenerator biomeGen = Object.FindAnyObjectByType<WorldBiomeGenerator>();
            Tilemap wallTilemap = FindOrCreateWallTopTilemap();

            BiomeDecorGenerator decorGen = Object.FindAnyObjectByType<BiomeDecorGenerator>();
            if (decorGen == null)
            {
                GameObject go = new GameObject("BiomeDecorGenerator");
                decorGen = go.AddComponent<BiomeDecorGenerator>();
            }

            SerializedObject so = new SerializedObject(decorGen);
            so.FindProperty("biomeGenerator").objectReferenceValue = biomeGen;
            so.FindProperty("wallTilemap").objectReferenceValue = wallTilemap;
            so.ApplyModifiedProperties();

            EditorUtility.SetDirty(decorGen);
            EditorSceneManager.MarkSceneDirty(gameScene);
            EditorSceneManager.SaveScene(gameScene);
            Debug.Log("[BiomeDecorSetup] Game 씬 BiomeDecorGenerator 배치 및 WorldBiomeGenerator/WallTopTilemap 연결 완료.");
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

    private static Tilemap FindOrCreateWallTopTilemap()
    {
        foreach (Tilemap tm in Object.FindObjectsByType<Tilemap>(FindObjectsInactive.Include))
        {
            if (tm != null && tm.name == "WallTopTilemap")
                return tm;
        }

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

        if (gridParent == null) return null;

        GameObject go = new GameObject("WallTopTilemap");
        go.transform.SetParent(gridParent, false);
        go.transform.localPosition = Vector3.zero;

        Tilemap tilemap = go.AddComponent<Tilemap>();
        tilemap.tileAnchor = new Vector3(0.5f, 0.95f, 0f);

        TilemapRenderer tmr = go.AddComponent<TilemapRenderer>();
        tmr.sortingOrder = 5;
        tmr.mode = TilemapRenderer.Mode.Individual;

        return tilemap;
    }
}
