using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class WorldSaveData
{
    public string worldId;
    public string worldName;
    public int seed;
    public string lastPlayedAt;
    public bool isNewWorld = true;

    // 플레이어 & 인벤토리
    public Vector3 playerPosition = Vector3.zero;
    public List<SavedItemSlot> inventorySlots = new List<SavedItemSlot>();

    // 월드 지형 & 유물 방
    public List<SavedWallTile> modifiedWalls = new List<SavedWallTile>();
    public List<Vector2Int> spawnedRelicRooms = new List<Vector2Int>();
    public List<Vector2Int> exploredTiles = new List<Vector2Int>();

    // 설치 오브젝트 & 상자
    public List<SavedPlacedObject> placedObjects = new List<SavedPlacedObject>();

    // 고대 대지 코어 상태
    public bool[] coreSocketsActivated;
    public bool coreIsAwakened;
    public bool coreRewardDropped;
}

[Serializable]
public class SavedItemSlot
{
    public int slotIndex;
    public string itemName;
    public int amount;
}

[Serializable]
public class SavedWallTile
{
    public int x;
    public int y;
    public bool isBroken;
    public string tileName;
}

[Serializable]
public class SavedPlacedObject
{
    public int x;
    public int y;
    public string prefabId;
    public List<SavedItemSlot> chestSlots = new List<SavedItemSlot>();
}