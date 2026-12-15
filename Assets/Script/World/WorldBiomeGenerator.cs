using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

[Serializable]
public class BiomeDefinition
{
    public string biomeName = "흙 동굴";
    public float minDistance = 0f;

    [Header("Visuals (타일이 비어있으면 기본 타일에 색상만 입힘)")]
    public TileBase overrideWallTile;
    public TileBase overrideFloorTile;
    public Color wallTint = Color.white;
    public Color floorTint = Color.white;

    [Header("Terrain & Caverns")]
    [Tooltip("기본 돌 체력에 곱해지는 배수 (깊을수록 단단함)")]
    public float wallHealthMultiplier = 1f;
    [Tooltip("낮을수록 빈 동굴(공동)이 넓게 생성됨 (0.62~0.76 권장)")]
    [Range(0.50f, 0.85f)] public float caveThreshold = 0.72f;

    [Header("Allowed Ores (Ore Entries의 이름과 일치)")]
    public List<string> allowedOreNames = new List<string>();
}

public class WorldBiomeGenerator : MonoBehaviour
{
    [Header("Random World Seed")]
    [Tooltip("체크하면 플레이할 때마다 새로운 랜덤 시드로 맵 생성")]
    [SerializeField] private bool useRandomSeed = true;
    [SerializeField] private int worldSeed = 12345;

    [Header("Spawn & Biome Border")]
    [SerializeField] private int startRoomRadius = 7;
    [SerializeField] private Vector2Int ancientCoreCenter = new Vector2Int(0, 3);
    [SerializeField] private float borderWarpScale = 0.04f;
    [SerializeField] private float borderWarpAmplitude = 10f;

    [Header("Cave Generation (대형 공동 + 연결 통로)")]
    [SerializeField] private float cavernScale = 0.048f;
    [SerializeField, Range(0.30f, 0.85f)] private float cavernThreshold = 0.56f;
    [SerializeField] private float tunnelScale = 0.075f;
    [SerializeField, Range(0.50f, 0.98f)] private float tunnelThreshold = 0.87f;

    [Header("Ancient Relic Rooms")]
    [SerializeField] private int macroGridSize = 48;
    [SerializeField, Range(0f, 1f)] private float relicRoomSpawnChance = 0.65f;
    [SerializeField] private float relicRoomMinDistanceFromSpawn = 22f;
    [SerializeField] private int relicRoomHalfExtent = 3;
    [SerializeField] private Color relicRoomWallTint = new Color(0.68f, 0.66f, 0.78f, 1f);

    [Header("Biomes (거리 오름차순 정렬)")]
    public List<BiomeDefinition> biomes = new List<BiomeDefinition>();

    public struct RelicRoomInfo
    {
        public bool exists;
        public Vector2Int center;
        public int entranceSide;
        public int entranceWidth;
        public int roomSeed;
    }

    private readonly Dictionary<Vector2Int, RelicRoomInfo> relicRoomCache = new Dictionary<Vector2Int, RelicRoomInfo>();
    private bool seedInitialized = false;

    public Vector2 NoiseOffset { get; private set; }
    public Vector2 CaveOffset { get; private set; }
    public Vector2 TunnelOffset { get; private set; }
    public int ActiveSeed { get; private set; }
    public Color RelicWallTint => relicRoomWallTint;
    public int RelicRoomHalfExtent => relicRoomHalfExtent;

    private void Awake()
    {
        if (!seedInitialized)
        {
            InitializeSeed();
        }
    }

    public void SetSeed(int newSeed)
    {
        useRandomSeed = false;
        worldSeed = newSeed;
        ActiveSeed = newSeed;

        System.Random prng = new System.Random(ActiveSeed);
        NoiseOffset = new Vector2(prng.Next(-50000, 50000), prng.Next(-50000, 50000));
        CaveOffset = new Vector2(prng.Next(-50000, 50000), prng.Next(-50000, 50000));
        TunnelOffset = new Vector2(prng.Next(-50000, 50000), prng.Next(-50000, 50000));
        relicRoomCache.Clear();
        seedInitialized = true;
    }

    public void InitializeSeed()
    {
        ActiveSeed = useRandomSeed
            ? UnityEngine.Random.Range(-999999, 999999)
            : worldSeed;

        System.Random prng = new System.Random(ActiveSeed);
        NoiseOffset = new Vector2(prng.Next(-50000, 50000), prng.Next(-50000, 50000));
        CaveOffset = new Vector2(prng.Next(-50000, 50000), prng.Next(-50000, 50000));
        TunnelOffset = new Vector2(prng.Next(-50000, 50000), prng.Next(-50000, 50000));
        relicRoomCache.Clear();
        seedInitialized = true;
    }

