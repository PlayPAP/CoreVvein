using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HomeMenuUI : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject worldSelectPanel;
    [SerializeField] private GameObject createWorldPopup;

    [Header("Main Menu Buttons")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button quitButton;

    [Header("World List")]
    [SerializeField] private Transform worldListParent;
    [SerializeField] private GameObject worldSlotPrefab;
    [SerializeField] private TMP_Text emptyListText;
    [SerializeField] private Button openCreatePopupButton;
    [SerializeField] private Button backToMainButton;

    [Header("Create World Popup")]
    [SerializeField] private TMP_InputField worldNameInput;
    [SerializeField] private TMP_InputField seedInput;
    [SerializeField] private Button confirmCreateButton;
    [SerializeField] private Button cancelCreateButton;

    private void Start()
    {
        ShowMainMenu();

        if (playButton != null) playButton.onClick.AddListener(ShowWorldSelect);
        if (quitButton != null) quitButton.onClick.AddListener(OnClickQuit);

        if (openCreatePopupButton != null) openCreatePopupButton.onClick.AddListener(OpenCreatePopup);
        if (backToMainButton != null) backToMainButton.onClick.AddListener(ShowMainMenu);

        if (confirmCreateButton != null) confirmCreateButton.onClick.AddListener(OnClickConfirmCreate);
        if (cancelCreateButton != null) cancelCreateButton.onClick.AddListener(CloseCreatePopup);
    }

    public void ShowMainMenu()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
        if (worldSelectPanel != null) worldSelectPanel.SetActive(false);
        if (createWorldPopup != null) createWorldPopup.SetActive(false);
    }

    public void ShowWorldSelect()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (worldSelectPanel != null) worldSelectPanel.SetActive(true);
        if (createWorldPopup != null) createWorldPopup.SetActive(false);

        RefreshWorldList();
    }

    private void OpenCreatePopup()
    {
        if (createWorldPopup == null) return;
        createWorldPopup.SetActive(true);
        if (worldNameInput != null) worldNameInput.text = "";
        if (seedInput != null) seedInput.text = "";
    }

    private void CloseCreatePopup()
    {
        if (createWorldPopup != null) createWorldPopup.SetActive(false);
    }

    private void OnClickConfirmCreate()
    {
        if (WorldSaveManager.Instance == null) return;
        string wName = worldNameInput != null ? worldNameInput.text : "";
        string seedStr = seedInput != null ? seedInput.text : "";
        WorldSaveManager.Instance.CreateAndStartNewWorld(wName, seedStr);
    }

    private void RefreshWorldList()
    {
        if (worldListParent == null || worldSlotPrefab == null || WorldSaveManager.Instance == null) return;

        foreach (Transform child in worldListParent)
        {
            Destroy(child.gameObject);
        }

        List<WorldSaveData> worlds = WorldSaveManager.Instance.GetAllSavedWorlds();
        if (emptyListText != null)
        {
            emptyListText.gameObject.SetActive(worlds.Count == 0);
        }

        for (int i = 0; i < worlds.Count; i++)
        {
            WorldSaveData w = worlds[i];
            string capturedId = w.worldId;

            GameObject slotObj = Instantiate(worldSlotPrefab, worldListParent);

            TMP_Text nameText = slotObj.transform.Find("WorldNameText")?.GetComponent<TMP_Text>();
            TMP_Text infoText = slotObj.transform.Find("WorldInfoText")?.GetComponent<TMP_Text>();
            Button loadBtn = slotObj.transform.Find("LoadButton")?.GetComponent<Button>();
            Button deleteBtn = slotObj.transform.Find("DeleteButton")?.GetComponent<Button>();

            if (nameText != null) nameText.text = w.worldName;
            if (infoText != null) infoText.text = $"시드: {w.seed}  |  최근 플레이: {w.lastPlayedAt}";

            if (loadBtn != null)
            {
                loadBtn.onClick.AddListener(() => WorldSaveManager.Instance.LoadAndStartWorld(capturedId));
            }

            if (deleteBtn != null)
            {
                deleteBtn.onClick.AddListener(() =>
                {
                    WorldSaveManager.Instance.DeleteWorld(capturedId);
                    RefreshWorldList();
                });
            }
        }
    }

    private void OnClickQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}