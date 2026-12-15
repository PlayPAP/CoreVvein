using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PrismPickaxeVfxSetup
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
        return gameYaml.Contains("Assembly-CSharp::PrismPickaxeVFX");
    }

    [MenuItem("Tools/Setup Prism Pickaxe VFX on Player")]
    public static void RunSetup()
    {
        if (!File.Exists(GameScenePath))
        {
            Debug.LogError($"[PrismPickaxeVfxSetup] 씬을 찾을 수 없습니다: {GameScenePath}");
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
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj == null) playerObj = GameObject.Find("Player");

            if (playerObj == null)
            {
                Debug.LogError("[PrismPickaxeVfxSetup] Game 씬에서 Player 오브젝트를 찾을 수 없습니다.");
                return;
            }

            if (playerObj.GetComponent<PrismPickaxeVFX>() == null)
            {
                playerObj.AddComponent<PrismPickaxeVFX>();
                EditorUtility.SetDirty(playerObj);
                EditorSceneManager.MarkSceneDirty(gameScene);
                EditorSceneManager.SaveScene(gameScene);
                Debug.Log("[PrismPickaxeVfxSetup] Player 오브젝트에 PrismPickaxeVFX 부착 완료.");
            }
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
}
