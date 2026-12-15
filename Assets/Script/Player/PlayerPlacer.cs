using UnityEngine;
using UnityEngine.EventSystems;

public class PlayerPlacer : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ChunkManager chunkManager;
    [SerializeField] private Camera mainCamera;

    [Header("Placement Settings")]
    [SerializeField] private float placeRange = 3.5f;
    [SerializeField] private int previewSortingOrder = 4;

    private SpriteRenderer previewRenderer;

    public static bool BlockMiningUntilMouseUp { get; private set; }

    private void Start()
    {
        if (mainCamera == null) mainCamera = Camera.main;
        if (chunkManager == null) chunkManager = FindAnyObjectByType<ChunkManager>();

        GameObject previewObj = new GameObject("PlacementPreview");
        previewRenderer = previewObj.AddComponent<SpriteRenderer>();
        previewRenderer.sortingOrder = previewSortingOrder;
        previewRenderer.enabled = false;
    }

    private void OnDisable()
    {
        BlockMiningUntilMouseUp = false;
    }

    private void Update()
    {
        if (!Input.GetMouseButton(0))
        {
            BlockMiningUntilMouseUp = false;
        }

        if (InventoryManager.Instance == null || chunkManager == null || mainCamera == null)
            return;

        if ((CraftingUI.Instance != null && CraftingUI.Instance.IsOpen) ||
            (ChestUI.Instance != null && ChestUI.Instance.IsOpen) ||
            (AncientCoreUI.Instance != null && AncientCoreUI.Instance.IsOpen) ||
            (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
        {
            previewRenderer.enabled = false;
            return;
        }

        ItemData selectedItem = InventoryManager.Instance.GetSelectedItem();
        if (selectedItem == null || selectedItem.placeablePrefab == null)
        {
            previewRenderer.enabled = false;
            return;
        }

        Vector3 mouseScreen = Input.mousePosition;
        mouseScreen.z = -mainCamera.transform.position.z;
        Vector3 mouseWorld = mainCamera.ScreenToWorldPoint(mouseScreen);
        Vector2Int targetCell = new Vector2Int(Mathf.FloorToInt(mouseWorld.x), Mathf.FloorToInt(mouseWorld.y));
        Vector3 snappedCenter = new Vector3(targetCell.x + 0.5f, targetCell.y + 0.5f, 0f);

        bool inRange = Vector2.Distance(transform.position, snappedCenter) <= placeRange;
        bool canPlace = inRange && chunkManager.CanPlaceAt(targetCell);

        previewRenderer.enabled = true;
        previewRenderer.sprite = selectedItem.icon;
        previewRenderer.transform.position = snappedCenter;
        previewRenderer.color = canPlace
            ? new Color(0.6f, 1f, 0.6f, 0.55f)
            : new Color(1f, 0.4f, 0.4f, 0.45f);

        if (Input.GetMouseButtonDown(0) && canPlace)
        {
            BlockMiningUntilMouseUp = true;
            PlaceObject(selectedItem, targetCell, snappedCenter);
        }
    }

    private void PlaceObject(ItemData item, Vector2Int cellPos, Vector3 worldCenter)
    {
        GameObject placed = Instantiate(item.placeablePrefab, worldCenter, Quaternion.identity);
        chunkManager.RegisterPlacedObject(cellPos, placed);

        if (placed.TryGetComponent(out PlaceableObject placeable))
        {
            placeable.gridPos = cellPos;
            if (placeable.itemData == null) placeable.itemData = item;
        }

        InventoryManager.Instance.RemoveItem(item, 1);
        if (SFXManager.Instance != null) SFXManager.Instance.PlayPlace();
    }
}