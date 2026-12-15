using System.Collections.Generic;
using UnityEngine;

public class Chest : MonoBehaviour
{
    [Header("Storage Settings")]
    public int slotCount = 16;
    [SerializeField] private float interactRange = 2.2f;
    [SerializeField] private GameObject interactPrompt;

    [HideInInspector] public InventorySlot[] chestSlots;

    private Transform player;

    private void Awake()
    {
        EnsureSlotsInitialized();
    }

    public void EnsureSlotsInitialized()
    {
        if (chestSlots != null && chestSlots.Length == slotCount) return;

        chestSlots = new InventorySlot[slotCount];
        for (int i = 0; i < slotCount; i++)
        {
            chestSlots[i] = new InventorySlot();
        }
    }

    public void SetSlotItem(int index, ItemData item, int count)
    {
        EnsureSlotsInitialized();
        if (index < 0 || index >= chestSlots.Length || item == null || count <= 0) return;
        chestSlots[index].Set(item, count);
    }

    private void Start()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) player = playerObj.transform;
        if (interactPrompt != null) interactPrompt.SetActive(false);
    }

    private void Update()
    {
        if (player == null || ChestUI.Instance == null) return;

        // 제작 창이 열려 있을 때는 키 입력 충돌 방지
        if (CraftingUI.Instance != null && CraftingUI.Instance.IsOpen) return;

        float dist = Vector2.Distance(transform.position, player.position);
        bool inRange = dist <= interactRange;
        bool isThisChestOpen = ChestUI.Instance.IsOpen && ChestUI.Instance.CurrentChest == this;

        if (interactPrompt != null)
        {
            interactPrompt.SetActive(inRange && !ChestUI.Instance.IsOpen);
        }

        if (inRange && Input.GetKeyDown(KeyCode.E))
        {
            if (isThisChestOpen) ChestUI.Instance.Close();
            else if (!ChestUI.Instance.IsOpen) ChestUI.Instance.Open(this);
        }
        else if (!inRange && isThisChestOpen)
        {
            ChestUI.Instance.Close();
        }
    }

    // 상자가 곡괭이로 부서졌을 때 내부 보관 아이템 전체 드롭
    public void DropAllItems(ChunkManager cm, Vector3 dropOrigin)
    {
        if (ChestUI.Instance != null && ChestUI.Instance.CurrentChest == this)
        {
            ChestUI.Instance.Close();
        }

        if (cm == null || chestSlots == null) return;

        for (int i = 0; i < chestSlots.Length; i++)
        {
            if (!chestSlots[i].IsEmpty)
            {
                cm.SpawnDroppedItem(dropOrigin, chestSlots[i].item, chestSlots[i].count);
                chestSlots[i].Clear();
            }
        }
    }

    public List<SavedItemSlot> ExportChestSlotsForSave()
    {
        EnsureSlotsInitialized();
        List<SavedItemSlot> result = new List<SavedItemSlot>();

        for (int i = 0; i < chestSlots.Length; i++)
        {
            if (chestSlots[i] != null && !chestSlots[i].IsEmpty && chestSlots[i].item != null)
            {
                result.Add(new SavedItemSlot
                {
                    slotIndex = i,
                    itemName = chestSlots[i].item.name,
                    amount = chestSlots[i].count
                });
            }
        }

        return result;
    }

    public void ImportChestSlotsFromSave(List<SavedItemSlot> savedSlots)
    {
        EnsureSlotsInitialized();
        for (int i = 0; i < chestSlots.Length; i++)
        {
            chestSlots[i].Clear();
        }

        if (savedSlots == null || WorldSaveManager.Instance == null) return;

        for (int i = 0; i < savedSlots.Count; i++)
        {
            SavedItemSlot s = savedSlots[i];
            if (s == null || s.amount <= 0) continue;
            if (s.slotIndex < 0 || s.slotIndex >= chestSlots.Length) continue;

            ItemData item = WorldSaveManager.Instance.ResolveItem(s.itemName);
            if (item != null)
            {
                chestSlots[s.slotIndex].Set(item, s.amount);
            }
        }
    }
}