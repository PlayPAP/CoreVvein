using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SettingsPanelUI : MonoBehaviour
{
    public const string BGM_VOLUME_KEY = "BGMVolume";
    public const string SFX_VOLUME_KEY = "SFXVolume";

    [Header("Sliders")]
    [SerializeField] private Slider bgmSlider;
    [SerializeField] private Slider sfxSlider;

    [Header("Value Labels (선택)")]
    [SerializeField] private TMP_Text bgmValueText;
    [SerializeField] private TMP_Text sfxValueText;

    [Header("Buttons & Preview")]
    [SerializeField] private Button closeButton;
    [SerializeField] private AudioSource titleBgmSource;
    [SerializeField] private AudioSource sfxPreviewSource;
    [SerializeField] private AudioClip sfxPreviewClip;

    private float lastSfxPreviewTime = -1f;

    public static float GetBGMVolume() => PlayerPrefs.GetFloat(BGM_VOLUME_KEY, 0.8f);
    public static float GetSFXVolume() => PlayerPrefs.GetFloat(SFX_VOLUME_KEY, 0.8f);

    private void Awake()
    {
        if (bgmSlider != null)
        {
            bgmSlider.minValue = 0f;
            bgmSlider.maxValue = 1f;
            bgmSlider.onValueChanged.AddListener(OnBGMVolumeChanged);
        }

        if (sfxSlider != null)
        {
            sfxSlider.minValue = 0f;
            sfxSlider.maxValue = 1f;
            sfxSlider.onValueChanged.AddListener(OnSFXVolumeChanged);
        }

        if (closeButton != null)
        {
            closeButton.onClick.AddListener(ClosePanel);
        }
    }

    private void OnEnable()
    {
        float savedBgm = GetBGMVolume();
        float savedSfx = GetSFXVolume();

        if (bgmSlider != null) bgmSlider.SetValueWithoutNotify(savedBgm);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(savedSfx);

        UpdateLabels(savedBgm, savedSfx);
        ApplyBGMVolume(savedBgm);
        ApplySFXVolume(savedSfx);
    }

    public void OnBGMVolumeChanged(float value)
    {
        float clamped = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(BGM_VOLUME_KEY, clamped);
        PlayerPrefs.Save();

        UpdateLabels(clamped, GetSFXVolume());
        ApplyBGMVolume(clamped);
    }

    public void OnSFXVolumeChanged(float value)
    {
        float clamped = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(SFX_VOLUME_KEY, clamped);
        PlayerPrefs.Save();

        UpdateLabels(GetBGMVolume(), clamped);
        ApplySFXVolume(clamped);

        // 슬라이더 드래그 중 효과음 미리듣기 (0.18초 간격 제한)
        if (Time.unscaledTime - lastSfxPreviewTime >= 0.18f)
        {
            lastSfxPreviewTime = Time.unscaledTime;
            PlayPreviewSFX(clamped);
        }
    }

    private void UpdateLabels(float bgm, float sfx)
    {
        if (bgmValueText != null)
            bgmValueText.text = $"{Mathf.RoundToInt(bgm * 100f)}%";

        if (sfxValueText != null)
            sfxValueText.text = $"{Mathf.RoundToInt(sfx * 100f)}%";
    }

    private void ApplyBGMVolume(float volume)
    {
        if (titleBgmSource != null)
        {
            titleBgmSource.volume = volume;
        }
    }

    private void ApplySFXVolume(float volume)
    {
        if (SFXManager.Instance != null)
        {
            SFXManager.Instance.SendMessage("SetVolume", volume, SendMessageOptions.DontRequireReceiver);
        }

        if (sfxPreviewSource != null)
        {
            sfxPreviewSource.volume = volume;
        }
    }

    private void PlayPreviewSFX(float volume)
    {
        if (SFXManager.Instance != null)
        {
            SFXManager.Instance.PlayPickup();
        }
        else if (sfxPreviewSource != null && sfxPreviewClip != null)
        {
            sfxPreviewSource.PlayOneShot(sfxPreviewClip, volume);
        }
    }

    public void ClosePanel()
    {
        gameObject.SetActive(false);
    }
}