using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 창세의 프리즘 곡괭이 채굴 타격 지점에 생성되어 3초간 무지개빛을 발하는 임시 2D 광원.
/// </summary>
public class PrismaticStrikeLight : MonoBehaviour
{
    private Light2D light2D;
    private float duration = 3f;
    private float elapsed = 0f;
    private float baseIntensity = 1.6f;
    private float hueOffset;

    public void Initialize(float outerRadius = 5f, float lifeSeconds = 3f)
    {
        duration = Mathf.Max(0.1f, lifeSeconds);
        elapsed = 0f;
        hueOffset = Random.value;

        if (light2D == null) light2D = GetComponent<Light2D>();
        if (light2D == null) light2D = gameObject.AddComponent<Light2D>();

        light2D.lightType = Light2D.LightType.Point;
        light2D.pointLightInnerRadius = 1.2f;
        light2D.pointLightOuterRadius = outerRadius;
        light2D.falloffIntensity = 0.5f;
        light2D.intensity = baseIntensity;
        light2D.color = Color.HSVToRGB(hueOffset, 0.75f, 1f);
    }

    public void Refresh(Vector3 position, float outerRadius = 5f, float lifeSeconds = 3f)
    {
        transform.position = position;
        duration = Mathf.Max(0.1f, lifeSeconds);
        elapsed = 0f;
        if (light2D != null)
        {
            light2D.pointLightOuterRadius = outerRadius;
            light2D.intensity = baseIntensity;
        }
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        if (elapsed >= duration)
        {
            Destroy(gameObject);
            return;
        }

        if (light2D == null) return;

        float hue = Mathf.Repeat(hueOffset + elapsed * 0.75f, 1f);
        light2D.color = Color.HSVToRGB(hue, 0.75f, 1f);

        float fadeStart = duration * 0.65f;
        if (elapsed > fadeStart)
        {
            float fadeT = Mathf.Clamp01((elapsed - fadeStart) / Mathf.Max(0.01f, duration - fadeStart));
            light2D.intensity = Mathf.Lerp(baseIntensity, 0f, fadeT);
        }
    }
}
