using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class ItemTooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler
{
    [Header("Slot Binding")]
    [SerializeField] private bool autoDetectInventoryIndex = true;
    [SerializeField] private int manualSlotIndex = -1;

    private ItemData directItem;
    private int directCount = 1;
    private bool useDirectItem = false;
    private bool isPointerOver = false;

    public void SetItem(ItemData item, int count = 1)
    {
        useDirectItem = true;
        directItem = item;
        directCount = count;

        if (isPointerOver)
        {
            if (directItem != null) ItemTooltipUI.Instance?.Show(directItem, directCount);
            else ItemTooltipUI.Instance?.Hide();
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        // 슬롯 묶음 부모(Grid 등)에 잘못 붙은 경우 무시
        if (GetComponent<LayoutGroup>() != null) return;

        isPointerOver = true;
        ShowCurrentSlotTooltip();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isPointerOver = false;
        ItemTooltipUI.Instance?.Hide();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        ItemTooltipUI.Instance?.Hide();
    }

    private void OnDisable()
    {
        if (isPointerOver)
        {
            isPointerOver = false;
            ItemTooltipUI.Instance?.Hide();
        }
    }

    private void ShowCurrentSlotTooltip()
    {
        if (ItemTooltipUI.Instance == null) return;

        if (useDirectItem)
        {
            if (directItem != null) ItemTooltipUI.Instance.Show(directItem, directCount);
            else ItemTooltipUI.Instance.Hide();
            return;
        }

        if (InventoryManager.Instance == null) return;

        int index = ResolveSlotIndex();
        InventorySlot slot = InventoryManager.Instance.GetSlot(index);

        if (slot != null && !slot.IsEmpty && slot.item != null)
        {
            ItemTooltipUI.Instance.Show(slot.item, slot.count);
        }
        else
        {
            ItemTooltipUI.Instance.Hide();
        }
    }

    private int ResolveSlotIndex()
    {
        if (!autoDetectInventoryIndex) return manualSlotIndex;

        int siblingIndex = transform.GetSiblingIndex();
        if (transform.parent != null && InventoryManager.Instance != null)
        {
            int hotbarSize = InventoryManager.Instance.hotbarSize;
            int bagSlotCount = InventoryManager.Instance.totalSlots - hotbarSize;

            // 1) 부모 아래에 메인 가방 24칸이 한 번에 들어있는 경우
            if (transform.parent.childCount == bagSlotCount)
            {
                return hotbarSize + siblingIndex;
            }

            // 2) 메인 가방이 8칸씩 3줄(Row)로 나뉘어 있는 경우
            if (transform.parent.childCount == hotbarSize &&
                transform.parent.parent != null &&
                transform.parent.parent.childCount == bagSlotCount / hotbarSize)
            {
                int rowIndex = transform.parent.GetSiblingIndex();
                return hotbarSize + (rowIndex * hotbarSize) + siblingIndex;
            }
        }

        return siblingIndex;
    }
}