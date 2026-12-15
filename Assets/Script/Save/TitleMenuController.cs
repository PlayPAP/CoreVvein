using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class TitleMenuController : MonoBehaviour
{
    [System.Serializable]
    public class MenuButtonEntry
    {
        public Button button;
        public Outline borderOutline;
        public GameObject arrowIcon; // 선택 시 켜질 '▶' 텍스트 또는 이미지
    }

    [Header("Menu Buttons (새 게임 / 이어하기 / 설정 / 종료 순서)")]
    [SerializeField] private List<MenuButtonEntry> menuButtons = new List<MenuButtonEntry>();

    [Header("Connected UI")]
    [SerializeField] private HomeMenuUI homeMenuUI;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private Button closeSettingsButton;

    [Header("Colors (타이틀 이미지 톤 맞춤)")]
    [SerializeField] private Color selectedBorderColor = new Color32(246, 202, 68, 255);
    [SerializeField] private Color normalBorderColor = new Color32(82, 92, 130, 255);

    private int selectedIndex = 0;

    private void Start()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (closeSettingsButton != null)
        {
            closeSettingsButton.onClick.AddListener(() => settingsPanel?.SetActive(false));
        }

        for (int i = 0; i < menuButtons.Count; i++)
        {
            int capturedIndex = i;
            Button btn = menuButtons[i].button;
            if (btn == null) continue;

            btn.onClick.AddListener(() => ExecuteButtonAction(capturedIndex));

            // 마우스 호버 시 해당 버튼으로 선택 커서 이동
            EventTrigger trigger = btn.gameObject.GetComponent<EventTrigger>();
            if (trigger == null) trigger = btn.gameObject.AddComponent<EventTrigger>();

            EventTrigger.Entry enterEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enterEntry.callback.AddListener(_ => SelectButton(capturedIndex));
            trigger.triggers.Add(enterEntry);
        }

        SelectButton(0);
    }

    private void Update()
    {
        if (settingsPanel != null && settingsPanel.activeSelf)
        {
            if (Input.GetKeyDown(KeyCode.Escape)) settingsPanel.SetActive(false);
            return;
        }

        if (menuButtons.Count == 0) return;

        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
        {
            SelectButton((selectedIndex + 1) % menuButtons.Count);
        }
        else if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
        {
            SelectButton((selectedIndex - 1 + menuButtons.Count) % menuButtons.Count);
        }
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
        {
            ExecuteButtonAction(selectedIndex);
        }
    }

    public void SelectButton(int index)
    {
        if (index < 0 || index >= menuButtons.Count) return;
        selectedIndex = index;

        for (int i = 0; i < menuButtons.Count; i++)
        {
            bool isSelected = (i == selectedIndex);
            MenuButtonEntry entry = menuButtons[i];

            if (entry.arrowIcon != null)
                entry.arrowIcon.SetActive(isSelected);

            if (entry.borderOutline != null)
                entry.borderOutline.effectColor = isSelected ? selectedBorderColor : normalBorderColor;
        }
    }

    private void ExecuteButtonAction(int index)
    {
        switch (index)
        {
            case 0: // 새 게임
                if (homeMenuUI != null)
                {
                    homeMenuUI.ShowWorldSelect();
                    homeMenuUI.SendMessage("OpenCreatePopup", SendMessageOptions.DontRequireReceiver);
                }
                break;

            case 1: // 이어하기
                if (homeMenuUI != null)
                {
                    homeMenuUI.ShowWorldSelect();
                }
                break;

            case 2: // 설정
                if (settingsPanel != null)
                {
                    settingsPanel.SetActive(!settingsPanel.activeSelf);
                }
                break;

            case 3: // 종료
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
                break;
        }
    }
}