using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

[Serializable]
public class CoreSocketRequirement
{
    public string socketName = "구리 소켓";
    public ItemData requiredIngot;
    public int requiredAmount = 3;
    public Color socketColor = new Color(0.85f, 0.55f, 0.3f, 1f);
}

public class AncientCore : MonoBehaviour
{
    public static AncientCore Instance { get; private set; }

    [Header("Core Requirements (10종 주괴 각 3개)")]
    [SerializeField] private List<CoreSocketRequirement> sockets = new List<CoreSocketRequirement>();

    [Header("Ending Reward")]
    [SerializeField] private ItemData endingPickaxeItem;
    [SerializeField] private Vector3 rewardDropOffset = new Vector3(0f, -1.3f, 0f);

    [Header("Interaction & Visuals")]
    [SerializeField] private float interactRange = 2.6f;
    [SerializeField] private GameObject interactPrompt;
    [SerializeField] private Light2D coreLight;
    [SerializeField] private SpriteRenderer coreRenderer;
    [SerializeField] private List<SpriteRenderer> socketGemRenderers = new List<SpriteRenderer>();

    [Header("Light Scaling")]
    [SerializeField] private float baseLightRadius = 4.5f;
    [SerializeField] private float radiusPerSocket = 1.1f;
    [SerializeField] private float awakenedLightRadius = 24f;

    public IReadOnlyList<CoreSocketRequirement> Sockets => sockets;
    public bool IsAwakened { get; private set; }
    public bool IsPlayingEnding { get; private set; }

    private bool[] socketActivated;
    private bool rewardDropped = false;
    private Transform playerTransform;
    private ChunkManager chunkManager;

    private void Awake()
    {
        Instance = this;
        socketActivated = new bool[sockets.Count];

        if (coreLight == null) coreLight = GetComponentInChildren<Light2D>();
        if (coreRenderer == null) coreRenderer = GetComponent<SpriteRenderer>();
        if (interactPrompt != null) interactPrompt.SetActive(false);
    }

    private void Start()
    {
        chunkManager = FindFirstObjectByType<ChunkManager>();
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) playerTransform = playerObj.transform;

        RefreshCoreVisuals();

