using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 인벤토리 장신구 3슬롯 중 하나를 표시하고 좌클릭 장착/교환/해제를 처리한다.
/// </summary>
public class AccessorySlotUI : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private int accessoryIndex = 0;
    [SerializeField] private Image iconImage;
    [SerializeField] private ItemTooltipTrigger tooltipTrigger;

    private bool isSubscribed = false;

    private void Awake()
    {
        if (tooltipTrigger == null) tooltipTrigger = GetComponent<ItemTooltipTrigger>();
        if (tooltipTrigger != null) tooltipTrigger.SetItem(null, 0);
    }

    private void OnEnable()
    {
        Subscribe();
        Refresh();
    }

    private void Start()
    {
        Subscribe();
        Refresh();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private void OnDestroy()
    {
        Unsubscribe();
    }

    public void Init(int index)
    {
        accessoryIndex = index;
        Refresh();
    }

    public void Refresh()
    {
        InventorySlot slot = InventoryManager.Instance != null
            ? InventoryManager.Instance.GetAccessorySlot(accessoryIndex)
            : null;

        bool hasItem = slot != null && !slot.IsEmpty && slot.item != null;

        if (iconImage != null)
        {
            iconImage.enabled = hasItem;
            iconImage.preserveAspect = true;
            iconImage.sprite = hasItem ? slot.item.icon : null;
        }

        if (tooltipTrigger != null)
        {
            tooltipTrigger.SetItem(hasItem ? slot.item : null, hasItem ? slot.count : 0);
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (InventoryManager.Instance == null) return;

        if (eventData.button == PointerEventData.InputButton.Left)
        {
            InventoryManager.Instance.OnAccessorySlotLeftClick(accessoryIndex);
        }
    }

    private void Subscribe()
    {
        if (isSubscribed || InventoryManager.Instance == null) return;
        InventoryManager.Instance.OnInventoryChanged += Refresh;
        isSubscribed = true;
    }

    private void Unsubscribe()
    {
        if (!isSubscribed) return;
        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.OnInventoryChanged -= Refresh;
        }
        isSubscribed = false;
    }
}
