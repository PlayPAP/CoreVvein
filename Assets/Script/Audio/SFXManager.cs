using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class SFXManager : MonoBehaviour
{
    public static SFXManager Instance { get; private set; }

    [Header("Stone Audio Clips (돌/벽)")]
    [SerializeField] private AudioClip stoneHitClip;
    [SerializeField] private AudioClip stoneBreakClip;

    [Header("Ore Audio Clips (광물)")]
    [SerializeField] private AudioClip oreHitClip;
    [SerializeField] private AudioClip oreBreakClip;

    [Header("Action Audio Clips (획득/제작/설치)")]
    [SerializeField] private AudioClip pickupClip;
    [SerializeField] private AudioClip craftClip;
    [SerializeField] private AudioClip placeClip;

    [Header("Volume Settings")]
    [Range(0f, 1f)][SerializeField] private float sfxVolume = 0.6f;
    [SerializeField] private KeyCode muteToggleKey = KeyCode.M;

    private AudioSource sfxSource;
    private bool isMuted = false;
    private float lastHitSfxTime;
    private float lastBreakSfxTime;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        sfxSource = GetComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.loop = false;
        sfxSource.spatialBlend = 0f;

        sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("SFXVolume", 0.8f));

        BuildFallbackClipsIfNeeded();
    }

    private void Update()
    {
        if (Input.GetKeyDown(muteToggleKey))
        {
            isMuted = !isMuted;
            sfxSource.mute = isMuted;
        }
    }

    public void PlayStoneHit() { if (Time.unscaledTime - lastHitSfxTime < 0.04f) return; lastHitSfxTime = Time.unscaledTime; PlayClip(stoneHitClip, 0.85f, 0.92f, 1.08f); }
    public void PlayStoneBreak() { if (Time.unscaledTime - lastBreakSfxTime < 0.04f) return; lastBreakSfxTime = Time.unscaledTime; PlayClip(stoneBreakClip, 1.0f, 0.90f, 1.05f); }
    public void PlayOreHit() { if (Time.unscaledTime - lastHitSfxTime < 0.04f) return; lastHitSfxTime = Time.unscaledTime; PlayClip(oreHitClip, 0.90f, 0.94f, 1.10f); }
    public void PlayOreBreak() { if (Time.unscaledTime - lastBreakSfxTime < 0.04f) return; lastBreakSfxTime = Time.unscaledTime; PlayClip(oreBreakClip, 1.0f, 0.94f, 1.08f); }

    // 기존 호출 호환용
    public void PlayMineHit() => PlayStoneHit();
    public void PlayMineBreak() => PlayStoneBreak();

    public void PlayPickup() => PlayClip(pickupClip, 0.8f, 0.96f, 1.12f);
    public void PlayCraft() => PlayClip(craftClip, 1.0f, 0.98f, 1.02f);
    public void PlayPlace() => PlayClip(placeClip, 0.9f, 0.94f, 1.06f);

    private void PlayClip(AudioClip clip, float volumeScale, float minPitch, float maxPitch)
    {
        if (clip == null || sfxSource == null || isMuted) return;

        sfxSource.pitch = Random.Range(minPitch, maxPitch);
        sfxSource.PlayOneShot(clip, sfxVolume * volumeScale);
    }

    public void SetVolume(float volume)
    {
        sfxVolume = Mathf.Clamp01(volume);
    }

    private void BuildFallbackClipsIfNeeded()
    {
        if (stoneHitClip == null)
            stoneHitClip = CreateSynthClip("Fallback_StoneHit", 0.06f, 220f, 95f, 0.55f, 0.28f);

        if (stoneBreakClip == null)
            stoneBreakClip = CreateSynthClip("Fallback_StoneBreak", 0.14f, 160f, 55f, 0.75f, 0.34f);

        if (oreHitClip == null)
            oreHitClip = CreateSynthClip("Fallback_OreHit", 0.07f, 780f, 1120f, 0.15f, 0.25f);

        if (oreBreakClip == null)
            oreBreakClip = CreateSynthClip("Fallback_OreBreak", 0.15f, 640f, 1280f, 0.28f, 0.30f);

        if (pickupClip == null)
            pickupClip = CreateSynthClip("Fallback_Pickup", 0.08f, 560f, 920f, 0.0f, 0.24f);

        if (craftClip == null)
            craftClip = CreateChimeClip("Fallback_Craft", 0.22f, 0.28f);

        if (placeClip == null)
            placeClip = CreateSynthClip("Fallback_Place", 0.08f, 210f, 120f, 0.25f, 0.30f);
    }

    private AudioClip CreateSynthClip(string clipName, float duration, float startFreq, float endFreq, float noiseMix, float gain)
    {
        int sampleRate = 44100;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];
        float phase = 0f;
        System.Random rng = new System.Random(clipName.GetHashCode());

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;
            float env = (1f - t) * (1f - t);
            float freq = Mathf.Lerp(startFreq, endFreq, t);
            phase += (2f * Mathf.PI * freq) / sampleRate;

            float tone = Mathf.Sin(phase);
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            samples[i] = Mathf.Lerp(tone, noise, noiseMix) * env * gain;
        }

        AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private AudioClip CreateChimeClip(string clipName, float duration, float gain)
    {
        int sampleRate = 44100;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];
        float[] notes = { 523.25f, 659.25f, 783.99f };
        float phase = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;
            int noteIndex = Mathf.Min(notes.Length - 1, Mathf.FloorToInt(t * notes.Length));
            float localT = (t * notes.Length) - noteIndex;
            float env = (1f - localT * 0.6f) * (1f - t * 0.5f);

            phase += (2f * Mathf.PI * notes[noteIndex]) / sampleRate;
            samples[i] = Mathf.Sin(phase) * env * gain;
        }

        AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}