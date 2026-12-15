using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public class WorldSaveManager : MonoBehaviour
{
    public static WorldSaveManager Instance { get; private set; }

    [Header("Scene Names")]
    [SerializeField] private string titleSceneName = "TitleScene";
    [SerializeField] private string gameSceneName = "Game";

    [Header("Asset Registries (저장/복원용 에셋 연결)")]
    [SerializeField] private List<ItemData> allItems = new List<ItemData>();
    [SerializeField] private List<TileBase> allPlaceableTiles = new List<TileBase>();
    [SerializeField] private List<GameObject> allPlaceablePrefabs = new List<GameObject>();

    public WorldSaveData ActiveWorld { get; private set; }
    public bool HasActiveWorld => ActiveWorld != null;

    private string SaveFolderPath => Path.Combine(Application.persistentDataPath, "Saves");

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (!Directory.Exists(SaveFolderPath))
        {
            Directory.CreateDirectory(SaveFolderPath);
        }
    }

    // 모든 저장된 월드 목록 불러오기 (최신순)
    public List<WorldSaveData> GetAllSavedWorlds()
    {
        List<WorldSaveData> list = new List<WorldSaveData>();
        if (!Directory.Exists(SaveFolderPath)) return list;

        string[] files = Directory.GetFiles(SaveFolderPath, "*.json");
        for (int i = 0; i < files.Length; i++)
        {
            try
            {
                string json = File.ReadAllText(files[i]);
                WorldSaveData data = JsonUtility.FromJson<WorldSaveData>(json);
                if (data != null && !string.IsNullOrEmpty(data.worldId))
                {
                    list.Add(data);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"세이브 파일 읽기 실패: {files[i]} / {e.Message}");
            }
        }

        list.Sort((a, b) => string.CompareOrdinal(b.lastPlayedAt, a.lastPlayedAt));
        return list;
    }

    // 새 월드 생성 후 게임 씬으로 진입
    public void CreateAndStartNewWorld(string worldName, string seedInput)
    {
        string finalName = string.IsNullOrWhiteSpace(worldName) ? "새로운 지하세계" : worldName.Trim();
        int finalSeed = ParseOrGenerateSeed(seedInput);

        WorldSaveData newData = new WorldSaveData
        {
            worldId = DateTime.Now.ToString("yyyyMMdd_HHmmss_") + UnityEngine.Random.Range(100, 999),
            worldName = finalName,
            seed = finalSeed,
            lastPlayedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
            isNewWorld = true,
            playerPosition = Vector3.zero
        };

        ActiveWorld = newData;
        WriteWorldFile(newData);
        SceneManager.LoadScene(gameSceneName);
    }

    // 기존 월드 불러오기 후 게임 씬으로 진입
    public void LoadAndStartWorld(string worldId)
    {
        string path = GetFilePath(worldId);
        if (!File.Exists(path)) return;

        string json = File.ReadAllText(path);
        WorldSaveData loaded = JsonUtility.FromJson<WorldSaveData>(json);
        if (loaded == null) return;

        loaded.isNewWorld = false;
        ActiveWorld = loaded;
        SceneManager.LoadScene(gameSceneName);
    }

    // 현재 플레이 중인 월드 상태 저장
    public void SaveCurrentWorld()
    {
        if (ActiveWorld == null) return;

        ActiveWorld.isNewWorld = false;
        ActiveWorld.lastPlayedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm");

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            ActiveWorld.playerPosition = playerObj.transform.position;
        }

        if (InventoryManager.Instance != null)
        {
            ActiveWorld.inventorySlots = InventoryManager.Instance.ExportSlotsForSave();
        }

        ChunkManager chunkManager = FindFirstObjectByType<ChunkManager>();
        if (chunkManager != null)
        {
            chunkManager.ExportWorldState(ActiveWorld);
        }

        if (AncientCore.Instance != null)
        {
            AncientCore.Instance.ExportCoreState(ActiveWorld);
        }

        if (MinimapController.Instance != null)
        {
            ActiveWorld.exploredTiles = MinimapController.Instance.ExportExploredTiles();
        }

        WriteWorldFile(ActiveWorld);
    }

    public void SaveAndReturnToHome()
    {
        SaveCurrentWorld();
        Time.timeScale = 1f;
        SceneManager.LoadScene(titleSceneName);
    }

    public void DeleteWorld(string worldId)
    {
        string path = GetFilePath(worldId);
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    public ItemData ResolveItem(string itemName)
    {
        if (string.IsNullOrEmpty(itemName)) return null;
        for (int i = 0; i < allItems.Count; i++)
        {
            if (allItems[i] != null && (allItems[i].itemName == itemName || allItems[i].name == itemName))
                return allItems[i];
        }
        return null;
    }

    public TileBase ResolveTile(string tileName)
    {
        if (string.IsNullOrEmpty(tileName)) return null;
        for (int i = 0; i < allPlaceableTiles.Count; i++)
        {
            if (allPlaceableTiles[i] != null && allPlaceableTiles[i].name == tileName)
                return allPlaceableTiles[i];
        }
        return null;
    }

    public GameObject ResolvePrefab(string prefabId)
    {
        if (string.IsNullOrEmpty(prefabId)) return null;
        for (int i = 0; i < allPlaceablePrefabs.Count; i++)
        {
            if (allPlaceablePrefabs[i] != null && allPlaceablePrefabs[i].name == prefabId)
                return allPlaceablePrefabs[i];
        }
        return null;
    }

    private void WriteWorldFile(WorldSaveData data)
    {
        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(GetFilePath(data.worldId), json);
    }

    private string GetFilePath(string worldId)
    {
        return Path.Combine(SaveFolderPath, worldId + ".json");
    }

    private int ParseOrGenerateSeed(string seedInput)
    {
        if (string.IsNullOrWhiteSpace(seedInput))
            return UnityEngine.Random.Range(10000, 999999);

        if (int.TryParse(seedInput.Trim(), out int numericSeed))
            return numericSeed;

        return Mathf.Abs(seedInput.Trim().GetHashCode());
    }
}