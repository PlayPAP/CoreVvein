using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Tilemaps;
using TMPro;

public class MinimapController : MonoBehaviour
{
    public static MinimapController Instance { get; private set; }

    [Header("World References")]
    [SerializeField] private Transform player;
    [SerializeField] private Tilemap wallTilemap;
    [SerializeField] private Tilemap groundTilemap;
    [SerializeField] private Vector2Int ancientCoreTile = new Vector2Int(0, 3);

    [Header("Corner Minimap UI (우측 상단)")]
    [SerializeField] private RawImage cornerMinimapImage;
    [SerializeField] private TMP_Text coordText;
    [SerializeField] private Button openFullMapButton;

    [Header("Full Map UI (M키 확대 지도)")]
    [SerializeField] private GameObject fullMapPanel;
    [SerializeField] private RawImage fullMapImage;
    [SerializeField] private Button closeFullMapButton;
    [SerializeField] private Button zoomInButton;
    [SerializeField] private Button zoomOutButton;

    [Header("Map Settings")]
    [SerializeField] private int cornerMapPixels = 81;   // 홀수 권장 (중앙이 플레이어)
    [SerializeField] private int fullMapPixels = 201;    // 홀수 권장
    [SerializeField] private int revealRadius = 11;      // 시야 밝힘 반경 (타일)
    [SerializeField] private float refreshInterval = 0.12f;

    [Header("Tile Colors")]
    [SerializeField] private Color32 unexploredColor = new Color32(12, 14, 22, 235);
    [SerializeField] private Color32 dirtFloorColor = new Color32(118, 82, 54, 255);
    [SerializeField] private Color32 limestoneFloorColor = new Color32(176, 164, 134, 255);
    [SerializeField] private Color32 crystalFloorColor = new Color32(84, 108, 178, 255);
    [SerializeField] private Color32 abyssFloorColor = new Color32(54, 44, 92, 255);
    [SerializeField] private Color32 wallTintMultiply = new Color32(130, 130, 145, 255);
    [SerializeField] private Color32 coreMarkerColor = new Color32(80, 240, 255, 255);
    [SerializeField] private Color32 playerMarkerColor = new Color32(255, 235, 90, 255);

    private readonly HashSet<Vector2Int> exploredTiles = new HashSet<Vector2Int>();

    private Texture2D cornerTexture;
    private Texture2D fullTexture;
    private Color32[] cornerBuffer;
    private Color32[] fullBuffer;

    private Vector2Int lastRevealCenter = new Vector2Int(int.MaxValue, int.MaxValue);
    private float nextRefreshTime;
    private int cornerZoom = 1; // 1 = 1타일/픽셀, 2 = 2타일/픽셀
    private int fullZoom = 1;
    private int lastFullMapCloseFrame = -1;