        if (WorldSaveManager.Instance != null && WorldSaveManager.Instance.HasActiveWorld && !WorldSaveManager.Instance.ActiveWorld.isNewWorld)
        {
            ImportCoreState(WorldSaveManager.Instance.ActiveWorld);
        }
    }

    private void Update()
    {
        if (playerTransform == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) playerTransform = playerObj.transform;
            else return;
        }

        if (IsPlayingEnding) return;

        float distToCore = Vector2.Distance(playerTransform.position, transform.position);
        bool inRange = distToCore <= interactRange;

        if (interactPrompt != null)
        {
            bool uiOpen = AncientCoreUI.Instance != null && AncientCoreUI.Instance.IsOpen;
            interactPrompt.SetActive(inRange && !uiOpen);
        }

        if (inRange && Input.GetKeyDown(KeyCode.E))
        {
            if (AncientCoreUI.Instance != null)
            {
                AncientCoreUI.Instance.Toggle(this);
            }
        }
    }

    public bool IsSocketActivated(int index)
    {
        if (socketActivated == null || index < 0 || index >= socketActivated.Length) return false;
        return socketActivated[index];
    }

    public int GetActivatedSocketCount()
    {
        if (socketActivated == null) return 0;
        int count = 0;
        for (int i = 0; i < socketActivated.Length; i++)
        {
            if (socketActivated[i]) count++;
        }
        return count;
    }

    public bool TryDepositSocket(int index)
    {
        if (IsAwakened || IsPlayingEnding || InventoryManager.Instance == null) return false;
        if (index < 0 || index >= sockets.Count || socketActivated[index]) return false;

        CoreSocketRequirement req = sockets[index];
        if (req.requiredIngot == null) return false;

        int have = InventoryManager.Instance.GetItemCount(req.requiredIngot);
        if (have < req.requiredAmount) return false;

        InventoryManager.Instance.RemoveItem(req.requiredIngot, req.requiredAmount);
        socketActivated[index] = true;

        if (SFXManager.Instance != null) SFXManager.Instance.PlayPickup();
        RefreshCoreVisuals();
        CheckAllSocketsAwakened();
        return true;
    }

    public int TryDepositAllAvailable()
    {
        if (IsAwakened || IsPlayingEnding || InventoryManager.Instance == null) return 0;

        int activatedNow = 0;
        for (int i = 0; i < sockets.Count; i++)
        {
            if (socketActivated[i]) continue;
            CoreSocketRequirement req = sockets[i];
            if (req.requiredIngot == null) continue;

            if (InventoryManager.Instance.GetItemCount(req.requiredIngot) >= req.requiredAmount)
            {
                InventoryManager.Instance.RemoveItem(req.requiredIngot, req.requiredAmount);
                socketActivated[i] = true;
                activatedNow++;
            }
        }

        if (activatedNow > 0)
        {
            if (SFXManager.Instance != null) SFXManager.Instance.PlayPickup();
            RefreshCoreVisuals();
            CheckAllSocketsAwakened();
        }

        return activatedNow;
    }

    private void RefreshCoreVisuals()
    {
        int activeCount = GetActivatedSocketCount();

        if (coreLight != null)
        {
            coreLight.pointLightOuterRadius = IsAwakened
                ? awakenedLightRadius
                : baseLightRadius + (activeCount * radiusPerSocket);

            coreLight.intensity = IsAwakened ? 1.8f : 1.0f + (activeCount * 0.06f);
        }

        for (int i = 0; i < socketGemRenderers.Count; i++)
        {
            if (socketGemRenderers[i] == null) continue;
            bool on = i < socketActivated.Length && socketActivated[i];
            Color gemCol = (i < sockets.Count) ? sockets[i].socketColor : Color.cyan;
            socketGemRenderers[i].color = on ? gemCol : new Color(0.22f, 0.22f, 0.25f, 1f);
        }
    }

    private void CheckAllSocketsAwakened()
    {
        if (sockets.Count == 0) return;
        if (GetActivatedSocketCount() < sockets.Count) return;

        IsAwakened = true;
        StartCoroutine(AwakeningSequenceCoroutine());
    }

    private IEnumerator AwakeningSequenceCoroutine()
    {
        IsPlayingEnding = true;

        if (AncientCoreUI.Instance != null && AncientCoreUI.Instance.IsOpen)
        {
            AncientCoreUI.Instance.Close();
        }

        if (SFXManager.Instance != null) SFXManager.Instance.PlayOreBreak();

        Camera mainCam = Camera.main;
        Vector3 originalCamPos = mainCam != null ? mainCam.transform.localPosition : Vector3.zero;

        float duration = 2.2f;
        float elapsed = 0f;
        float startRadius = coreLight != null ? coreLight.pointLightOuterRadius : baseLightRadius;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            if (coreLight != null)
            {
                coreLight.pointLightOuterRadius = Mathf.Lerp(startRadius, awakenedLightRadius, t * t);
                coreLight.intensity = Mathf.Lerp(1.4f, 2.4f, Mathf.Sin(t * Mathf.PI * 0.5f));
            }

            if (mainCam != null)
            {
                float shakeStrength = Mathf.Lerp(0.18f, 0.02f, t);
                Vector2 offset = UnityEngine.Random.insideUnitCircle * shakeStrength;
                mainCam.transform.localPosition = originalCamPos + new Vector3(offset.x, offset.y, 0f);
            }

            yield return null;
        }

        if (mainCam != null)
        {
            mainCam.transform.localPosition = originalCamPos;
        }

        RefreshCoreVisuals();
        IsPlayingEnding = false;

        // UI 창 없이 곧바로 코어 앞에 엔딩 곡괭이 드롭
        DropEndingReward();
    }

    public void DropEndingReward()
    {
        if (rewardDropped || endingPickaxeItem == null) return;
        rewardDropped = true;

        Vector3 dropPos = transform.position + rewardDropOffset;
        if (chunkManager != null)
        {
            chunkManager.SpawnDroppedItem(dropPos, endingPickaxeItem, 1);
        }

        if (SFXManager.Instance != null) SFXManager.Instance.PlayPickup();
    }

    public void ExportCoreState(WorldSaveData data)
    {
        if (data == null) return;
        data.coreSocketsActivated = socketActivated != null ? (bool[])socketActivated.Clone() : new bool[0];
        data.coreIsAwakened = IsAwakened;
        data.coreRewardDropped = rewardDropped;
    }

    public void ImportCoreState(WorldSaveData data)
    {
        if (data == null) return;
        if (data.coreSocketsActivated != null && socketActivated != null && data.coreSocketsActivated.Length == socketActivated.Length)
        {
            socketActivated = (bool[])data.coreSocketsActivated.Clone();
        }
        IsAwakened = data.coreIsAwakened;
        rewardDropped = data.coreRewardDropped;
        RefreshCoreVisuals();
    }
}