using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class ChunkManager : MonoBehaviour
{
    [System.Serializable]
    public class OreSpawnEntry
    {
        public string oreName;
        public TileBase oreTopTile;
        public TileBase oreFrontTile;
        public Color32 oreSpeckColor = new Color32(218, 145, 72, 255);
        [Range(0.5f, 0.95f)] public float noiseThreshold = 0.72f;
        public float noiseOffset = 500f;
        public float minDistanceFromOrigin = 0f;
        public float maxDistanceFromOrigin = 0f;
    }

    [System.Serializable]
    public class StratumIngotEntry
    {
        public float minDistanceFromOrigin = 0f;
        public float maxDistanceFromOrigin = 0f;
        public ItemData ingotItem;
    }

    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform gridParent;
    [SerializeField] private GameObject chunkPrefab;
    [SerializeField] private GameObject droppedItemPrefab;
    [SerializeField] private WorldBiomeGenerator biomeGenerator;

    [Header("Tiles & Mineable Data")]
    [SerializeField] private TileBase groundTile;
    [SerializeField] private TileBase wallTile;
    [SerializeField] private TileBase oreTile;
    [SerializeField] private TileBase wallFrontTile;
    [SerializeField] private TileBase oreFrontTile;
    [SerializeField] private List<OreSpawnEntry> oreEntries = new List<OreSpawnEntry>();
    [SerializeField] private List<TileData> mineableTileList = new List<TileData>();

    [Header("2.5D Core Keeper Style Settings")]
    [SerializeField] private float wallTopHeightOffset = 0.45f;
    [SerializeField] private Color groundBaseTint = new Color(0.78f, 0.75f, 0.72f, 1f);
    [SerializeField] private Color wallTopTint = Color.white;

    [Header("World Settings")]
    [SerializeField] private int chunkSize = 16;
    [SerializeField] private int loadRadius = 2;
    [SerializeField] private float noiseScale = 0.08f;
    [SerializeField] private int seed = 12345;

    [Header("Ore Generation Settings (광물 밀도 및 광맥 크기)")]
    [Range(0.1f, 2.0f)] [SerializeField] private float globalOreMultiplier = 0.55f;
    [Range(0.10f, 0.45f)] [SerializeField] private float oreNoiseFrequency = 0.24f;

    [Header("Fallback Cave Settings (BiomeGenerator 미연결 시)")]
    [SerializeField] private int startRoomRadius = 7;
    [SerializeField] private float cavernScale = 0.048f;
    [SerializeField, Range(0.30f, 0.85f)] private float cavernThreshold = 0.56f;
    [SerializeField] private float tunnelScale = 0.075f;
    [SerializeField, Range(0.50f, 0.98f)] private float tunnelThreshold = 0.87f;

    [Header("Relic Rooms & Chest Loot")]
    [SerializeField] private GameObject chestPrefab;
    [SerializeField] private List<ItemData> relicPool = new List<ItemData>();
    [SerializeField] private ItemData torchItem;
    [SerializeField] private List<StratumIngotEntry> stratumIngots = new List<StratumIngotEntry>();

    private Tilemap groundLayer;
    private Tilemap shadowLayer;
    private Tilemap wallFrontLayer;
    private Tilemap wallTopLayer;

    private HashSet<Vector2Int> loadedChunks = new HashSet<Vector2Int>();
    private HashSet<Vector2Int> spawnedRelicRooms = new HashSet<Vector2Int>();
    private Dictionary<TileBase, TileData> tileDataLookup = new Dictionary<TileBase, TileData>();
    private Dictionary<Vector2Int, TileBase> modifiedWalls = new Dictionary<Vector2Int, TileBase>();
    private Dictionary<Vector2Int, int> currentTileHealth = new Dictionary<Vector2Int, int>();
    private Dictionary<TileBase, TileBase> oreFrontLookup = new Dictionary<TileBase, TileBase>();
    private Dictionary<Vector2Int, GameObject> placedObjects = new Dictionary<Vector2Int, GameObject>();

    private TileBase runtimeWallFrontTile;
    private TileBase runtimeOreFrontTile;
    private TileBase runtimeHardShadowTile;
    private TileBase runtimeInteriorColliderTile;

    private Vector2Int lastPlayerChunk = new Vector2Int(int.MaxValue, int.MaxValue);

    private void Awake()
    {
        if (biomeGenerator == null) biomeGenerator = GetComponent<WorldBiomeGenerator>();

        if (WorldSaveManager.Instance != null && WorldSaveManager.Instance.HasActiveWorld)
        {
            seed = WorldSaveManager.Instance.ActiveWorld.seed;
            if (biomeGenerator != null) biomeGenerator.SetSeed(seed);
        }

        foreach (TileData data in mineableTileList)
        {
            if (data != null && data.tileAsset != null && !tileDataLookup.ContainsKey(data.tileAsset))
            {
                tileDataLookup.Add(data.tileAsset, data);
            }
        }

        // 바이옴 전용 벽 타일도 기본 벽 채광 데이터(WallData)로 채광 가능하도록 등록
        if (biomeGenerator != null && biomeGenerator.biomes != null && wallTile != null &&
            tileDataLookup.TryGetValue(wallTile, out TileData defaultWallData))
        {
            foreach (BiomeDefinition biome in biomeGenerator.biomes)
            {
                if (biome != null && biome.overrideWallTile != null && !tileDataLookup.ContainsKey(biome.overrideWallTile))
                {
                    tileDataLookup.Add(biome.overrideWallTile, defaultWallData);
                }
            }
        }

        BuildProceduralPixelTiles();
        InitializeSharedLayers();
    }

    private void Start()
    {
        if (WorldSaveManager.Instance != null && WorldSaveManager.Instance.HasActiveWorld)
        {
            WorldSaveData data = WorldSaveManager.Instance.ActiveWorld;
            if (!data.isNewWorld)
            {
                ImportWorldState(data);
            }
        }
    }

    private void InitializeSharedLayers()
    {
        Transform parent = gridParent != null ? gridParent : transform;
        groundLayer = GetOrCreateLayer(parent, "GroundTilemap", 0, 0.5f, false);
        groundLayer.color = groundBaseTint;

        shadowLayer = GetOrCreateLayer(parent, "ShadowTilemap", 1, 0.5f, false);
        wallFrontLayer = GetOrCreateLayer(parent, "WallFrontTilemap", 2, 0.5f, true);
        wallTopLayer = GetOrCreateLayer(parent, "WallTopTilemap", 5, 0.5f + wallTopHeightOffset, false);
    }

    private Tilemap GetOrCreateLayer(Transform parent, string layerName, int sortingOrder, float anchorY, bool withCollider)
    {
        Transform tr = parent.Find(layerName);
        GameObject go = tr != null ? tr.gameObject : new GameObject(layerName);
        if (tr == null) go.transform.SetParent(parent, false);
        go.transform.localPosition = Vector3.zero;

        Tilemap tm = go.GetComponent<Tilemap>();
        if (tm == null) tm = go.AddComponent<Tilemap>();
        tm.tileAnchor = new Vector3(0.5f, anchorY, 0f);

        TilemapRenderer tmr = go.GetComponent<TilemapRenderer>();
        if (tmr == null) tmr = go.AddComponent<TilemapRenderer>();
        tmr.sortingOrder = sortingOrder;
        tmr.mode = (sortingOrder == 5)
            ? TilemapRenderer.Mode.Individual
            : TilemapRenderer.Mode.Chunk;

        if (withCollider)
        {
            Rigidbody2D rb = go.GetComponent<Rigidbody2D>();
            if (rb == null) rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Static;

            TilemapCollider2D tmc = go.GetComponent<TilemapCollider2D>();
            if (tmc == null) tmc = go.AddComponent<TilemapCollider2D>();
            tmc.compositeOperation = Collider2D.CompositeOperation.Merge;

            CompositeCollider2D cc = go.GetComponent<CompositeCollider2D>();
            if (cc == null) cc = go.AddComponent<CompositeCollider2D>();
            cc.geometryType = CompositeCollider2D.GeometryType.Outlines;
            cc.edgeRadius = 0.02f;
        }

        return tm;
    }

    private void BuildProceduralPixelTiles()
    {
        runtimeHardShadowTile = CreateHardEdgeShadowTile(3);
        runtimeInteriorColliderTile = CreateInvisibleColliderTile();

        runtimeWallFrontTile = wallFrontTile != null
            ? wallFrontTile
            : CreateStratifiedFrontTile(
                new Color32(118, 122, 130, 255),
                new Color32(88, 92, 100, 255),
                new Color32(64, 67, 74, 255),
                new Color32(28, 30, 35, 255),
                false,
                default
            );

        runtimeOreFrontTile = oreFrontTile != null
            ? oreFrontTile
            : CreateStratifiedFrontTile(
                new Color32(124, 118, 112, 255),
                new Color32(92, 86, 82, 255),
                new Color32(66, 62, 60, 255),
                new Color32(28, 26, 28, 255),
                true,
                new Color32(218, 145, 72, 255)
            );

        oreFrontLookup.Clear();
        foreach (OreSpawnEntry entry in oreEntries)
        {
            if (entry.oreTopTile == null || oreFrontLookup.ContainsKey(entry.oreTopTile)) continue;

            TileBase front = entry.oreFrontTile != null
                ? entry.oreFrontTile
                : CreateFrontFromTopTile(entry.oreTopTile, entry.oreSpeckColor);

            oreFrontLookup.Add(entry.oreTopTile, front);
        }
    }

    private Tile CreateInvisibleColliderTile()
    {
        Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.SetPixels32(new Color32[16 * 16]);
        tex.Apply();

        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
        Tile tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = sprite;
        tile.colliderType = Tile.ColliderType.Grid;
        return tile;
    }

    private Tile CreateHardEdgeShadowTile(int shadowPixelHeight)
    {
        Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;

        Color32 clear = new Color32(0, 0, 0, 0);
        Color32 shadow = new Color32(16, 14, 22, 175);

        for (int y = 0; y < 16; y++)
        {
            bool isShadowRow = y >= (16 - shadowPixelHeight);
            for (int x = 0; x < 16; x++)
            {
                tex.SetPixel(x, y, isShadowRow ? shadow : clear);
            }
        }
        tex.Apply();

        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
        Tile tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = sprite;
        tile.colliderType = Tile.ColliderType.None;
        return tile;
    }

    private Tile CreateStratifiedFrontTile(Color32 cLight, Color32 cMid, Color32 cDark, Color32 cOutline, bool hasOreSpecks, Color32 cOre)
    {
        Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 16; x++)
            {
                if (y == 0) tex.SetPixel(x, y, cOutline);
                else if (y == 7) tex.SetPixel(x, y, cLight);
                else if (y == 4 && (x % 5 != 0)) tex.SetPixel(x, y, cDark);
                else if (hasOreSpecks && IsOreSpeckPixel(x, y))
                    tex.SetPixel(x, y, cOre);
                else if (hasOreSpecks && IsOreShadowPixel(x, y))
                    tex.SetPixel(x, y, cOutline);
                else tex.SetPixel(x, y, ((x + y * 3) % 7 == 0) ? cDark : cMid);
            }
        }
        tex.Apply();

        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
        Tile tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = sprite;
        tile.colliderType = Tile.ColliderType.Grid;
        return tile;
    }

    private TileBase CreateFrontFromTopTile(TileBase topTile, Color32 fallbackOreColor)
    {
        Sprite topSprite = null;
        if (topTile is Tile standardTile)
        {
            topSprite = standardTile.sprite;
        }
        else if (topTile is RuleTile ruleTile)
        {
            topSprite = ruleTile.m_DefaultSprite;
        }
        else if (topTile is AutoTile autoTile)
        {
            topSprite = autoTile.m_DefaultSprite;
        }

        if (topSprite == null || topSprite.texture == null || !topSprite.texture.isReadable)
        {
            return CreateStratifiedFrontTile(
                new Color32(118, 122, 130, 255),
                new Color32(88, 92, 100, 255),
                new Color32(64, 67, 74, 255),
                new Color32(28, 30, 35, 255),
                true,
                fallbackOreColor
            );
        }

        Rect rect = topSprite.textureRect;
        int srcW = Mathf.RoundToInt(rect.width);
        int srcH = Mathf.RoundToInt(rect.height);
        int startX = Mathf.RoundToInt(rect.x);
        int startY = Mathf.RoundToInt(rect.y);

        int outSize = 64;
        int visibleFrontHeight = Mathf.RoundToInt(outSize * wallTopHeightOffset);
        int dotScale = 4;

        Texture2D tex = new Texture2D(outSize, outSize, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < outSize; y++)
        {
            int snappedY = (y / dotScale) * dotScale;
            float v = Mathf.Clamp01((float)snappedY / Mathf.Max(1, visibleFrontHeight - dotScale));
            int sampleY = startY + Mathf.Clamp(Mathf.FloorToInt(v * (srcH - 1)), 0, srcH - 1);

            for (int x = 0; x < outSize; x++)
            {
                int snappedX = (x / dotScale) * dotScale;
                float u = (float)snappedX / outSize;
                int sampleX = startX + Mathf.Clamp(Mathf.FloorToInt(u * srcW), 0, srcW - 1);

                Color baseCol = topSprite.texture.GetPixel(sampleX, sampleY);

                if (y < dotScale)
                {
                    baseCol *= 0.24f;
                }
                else if (y >= visibleFrontHeight - dotScale && y < visibleFrontHeight)
                {
                    baseCol *= 0.85f;
                }
                else
                {
                    float shade = (snappedY == 12 && ((snappedX / dotScale) % 5 != 0)) ? 0.50f : 0.65f;
                    baseCol *= shade;
                }

                baseCol.a = 1f;
                tex.SetPixel(x, y, baseCol);
            }
        }
        tex.Apply();

        Sprite frontSprite = Sprite.Create(tex, new Rect(0, 0, outSize, outSize), new Vector2(0.5f, 0.5f), outSize);
        Tile frontTile = ScriptableObject.CreateInstance<Tile>();
        frontTile.sprite = frontSprite;
        frontTile.colliderType = Tile.ColliderType.Grid;
        return frontTile;
    }

    private bool IsOreSpeckPixel(int x, int y)
    {
        return (x == 3 && y == 3) || (x == 4 && y == 3) || (x == 4 && y == 4)
            || (x == 10 && y == 5) || (x == 11 && y == 5) || (x == 11 && y == 6);
    }

    private bool IsOreShadowPixel(int x, int y)
    {
        return (x == 3 && y == 2) || (x == 4 && y == 2)
            || (x == 10 && y == 4) || (x == 11 && y == 4);
    }

    private void Update()
    {
        if (player == null) return;

        Vector2Int currentChunk = WorldToChunkCoord(player.position);

        if (currentChunk != lastPlayerChunk)
        {
            lastPlayerChunk = currentChunk;
            UpdateChunks(currentChunk);
        }
    }

    public Vector2Int WorldToChunkCoord(Vector3 worldPos)
    {
        int x = Mathf.FloorToInt(worldPos.x / chunkSize);
        int y = Mathf.FloorToInt(worldPos.y / chunkSize);
        return new Vector2Int(x, y);
    }

    private void UpdateChunks(Vector2Int centerChunk)
    {
        HashSet<Vector2Int> neededChunks = new HashSet<Vector2Int>();

        for (int x = -loadRadius; x <= loadRadius; x++)
        {
            for (int y = -loadRadius; y <= loadRadius; y++)
            {
                Vector2Int coord = new Vector2Int(centerChunk.x + x, centerChunk.y + y);
                neededChunks.Add(coord);

                if (!loadedChunks.Contains(coord))
                {
                    LoadChunk(coord);
                }
            }
        }

        List<Vector2Int> toUnload = new List<Vector2Int>();
        foreach (Vector2Int coord in loadedChunks)
        {
            if (!neededChunks.Contains(coord))
            {
                toUnload.Add(coord);
            }
        }

        foreach (Vector2Int coord in toUnload)
        {
            UnloadChunk(coord);
        }
    }

    private void LoadChunk(Vector2Int chunkCoord)
    {
        int startX = chunkCoord.x * chunkSize;
        int startY = chunkCoord.y * chunkSize;

        TrySpawnRelicRoomsInChunk(startX, startY);

        BoundsInt bounds = new BoundsInt(startX, startY, 0, chunkSize, chunkSize, 1);
        int total = chunkSize * chunkSize;

        TileBase[] groundTiles = new TileBase[total];
        TileBase[] shadowTiles = new TileBase[total];
        TileBase[] frontTiles = new TileBase[total];
        TileBase[] topTiles = new TileBase[total];

        for (int y = 0; y < chunkSize; y++)
        {
            for (int x = 0; x < chunkSize; x++)
            {
                int idx = y * chunkSize + x;
                int globalX = startX + x;
                int globalY = startY + y;
                Vector2Int globalPos = new Vector2Int(globalX, globalY);

                BiomeDefinition biome = biomeGenerator != null ? biomeGenerator.GetBiomeAt(globalPos) : null;
                groundTiles[idx] = (biome != null && biome.overrideFloorTile != null)
                    ? biome.overrideFloorTile
                    : groundTile;

                TileBase currentWall = null;
                if (modifiedWalls.TryGetValue(globalPos, out TileBase savedWall))
                {
                    currentWall = savedWall;
                }
                else if (IsWallAt(globalX, globalY))
                {
                    currentWall = GetDefaultWallTileAt(globalX, globalY, biome);
                }

                topTiles[idx] = currentWall;

                if (currentWall != null)
                {
                    if (!IsWallAt(globalX, globalY - 1))
                    {
                        frontTiles[idx] = GetFrontTileForWall(currentWall);
                    }
                    else
                    {
                        frontTiles[idx] = runtimeInteriorColliderTile;
                    }
                }
                else if (IsWallAt(globalX, globalY + 1))
                {
                    shadowTiles[idx] = runtimeHardShadowTile;
                }
            }
        }

        groundLayer.SetTilesBlock(bounds, groundTiles);
        shadowLayer.SetTilesBlock(bounds, shadowTiles);
        wallFrontLayer.SetTilesBlock(bounds, frontTiles);
        wallTopLayer.SetTilesBlock(bounds, topTiles);

        // 바이옴별 바닥·벽 윗면·벽 앞면 색조 적용
        for (int y = 0; y < chunkSize; y++)
        {
            for (int x = 0; x < chunkSize; x++)
            {
                int idx = y * chunkSize + x;
                int globalX = startX + x;
                int globalY = startY + y;
                Vector2Int globalPos = new Vector2Int(globalX, globalY);
                Vector3Int cellPos = new Vector3Int(globalX, globalY, 0);

                BiomeDefinition biome = biomeGenerator != null ? biomeGenerator.GetBiomeAt(globalPos) : null;

                groundLayer.SetTileFlags(cellPos, TileFlags.None);
                groundLayer.SetColor(cellPos, biome != null ? biome.floorTint : Color.white);

                TileBase wall = topTiles[idx];
                if (wall != null)
                {
                    wallTopLayer.SetTileFlags(cellPos, TileFlags.None);
                    wallTopLayer.SetColor(cellPos, GetWallTopColorAt(globalPos, wall, biome));

                    wallFrontLayer.SetTileFlags(cellPos, TileFlags.None);
                    wallFrontLayer.SetColor(cellPos, GetWallFrontColorAt(globalPos, wall, biome));
                }
                else if (!wallTopLayer.HasTile(cellPos) &&
                         !placedObjects.ContainsKey(globalPos) &&
                         !IsInsideSpawnedRelicRoom(globalPos))
                {
                    BiomeDecorGenerator.Instance?.TrySpawnDecorAt(globalPos, seed);
                }
            }
        }

        loadedChunks.Add(chunkCoord);
        RefreshChunkBorderRules(chunkCoord);
        ReapplyBorderColors(chunkCoord, includeInnerWallEdge: true);
    }

    private void UnloadChunk(Vector2Int chunkCoord)
    {
        int startX = chunkCoord.x * chunkSize;
        int startY = chunkCoord.y * chunkSize;
        BoundsInt bounds = new BoundsInt(startX, startY, 0, chunkSize, chunkSize, 1);
        TileBase[] emptyTiles = new TileBase[chunkSize * chunkSize];

        groundLayer.SetTilesBlock(bounds, emptyTiles);
        shadowLayer.SetTilesBlock(bounds, emptyTiles);
        wallFrontLayer.SetTilesBlock(bounds, emptyTiles);
        wallTopLayer.SetTilesBlock(bounds, emptyTiles);

        loadedChunks.Remove(chunkCoord);
        BiomeDecorGenerator.Instance?.UnloadChunkDecors(chunkCoord);
        ReapplyBorderColors(chunkCoord, includeInnerWallEdge: false);
    }

    private bool IsInsideSpawnedRelicRoom(Vector2Int globalPos)
    {
        if (spawnedRelicRooms == null || spawnedRelicRooms.Count == 0) return false;
        int halfExtent = biomeGenerator != null ? biomeGenerator.RelicRoomHalfExtent + 1 : 4;
        foreach (Vector2Int center in spawnedRelicRooms)
        {
            if (Mathf.Abs(globalPos.x - center.x) <= halfExtent &&
                Mathf.Abs(globalPos.y - center.y) <= halfExtent)
            {
                return true;
            }
        }
        return false;
    }

    private void RefreshChunkBorderRules(Vector2Int chunkCoord)
    {
        int startX = chunkCoord.x * chunkSize;
        int startY = chunkCoord.y * chunkSize;

        for (int i = -1; i <= chunkSize; i++)
        {
            wallTopLayer.RefreshTile(new Vector3Int(startX + i, startY - 1, 0));
            wallTopLayer.RefreshTile(new Vector3Int(startX + i, startY, 0));
            wallTopLayer.RefreshTile(new Vector3Int(startX + i, startY + chunkSize - 1, 0));
            wallTopLayer.RefreshTile(new Vector3Int(startX + i, startY + chunkSize, 0));

            wallTopLayer.RefreshTile(new Vector3Int(startX - 1, startY + i, 0));
            wallTopLayer.RefreshTile(new Vector3Int(startX, startY + i, 0));
            wallTopLayer.RefreshTile(new Vector3Int(startX + chunkSize - 1, startY + i, 0));
            wallTopLayer.RefreshTile(new Vector3Int(startX + chunkSize, startY + i, 0));
        }
    }

    private bool IsNaturalOpenAt(int globalX, int globalY)
    {
        Vector2Int pos = new Vector2Int(globalX, globalY);
        if (biomeGenerator != null)
        {
            BiomeDefinition biome = biomeGenerator.GetBiomeAt(pos);
            return biomeGenerator.IsOpenCavern(pos, biome);
        }

        int startRadiusSqr = startRoomRadius * startRoomRadius;
        Vector2Int coreDelta = pos - new Vector2Int(0, 3);
        if (pos.sqrMagnitude <= startRadiusSqr || coreDelta.sqrMagnitude <= startRadiusSqr)
            return true;

        float cavernNoise = Mathf.PerlinNoise((globalX + seed) * cavernScale, (globalY + seed) * cavernScale);
        if (cavernNoise >= cavernThreshold)
            return true;

        float rawTunnel = Mathf.PerlinNoise((globalX + seed + 1373f) * tunnelScale, (globalY + seed - 911f) * tunnelScale);
        float ridgeNoise = 1f - Mathf.Abs(rawTunnel * 2f - 1f);
        return ridgeNoise >= tunnelThreshold;
    }

    private bool IsExposedToNaturalCavern(int globalX, int globalY)
    {
        return IsNaturalOpenAt(globalX + 1, globalY) ||
               IsNaturalOpenAt(globalX - 1, globalY) ||
               IsNaturalOpenAt(globalX, globalY + 1) ||
               IsNaturalOpenAt(globalX, globalY - 1);
    }

    private bool IsWallAt(int globalX, int globalY)
    {
        Vector2Int pos = new Vector2Int(globalX, globalY);
        if (modifiedWalls.TryGetValue(pos, out TileBase saved))
            return saved != null;

        return !IsNaturalOpenAt(globalX, globalY);
    }

    private TileBase GetFrontTileForWall(TileBase topTile)
    {
        if (topTile != null && oreFrontLookup.TryGetValue(topTile, out TileBase customOreFront))
            return customOreFront;

        return (topTile == oreTile && oreTile != null) ? runtimeOreFrontTile : runtimeWallFrontTile;
    }

    private float ApplyGlobalOreMultiplier(float baseThreshold)
    {
        float clampedMult = Mathf.Clamp(globalOreMultiplier, 0.1f, 2.0f);
        // Perlin 노이즈 꼬리 확률은 임계값에 따라 지수적으로 감소하므로 로그 환산으로 배율 반영
        float deltaThreshold = -0.055f * Mathf.Log(clampedMult);
        return Mathf.Clamp(baseThreshold + deltaThreshold, 0.50f, 0.94f);
    }

    private TileBase GetDefaultWallTileAt(int globalX, int globalY, BiomeDefinition biome)
    {
        Vector2Int pos = new Vector2Int(globalX, globalY);
        if (biomeGenerator != null && biomeGenerator.IsRelicWallAt(pos))
        {
            return wallTile;
        }

        Vector2 seedOffset = biomeGenerator != null
            ? biomeGenerator.NoiseOffset
            : new Vector2(seed, seed);

        if (oreEntries != null && oreEntries.Count > 0)
        {
            float distFromOrigin = Mathf.Sqrt(globalX * globalX + globalY * globalY);

            for (int i = oreEntries.Count - 1; i >= 0; i--)
            {
                OreSpawnEntry entry = oreEntries[i];
                if (entry.oreTopTile == null || distFromOrigin < entry.minDistanceFromOrigin) continue;
                if (entry.maxDistanceFromOrigin > 0f && distFromOrigin > entry.maxDistanceFromOrigin) continue;
                if (biomeGenerator != null && !biomeGenerator.IsOreAllowed(entry.oreName, biome)) continue;

                float oreNoise = Mathf.PerlinNoise(
                    (globalX + seedOffset.x + entry.noiseOffset) * oreNoiseFrequency,
                    (globalY + seedOffset.y + entry.noiseOffset) * oreNoiseFrequency
                );

                float effectiveThreshold = ApplyGlobalOreMultiplier(entry.noiseThreshold);
                if (oreNoise > effectiveThreshold)
                {
                    return entry.oreTopTile;
                }
            }

            return (biome != null && biome.overrideWallTile != null) ? biome.overrideWallTile : wallTile;
        }

        float fallbackNoise = Mathf.PerlinNoise(
            (globalX + seedOffset.x + 500f) * oreNoiseFrequency,
            (globalY + seedOffset.y + 500f) * oreNoiseFrequency
        );
        TileBase preferredWall = (biome != null && biome.overrideWallTile != null) ? biome.overrideWallTile : wallTile;
        return (oreTile != null && fallbackNoise > ApplyGlobalOreMultiplier(0.72f)) ? oreTile : preferredWall;
    }

    private Color GetWallTopColorAt(Vector2Int globalPos, TileBase tile, BiomeDefinition cachedBiome = null)
    {
        if (tile == null || IsOreTile(tile)) return wallTopTint;
        if (biomeGenerator != null && biomeGenerator.IsRelicWallAt(globalPos))
            return wallTopTint * biomeGenerator.RelicWallTint;

        BiomeDefinition biome = cachedBiome ?? (biomeGenerator != null ? biomeGenerator.GetBiomeAt(globalPos) : null);
        return biome != null ? wallTopTint * biome.wallTint : wallTopTint;
    }

    private Color GetWallFrontColorAt(Vector2Int globalPos, TileBase tile, BiomeDefinition cachedBiome = null)
    {
        if (tile == null || IsOreTile(tile)) return Color.white;
        if (biomeGenerator != null && biomeGenerator.IsRelicWallAt(globalPos))
            return biomeGenerator.RelicWallTint;

        BiomeDefinition biome = cachedBiome ?? (biomeGenerator != null ? biomeGenerator.GetBiomeAt(globalPos) : null);
        return biome != null ? biome.wallTint : Color.white;
    }

    private Color GetWallTopDisplayColor(Vector2Int globalPos, TileBase tile, BiomeDefinition cachedBiome = null)
    {
        Color baseTop = GetWallTopColorAt(globalPos, tile, cachedBiome);
        if (currentTileHealth.TryGetValue(globalPos, out int hp) &&
            tileDataLookup.TryGetValue(tile, out TileData data))
        {
            int maxHp = GetMaxTileHealthAt(globalPos, data);
            float ratio = (float)hp / Mathf.Max(1, maxHp);
            return Color.Lerp(baseTop * 0.45f, baseTop, ratio);
        }
        return baseTop;
    }

    private void ReapplyBorderColors(Vector2Int chunkCoord, bool includeInnerWallEdge)
    {
        int startX = chunkCoord.x * chunkSize;
        int startY = chunkCoord.y * chunkSize;
        int minOffset = -1;
        int maxOffset = chunkSize;

        for (int y = minOffset; y <= maxOffset; y++)
        {
            for (int x = minOffset; x <= maxOffset; x++)
            {
                bool isOuterRing = x == -1 || x == chunkSize || y == -1 || y == chunkSize;
                bool isInnerEdge = !isOuterRing && (x == 0 || x == chunkSize - 1 || y == 0 || y == chunkSize - 1);

                if (!isOuterRing && !(includeInnerWallEdge && isInnerEdge))
                    continue;

                Vector2Int globalPos = new Vector2Int(startX + x, startY + y);
                Vector3Int cellPos = new Vector3Int(globalPos.x, globalPos.y, 0);
                BiomeDefinition biome = biomeGenerator != null ? biomeGenerator.GetBiomeAt(globalPos) : null;

                if (isOuterRing && groundLayer.HasTile(cellPos))
                {
                    groundLayer.SetTileFlags(cellPos, TileFlags.None);
                    groundLayer.SetColor(cellPos, biome != null ? biome.floorTint : Color.white);
                }

                TileBase wall = wallTopLayer.GetTile(cellPos);
                if (wall != null)
                {
                    wallTopLayer.SetTileFlags(cellPos, TileFlags.None);
                    wallTopLayer.SetColor(cellPos, GetWallTopDisplayColor(globalPos, wall, biome));
                }
            }
        }
    }

    private int GetMaxTileHealthAt(Vector2Int globalPos, TileData data)
    {
        if (data == null) return 1;
        if (biomeGenerator == null || IsOreTile(data.tileAsset)) return data.maxHealth;

        BiomeDefinition biome = biomeGenerator.GetBiomeAt(globalPos);
        float mult = biome != null ? Mathf.Max(0.1f, biome.wallHealthMultiplier) : 1f;
        return Mathf.Max(1, Mathf.RoundToInt(data.maxHealth * mult));
    }

    public bool HasMineableTile(Vector2Int globalTilePos)
    {
        if (placedObjects.ContainsKey(globalTilePos))
            return true;

        Vector3Int cellPos = new Vector3Int(globalTilePos.x, globalTilePos.y, 0);
        TileBase tile = wallTopLayer.GetTile(cellPos);
        return tile != null && tileDataLookup.ContainsKey(tile);
    }

    public bool DamageTile(Vector2Int globalTilePos, int damage)
    {
        // 1) 설치물(횃불, 작업대, 상자) 채광
        if (placedObjects.TryGetValue(globalTilePos, out GameObject placedObj) && placedObj != null)
        {
            if (placedObj.TryGetComponent(out PlaceableObject placeable))
            {
                bool broken = placeable.TakeDamage(damage);
                if (broken)
                {
                    placedObjects.Remove(globalTilePos);
                    placeable.OnBroken(this);
                    Destroy(placedObj);
                    if (SFXManager.Instance != null) SFXManager.Instance.PlayStoneBreak();
                }
                else
                {
                    if (SFXManager.Instance != null) SFXManager.Instance.PlayStoneHit();
                }
                return true;
            }
        }

        // 2) 벽/광석 타일 채광
        Vector3Int cellPos = new Vector3Int(globalTilePos.x, globalTilePos.y, 0);
        TileBase currentTile = wallTopLayer.GetTile(cellPos);
        if (currentTile == null || !tileDataLookup.TryGetValue(currentTile, out TileData data))
            return false;

        if (damage < data.requiredMiningPower)
            return false;

        int maxHp = GetMaxTileHealthAt(globalTilePos, data);
        if (!currentTileHealth.TryGetValue(globalTilePos, out int hp))
        {
            hp = maxHp;
        }

        hp -= damage;

        if (hp > 0)
        {
            currentTileHealth[globalTilePos] = hp;
            float ratio = (float)hp / maxHp;

            Color baseTop = GetWallTopColorAt(globalTilePos, currentTile);
            wallTopLayer.SetTileFlags(cellPos, TileFlags.None);
            wallTopLayer.SetColor(cellPos, Color.Lerp(baseTop * 0.45f, baseTop, ratio));

            Color baseFront = GetWallFrontColorAt(globalTilePos, currentTile);
            wallFrontLayer.SetTileFlags(cellPos, TileFlags.None);
            wallFrontLayer.SetColor(cellPos, Color.Lerp(baseFront * 0.5f, baseFront, ratio));

            if (SFXManager.Instance != null)
            {
                if (IsOreTile(currentTile)) SFXManager.Instance.PlayOreHit();
                else SFXManager.Instance.PlayStoneHit();
            }
        }
        else
        {
            if (SFXManager.Instance != null)
            {
                if (IsOreTile(currentTile)) SFXManager.Instance.PlayOreBreak();
                else SFXManager.Instance.PlayStoneBreak();
            }

            currentTileHealth.Remove(globalTilePos);
            modifiedWalls[globalTilePos] = null;

            wallTopLayer.SetTileFlags(cellPos, TileFlags.None);
            wallTopLayer.SetColor(cellPos, wallTopTint);
            wallTopLayer.SetTile(cellPos, null);

            wallFrontLayer.SetTileFlags(cellPos, TileFlags.None);
            wallFrontLayer.SetColor(cellPos, Color.white);
            wallFrontLayer.SetTile(cellPos, null);

            if (wallFrontLayer.TryGetComponent(out CompositeCollider2D composite))
            {
                composite.GenerateGeometry();
            }

            SpawnDroppedItem(globalTilePos, data);

            RefreshWallVisualsAt(globalTilePos + Vector2Int.up);
            RefreshWallVisualsAt(globalTilePos);
            RefreshWallVisualsAt(globalTilePos + Vector2Int.down);

            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    Vector2Int nPos = new Vector2Int(globalTilePos.x + dx, globalTilePos.y + dy);
                    Vector3Int nCell = new Vector3Int(nPos.x, nPos.y, 0);
                    wallTopLayer.RefreshTile(nCell);

                    TileBase nWall = wallTopLayer.GetTile(nCell);
                    if (nWall != null)
                    {
                        wallTopLayer.SetTileFlags(nCell, TileFlags.None);
                        wallTopLayer.SetColor(nCell, GetWallTopDisplayColor(nPos, nWall));
                    }
                }
            }
        }

        return true;
    }

    private bool IsOreTile(TileBase tile)
    {
        if (tile == null) return false;
        if (tile == oreTile) return true;
        return oreFrontLookup.ContainsKey(tile);
    }

    private void RefreshWallVisualsAt(Vector2Int globalPos)
    {
        Vector3Int cellPos = new Vector3Int(globalPos.x, globalPos.y, 0);
        TileBase top = wallTopLayer.GetTile(cellPos);

        if (top != null)
        {
            bool exposedSouth = !IsWallAt(globalPos.x, globalPos.y - 1);
            TileBase front = exposedSouth
                ? GetFrontTileForWall(top)
                : runtimeInteriorColliderTile;
            wallFrontLayer.SetTile(cellPos, front);
            wallFrontLayer.SetTileFlags(cellPos, TileFlags.None);
            wallFrontLayer.SetColor(cellPos, GetWallFrontColorAt(globalPos, top));
            shadowLayer.SetTile(cellPos, null);
        }
        else
        {
            wallFrontLayer.SetTile(cellPos, null);
            bool hasNorthWall = IsWallAt(globalPos.x, globalPos.y + 1);
            shadowLayer.SetTile(cellPos, hasNorthWall ? runtimeHardShadowTile : null);
        }

        if (wallFrontLayer.TryGetComponent(out CompositeCollider2D composite))
        {
            composite.GenerateGeometry();
        }
    }

    private void SpawnDroppedItem(Vector2Int globalTilePos, TileData data)
    {
        if (data == null) return;
        Vector3 spawnPos = new Vector3(globalTilePos.x + 0.5f, globalTilePos.y + 0.5f, 0f);
        SpawnDroppedItem(spawnPos, data.dropItem, data.dropAmount);
    }

    public void SpawnDroppedItem(Vector3 worldPos, ItemData item, int amount)
    {
        if (droppedItemPrefab == null || item == null || amount <= 0) return;

        Vector2 scatter = Random.insideUnitCircle * 0.22f;
        GameObject itemObj = Instantiate(droppedItemPrefab, worldPos + (Vector3)scatter, Quaternion.identity);

        if (itemObj.TryGetComponent(out DroppedItem droppedItem))
        {
            droppedItem.Initialize(item, amount);
        }
    }

    public bool CanPlaceAt(Vector2Int globalTilePos)
    {
        if (wallTopLayer == null) return false;
        Vector3Int cellPos = new Vector3Int(globalTilePos.x, globalTilePos.y, 0);

        return wallTopLayer.GetTile(cellPos) == null && !placedObjects.ContainsKey(globalTilePos);
    }

    public void RegisterPlacedObject(Vector2Int globalTilePos, GameObject obj)
    {
        placedObjects[globalTilePos] = obj;
        BiomeDecorGenerator.Instance?.RemoveDecorAt(globalTilePos);
    }

    public GameObject GetPlacedObjectAt(Vector2Int globalTilePos)
    {
        placedObjects.TryGetValue(globalTilePos, out GameObject obj);
        return obj;
    }

    public void RemovePlacedObject(Vector2Int globalTilePos)
    {
        placedObjects.Remove(globalTilePos);
    }

    public void ExportWorldState(WorldSaveData data)
    {
        if (data == null) return;

        data.modifiedWalls.Clear();
        foreach (var kv in modifiedWalls)
        {
            data.modifiedWalls.Add(new SavedWallTile
            {
                x = kv.Key.x,
                y = kv.Key.y,
                isBroken = kv.Value == null,
                tileName = kv.Value != null ? kv.Value.name : ""
            });
        }

        data.spawnedRelicRooms = new List<Vector2Int>(spawnedRelicRooms);
        data.placedObjects.Clear();

        foreach (var kv in placedObjects)
        {
            if (kv.Value == null) continue;
            SavedPlacedObject savedObj = new SavedPlacedObject
            {
                x = kv.Key.x,
                y = kv.Key.y,
                prefabId = kv.Value.name.Replace("(Clone)", "").Trim()
            };

            if (kv.Value.TryGetComponent(out Chest chest))
            {
                savedObj.chestSlots = chest.ExportChestSlotsForSave();
            }
            data.placedObjects.Add(savedObj);
        }
    }

    public void ImportWorldState(WorldSaveData data)
    {
        if (data == null || WorldSaveManager.Instance == null) return;

        modifiedWalls.Clear();
        if (data.modifiedWalls != null)
        {
            for (int i = 0; i < data.modifiedWalls.Count; i++)
            {
                SavedWallTile w = data.modifiedWalls[i];
                Vector2Int pos = new Vector2Int(w.x, w.y);
                modifiedWalls[pos] = w.isBroken ? null : WorldSaveManager.Instance.ResolveTile(w.tileName);
            }
        }

        spawnedRelicRooms = data.spawnedRelicRooms != null
            ? new HashSet<Vector2Int>(data.spawnedRelicRooms)
            : new HashSet<Vector2Int>();

        if (data.placedObjects != null)
        {
            for (int i = 0; i < data.placedObjects.Count; i++)
            {
                SavedPlacedObject p = data.placedObjects[i];
                Vector2Int pos = new Vector2Int(p.x, p.y);
                GameObject prefab = WorldSaveManager.Instance.ResolvePrefab(p.prefabId);
                if (prefab == null) continue;

                Vector3 worldPos = new Vector3(pos.x + 0.5f, pos.y + 0.5f, 0f);
                GameObject obj = Instantiate(prefab, worldPos, Quaternion.identity);
                RegisterPlacedObject(pos, obj);

                if (obj.TryGetComponent(out PlaceableObject placeable))
                    placeable.gridPos = pos;

                if (obj.TryGetComponent(out Chest chest))
                    chest.ImportChestSlotsFromSave(p.chestSlots);
            }
        }

        if (player != null)
        {
            player.position = data.playerPosition;
        }
    }

    private void TrySpawnRelicRoomsInChunk(int startX, int startY)
    {
        if (biomeGenerator == null) return;

        List<WorldBiomeGenerator.RelicRoomInfo> rooms = biomeGenerator.GetRelicRoomsInBounds(
            startX,
            startY,
            startX + chunkSize - 1,
            startY + chunkSize - 1
        );

        int halfExtent = biomeGenerator.RelicRoomHalfExtent;
        int wallRadius = halfExtent + 1;

        for (int i = 0; i < rooms.Count; i++)
        {
            WorldBiomeGenerator.RelicRoomInfo room = rooms[i];
            if (spawnedRelicRooms.Contains(room.center)) continue;

            spawnedRelicRooms.Add(room.center);

            // 방 내부(-3 ~ +3) 및 출입구 타일을 빈 바닥으로 확정 기록해 청크 재로드 시에도 형태 유지
            for (int dx = -wallRadius; dx <= wallRadius; dx++)
            {
                for (int dy = -wallRadius; dy <= wallRadius; dy++)
                {
                    int maxAbs = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy));
                    bool isInterior = maxAbs <= halfExtent;
                    bool isDoorway = maxAbs == wallRadius && biomeGenerator.IsEntranceTile(room, dx, dy);

                    if (!isInterior && !isDoorway) continue;

                    Vector2Int pos = new Vector2Int(room.center.x + dx, room.center.y + dy);
                    if (!modifiedWalls.ContainsKey(pos))
                    {
                        modifiedWalls[pos] = null;
                    }
                }
            }

            if (chestPrefab != null && !placedObjects.ContainsKey(room.center))
            {
                Vector3 chestPos = new Vector3(room.center.x + 0.5f, room.center.y + 0.5f, 0f);
                GameObject chestObj = Instantiate(chestPrefab, chestPos, Quaternion.identity);
                RegisterPlacedObject(room.center, chestObj);

                if (chestObj.TryGetComponent(out PlaceableObject placeable))
                {
                    placeable.gridPos = room.center;
                }

                if (chestObj.TryGetComponent(out Chest chest))
                {
                    PopulateRelicChest(chest, room);
                }
            }
        }
    }

    private void PopulateRelicChest(Chest chest, WorldBiomeGenerator.RelicRoomInfo room)
    {
        chest.EnsureSlotsInitialized();
        System.Random prng = new System.Random(room.roomSeed ^ 0x517cc1b7);

        ItemData relic = PickValidRelic(prng);
        if (relic != null)
        {
            chest.SetSlotItem(0, relic, 1);
        }

        int slotIndex = 1;
        if (torchItem != null)
        {
            int torchCount = prng.Next(3, 6);
            chest.SetSlotItem(slotIndex++, torchItem, torchCount);
        }

        ItemData ingot = PickStratumIngot(room.center.magnitude, prng);
        if (ingot != null && slotIndex < chest.slotCount)
        {
            int ingotCount = prng.Next(1, 3);
            chest.SetSlotItem(slotIndex, ingot, ingotCount);
        }
    }

    private ItemData PickValidRelic(System.Random prng)
    {
        if (relicPool == null || relicPool.Count == 0) return null;

        List<ItemData> valid = new List<ItemData>(relicPool.Count);
        for (int i = 0; i < relicPool.Count; i++)
        {
            if (relicPool[i] != null) valid.Add(relicPool[i]);
        }

        if (valid.Count == 0) return null;
        return valid[prng.Next(0, valid.Count)];
    }

    private ItemData PickStratumIngot(float distanceFromOrigin, System.Random prng)
    {
        if (stratumIngots == null || stratumIngots.Count == 0) return null;

        List<ItemData> candidates = new List<ItemData>();
        for (int i = 0; i < stratumIngots.Count; i++)
        {
            StratumIngotEntry entry = stratumIngots[i];
            if (entry == null || entry.ingotItem == null) continue;
            if (distanceFromOrigin < entry.minDistanceFromOrigin) continue;
            if (entry.maxDistanceFromOrigin > 0f && distanceFromOrigin > entry.maxDistanceFromOrigin) continue;
            candidates.Add(entry.ingotItem);
        }

        if (candidates.Count == 0)
        {
            for (int i = 0; i < stratumIngots.Count; i++)
            {
                if (stratumIngots[i] != null && stratumIngots[i].ingotItem != null)
                {
                    candidates.Add(stratumIngots[i].ingotItem);
                }
            }
        }

        if (candidates.Count == 0) return null;
        return candidates[prng.Next(0, candidates.Count)];
    }
}