    public bool IsFullMapOpen => fullMapPanel != null && fullMapPanel.activeSelf;
    public bool WasClosedThisFrame => lastFullMapCloseFrame == Time.frameCount;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        InitTextures();
    }

    private void Start()
    {
        if (player == null)
        {
            GameObject pObj = GameObject.FindGameObjectWithTag("Player");
            if (pObj != null) player = pObj.transform;
        }

        if (wallTilemap == null || groundTilemap == null)
        {
            foreach (Tilemap tm in FindObjectsByType<Tilemap>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tm == null) continue;
                if (wallTilemap == null && tm.name == "WallTopTilemap") wallTilemap = tm;
                else if (groundTilemap == null && tm.name == "GroundTilemap") groundTilemap = tm;
            }
        }

        if (fullMapPanel != null) fullMapPanel.SetActive(false);

        if (openFullMapButton != null) openFullMapButton.onClick.AddListener(() => SetFullMapOpen(true));
        if (closeFullMapButton != null) closeFullMapButton.onClick.AddListener(() => SetFullMapOpen(false));
        if (zoomInButton != null) zoomInButton.onClick.AddListener(() => ChangeZoom(-1));
        if (zoomOutButton != null) zoomOutButton.onClick.AddListener(() => ChangeZoom(1));

        if (WorldSaveManager.Instance != null &&
            WorldSaveManager.Instance.HasActiveWorld &&
            !WorldSaveManager.Instance.ActiveWorld.isNewWorld)
        {
            ImportExploredTiles(WorldSaveManager.Instance.ActiveWorld.exploredTiles);
        }

        // 고대 코어 주변 기본 시야 확보
        RevealAround(ancientCoreTile, 6);

        if (player != null)
        {
            Vector2Int pTile = WorldToTile(player.position);
            RevealAround(pTile, revealRadius);
            lastRevealCenter = pTile;

            if (coordText != null)
            {
                coordText.text = $"X: {pTile.x}  Y: {pTile.y}";
            }
        }

        RedrawMaps();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.M))
        {
            SetFullMapOpen(!IsFullMapOpen);
        }
        else if (IsFullMapOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            SetFullMapOpen(false);
        }

        if (IsFullMapOpen)
        {
            float scroll = Input.mouseScrollDelta.y;
            if (scroll > 0.1f) ChangeZoom(-1);
            else if (scroll < -0.1f) ChangeZoom(1);
        }

        if (player == null) return;

        Vector2Int currentTile = WorldToTile(player.position);
        if (currentTile != lastRevealCenter)
        {
            lastRevealCenter = currentTile;
            RevealAround(currentTile, revealRadius);

            if (coordText != null)
            {
                coordText.text = $"X: {currentTile.x}  Y: {currentTile.y}";
            }
        }

        if (Time.unscaledTime >= nextRefreshTime)
        {
            nextRefreshTime = Time.unscaledTime + refreshInterval;
            RedrawMaps();
        }
    }

    private void InitTextures()
    {
        cornerTexture = new Texture2D(cornerMapPixels, cornerMapPixels, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        cornerBuffer = new Color32[cornerMapPixels * cornerMapPixels];
        if (cornerMinimapImage != null) cornerMinimapImage.texture = cornerTexture;

        fullTexture = new Texture2D(fullMapPixels, fullMapPixels, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        fullBuffer = new Color32[fullMapPixels * fullMapPixels];
        if (fullMapImage != null) fullMapImage.texture = fullTexture;
    }

    public void SetFullMapOpen(bool open)
    {
        if (fullMapPanel == null) return;
        bool wasOpen = fullMapPanel.activeSelf;
        fullMapPanel.SetActive(open);
        if (!open && wasOpen) lastFullMapCloseFrame = Time.frameCount;
        if (open) RedrawMaps();
    }

    private void ChangeZoom(int delta)
    {
        if (IsFullMapOpen)
            fullZoom = Mathf.Clamp(fullZoom + delta, 1, 3);
        else
            cornerZoom = Mathf.Clamp(cornerZoom + delta, 1, 3);

        RedrawMaps();
    }

    private void RevealAround(Vector2Int center, int radius)
    {
        int rSqr = radius * radius;
        for (int dy = -radius; dy <= radius; dy++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                if (dx * dx + dy * dy <= rSqr)
                {
                    exploredTiles.Add(new Vector2Int(center.x + dx, center.y + dy));
                }
            }
        }
    }

    private void RedrawMaps()
    {
        if (player == null) return;
        Vector2Int centerTile = WorldToTile(player.position);

        RenderAreaToTexture(cornerTexture, cornerBuffer, cornerMapPixels, centerTile, cornerZoom);

        if (IsFullMapOpen && fullTexture != null)
        {
            RenderAreaToTexture(fullTexture, fullBuffer, fullMapPixels, centerTile, fullZoom);
        }
    }

    private void RenderAreaToTexture(Texture2D tex, Color32[] buffer, int size, Vector2Int centerTile, int step)
    {
        if (tex == null || buffer == null) return;

        int half = size / 2;

        for (int py = 0; py < size; py++)
        {
            int tileY = centerTile.y + (py - half) * step;
            int rowOffset = py * size;

            for (int px = 0; px < size; px++)
            {
                int tileX = centerTile.x + (px - half) * step;
                buffer[rowOffset + px] = SampleTileColor(tileX, tileY);
            }
        }

        // 고대 코어 마커 (3x3)
        int corePx = half + (ancientCoreTile.x - centerTile.x) / step;
        int corePy = half + (ancientCoreTile.y - centerTile.y) / step;
        DrawMarker(buffer, size, corePx, corePy, 1, coreMarkerColor);

        // 플레이어 중앙 마커 (3x3)
        DrawMarker(buffer, size, half, half, 1, playerMarkerColor);

        tex.SetPixels32(buffer);
        tex.Apply(false);
    }

    private Color32 SampleTileColor(int x, int y)
    {
        Vector2Int pos = new Vector2Int(x, y);
        if (!exploredTiles.Contains(pos))
        {
            return unexploredColor;
        }

        float dist = Vector2.Distance(new Vector2(ancientCoreTile.x, ancientCoreTile.y), new Vector2(x, y));
        Color32 baseColor;
        if (dist < 45f) baseColor = dirtFloorColor;
        else if (dist < 95f) baseColor = limestoneFloorColor;
        else if (dist < 155f) baseColor = crystalFloorColor;
        else baseColor = abyssFloorColor;

        Vector3Int cell = new Vector3Int(x, y, 0);
        bool hasWall = wallTilemap != null && wallTilemap.HasTile(cell);

        if (hasWall)
        {
            return new Color32(
                (byte)((baseColor.r * wallTintMultiply.r) / 255),
                (byte)((baseColor.g * wallTintMultiply.g) / 255),
                (byte)((baseColor.b * wallTintMultiply.b) / 255),
                255
            );
        }

        return baseColor;
    }

    private void DrawMarker(Color32[] buffer, int size, int cx, int cy, int radius, Color32 color)
    {
        for (int dy = -radius; dy <= radius; dy++)
        {
            int py = cy + dy;
            if (py < 0 || py >= size) continue;

            for (int dx = -radius; dx <= radius; dx++)
            {
                int px = cx + dx;
                if (px < 0 || px >= size) continue;

                buffer[py * size + px] = color;
            }
        }
    }

    private Vector2Int WorldToTile(Vector3 worldPos)
    {
        return new Vector2Int(Mathf.FloorToInt(worldPos.x), Mathf.FloorToInt(worldPos.y));
    }

    // 세이브 / 로드 연동용
    public List<Vector2Int> ExportExploredTiles()
    {
        return new List<Vector2Int>(exploredTiles);
    }

    public void ImportExploredTiles(List<Vector2Int> savedTiles)
    {
        exploredTiles.Clear();
        if (savedTiles != null)
        {
            for (int i = 0; i < savedTiles.Count; i++)
            {
                exploredTiles.Add(savedTiles[i]);
            }
        }
        RedrawMaps();
    }
}