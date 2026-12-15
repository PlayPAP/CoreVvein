using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class AncientCoreUI : MonoBehaviour
{
    public static AncientCoreUI Instance { get; private set; }

    [Header("Main Panel")]
    [SerializeField] private GameObject corePanel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text progressText;
    [SerializeField] private Button depositAllButton;
    [SerializeField] private Button closeButton;

    [Header("Socket List (프리팹 자동 생성 방식)")]
    [SerializeField] private Transform socketListParent;
    [SerializeField] private GameObject socketRowPrefab;

    public bool IsOpen => corePanel != null && corePanel.activeSelf;

    private AncientCore currentCore;
    private int lastOpenedFrame = -1;
    private int lastClosedFrame = -1;

    private class SpawnedSocketRow
    {
        public int index;
        public Image iconImage;
        public TMP_Text labelText;
        public TMP_Text statusText;
        public Button depositButton;
    }

    private readonly List<SpawnedSocketRow> spawnedRows = new List<SpawnedSocketRow>();

    private void Awake()
    {
        Instance = this;
        if (corePanel != null) corePanel.SetActive(false);

        if (depositAllButton != null)
        {
            depositAllButton.onClick.AddListener(OnClickDepositAll);
        }
        if (closeButton != null)
        {
            closeButton.onClick.AddListener(Close);
        }
    }

    private void Update()
    {
        if (Time.frameCount == lastOpenedFrame) return;

        if (IsOpen && (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Escape)))
        {
            Close();
        }
    }

    public void Toggle(AncientCore core)
    {
        if (Time.frameCount == lastClosedFrame) return;

        if (IsOpen) Close();
        else Open(core);
    }

    public void Open(AncientCore core)
    {
        if (core == null || corePanel == null || Time.frameCount == lastClosedFrame) return;

        lastOpenedFrame = Time.frameCount;
        currentCore = core;
        corePanel.SetActive(true);

        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.OnInventoryChanged -= RefreshUI;
            InventoryManager.Instance.OnInventoryChanged += RefreshUI;
        }

        RebuildRowsIfNeeded();
        RefreshUI();
    }

    public void Close()
    {
        lastClosedFrame = Time.frameCount;

        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.OnInventoryChanged -= RefreshUI;
        }

        currentCore = null;
        if (corePanel != null) corePanel.SetActive(false);
        ItemTooltipUI.Instance?.Hide();
    }

    private void RebuildRowsIfNeeded()
    {
        if (currentCore == null || socketListParent == null || socketRowPrefab == null) return;
        if (spawnedRows.Count == currentCore.Sockets.Count) return;

        foreach (Transform child in socketListParent)
        {
            Destroy(child.gameObject);
        }
        spawnedRows.Clear();

        for (int i = 0; i < currentCore.Sockets.Count; i++)
        {
            int capturedIndex = i;
            GameObject rowObj = Instantiate(socketRowPrefab, socketListParent);

            SpawnedSocketRow row = new SpawnedSocketRow
            {
                index = capturedIndex,
                iconImage = rowObj.transform.Find("Icon")?.GetComponent<Image>(),
                labelText = rowObj.transform.Find("LabelText")?.GetComponent<TMP_Text>(),
                statusText = rowObj.transform.Find("StatusText")?.GetComponent<TMP_Text>(),
                depositButton = rowObj.GetComponentInChildren<Button>(true)
            };

            if (row.depositButton != null)
            {
                row.depositButton.onClick.AddListener(() => OnClickDepositSingle(capturedIndex));
            }

            spawnedRows.Add(row);
        }
    }

    private void RefreshUI()
    {
        if (currentCore == null) return;

        int activeCount = currentCore.GetActivatedSocketCount();
        int totalCount = currentCore.Sockets.Count;

        if (titleText != null)
            titleText.text = currentCore.IsAwakened ? "고대 대지 코어 · 완전 각성" : "고대 대지 코어";

        if (progressText != null)
            progressText.text = $"코어 공명도: {activeCount} / {totalCount}";

        bool anyCanDeposit = false;

        for (int i = 0; i < spawnedRows.Count; i++)
        {
            SpawnedSocketRow row = spawnedRows[i];
            CoreSocketRequirement req = currentCore.Sockets[i];
            bool activated = currentCore.IsSocketActivated(i);

            int have = (req.requiredIngot != null && InventoryManager.Instance != null)
                ? InventoryManager.Instance.GetItemCount(req.requiredIngot)
                : 0;

            bool canDeposit = !activated && !currentCore.IsAwakened && have >= req.requiredAmount;
            if (canDeposit) anyCanDeposit = true;

            if (row.iconImage != null && req.requiredIngot != null)
            {
                row.iconImage.preserveAspect = true;
                row.iconImage.sprite = req.requiredIngot.icon;
                row.iconImage.color = activated ? Color.white : new Color(0.75f, 0.75f, 0.75f, 1f);
            }

            if (row.labelText != null)
            {
                string itemName = req.requiredIngot != null ? req.requiredIngot.itemName : req.socketName;
                row.labelText.text = itemName;
            }

            if (row.statusText != null)
            {
                if (activated)
                    row.statusText.text = "<color=#81C784>공명 완료</color>";
                else if (canDeposit)
                    row.statusText.text = $"<color=#FFE082>{have} / {req.requiredAmount}</color>";
                else
                    row.statusText.text = $"<color=#E57373>{have} / {req.requiredAmount}</color>";
            }

            if (row.depositButton != null)
            {
                row.depositButton.interactable = canDeposit;
            }
        }

        if (depositAllButton != null)
        {
            depositAllButton.interactable = anyCanDeposit;
        }
    }

    private void OnClickDepositSingle(int index)
    {
        if (currentCore == null) return;
        if (currentCore.TryDepositSocket(index))
        {
            RefreshUI();
        }
    }

    private void OnClickDepositAll()
    {
        if (currentCore == null) return;
        if (currentCore.TryDepositAllAvailable() > 0)
        {
            RefreshUI();
        }
    }
}