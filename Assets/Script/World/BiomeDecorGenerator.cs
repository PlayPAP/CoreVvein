using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.Rendering.Universal;

public class BiomeDecorGenerator : MonoBehaviour
{
    public static BiomeDecorGenerator Instance { get; private set; }

    [System.Serializable]
    public class BiomeDecorSet
    {
        public string biomeName;
        [Range(0f, 0.35f)] public float spawnChance = 0.08f;
        public List<Sprite> customSprites = new List<Sprite>(); // 비워두면 도트 스프라이트 자동 생성
        public bool enableGlowLight = false;
        public Color glowColor = Color.white;
        public float glowRadius = 2.0f;
        public float glowIntensity = 0.55f;
    }

    [Header("World References")]
    [SerializeField] private WorldBiomeGenerator biomeGenerator;
    [SerializeField] private Tilemap wallTilemap;
    [SerializeField] private Vector2Int ancientCoreTile = new Vector2Int(0, 3);
    [SerializeField] private int coreSafeRadius = 5;

    [Header("Biome Decor Settings")]
    [SerializeField] private List<BiomeDecorSet> biomeDecorSets = new List<BiomeDecorSet>();

    [Header("Rendering")]
    [SerializeField] private string sortingLayerName = "Default";
    [SerializeField] private int sortingOrder = 2; // 바닥 타일 위, 플레이어/설치물 아래

    private readonly Dictionary<Vector2Int, GameObject> activeDecors = new Dictionary<Vector2Int, GameObject>();
    private readonly Dictionary<Vector2Int, List<Vector2Int>> chunkDecorIndex = new Dictionary<Vector2Int, List<Vector2Int>>();
    private readonly Dictionary<string, List<Sprite>> runtimeSpritesByBiome = new Dictionary<string, List<Sprite>>();

