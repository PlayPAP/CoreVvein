using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GamePauseUI : MonoBehaviour
{
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button saveButton;
    [SerializeField] private Button saveAndHomeButton;
    [SerializeField] private TMP_Text saveFeedbackText;

    private bool isPaused = false;

    private void Start()
    {
        if (pausePanel != null) pausePanel.SetActive(false);
        if (saveFeedbackText != null) saveFeedbackText.text = "";

        if (resumeButton != null) resumeButton.onClick.AddListener(Resume);
        if (saveButton != null) saveButton.onClick.AddListener(OnClickSave);
        if (saveAndHomeButton != null) saveAndHomeButton.onClick.AddListener(OnClickSaveAndHome);
    }

    private void Update()
    {
        // 다른 UI 창이 열려 있지 않을 때 ESC로 일시정지 메뉴 열기
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if ((AncientCoreUI.Instance != null && AncientCoreUI.Instance.IsOpen) ||
                (ChestUI.Instance != null && ChestUI.Instance.IsOpen) ||
                (CraftingUI.Instance != null && CraftingUI.Instance.IsOpen) ||
                (MinimapController.Instance != null && (MinimapController.Instance.IsFullMapOpen || MinimapController.Instance.WasClosedThisFrame)))
            {
                return;
            }

            if (isPaused) Resume();
            else Pause();
        }
    }

    public void Pause()
    {
        isPaused = true;
        if (pausePanel != null) pausePanel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void Resume()
    {
        isPaused = false;
        if (pausePanel != null) pausePanel.SetActive(false);
        Time.timeScale = 1f;
    }

    private void OnClickSave()
    {
        if (WorldSaveManager.Instance != null)
        {
            WorldSaveManager.Instance.SaveCurrentWorld();
            StopAllCoroutines();
            StartCoroutine(ShowSavedMessage());
        }
    }

    private void OnClickSaveAndHome()
    {
        if (WorldSaveManager.Instance != null)
        {
            WorldSaveManager.Instance.SaveAndReturnToHome();
        }
    }

    private IEnumerator ShowSavedMessage()
    {
        if (saveFeedbackText != null)
        {
            saveFeedbackText.text = "월드가 저장되었습니다!";
            yield return new WaitForSecondsRealtime(1.8f);
            saveFeedbackText.text = "";
        }
    }
}