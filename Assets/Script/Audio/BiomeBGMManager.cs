using System.Collections.Generic;
using UnityEngine;

public class BiomeBGMManager : MonoBehaviour
{
    public static BiomeBGMManager Instance { get; private set; }

    [System.Serializable]
    public class BiomeMusicEntry
    {
        public string biomeName;   // 예: "흙 동굴", "석회암 지대", "수정 동굴", "심연 지대"
        public AudioClip bgmClip;
        [Range(0.1f, 1.5f)] public float trackGain = 1f;
    }

    [Header("References")]
    [SerializeField] private WorldBiomeGenerator biomeGenerator;
    [SerializeField] private Transform player;

    [Header("Biome BGM List")]
    [SerializeField] private List<BiomeMusicEntry> biomeMusics = new List<BiomeMusicEntry>();
    [SerializeField] private AudioClip fallbackBgm;

    [Header("Crossfade Settings")]
    [SerializeField] private float crossfadeDuration = 1.5f;
    [SerializeField] private float checkInterval = 0.25f;

    private AudioSource sourceA;
    private AudioSource sourceB;
    private bool usingSourceA = true;

    private AudioClip currentClip;
    private float currentTrackGain = 1f;
    private float fadeProgress = 1f;
    private float nextCheckTime;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        sourceA = gameObject.AddComponent<AudioSource>();
        sourceB = gameObject.AddComponent<AudioSource>();

        ConfigureSource(sourceA);
        ConfigureSource(sourceB);
    }

    private void Start()
    {
        if (biomeGenerator == null)
            biomeGenerator = FindFirstObjectByType<WorldBiomeGenerator>();

        if (player == null)
        {
            GameObject pObj = GameObject.FindGameObjectWithTag("Player");
            if (pObj != null) player = pObj.transform;
        }

        UpdateBiomeMusic(immediate: true);
    }

    private void Update()
    {
        if (Time.unscaledTime >= nextCheckTime)
        {
            nextCheckTime = Time.unscaledTime + checkInterval;
            UpdateBiomeMusic(immediate: false);
        }

        UpdateCrossfadeAndVolume();
    }

    private void ConfigureSource(AudioSource src)
    {
        src.loop = true;
        src.playOnAwake = false;
        src.spatialBlend = 0f;
        src.volume = 0f;
    }

    private void UpdateBiomeMusic(bool immediate)
    {
        if (player == null || biomeGenerator == null) return;

        Vector2Int tilePos = new Vector2Int(
            Mathf.FloorToInt(player.position.x),
            Mathf.FloorToInt(player.position.y)
        );

        BiomeDefinition biome = biomeGenerator.GetBiomeAt(tilePos);
        string detectedBiomeName = GetBiomeName(biome);

        AudioClip targetClip = fallbackBgm;
        float targetGain = 1f;

        for (int i = 0; i < biomeMusics.Count; i++)
        {
            if (biomeMusics[i].biomeName == detectedBiomeName && biomeMusics[i].bgmClip != null)
            {
                targetClip = biomeMusics[i].bgmClip;
                targetGain = biomeMusics[i].trackGain;
                break;
            }
        }

        if (targetClip == null || targetClip == currentClip) return;

        SwitchTrack(targetClip, targetGain, immediate);
    }

    public void SwitchTrack(AudioClip nextClip, float gain = 1f, bool immediate = false)
    {
        currentClip = nextClip;
        currentTrackGain = gain;

        AudioSource active = usingSourceA ? sourceA : sourceB;
        AudioSource next = usingSourceA ? sourceB : sourceA;

        next.clip = nextClip;
        next.time = 0f;
        next.Play();

        if (immediate || crossfadeDuration <= 0.01f)
        {
            active.Stop();
            active.volume = 0f;
            fadeProgress = 1f;
        }
        else
        {
            fadeProgress = 0f;
        }

        usingSourceA = !usingSourceA;
    }

    private void UpdateCrossfadeAndVolume()
    {
        float masterBgmVolume = PlayerPrefs.GetFloat("BGMVolume", 0.8f);

        if (fadeProgress < 1f)
        {
            fadeProgress = Mathf.MoveTowards(fadeProgress, 1f, Time.unscaledDeltaTime / crossfadeDuration);
        }

        AudioSource active = usingSourceA ? sourceA : sourceB;
        AudioSource previous = usingSourceA ? sourceB : sourceA;

        if (active != null && active.isPlaying)
        {
            active.volume = masterBgmVolume * currentTrackGain * fadeProgress;
        }

        if (previous != null && previous.isPlaying)
        {
            previous.volume = masterBgmVolume * (1f - fadeProgress);
            if (fadeProgress >= 1f)
            {
                previous.Stop();
                previous.volume = 0f;
            }
        }
    }

    private string GetBiomeName(BiomeDefinition biome)
    {
        if (biome == null) return "";
        return biome.biomeName;
    }
}