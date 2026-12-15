using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class ChestSlotUI : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private Image iconImage;
    [SerializeField] private TextMeshProUGUI countText;

    private Chest targetChest;
    private int slotIndex;

    public void Setup(Chest chest, int index)
    {
        targetChest = chest;
        slotIndex = index;
        Refresh();
    }

    public void Refresh()
    {
        if (targetChest == null || targetChest.chestSlots == null ||
            slotIndex < 0 || slotIndex >= targetChest.chestSlots.Length)
        {
            if (iconImage != null) iconImage.enabled = false;
            if (countText != null) countText.text = "";
            return;
        }

        InventorySlot slot = targetChest.chestSlots[slotIndex];
        if (slot == null || slot.IsEmpty)
        {
            if (iconImage != null) iconImage.enabled = false;
            if (countText != null) countText.text = "";
        }
        else
        {
            if (iconImage != null)
            {
                iconImage.enabled = true;
                iconImage.preserveAspect = true;
                iconImage.sprite = slot.item.icon;
            }
            if (countText != null)
            {
                countText.text = (slot.item.isStackable && slot.count > 1) ? slot.count.ToString() : "";
            }
        }
        var trigger = GetComponent<ItemTooltipTrigger>();
        if (trigger != null)
        {
            if (slot != null && !slot.IsEmpty && slot.item != null)
                trigger.SetItem(slot.item, slot.count);
            else
                trigger.SetItem(null, 0);
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (targetChest == null || targetChest.chestSlots == null || InventoryManager.Instance == null)
            return;
        if (slotIndex < 0 || slotIndex >= targetChest.chestSlots.Length)
            return;

        InventorySlot slot = targetChest.chestSlots[slotIndex];
        InventorySlot held = InventoryManager.Instance.heldSlot;

        if (eventData.button == PointerEventData.InputButton.Left)
        {
            HandleLeftClick(slot, held);
        }
        else if (eventData.button == PointerEventData.InputButton.Right)
        {
            HandleRightClick(slot, held);
        }
        else
        {
            return;
        }

        Refresh();
        InventoryManager.Instance.NotifyInventoryChanged();
    }

    private void HandleLeftClick(InventorySlot slot, InventorySlot held)
    {
        if (held.IsEmpty)
        {
            if (!slot.IsEmpty)
            {
                held.Set(slot.item, slot.count);
                slot.Clear();
            }
        }
        else
        {
            if (slot.IsEmpty)
            {
                slot.Set(held.item, held.count);
                held.Clear();
            }
            else if (slot.item == held.item && slot.item.isStackable)
            {
                int space = slot.item.maxStack - slot.count;
                int toMove = Mathf.Min(space, held.count);
                slot.count += toMove;
                held.count -= toMove;
                if (held.count <= 0) held.Clear();
            }
            else
            {
                ItemData tempItem = slot.item;
                int tempCount = slot.count;
                slot.Set(held.item, held.count);
                held.Set(tempItem, tempCount);
            }
        }
    }

    private void HandleRightClick(InventorySlot slot, InventorySlot held)
    {
        if (held.IsEmpty && !slot.IsEmpty && slot.count > 1)
        {
            int half = slot.count / 2;
            held.Set(slot.item, half);
            slot.count -= half;
        }
        else if (!held.IsEmpty)
        {
            if (slot.IsEmpty)
            {
                slot.Set(held.item, 1);
                held.count--;
                if (held.count <= 0) held.Clear();
            }
            else if (slot.item == held.item && slot.item.isStackable && slot.count < slot.item.maxStack)
            {
                slot.count++;
                held.count--;
                if (held.count <= 0) held.Clear();
            }
        }
    }
}
