using UnityEngine;
using UnityEngine.Rendering.Universal;

public class TorchLight : MonoBehaviour
{
    [Header("Light Flicker Settings")]
    [SerializeField] private Light2D torchLight;
    [SerializeField] private float baseIntensity = 1.15f;
    [SerializeField] private float intensityVariation = 0.15f;
    [SerializeField] private float baseOuterRadius = 5.5f;
    [SerializeField] private float radiusVariation = 0.25f;
    [SerializeField] private float flickerSpeed = 6f;

    private float noiseSeed;

    private void Awake()
    {
        if (torchLight == null) torchLight = GetComponentInChildren<Light2D>();
        noiseSeed = Random.Range(0f, 100f);
    }

    private void Update()
    {
        if (torchLight == null) return;

        float noise = Mathf.PerlinNoise(noiseSeed, Time.time * flickerSpeed);
        float offset = (noise - 0.5f) * 2f;

        torchLight.intensity = baseIntensity + offset * intensityVariation;
        torchLight.pointLightOuterRadius = baseOuterRadius + offset * radiusVariation;
    }
}