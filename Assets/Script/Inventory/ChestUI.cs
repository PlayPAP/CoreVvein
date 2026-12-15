using System.Collections.Generic;
using UnityEngine;

public class ChestUI : MonoBehaviour
{
    public static ChestUI Instance { get; private set; }

    [Header("UI References")]
    [SerializeField] private GameObject chestPanel;
    [SerializeField] private Transform chestSlotParent;
    [SerializeField] private GameObject chestSlotPrefab;
    [SerializeField] private GameObject playerInventoryPanel; // 연결하면 상자 열 때 가방도 함께 열림

    public Chest CurrentChest { get; private set; }
    public bool IsOpen => chestPanel != null && chestPanel.activeSelf;

    private List<ChestSlotUI> spawnedSlots = new List<ChestSlotUI>();

    private void Awake()
    {
        Instance = this;
        if (chestPanel != null) chestPanel.SetActive(false);
    }

    private void Update()
    {
        if (IsOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            Close();
        }
    }

    public void Open(Chest chest)
    {
        if (chest == null || chestPanel == null) return;

        CurrentChest = chest;
        chestPanel.SetActive(true);
        if (playerInventoryPanel != null) playerInventoryPanel.SetActive(true);

        foreach (Transform child in chestSlotParent)
        {
            Destroy(child.gameObject);
        }
        spawnedSlots.Clear();

        for (int i = 0; i < chest.slotCount; i++)
        {
            GameObject slotObj = Instantiate(chestSlotPrefab, chestSlotParent);
            if (slotObj.TryGetComponent(out ChestSlotUI slotUI))
            {
                slotUI.Setup(chest, i);
                spawnedSlots.Add(slotUI);
            }
        }
    }

    public void Close()
    {
        CurrentChest = null;
        if (chestPanel != null) chestPanel.SetActive(false);
        if (playerInventoryPanel != null) playerInventoryPanel.SetActive(false);
        ItemTooltipUI.Instance?.Hide();
    }
}