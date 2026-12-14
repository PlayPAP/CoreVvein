using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class PrismaticPickaxeEffect : MonoBehaviour
{
    [Header("Magnet Settings")]
    [SerializeField] private float magnetRadius = 6.5f;
    [SerializeField] private float magnetPullSpeed = 14f;

    private static readonly Color[] PrismaticColors = new Color[]
    {
        new Color(1.0f, 0.45f, 0.45f, 1f), // 루비
        new Color(1.0f, 0.85f, 0.40f, 1f), // 토파즈
        new Color(0.45f, 1.0f, 0.65f, 1f), // 에메랄드
        new Color(0.45f, 0.80f, 1.0f, 1f), // 사파이어
        new Color(0.85f, 0.60f, 1.0f, 1f)  // 문스톤
    };

    private void Update()
    {
        if (InventoryManager.Instance == null) return;

        ItemData equipped = InventoryManager.Instance.GetSelectedItem();
        if (equipped == null || !equipped.isPrismaticCorePickaxe) return;

        PullNearbyItems();
    }

    private void PullNearbyItems()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, magnetRadius);
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i] == null) continue;
            if (hits[i].TryGetComponent(out DroppedItem item))
            {
                item.transform.position = Vector3.MoveTowards(
                    item.transform.position,
                    transform.position,
                    magnetPullSpeed * Time.deltaTime
                );
            }
        }
    }

    public static void SpawnPrismaticLight(Vector2Int tilePos)
    {
        GameObject lightObj = new GameObject("PrismaticMiningLight");
        lightObj.transform.position = new Vector3(tilePos.x + 0.5f, tilePos.y + 0.5f, 0f);

        Light2D light2D = lightObj.AddComponent<Light2D>();
        light2D.lightType = Light2D.LightType.Point;
        light2D.pointLightOuterRadius = 5.0f;
        light2D.pointLightInnerRadius = 1.2f;
        light2D.intensity = 1.4f;
        light2D.color = PrismaticColors[Random.Range(0, PrismaticColors.Length)];

        lightObj.AddComponent<PrismaticLightFader>();
    }
}

public class PrismaticLightFader : MonoBehaviour
{
    private void Start()
    {
        StartCoroutine(FadeAndDestroy());
    }

    private IEnumerator FadeAndDestroy()
    {
        Light2D light2D = GetComponent<Light2D>();
        float duration = 3.0f;
        float elapsed = 0f;
        float startIntensity = light2D != null ? light2D.intensity : 1.4f;
        float startRadius = light2D != null ? light2D.pointLightOuterRadius : 5.0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            if (light2D != null)
            {
                light2D.intensity = Mathf.Lerp(startIntensity, 0f, t);
                light2D.pointLightOuterRadius = Mathf.Lerp(startRadius, 1.0f, t);
            }
            yield return null;
        }

        Destroy(gameObject);
    }
}