    private int cachedSeed = 12345;
    private bool initialized;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        EnsureInitialized();
    }

    private void EnsureInitialized()
    {
        if (initialized) return;
        initialized = true;

        if (biomeGenerator == null)
            biomeGenerator = FindFirstObjectByType<WorldBiomeGenerator>();

        if (wallTilemap == null)
        {
            foreach (Tilemap tm in FindObjectsByType<Tilemap>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tm != null && tm.name == "WallTopTilemap")
                {
                    wallTilemap = tm;
                    break;
                }
            }
        }

        if (WorldSaveManager.Instance != null && WorldSaveManager.Instance.HasActiveWorld)
            cachedSeed = WorldSaveManager.Instance.ActiveWorld.seed;

        EnsureDefaultBiomeSets();
        BuildRuntimeSprites();
    }

    public void SetSeed(int seed)
    {
        cachedSeed = seed;
    }

    /// <summary>
    /// 빈 바닥 타일 1칸에 대해 바이옴 분위기를 판별하고 확률적으로 장식 오브젝트 생성
    /// </summary>
    public void TrySpawnDecorAt(Vector2Int tilePos, int worldSeed)
    {
        EnsureInitialized();
        cachedSeed = worldSeed;

        if (activeDecors.ContainsKey(tilePos)) return;
        if (wallTilemap != null && wallTilemap.HasTile(new Vector3Int(tilePos.x, tilePos.y, 0))) return;

        // 시작 지점(0,0) 및 고대 코어(0,3) 제단 주변 보호
        if (Vector2.Distance(tilePos, ancientCoreTile) <= coreSafeRadius) return;
        if (Mathf.Abs(tilePos.x) <= 2 && Mathf.Abs(tilePos.y) <= 2) return;

        string biomeName = ResolveBiomeName(tilePos);
        BiomeDecorSet set = FindDecorSet(biomeName);
        if (set == null || set.spawnChance <= 0f) return;

        // 결정론적 해시로 생성 여부 및 종류 결정
        uint hash = HashCoords(worldSeed, tilePos.x, tilePos.y);
        float roll = (hash & 0xFFFF) / 65535f;
        if (roll >= set.spawnChance) return;

        if (!runtimeSpritesByBiome.TryGetValue(set.biomeName, out List<Sprite> sprites) || sprites.Count == 0)
            return;

        int spriteIdx = (int)((hash >> 16) % (uint)sprites.Count);
        Sprite chosenSprite = sprites[spriteIdx];
        bool flipX = ((hash >> 24) & 1u) == 1u;

        // 미세 위치 오프셋으로 격자 느낌 완화
        float offsetX = (((hash >> 25) & 0x7u) / 7f - 0.5f) * 0.24f;
        float offsetY = (((hash >> 28) & 0x7u) / 7f - 0.5f) * 0.20f;

        GameObject decorObj = new GameObject($"Decor_{set.biomeName}_{tilePos.x}_{tilePos.y}");
        decorObj.transform.SetParent(transform);
        decorObj.transform.position = new Vector3(tilePos.x + 0.5f + offsetX, tilePos.y + 0.5f + offsetY, 0f);

        SpriteRenderer sr = decorObj.AddComponent<SpriteRenderer>();
        sr.sprite = chosenSprite;
        sr.flipX = flipX;
        sr.sortingLayerName = sortingLayerName;
        sr.sortingOrder = sortingOrder;

        // 발광 장식일 경우 일부 개체(약 45%)에만 은은한 Light2D 부착해 성능 유지
        bool shouldGlow = set.enableGlowLight && (((hash >> 20) & 0xFu) < 7u);
        if (shouldGlow)
        {
            Light2D light = decorObj.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = set.glowColor;
            light.pointLightOuterRadius = set.glowRadius;
            light.pointLightInnerRadius = 0.2f;
            light.intensity = set.glowIntensity;
            light.falloffIntensity = 0.65f;
        }

        activeDecors[tilePos] = decorObj;

        Vector2Int chunkKey = new Vector2Int(Mathf.FloorToInt(tilePos.x / 16f), Mathf.FloorToInt(tilePos.y / 16f));
        if (!chunkDecorIndex.TryGetValue(chunkKey, out List<Vector2Int> list))
        {
            list = new List<Vector2Int>();
            chunkDecorIndex[chunkKey] = list;
        }
        list.Add(tilePos);
    }

    /// <summary>
    /// 벽 설치, 작업대/상자/횃불 배치, 또는 채광 타격 시 해당 칸의 장식 제거
    /// </summary>
    public void RemoveDecorAt(Vector2Int tilePos)
    {
        if (activeDecors.TryGetValue(tilePos, out GameObject obj))
        {
            if (obj != null) Destroy(obj);
            activeDecors.Remove(tilePos);
        }
    }

    /// <summary>
    /// 멀어진 청크가 언로드될 때 해당 구역 장식 오브젝트 정리
    /// </summary>
    public void UnloadChunkDecors(Vector2Int chunkCoord)
    {
        if (!chunkDecorIndex.TryGetValue(chunkCoord, out List<Vector2Int> positions)) return;

        for (int i = 0; i < positions.Count; i++)
        {
            RemoveDecorAt(positions[i]);
        }
        chunkDecorIndex.Remove(chunkCoord);
    }

    private string ResolveBiomeName(Vector2Int tilePos)
    {
        if (biomeGenerator != null)
        {
            BiomeDefinition biome = biomeGenerator.GetBiomeAt(tilePos);
            if (biome != null && !string.IsNullOrEmpty(biome.biomeName))
                return biome.biomeName;
        }

        float dist = Vector2.Distance(ancientCoreTile, tilePos);
        if (dist < 45f) return "흙 동굴";
        if (dist < 95f) return "석회암 지대";
        if (dist < 155f) return "수정 동굴";
        return "심연 지대";
    }

    private BiomeDecorSet FindDecorSet(string biomeName)
    {
        for (int i = 0; i < biomeDecorSets.Count; i++)
        {
            if (biomeDecorSets[i].biomeName == biomeName)
                return biomeDecorSets[i];
        }
        return biomeDecorSets.Count > 0 ? biomeDecorSets[0] : null;
    }

    private void EnsureDefaultBiomeSets()
    {
        if (biomeDecorSets.Count > 0) return;

        biomeDecorSets.Add(new BiomeDecorSet
        {
            biomeName = "흙 동굴",
            spawnChance = 0.085f,
            enableGlowLight = true,
            glowColor = new Color(1f, 0.78f, 0.42f),
            glowRadius = 1.9f,
            glowIntensity = 0.45f
        });

        biomeDecorSets.Add(new BiomeDecorSet
        {
            biomeName = "석회암 지대",
            spawnChance = 0.075f,
            enableGlowLight = false
        });

        biomeDecorSets.Add(new BiomeDecorSet
        {
            biomeName = "수정 동굴",
            spawnChance = 0.095f,
            enableGlowLight = true,
            glowColor = new Color(0.55f, 0.85f, 1f),
            glowRadius = 2.3f,
            glowIntensity = 0.6f
        });

        biomeDecorSets.Add(new BiomeDecorSet
        {
            biomeName = "심연 지대",
            spawnChance = 0.085f,
            enableGlowLight = true,
            glowColor = new Color(0.25f, 0.95f, 0.92f),
            glowRadius = 2.2f,
            glowIntensity = 0.58f
        });
    }

    private void BuildRuntimeSprites()
    {
        runtimeSpritesByBiome.Clear();

        for (int i = 0; i < biomeDecorSets.Count; i++)
        {
            BiomeDecorSet set = biomeDecorSets[i];
            if (set.customSprites != null && set.customSprites.Count > 0)
            {
                runtimeSpritesByBiome[set.biomeName] = new List<Sprite>(set.customSprites);
                continue;
            }

            List<Sprite> generated = new List<Sprite>();
            switch (set.biomeName)
            {
                case "석회암 지대":
                    generated.Add(CreateCrystalOrSpireSprite(new Color32(198, 186, 154, 255), new Color32(236, 228, 204, 255), new Color32(124, 112, 92, 255)));
                    generated.Add(CreateRockSprite(new Color32(182, 170, 140, 255), new Color32(106, 142, 82, 255)));
                    break;

                case "수정 동굴":
                    generated.Add(CreateCrystalOrSpireSprite(new Color32(72, 204, 245, 255), new Color32(220, 250, 255, 255), new Color32(48, 86, 156, 255)));
                    generated.Add(CreateCrystalOrSpireSprite(new Color32(232, 96, 198, 255), new Color32(255, 220, 248, 255), new Color32(128, 44, 126, 255)));
                    break;

                case "심연 지대":
                    generated.Add(CreateCrystalOrSpireSprite(new Color32(42, 226, 218, 255), new Color32(195, 255, 250, 255), new Color32(24, 34, 68, 255)));
                    generated.Add(CreateMushroomSprite(new Color32(48, 178, 196, 255), new Color32(165, 252, 255, 255), new Color32(58, 72, 112, 255)));
                    break;

                default: // 흙 동굴
                    generated.Add(CreateMushroomSprite(new Color32(214, 128, 54, 255), new Color32(255, 224, 140, 255), new Color32(218, 202, 176, 255)));
                    generated.Add(CreateRockSprite(new Color32(128, 124, 120, 255), new Color32(86, 152, 72, 255)));
                    break;
            }
            runtimeSpritesByBiome[set.biomeName] = generated;
        }
    }

    private Sprite CreateMushroomSprite(Color32 capColor, Color32 spotColor, Color32 stemColor)
    {
        Texture2D tex = NewPixelTex(16, 16);
        Color32 outline = new Color32(24, 20, 28, 255);

        // 큰 버섯 + 옆 작은 버섯 도트 패턴
        FillRect(tex, 5, 3, 3, 4, stemColor);
        FillRect(tex, 3, 7, 7, 3, capColor);
        FillRect(tex, 4, 10, 5, 1, capColor);
        tex.SetPixel(5, 8, spotColor);
        tex.SetPixel(8, 9, spotColor);

        FillRect(tex, 10, 3, 2, 2, stemColor);
        FillRect(tex, 9, 5, 4, 2, capColor);
        tex.SetPixel(10, 6, spotColor);

        ApplyOutline(tex, outline);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.35f), 32f);
    }

    private Sprite CreateRockSprite(Color32 stoneColor, Color32 mossColor)
    {
        Texture2D tex = NewPixelTex(16, 16);
        Color32 outline = new Color32(26, 24, 30, 255);
        Color32 shadow = new Color32((byte)(stoneColor.r * 0.7f), (byte)(stoneColor.g * 0.7f), (byte)(stoneColor.b * 0.7f), 255);

        FillRect(tex, 3, 3, 8, 4, stoneColor);
        FillRect(tex, 4, 7, 6, 2, mossColor);
        FillRect(tex, 3, 3, 8, 1, shadow);
        FillRect(tex, 10, 3, 3, 3, stoneColor);
        FillRect(tex, 10, 5, 3, 1, mossColor);

        ApplyOutline(tex, outline);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.35f), 32f);
    }

    private Sprite CreateCrystalOrSpireSprite(Color32 mainColor, Color32 highlightColor, Color32 baseColor)
    {
        Texture2D tex = NewPixelTex(16, 16);
        Color32 outline = new Color32(20, 18, 32, 255);

        // 중앙 큰 결정
        FillRect(tex, 6, 3, 4, 7, mainColor);
        FillRect(tex, 7, 10, 2, 2, highlightColor);
        FillRect(tex, 6, 4, 1, 6, highlightColor);

        // 좌측 작은 결정
        FillRect(tex, 3, 3, 3, 4, mainColor);
        tex.SetPixel(4, 7, highlightColor);

        // 우측 작은 결정
        FillRect(tex, 10, 3, 3, 5, mainColor);
        tex.SetPixel(10, 8, highlightColor);

        // 하단 암석 받침
        FillRect(tex, 3, 2, 10, 2, baseColor);

        ApplyOutline(tex, outline);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.35f), 32f);
    }

    private Texture2D NewPixelTex(int w, int h)
    {
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        Color32[] clear = new Color32[w * h];
        tex.SetPixels32(clear);
        return tex;
    }

    private void FillRect(Texture2D tex, int x0, int y0, int w, int h, Color32 col)
    {
        for (int y = y0; y < y0 + h; y++)
            for (int x = x0; x < x0 + w; x++)
                if (x >= 1 && x < tex.width - 1 && y >= 1 && y < tex.height - 1)
                    tex.SetPixel(x, y, col);
    }

    private void ApplyOutline(Texture2D tex, Color32 outline)
    {
        int w = tex.width;
        int h = tex.height;
        Color32[] src = tex.GetPixels32();
        Color32[] dst = (Color32[])src.Clone();

        int[] dx = { -1, 1, 0, 0 };
        int[] dy = { 0, 0, -1, 1 };

        for (int y = 1; y < h - 1; y++)
        {
            for (int x = 1; x < w - 1; x++)
            {
                if (src[y * w + x].a > 0) continue;
                for (int d = 0; d < 4; d++)
                {
                    if (src[(y + dy[d]) * w + (x + dx[d])].a > 0)
                    {
                        dst[y * w + x] = outline;
                        break;
                    }
                }
            }
        }
        tex.SetPixels32(dst);
    }

    private uint HashCoords(int seed, int x, int y)
    {
        unchecked
        {
            uint h = (uint)seed * 374761393u;
            h += (uint)x * 668265263u;
            h = (h ^ (h >> 13)) * 1274126177u;
            h += (uint)y * 2246822519u;
            h ^= (h >> 16);
            return h;
        }
    }
}