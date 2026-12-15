using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class OreDensityBalanceSetup
{
    private const string GameScenePath = "Assets/Scenes/Game.unity";

    private static readonly Dictionary<string, float> TargetThresholds = new Dictionary<string, float>
    {
        { "구리", 0.66f },
        { "철", 0.68f },
        { "금", 0.70f },
        { "진주", 0.72f },
        { "문스톤", 0.73f },
        { "토파즈", 0.74f },
        { "에메랄드", 0.75f },
        { "사파이어", 0.76f },
        { "루비", 0.77f },
        { "다이아", 0.78f }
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
        if (!File.Exists(GameScenePath)) return true;

        string gameYaml = File.ReadAllText(GameScenePath);
        return gameYaml.Contains("globalOreMultiplier: 0.55") &&
               gameYaml.Contains("oreNoiseFrequency: 0.24");
    }

    [MenuItem("Tools/Apply Ore Density Balance")]
    public static void RunSetup()
    {
        if (!File.Exists(GameScenePath))
        {
            Debug.LogError($"[OreDensityBalanceSetup] 씬을 찾을 수 없습니다: {GameScenePath}");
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
            ChunkManager cm = Object.FindAnyObjectByType<ChunkManager>();
            if (cm == null)
            {
                Debug.LogError("[OreDensityBalanceSetup] Game 씬에서 ChunkManager를 찾을 수 없습니다.");
                return;
            }

            SerializedObject so = new SerializedObject(cm);
            so.FindProperty("globalOreMultiplier").floatValue = 0.55f;
            so.FindProperty("oreNoiseFrequency").floatValue = 0.24f;

            SerializedProperty entriesProp = so.FindProperty("oreEntries");
            if (entriesProp != null && entriesProp.isArray)
            {
                for (int i = 0; i < entriesProp.arraySize; i++)
                {
                    SerializedProperty elem = entriesProp.GetArrayElementAtIndex(i);
                    string oreName = elem.FindPropertyRelative("oreName").stringValue;
                    if (TargetThresholds.TryGetValue(oreName, out float targetThreshold))
                    {
                        elem.FindPropertyRelative("noiseThreshold").floatValue = targetThreshold;
                    }
                }
            }

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(cm);
            EditorSceneManager.MarkSceneDirty(gameScene);
            EditorSceneManager.SaveScene(gameScene);
            Debug.Log("[OreDensityBalanceSetup] Game 씬 ChunkManager 광물 밀도 배율(0.55), 광맥 주파수(0.24) 및 10종 광물 임계값 저장 완료.");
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
