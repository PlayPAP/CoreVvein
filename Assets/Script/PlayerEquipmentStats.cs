using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 장착 중인 장신구 스탯을 읽어 플레이어의 이동 속도와 시야 광원 반경을 실시간으로 갱신한다.
/// </summary>
public class PlayerEquipmentStats : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private Light2D visionLight;

    private float baseMoveSpeed;
    private float baseVisionRadius;
    private bool hasCachedBaseStats = false;
    private bool isSubscribed = false;

    private void Awake()
    {
        if (playerMovement == null) playerMovement = GetComponent<PlayerMovement>();
        if (visionLight == null) visionLight = GetComponentInChildren<Light2D>();

        CacheBaseStats();
    }

    private void OnEnable()
    {
        TrySubscribe();
        ApplyStats();
    }

    private void Start()
    {
        TrySubscribe();
        ApplyStats();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private void OnDestroy()
    {
        Unsubscribe();
    }

    private void CacheBaseStats()
    {
        if (hasCachedBaseStats) return;

        if (playerMovement != null) baseMoveSpeed = playerMovement.MoveSpeed;
        if (visionLight != null) baseVisionRadius = visionLight.pointLightOuterRadius;
        hasCachedBaseStats = true;
    }

    private void TrySubscribe()
    {
        if (isSubscribed || InventoryManager.Instance == null) return;
        InventoryManager.Instance.OnInventoryChanged += ApplyStats;
        isSubscribed = true;
    }

    private void Unsubscribe()
    {
        if (!isSubscribed) return;
        if (InventoryManager.Instance != null)
        {
            InventoryManager.Instance.OnInventoryChanged -= ApplyStats;
        }
        isSubscribed = false;
    }

    public void ApplyStats()
    {
        CacheBaseStats();

        float totalVisionBonus = InventoryManager.Instance != null
            ? InventoryManager.Instance.GetTotalVisionBonus()
            : 0f;
        float totalMoveSpeedBonus = InventoryManager.Instance != null
            ? InventoryManager.Instance.GetTotalMoveSpeedBonus()
            : 0f;

        if (visionLight != null)
        {
            visionLight.pointLightOuterRadius = Mathf.Max(1.5f, baseVisionRadius + totalVisionBonus);
        }

        if (playerMovement != null)
        {
            playerMovement.MoveSpeed = baseMoveSpeed * Mathf.Max(0.3f, 1f + totalMoveSpeedBonus);
        }
    }
}
