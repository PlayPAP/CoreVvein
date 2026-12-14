using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class PlayerMining : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ChunkManager chunkManager;
    [SerializeField] private HeldItemController heldItemController;

    [Header("Mining Settings")]
    [SerializeField] private float miningRange = 2.5f;
    [SerializeField] private int miningPower = 1;
    [SerializeField] private float defaultMineInterval = 0.3f;

    private Camera mainCamera;
    private float nextMineTime;

    private void Awake()
    {
        mainCamera = Camera.main;
        if (chunkManager == null) chunkManager = FindAnyObjectByType<ChunkManager>();
        if (heldItemController == null) heldItemController = GetComponent<HeldItemController>();
    }

    private void Update()
    {
        if (PlayerPlacer.BlockMiningUntilMouseUp)
            return;

        if ((CraftingUI.Instance != null && CraftingUI.Instance.IsOpen) ||
            (ChestUI.Instance != null && ChestUI.Instance.IsOpen) ||
            (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
        {
            return;
        }

        if (Input.GetMouseButton(0) && Time.time >= nextMineTime)
        {
            ItemData equipped = InventoryManager.Instance != null ? InventoryManager.Instance.GetSelectedItem() : null;
            float interval = GetCurrentMineInterval(equipped);

            if (AttemptMineAtMouse(equipped))
            {
                if (heldItemController != null)
                {
                    if (equipped != null && equipped.itemType == ItemType.Drill)
                        heldItemController.TriggerDrill(interval + 0.05f);
                    else
                        heldItemController.TriggerSwing();
                }

                nextMineTime = Time.time + interval;
            }
        }
    }

    private float GetCurrentMineInterval(ItemData equipped)
    {
        if (equipped != null &&
            (equipped.itemType == ItemType.Pickaxe || equipped.itemType == ItemType.Drill || equipped.itemType == ItemType.Hammer) &&
            equipped.mineInterval > 0f)
        {
            return equipped.mineInterval;
        }
        return defaultMineInterval;
    }

    private bool AttemptMineAtMouse(ItemData equipped)
    {
        if (mainCamera == null) mainCamera = Camera.main;
        if (chunkManager == null || mainCamera == null) return false;

        Vector3 mouseScreenPos = Input.mousePosition;
        mouseScreenPos.z = -mainCamera.transform.position.z;
        Vector3 mouseWorldPos = mainCamera.ScreenToWorldPoint(mouseScreenPos);

        Vector2Int targetTilePos = new Vector2Int(
            Mathf.FloorToInt(mouseWorldPos.x),
            Mathf.FloorToInt(mouseWorldPos.y)
        );

        // 위로 0.45칸 돌출된 벽 윗면을 클릭한 경우 아래 칸의 벽으로 보정
        if (!chunkManager.HasMineableTile(targetTilePos))
        {
            Vector2Int belowPos = new Vector2Int(targetTilePos.x, Mathf.FloorToInt(mouseWorldPos.y - 0.45f));
            if (chunkManager.HasMineableTile(belowPos))
            {
                targetTilePos = belowPos;
            }
        }

        Vector2 tileCenter = new Vector2(targetTilePos.x + 0.5f, targetTilePos.y + 0.5f);
        if (Vector2.Distance(transform.position, tileCenter) > miningRange)
            return false;

        int currentPower = miningPower;
        if (equipped != null &&
            (equipped.itemType == ItemType.Pickaxe || equipped.itemType == ItemType.Drill || equipped.itemType == ItemType.Hammer))
        {
            currentPower = equipped.miningPower;
        }

        // 망치 광역 채광 처리
        if (equipped != null && equipped.itemType == ItemType.Hammer && equipped.hammerAreaType != HammerAreaType.None)
        {
            List<Vector2Int> targets = GetHammerTargetTiles(targetTilePos, tileCenter, equipped.hammerAreaType);
            bool hitAny = false;

            foreach (Vector2Int pos in targets)
            {
                if (chunkManager.HasMineableTile(pos))
                {
                    if (chunkManager.DamageTile(pos, currentPower))
                        hitAny = true;
                }
            }
            return hitAny;
        }

        // 일반 / 곡괭이 / 드릴 단일 칸 채광
        return chunkManager.DamageTile(targetTilePos, currentPower);
    }

    private List<Vector2Int> GetHammerTargetTiles(Vector2Int originTile, Vector2 tileCenter, HammerAreaType areaType)
    {
        List<Vector2Int> cells = new List<Vector2Int>();
        Vector2 dir = tileCenter - (Vector2)transform.position;

        // 플레이어가 바라보는 4방향 기준 전방(forward)과 좌우 폭(perp) 축 계산
        Vector2Int forward;
        Vector2Int perp;
        if (Mathf.Abs(dir.x) >= Mathf.Abs(dir.y))
        {
            forward = new Vector2Int(dir.x >= 0f ? 1 : -1, 0);
            perp = new Vector2Int(0, 1);
        }
        else
        {
            forward = new Vector2Int(0, dir.y >= 0f ? 1 : -1);
            perp = new Vector2Int(1, 0);
        }

        if (areaType == HammerAreaType.TShape4)
        {
            // 바로 앞 3칸 + 다음 칸 중앙 1칸
            cells.Add(originTile - perp);
            cells.Add(originTile);
            cells.Add(originTile + perp);
            cells.Add(originTile + forward);
        }
        else if (areaType == HammerAreaType.Box3x2)
        {
            // 3x2칸 (6칸)
            for (int d = 0; d < 2; d++)
            {
                for (int w = -1; w <= 1; w++)
                {
                    cells.Add(originTile + forward * d + perp * w);
                }
            }
        }
        else if (areaType == HammerAreaType.Box3x3)
        {
            // 3x3칸 (9칸)
            for (int d = 0; d < 3; d++)
            {
                for (int w = -1; w <= 1; w++)
                {
                    cells.Add(originTile + forward * d + perp * w);
                }
            }
        }

        return cells;
    }
}