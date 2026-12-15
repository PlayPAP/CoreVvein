using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[Serializable]
public class InventorySlot
{
    public ItemData item;
    public int count;

    public bool IsEmpty => item == null || count <= 0;

    public void Clear()
    {
        item = null;
        count = 0;
    }

    public void Set(ItemData newItem, int newCount)
    {
        item = newItem;
        count = newCount;
    }
}

public class InventoryManager : MonoBehaviour
{
    public static InventoryManager Instance { get; private set; }

    [Header("Inventory Size")]
    public int hotbarSize = 8;
    public int totalSlots = 32; // 0~7: 핫바, 8~31: 메인 가방

    [Header("Starting Items")]
    [SerializeField] private List<ItemData> startingItems = new List<ItemData>();

    public InventorySlot[] slots;
    public InventorySlot[] accessorySlots = new InventorySlot[3];
    public InventorySlot heldSlot = new InventorySlot(); // 마우스로 집어 든 아이템
    public int selectedHotbarIndex = 0;

    public event Action OnInventoryChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        slots = new InventorySlot[totalSlots];
        for (int i = 0; i < totalSlots; i++)
        {
            slots[i] = new InventorySlot();
        }

        if (accessorySlots == null || accessorySlots.Length != 3)
        {
            accessorySlots = new InventorySlot[3];
        }
        for (int i = 0; i < accessorySlots.Length; i++)
        {
            if (accessorySlots[i] == null) accessorySlots[i] = new InventorySlot();
        }
    }

    private void Start()
    {
        if (WorldSaveManager.Instance != null &&
            WorldSaveManager.Instance.HasActiveWorld &&
            !WorldSaveManager.Instance.ActiveWorld.isNewWorld)
        {
            ImportSlotsFromSave(WorldSaveManager.Instance.ActiveWorld.inventorySlots);
            return;
        }

        // 게임 시작 시 기본 곡괭이/횃불 지급
        foreach (ItemData item in startingItems)
        {
            if (item != null) AddItem(item, 1, false);
        }
        OnInventoryChanged?.Invoke();
    }

    public ItemData GetSelectedItem()
    {
        if (selectedHotbarIndex < 0 || selectedHotbarIndex >= hotbarSize) return null;
        return slots[selectedHotbarIndex].item;
    }

    public void SelectHotbarSlot(int index)
    {
        if (index < 0 || index >= hotbarSize) return;
        selectedHotbarIndex = index;
        OnInventoryChanged?.Invoke();
    }

    // 아이템 추가 후 가방이 가득 차서 못 넣은 잔여 수량 반환
    public int AddItem(ItemData item, int amount, bool playPickupSound = true)
    {
        if (item == null || amount <= 0) return 0;
        int initialAmount = amount;

        // 1단계: 이미 같은 아이템이 있는 슬롯에 겹쳐 담기
        if (item.isStackable)
        {
            for (int i = 0; i < totalSlots; i++)
            {
                if (slots[i].item == item && slots[i].count < item.maxStack)
                {
                    int space = item.maxStack - slots[i].count;
                    int toAdd = Mathf.Min(space, amount);
                    slots[i].count += toAdd;
                    amount -= toAdd;

                    if (amount <= 0)
                    {
                        OnInventoryChanged?.Invoke();
                        if (playPickupSound && SFXManager.Instance != null) SFXManager.Instance.PlayPickup();
                        return 0;
                    }
                }
            }
        }

        // 2단계: 빈 슬롯에 새로 배치 (핫바 우선)
        for (int i = 0; i < totalSlots; i++)
        {
            if (slots[i].IsEmpty)
            {
                int toAdd = item.isStackable ? Mathf.Min(item.maxStack, amount) : 1;
                slots[i].Set(item, toAdd);
                amount -= toAdd;

                if (amount <= 0)
                {
                    OnInventoryChanged?.Invoke();
                    if (playPickupSound && SFXManager.Instance != null) SFXManager.Instance.PlayPickup();
                    return 0;
                }
            }
        }

        OnInventoryChanged?.Invoke();
        if (amount < initialAmount && playPickupSound && SFXManager.Instance != null)
            SFXManager.Instance.PlayPickup();

        return amount;
    }

    // 슬롯 좌클릭: 집기 / 내려놓기 / 합치기 / 교환
    public void OnSlotLeftClick(int index)
    {
        if (index < 0 || index >= totalSlots) return;
        InventorySlot clicked = slots[index];

        // 손이 비어있을 때 -> 슬롯 아이템 집기
        if (heldSlot.IsEmpty)
        {
            if (!clicked.IsEmpty)
            {
                heldSlot.Set(clicked.item, clicked.count);
                clicked.Clear();
            }
        }
        // 손에 아이템을 들고 있을 때
        else
        {
            if (clicked.IsEmpty)
            {
                clicked.Set(heldSlot.item, heldSlot.count);
                heldSlot.Clear();
            }
            else if (clicked.item == heldSlot.item && clicked.item.isStackable)
            {
                int space = clicked.item.maxStack - clicked.count;
                int toMove = Mathf.Min(space, heldSlot.count);
                clicked.count += toMove;
                heldSlot.count -= toMove;
                if (heldSlot.count <= 0) heldSlot.Clear();
            }
            else
            {
                // 서로 다른 아이템이면 위치 교환
                ItemData tempItem = clicked.item;
                int tempCount = clicked.count;
                clicked.Set(heldSlot.item, heldSlot.count);
                heldSlot.Set(tempItem, tempCount);
            }
        }

        OnInventoryChanged?.Invoke();
    }

    // 슬롯 우클릭: 절반 집기 또는 1개씩 내려놓기
    public void OnSlotRightClick(int index)
    {
        if (index < 0 || index >= totalSlots) return;
        InventorySlot clicked = slots[index];

        if (heldSlot.IsEmpty && !clicked.IsEmpty && clicked.count > 1)
        {
            int half = clicked.count / 2;
            heldSlot.Set(clicked.item, half);
            clicked.count -= half;
        }
        else if (!heldSlot.IsEmpty)
        {
            if (clicked.IsEmpty)
            {
                clicked.Set(heldSlot.item, 1);
                heldSlot.count--;
                if (heldSlot.count <= 0) heldSlot.Clear();
            }
            else if (clicked.item == heldSlot.item && clicked.item.isStackable && clicked.count < clicked.item.maxStack)
            {
                clicked.count++;
                heldSlot.count--;
                if (heldSlot.count <= 0) heldSlot.Clear();
            }
        }

        OnInventoryChanged?.Invoke();
    }

    // 특정 아이템의 총 보유 개수 반환
    public int GetItemCount(ItemData targetItem)
    {
        if (targetItem == null) return 0;

        int total = 0;
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i].item == targetItem)
            {
                total += slots[i].count;
            }
        }
        return total;
    }

    // 레시피 제작에 필요한 모든 재료가 충분한지 검사
    public bool CanCraft(CraftingRecipe recipe)
    {
        if (recipe == null || recipe.resultItem == null) return false;

        foreach (var ing in recipe.ingredients)
        {
            if (GetItemCount(ing.item) < ing.amount)
                return false;
        }
        return true;
    }

    // 재료 소모 후 결과 아이템 지급
    public bool Craft(CraftingRecipe recipe)
    {
        if (!CanCraft(recipe)) return false;

        foreach (var ing in recipe.ingredients)
        {
            RemoveItem(ing.item, ing.amount);
        }

        AddItem(recipe.resultItem, recipe.resultAmount, false);
        return true;
    }

    public void RemoveItem(ItemData targetItem, int amountToRemove)
    {
        int remaining = amountToRemove;

        for (int i = 0; i < slots.Length && remaining > 0; i++)
        {
            if (slots[i].item == targetItem)
            {
                int take = Mathf.Min(slots[i].count, remaining);
                slots[i].count -= take;
                remaining -= take;

                if (slots[i].count <= 0)
                {
                    slots[i].Clear();
                }
            }
        }

        OnInventoryChanged?.Invoke();
    }
    public void NotifyInventoryChanged()
    {
        OnInventoryChanged?.Invoke();
    }

    public InventorySlot GetSlot(int index)
    {
        if (slots == null || index < 0 || index >= slots.Length) return null;
        return slots[index];
    }

    public void ClearSlot(int index)
    {
        if (slots == null || index < 0 || index >= slots.Length) return;
        slots[index].Clear();
        OnInventoryChanged?.Invoke();
    }

    public void ClearHeldSlot()
    {
        heldSlot.Clear();
        OnInventoryChanged?.Invoke();
    }

    public InventorySlot GetAccessorySlot(int accIndex)
    {
        if (accessorySlots == null || accIndex < 0 || accIndex >= accessorySlots.Length) return null;
        return accessorySlots[accIndex];
    }

    /// <summary>
    /// 장신구 슬롯 좌클릭: 장신구 장착 / 교환 / 회수
    /// </summary>
    public void OnAccessorySlotLeftClick(int accIndex)
    {
        if (accessorySlots == null || accIndex < 0 || accIndex >= accessorySlots.Length) return;

        InventorySlot accSlot = accessorySlots[accIndex];
        if (accSlot == null)
        {
            accSlot = new InventorySlot();
            accessorySlots[accIndex] = accSlot;
        }

        if (heldSlot.IsEmpty)
        {
            if (accSlot.IsEmpty) return;

            heldSlot.Set(accSlot.item, accSlot.count);
            accSlot.Clear();
        }
        else
        {
            if (heldSlot.item == null || heldSlot.item.itemType != ItemType.Accessory)
                return;

            if (accSlot.IsEmpty)
            {
                accSlot.Set(heldSlot.item, heldSlot.count);
                heldSlot.Clear();
            }
            else
            {
                ItemData tempItem = accSlot.item;
                int tempCount = accSlot.count;
                accSlot.Set(heldSlot.item, heldSlot.count);
                heldSlot.Set(tempItem, tempCount);
            }
        }

        OnInventoryChanged?.Invoke();
    }

    public float GetTotalVisionBonus() => SumAccessoryStats(item => item.visionBonus);

    public float GetTotalMiningSpeedBonus() => SumAccessoryStats(item => item.miningSpeedBonus);

    public float GetTotalMoveSpeedBonus() => SumAccessoryStats(item => item.moveSpeedBonus);

    private float SumAccessoryStats(Func<ItemData, float> selector)
    {
        if (accessorySlots == null) return 0f;

        float total = 0f;
        for (int i = 0; i < accessorySlots.Length; i++)
        {
            InventorySlot slot = accessorySlots[i];
            if (slot != null && !slot.IsEmpty && slot.item != null)
            {
                total += selector(slot.item);
            }
        }
        return total;
    }

    public List<SavedItemSlot> ExportSlotsForSave()
    {
        List<SavedItemSlot> result = new List<SavedItemSlot>();

        if (slots != null)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null && !slots[i].IsEmpty && slots[i].item != null)
                {
                    result.Add(new SavedItemSlot
                    {
                        slotIndex = i,
                        itemName = slots[i].item.name,
                        amount = slots[i].count
                    });
                }
            }
        }

        if (accessorySlots != null)
        {
            int accOffset = slots != null ? slots.Length : totalSlots;
            for (int i = 0; i < accessorySlots.Length; i++)
            {
                if (accessorySlots[i] != null && !accessorySlots[i].IsEmpty && accessorySlots[i].item != null)
                {
                    result.Add(new SavedItemSlot
                    {
                        slotIndex = accOffset + i,
                        itemName = accessorySlots[i].item.name,
                        amount = accessorySlots[i].count
                    });
                }
            }
        }

        return result;
    }

    public void ImportSlotsFromSave(List<SavedItemSlot> savedSlots)
    {
        if (slots != null)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i]?.Clear();
            }
        }

        if (accessorySlots != null)
        {
            for (int i = 0; i < accessorySlots.Length; i++)
            {
                accessorySlots[i]?.Clear();
            }
        }

        if (savedSlots != null && WorldSaveManager.Instance != null)
        {
            int accOffset = slots != null ? slots.Length : totalSlots;
            for (int i = 0; i < savedSlots.Count; i++)
            {
                SavedItemSlot s = savedSlots[i];
                if (s == null || s.amount <= 0) continue;

                ItemData item = WorldSaveManager.Instance.ResolveItem(s.itemName);
                if (item == null) continue;

                if (slots != null && s.slotIndex >= 0 && s.slotIndex < slots.Length)
                {
                    slots[s.slotIndex].Set(item, s.amount);
                }
                else if (accessorySlots != null && s.slotIndex >= accOffset && s.slotIndex < accOffset + accessorySlots.Length)
                {
                    accessorySlots[s.slotIndex - accOffset].Set(item, s.amount);
                }
            }
        }

        OnInventoryChanged?.Invoke();
    }
}