    // 해당 타일 좌표의 바이옴 반환 (노이즈 왜곡으로 경계가 자연스럽게 일렁임)
    public BiomeDefinition GetBiomeAt(Vector2Int tilePos)
    {
        if (biomes == null || biomes.Count == 0) return null;

        float dist = tilePos.magnitude;
        float warp = (Mathf.PerlinNoise(
            (tilePos.x + NoiseOffset.x) * borderWarpScale,
            (tilePos.y + NoiseOffset.y) * borderWarpScale
        ) - 0.5f) * 2f * borderWarpAmplitude;

        float effectiveDist = Mathf.Max(0f, dist + warp);

        BiomeDefinition selected = biomes[0];
        for (int i = 0; i < biomes.Count; i++)
        {
            if (effectiveDist >= biomes[i].minDistance)
                selected = biomes[i];
            else
                break;
        }
        return selected;
    }

    // true면 벽 없이 뚫린 지하 빈 동굴(공동/통로)으로 생성
    public bool IsOpenCavern(Vector2Int tilePos, BiomeDefinition biome)
    {
        if (!seedInitialized) InitializeSeed();

        // ① 시작 안전 광장: 시작 지점 (0, 0) 및 고대 코어 (0, 3) 반경 이내
        int startRadiusSqr = startRoomRadius * startRoomRadius;
        if (tilePos.sqrMagnitude <= startRadiusSqr ||
            (tilePos - ancientCoreCenter).sqrMagnitude <= startRadiusSqr)
        {
            return true;
        }

        // 고대 유물 방 내부·외곽 벽·출입구 보존
        if (TryGetRelicRoomAtTile(tilePos, out RelicRoomInfo room))
        {
            int dx = tilePos.x - room.center.x;
            int dy = tilePos.y - room.center.y;
            int maxAbs = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy));

            if (maxAbs <= relicRoomHalfExtent)
                return true;

