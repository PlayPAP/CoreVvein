using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class BGMManager : MonoBehaviour
{
    [SerializeField] private AudioSource bgmSource;

    private void Awake()
    {
        if (bgmSource == null)
            bgmSource = GetComponent<AudioSource>();

        ApplySavedVolume();
    }

    private void Start()
    {
        ApplySavedVolume();
    }

    public void ApplySavedVolume()
    {
        SetVolume(PlayerPrefs.GetFloat("BGMVolume", 0.8f));
    }

    public void SetVolume(float volume)
    {
        if (bgmSource == null)
            bgmSource = GetComponent<AudioSource>();

        if (bgmSource != null)
            bgmSource.volume = Mathf.Clamp01(volume);
    }
}
