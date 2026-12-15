using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CraftingUI : MonoBehaviour
{
    public static CraftingUI Instance { get; private set; }

    [Header("UI References")]
    [SerializeField] private GameObject craftingPanel;
    [SerializeField] private GameObject playerInventoryPanel;
    [SerializeField] private Transform recipeListParent;
    [SerializeField] private GameObject recipeButtonPrefab;
    [SerializeField] private TMP_Text modeTitleText;
    [SerializeField] private TMP_Text detailTitleText;
    [SerializeField] private TMP_Text detailIngredientsText;
    [SerializeField] private Button craftButton;

    [Header("Pagination")]
    [SerializeField] private int itemsPerPage = 5;
    [SerializeField] private Button prevPageButton;
    [SerializeField] private Button nextPageButton;
    [SerializeField] private TMP_Text pageText;

    [Header("Recipes")]
    [SerializeField] private List<CraftingRecipe> handRecipes = new List<CraftingRecipe>();
    [SerializeField] private List<CraftingRecipe> workbenchRecipes = new List<CraftingRecipe>();

    [Header("Options")]
    [SerializeField] private bool openInventoryWithWorkbench = true;

    private List<CraftingRecipe> activeRecipes = new List<CraftingRecipe>();
    private CraftingRecipe selectedRecipe;
    private RectTransform panelRect;
    private int currentPage = 0;
    private bool isWorkbenchMode = false;
    private bool wasInventoryOpen = false;
    private bool isInventorySubscribed = false;
    private int lastClosedFrame = -1;

    public Workbench CurrentWorkbench { get; private set; }
    public bool IsOpen => craftingPanel != null && craftingPanel.activeSelf;

    private void Awake()
    {
        Instance = this;
        if (craftingPanel != null)
        {
            panelRect = craftingPanel.GetComponent<RectTransform>();
            craftingPanel.SetActive(false);
        }

        if (craftButton != null) craftButton.onClick.AddListener(OnClickCraft);
        if (prevPageButton != null) prevPageButton.onClick.AddListener(PrevPage);
        if (nextPageButton != null) nextPageButton.onClick.AddListener(NextPage);
    }

    private void Start()
    {
        SubscribeInventory();
    }

    private void OnEnable()
    {
        SubscribeInventory();
    }

    private void OnDisable()
    {
        if (isInventorySubscribed && InventoryManager.Instance != null)
        {
            InventoryManager.Instance.OnInventoryChanged -= OnInventoryUpdated;
            isInventorySubscribed = false;
        }
    }

    private void SubscribeInventory()
    {
        if (!isInventorySubscribed && InventoryManager.Instance != null)
        {
            InventoryManager.Instance.OnInventoryChanged += OnInventoryUpdated;
            isInventorySubscribed = true;
        }
    }

    private void Update()
    {
        if (IsOpen && isWorkbenchMode && (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Escape)))
        {
            Close();
            return;
        }
        if (playerInventoryPanel != null)
        {
            bool isInvOpen = playerInventoryPanel.activeInHierarchy;

            if (isInvOpen && !wasInventoryOpen)
            {
                bool isChestOpen = ChestUI.Instance != null && ChestUI.Instance.IsOpen;
                if (!IsOpen && !isChestOpen)
                {
                    OpenHandCrafting();
                }
            }
            else if (!isInvOpen && wasInventoryOpen)
            {
                if (IsOpen)
                {
                    Close();
                }
            }

            wasInventoryOpen = isInvOpen;
        }

        if (!IsOpen) return;

        float scroll = Input.mouseScrollDelta.y;
        if (scroll != 0f && panelRect != null &&
            RectTransformUtility.RectangleContainsScreenPoint(panelRect, Input.mousePosition))
        {
            if (scroll > 0f) PrevPage();
            else NextPage();
        }
    }

    public void OpenHandCrafting()
    {
        isWorkbenchMode = false;
        CurrentWorkbench = null;
        if (modeTitleText != null) modeTitleText.text = "기본 제작";
        OpenWithList(handRecipes);
    }

    public void ToggleWorkbench()
    {
        ToggleWorkbench("작업대 제작", workbenchRecipes, null);
    }

    public void ToggleWorkbench(string title, List<CraftingRecipe> targetRecipes, Workbench source = null)
    {
        if (Time.frameCount == lastClosedFrame) return;

        if (IsOpen && isWorkbenchMode)
        {
            Close();
        }
        else
        {
            OpenWorkbench(title, targetRecipes, source);
        }
    }

    public void Open() => OpenWorkbench("작업대 제작", workbenchRecipes, null);

    public void OpenWorkbench(string title, List<CraftingRecipe> targetRecipes, Workbench source = null)
    {
        if (Time.frameCount == lastClosedFrame) return;

        isWorkbenchMode = true;
        CurrentWorkbench = source;

        if (modeTitleText != null)
            modeTitleText.text = string.IsNullOrEmpty(title) ? "작업대 제작" : title;

        if (openInventoryWithWorkbench && playerInventoryPanel != null)
        {
            playerInventoryPanel.SetActive(true);
            wasInventoryOpen = true;
        }

        List<CraftingRecipe> listToUse = (targetRecipes != null && targetRecipes.Count > 0)
            ? targetRecipes
            : workbenchRecipes;

        OpenWithList(listToUse);
    }

    private void OpenWithList(List<CraftingRecipe> sourceList)
    {
        if (craftingPanel == null) return;
        craftingPanel.SetActive(true);

        activeRecipes.Clear();
        if (sourceList != null)
        {
            foreach (CraftingRecipe r in sourceList)
            {
                if (r != null && r.resultItem != null)
                    activeRecipes.Add(r);
            }
        }

        currentPage = 0;
        RefreshPage();

        if (activeRecipes.Count > 0)
        {
            SelectRecipe(activeRecipes[0]);
        }
        else
        {
            selectedRecipe = null;
            if (detailTitleText != null) detailTitleText.text = "제작 가능 품목 없음";
            if (detailIngredientsText != null) detailIngredientsText.text = "";
            if (craftButton != null) craftButton.interactable = false;
        }
    }

    public void Close()
    {
        lastClosedFrame = Time.frameCount;
        bool closedWorkbench = isWorkbenchMode;
        isWorkbenchMode = false;
        CurrentWorkbench = null;

        if (craftingPanel != null) craftingPanel.SetActive(false);

        if (closedWorkbench && openInventoryWithWorkbench && playerInventoryPanel != null)
        {
            playerInventoryPanel.SetActive(false);
            wasInventoryOpen = false;
        }
    }

    public void PrevPage()
    {
        if (currentPage <= 0) return;
        currentPage--;
        RefreshPage();
    }

    public void NextPage()
    {
        int totalPages = Mathf.Max(1, Mathf.CeilToInt((float)activeRecipes.Count / itemsPerPage));
        if (currentPage >= totalPages - 1) return;
        currentPage++;
        RefreshPage();
    }

    private void RefreshPage()
    {
        foreach (Transform child in recipeListParent)
        {
            Destroy(child.gameObject);
        }

        int totalPages = Mathf.Max(1, Mathf.CeilToInt((float)activeRecipes.Count / itemsPerPage));
        currentPage = Mathf.Clamp(currentPage, 0, totalPages - 1);

        int startIdx = currentPage * itemsPerPage;
        int endIdx = Mathf.Min(startIdx + itemsPerPage, activeRecipes.Count);

        for (int i = startIdx; i < endIdx; i++)
        {
            CraftingRecipe recipe = activeRecipes[i];
            GameObject btnObj = Instantiate(recipeButtonPrefab, recipeListParent);
            Image iconImg = btnObj.transform.Find("Icon")?.GetComponent<Image>();
            TMP_Text nameText = btnObj.transform.Find("NameText")?.GetComponent<TMP_Text>();

            if (iconImg != null)
            {
                iconImg.preserveAspect = true;
                iconImg.sprite = recipe.resultItem.icon;
            }
            if (nameText != null) nameText.text = recipe.recipeName;

            CraftingRecipe captured = recipe;
            btnObj.GetComponent<Button>().onClick.AddListener(() => SelectRecipe(captured));
        }

        if (pageText != null) pageText.text = $"{currentPage + 1} / {totalPages}";
        if (prevPageButton != null) prevPageButton.interactable = currentPage > 0;
        if (nextPageButton != null) nextPageButton.interactable = currentPage < totalPages - 1;
    }

    public void SelectRecipe(CraftingRecipe recipe)
    {
        selectedRecipe = recipe;
        if (selectedRecipe == null) return;

        if (detailTitleText != null)
            detailTitleText.text = $"{selectedRecipe.recipeName} (x{selectedRecipe.resultAmount})";

        string ingLines = "";
        foreach (var ing in selectedRecipe.ingredients)
        {
            if (ing.item == null) continue;
            int owned = InventoryManager.Instance.GetItemCount(ing.item);
            string colorHex = owned >= ing.amount ? "#A8FF9E" : "#FF8A8A";
            ingLines += $"<color={colorHex}>{ing.item.itemName}: {owned} / {ing.amount}</color>\n";
        }

        if (detailIngredientsText != null) detailIngredientsText.text = ingLines;
        if (craftButton != null) craftButton.interactable = InventoryManager.Instance.CanCraft(selectedRecipe);
    }

    private void OnInventoryUpdated()
    {
        if (IsOpen && selectedRecipe != null)
        {
            SelectRecipe(selectedRecipe);
        }
    }

    private void OnClickCraft()
    {
        if (selectedRecipe == null) return;

        if (InventoryManager.Instance.Craft(selectedRecipe))
        {
            if (SFXManager.Instance != null) SFXManager.Instance.PlayCraft();
            SelectRecipe(selectedRecipe);
        }
    }
}