            if (maxAbs == relicRoomHalfExtent + 1)
                return IsEntranceTile(room, dx, dy);
        }

        // ② 대형 동굴 공동 (저주파 펄린 노이즈)
        float cavernNoise = Mathf.PerlinNoise(
            (tilePos.x + CaveOffset.x) * cavernScale,
            (tilePos.y + CaveOffset.y) * cavernScale
        );
        if (cavernNoise >= cavernThreshold)
            return true;

        // ③ 동굴 연결 통로 (능선 노이즈)
        float rawTunnel = Mathf.PerlinNoise(
            (tilePos.x + TunnelOffset.x) * tunnelScale,
            (tilePos.y + TunnelOffset.y) * tunnelScale
        );
        float ridgeNoise = 1f - Mathf.Abs(rawTunnel * 2f - 1f);
        return ridgeNoise >= tunnelThreshold;
    }

    public bool IsRelicWallAt(Vector2Int tilePos)
    {
        if (!TryGetRelicRoomAtTile(tilePos, out RelicRoomInfo room))
            return false;

        int dx = tilePos.x - room.center.x;
        int dy = tilePos.y - room.center.y;
        int maxAbs = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy));
        return maxAbs == relicRoomHalfExtent + 1 && !IsEntranceTile(room, dx, dy);
    }

    public List<RelicRoomInfo> GetRelicRoomsInBounds(int minX, int minY, int maxX, int maxY)
    {
        List<RelicRoomInfo> rooms = new List<RelicRoomInfo>();
        int minMacroX = FloorDiv(minX, macroGridSize);
        int maxMacroX = FloorDiv(maxX, macroGridSize);
        int minMacroY = FloorDiv(minY, macroGridSize);
        int maxMacroY = FloorDiv(maxY, macroGridSize);

        for (int mx = minMacroX; mx <= maxMacroX; mx++)
        {
            for (int my = minMacroY; my <= maxMacroY; my++)
            {
                RelicRoomInfo room = GetRelicRoomForMacroCell(mx, my);
                if (room.exists &&
                    room.center.x >= minX && room.center.x <= maxX &&
                    room.center.y >= minY && room.center.y <= maxY)
                {
                    rooms.Add(room);
                }
            }
        }
        return rooms;
    }

    public bool IsEntranceTile(RelicRoomInfo room, int dx, int dy)
    {
        int wallRadius = relicRoomHalfExtent + 1;
        return room.entranceSide switch
        {
            0 => dy == wallRadius && (dx == 0 || (room.entranceWidth == 2 && dx == 1)),
            1 => dy == -wallRadius && (dx == 0 || (room.entranceWidth == 2 && dx == 1)),
            2 => dx == wallRadius && (dy == 0 || (room.entranceWidth == 2 && dy == 1)),
            3 => dx == -wallRadius && (dy == 0 || (room.entranceWidth == 2 && dy == 1)),
            _ => false
        };
    }

    private bool TryGetRelicRoomAtTile(Vector2Int tilePos, out RelicRoomInfo room)
    {
        int macroX = FloorDiv(tilePos.x, macroGridSize);
        int macroY = FloorDiv(tilePos.y, macroGridSize);
        room = GetRelicRoomForMacroCell(macroX, macroY);
        return room.exists;
    }

    private RelicRoomInfo GetRelicRoomForMacroCell(int macroX, int macroY)
    {
        if (!seedInitialized) InitializeSeed();

        Vector2Int macroCoord = new Vector2Int(macroX, macroY);
        if (relicRoomCache.TryGetValue(macroCoord, out RelicRoomInfo cached))
            return cached;

        int roomSeed = HashMacroCell(macroX, macroY);
        System.Random prng = new System.Random(roomSeed);

        RelicRoomInfo info = new RelicRoomInfo { exists = false, roomSeed = roomSeed };

        if (prng.NextDouble() < relicRoomSpawnChance)
        {
            int margin = relicRoomHalfExtent + 5; // 외곽 벽 포함해 매크로 구역 경계와 겹치지 않도록 여백 확보
            int minLocal = margin;
            int maxLocalExclusive = Mathf.Max(minLocal + 1, macroGridSize - margin);

            int localX = prng.Next(minLocal, maxLocalExclusive);
            int localY = prng.Next(minLocal, maxLocalExclusive);
            Vector2Int center = new Vector2Int(macroX * macroGridSize + localX, macroY * macroGridSize + localY);

            float minDistSq = relicRoomMinDistanceFromSpawn * relicRoomMinDistanceFromSpawn;
            if (center.sqrMagnitude > minDistSq)
            {
                info.exists = true;
                info.center = center;
                info.entranceSide = prng.Next(0, 4);
                info.entranceWidth = prng.Next(1, 3);
            }
        }

        relicRoomCache[macroCoord] = info;
        return info;
    }

    private int HashMacroCell(int macroX, int macroY)
    {
        unchecked
        {
            int h = ActiveSeed;
            h = (h * 397) ^ (macroX * 73856093);
            h = (h * 397) ^ (macroY * 19349663);
            h ^= (h >> 16);
            h *= 0x45d9f3b;
            h ^= (h >> 16);
            return h;
        }
    }

    private static int FloorDiv(int value, int divisor)
    {
        int q = value / divisor;
        int r = value % divisor;
        if (r != 0 && ((value < 0) ^ (divisor < 0))) q--;
        return q;
    }

    // 해당 바이옴에서 생성 가능한 광물인지 판별
    public bool IsOreAllowed(string oreName, BiomeDefinition biome)
    {
        if (biome == null || biome.allowedOreNames == null || biome.allowedOreNames.Count == 0)
            return true;

        for (int i = 0; i < biome.allowedOreNames.Count; i++)
        {
            if (string.Equals(biome.allowedOreNames[i], oreName, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    // 컴포넌트 추가 시 4개 바이옴 기본값 자동 세팅
    private void Reset()
    {
        biomes = new List<BiomeDefinition>
        {
            new BiomeDefinition
            {
                biomeName = "흙 동굴",
                minDistance = 0f,
                wallTint = new Color(0.86f, 0.74f, 0.62f, 1f),
                floorTint = new Color(0.92f, 0.84f, 0.76f, 1f),
                wallHealthMultiplier = 1.0f,
                caveThreshold = 0.73f,
                allowedOreNames = new List<string> { "Copper", "Iron", "Gold", "구리", "철", "금" }
            },
            new BiomeDefinition
            {
                biomeName = "석회암 지대",
                minDistance = 28f,
                wallTint = new Color(0.78f, 0.86f, 0.84f, 1f),
                floorTint = new Color(0.84f, 0.90f, 0.88f, 1f),
                wallHealthMultiplier = 1.4f,
                caveThreshold = 0.69f,
                allowedOreNames = new List<string> { "Gold", "Pearl", "Moonstone", "Topaz", "금", "진주", "문스톤", "토파즈" }
            },
            new BiomeDefinition
            {
                biomeName = "수정 동굴",
                minDistance = 62f,
                wallTint = new Color(0.58f, 0.78f, 1.0f, 1f),
                floorTint = new Color(0.72f, 0.84f, 0.98f, 1f),
                wallHealthMultiplier = 2.0f,
                caveThreshold = 0.65f,
                allowedOreNames = new List<string> { "Topaz", "Emerald", "Sapphire", "토파즈", "에메랄드", "사파이어" }
            },
            new BiomeDefinition
            {
                biomeName = "심연 지대",
                minDistance = 105f,
                wallTint = new Color(0.95f, 0.52f, 0.58f, 1f),
                floorTint = new Color(0.85f, 0.62f, 0.66f, 1f),
                wallHealthMultiplier = 2.8f,
                caveThreshold = 0.62f,
                allowedOreNames = new List<string> { "Sapphire", "Ruby", "Diamond", "사파이어", "루비", "다이아" }
            }
        };
    }
}