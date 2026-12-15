using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class PrismPickaxeVFX : MonoBehaviour
{
    public static PrismPickaxeVFX Instance { get; private set; }

    [Header("Equipped Aura Settings")]
    [SerializeField] private float auraLightRadius = 3.6f;
    [SerializeField] private float auraLightIntensity = 0.75f;
    [SerializeField] private float hueCycleSpeed = 0.45f;
    [SerializeField] private float ambientSparkleInterval = 0.14f;

    [Header("Strike & Swing VFX Settings")]
    [SerializeField] private float swingArcDuration = 0.2f;
    [SerializeField] private float shockwaveDuration = 0.28f;
    [SerializeField] private float strikeFlashIntensity = 2.4f;
    [SerializeField] private float cameraShakeIntensity = 0.09f;
    [SerializeField] private float cameraShakeDuration = 0.12f;

    [Header("Rendering Order")]
    [SerializeField] private string vfxSortingLayer = "Default";
    [SerializeField] private int vfxSortingOrder = 25;

    private Light2D equippedAuraLight;
    private Material spriteDefaultMat;
    private Sprite pixelSprite;
    private Sprite starSprite;

    private bool isPrismEquipped;
    private float currentHue;
    private float nextAmbientSparkleTime;

    private float shakeTimeRemaining;
    private Vector3 lastAppliedShakeOffset;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;

        spriteDefaultMat = new Material(Shader.Find("Sprites/Default"));
        pixelSprite = CreatePixelBlockSprite();
        starSprite = CreatePixelStarSprite();

        SetupEquippedAuraLight();
    }

    private void Update()
    {
        // 이전 프레임 카메라 진동 오프셋 원상복구 (카메라 추적 스크립트와 충돌 방지)
        if (lastAppliedShakeOffset != Vector3.zero && Camera.main != null)
        {
            Camera.main.transform.position -= lastAppliedShakeOffset;
            lastAppliedShakeOffset = Vector3.zero;
        }

        if (!isPrismEquipped) return;

        currentHue = Mathf.Repeat(currentHue + Time.deltaTime * hueCycleSpeed, 1f);
        Color rainbowColor = Color.HSVToRGB(currentHue, 0.75f, 1f);

        if (equippedAuraLight != null)
        {
            equippedAuraLight.color = rainbowColor;
        }

        if (Time.time >= nextAmbientSparkleTime)
        {
            nextAmbientSparkleTime = Time.time + ambientSparkleInterval;
            Vector2 offset = Random.insideUnitCircle * 0.75f;
            SpawnFloatingStar(transform.position + (Vector3)offset, rainbowColor, 0.32f, 0.45f);
        }
    }

    private void LateUpdate()
    {
        if (shakeTimeRemaining > 0f && Camera.main != null)
        {
            shakeTimeRemaining -= Time.deltaTime;
            float damper = Mathf.Clamp01(shakeTimeRemaining / cameraShakeDuration);
            Vector2 rand = Random.insideUnitCircle * (cameraShakeIntensity * damper);
            lastAppliedShakeOffset = new Vector3(rand.x, rand.y, 0f);
            Camera.main.transform.position += lastAppliedShakeOffset;
        }
    }

    public void SetEquipped(bool equipped)
    {
        if (isPrismEquipped == equipped) return;
        isPrismEquipped = equipped;

        if (equippedAuraLight != null)
        {
            equippedAuraLight.enabled = equipped;
        }

        if (equipped)
        {
            // 장착 순간 반짝임 링 연출
            for (int i = 0; i < 8; i++)
            {
                float angle = (i / 8f) * Mathf.PI * 2f;
                Vector3 pos = transform.position + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * 0.65f;
                Color c = Color.HSVToRGB(i / 8f, 0.8f, 1f);
                SpawnFloatingStar(pos, c, 0.42f, 0.4f);
            }
        }
    }

    /// <summary>
    /// 곡괭이 휘두르기 순간 무지개 참격 호(Arc) 생성
    /// </summary>
    public void PlaySwingArc(Vector3 origin, Vector3 targetWorldPos)
    {
        Vector2 dir = ((Vector2)(targetWorldPos - origin)).normalized;
        if (dir.sqrMagnitude < 0.001f) dir = Vector2.right;

        float centerAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        StartCoroutine(CoAnimateSwingArc(origin, centerAngle));
    }

    /// <summary>
    /// 3x3 광역 채광 타격 시 충격파, 9칸 별빛 파편, 섬광, 미세 카메라 진동 실행
    /// </summary>
    public void PlayAreaStrikeEffect(Vector3 centerWorldPos, int boxRadius = 1)
    {
        shakeTimeRemaining = cameraShakeDuration;

        StartCoroutine(CoAnimateSquareShockwave(centerWorldPos, boxRadius));
        StartCoroutine(CoAnimateStrikeFlash(centerWorldPos));

        // 3x3 영역 내 각 타일마다 무지개 스파크 및 별빛 생성
        int idx = 0;
        for (int dy = -boxRadius; dy <= boxRadius; dy++)
        {
            for (int dx = -boxRadius; dx <= boxRadius; dx++)
            {
                Vector3 tilePos = centerWorldPos + new Vector3(dx, dy, 0f);
                float hue = Mathf.Repeat(currentHue + idx * 0.11f, 1f);
                Color tileColor = Color.HSVToRGB(hue, 0.85f, 1f);

                SpawnBurstParticles(tilePos, tileColor, 5);
                if ((dx + dy) % 2 == 0)
                {
                    SpawnFloatingStar(tilePos + (Vector3)(Random.insideUnitCircle * 0.25f), tileColor, 0.48f, 0.42f);
                }
                idx++;
            }
        }
    }

    private void SetupEquippedAuraLight()
    {
        GameObject lightObj = new GameObject("PrismEquippedAuraLight");
        lightObj.transform.SetParent(transform);
        lightObj.transform.localPosition = Vector3.zero;

        equippedAuraLight = lightObj.AddComponent<Light2D>();
        equippedAuraLight.lightType = Light2D.LightType.Point;
        equippedAuraLight.pointLightOuterRadius = auraLightRadius;
        equippedAuraLight.pointLightInnerRadius = 0.5f;
        equippedAuraLight.intensity = auraLightIntensity;
        equippedAuraLight.falloffIntensity = 0.6f;
        equippedAuraLight.enabled = false;
    }

    private IEnumerator CoAnimateSwingArc(Vector3 origin, float centerAngleDeg)
    {
        GameObject arcObj = new GameObject("PrismSwingArc");
        arcObj.transform.position = origin;

        LineRenderer lr = arcObj.AddComponent<LineRenderer>();
        lr.material = spriteDefaultMat;
        lr.sortingLayerName = vfxSortingLayer;
        lr.sortingOrder = vfxSortingOrder;
        lr.useWorldSpace = true;
        lr.numCapVertices = 2;
        lr.numCornerVertices = 2;

        const int segments = 16;
        lr.positionCount = segments + 1;

        float arcSpan = 115f;
        float startAngle = centerAngleDeg - arcSpan * 0.5f;
        float elapsed = 0f;

        while (elapsed < swingArcDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / swingArcDuration);
            float radius = Mathf.Lerp(0.85f, 1.65f, t);
            float alpha = 1f - (t * t);

            lr.startWidth = Mathf.Lerp(0.28f, 0.04f, t);
            lr.endWidth = Mathf.Lerp(0.28f, 0.04f, t);
            lr.colorGradient = BuildRainbowGradient(alpha);

            for (int i = 0; i <= segments; i++)
            {
                float rad = (startAngle + (arcSpan * i / segments)) * Mathf.Deg2Rad;
                Vector3 pt = origin + new Vector3(Mathf.Cos(rad) * radius, Mathf.Sin(rad) * radius, 0f);
                lr.SetPosition(i, pt);
            }

            yield return null;
        }

        Destroy(arcObj);
    }

    private IEnumerator CoAnimateSquareShockwave(Vector3 center, int boxRadius)
    {
        GameObject waveObj = new GameObject("Prism3x3Shockwave");
        waveObj.transform.position = center;

        LineRenderer lr = waveObj.AddComponent<LineRenderer>();
        lr.material = spriteDefaultMat;
        lr.sortingLayerName = vfxSortingLayer;
        lr.sortingOrder = vfxSortingOrder;
        lr.useWorldSpace = true;
        lr.loop = true;
        lr.positionCount = 4;

        float baseHalfExtent = boxRadius + 0.5f;
        float elapsed = 0f;

        while (elapsed < shockwaveDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / shockwaveDuration);
            float extent = Mathf.Lerp(baseHalfExtent * 0.65f, baseHalfExtent * 1.25f, t);
            float alpha = 1f - t;

            lr.startWidth = Mathf.Lerp(0.16f, 0.02f, t);
            lr.endWidth = lr.startWidth;
            lr.colorGradient = BuildRainbowGradient(alpha);

            lr.SetPosition(0, center + new Vector3(-extent, -extent, 0f));
            lr.SetPosition(1, center + new Vector3(-extent, extent, 0f));
            lr.SetPosition(2, center + new Vector3(extent, extent, 0f));
            lr.SetPosition(3, center + new Vector3(extent, -extent, 0f));

            yield return null;
        }

        Destroy(waveObj);
    }

    private IEnumerator CoAnimateStrikeFlash(Vector3 center)
    {
        GameObject flashObj = new GameObject("PrismStrikeFlash");
        flashObj.transform.position = center;

        Light2D flashLight = flashObj.AddComponent<Light2D>();
        flashLight.lightType = Light2D.LightType.Point;
        flashLight.pointLightOuterRadius = 5.2f;
        flashLight.pointLightInnerRadius = 0.8f;
        flashLight.color = Color.HSVToRGB(currentHue, 0.55f, 1f);
        flashLight.intensity = strikeFlashIntensity;

        float duration = 0.32f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            flashLight.intensity = Mathf.Lerp(strikeFlashIntensity, 0f, t);
            flashLight.pointLightOuterRadius = Mathf.Lerp(5.2f, 2.2f, t);
            yield return null;
        }

        Destroy(flashObj);
    }

    private void SpawnBurstParticles(Vector3 pos, Color color, int count)
    {
        GameObject pObj = new GameObject("PrismBurstParticles");
        pObj.transform.position = pos;

        ParticleSystem ps = pObj.AddComponent<ParticleSystem>();
        // 재생 중인 상태에서는 duration 수정이 불가하므로 먼저 완전히 정지
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.playOnAwake = false;
        main.duration = 0.35f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.38f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 4.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
        main.startColor = new ParticleSystem.MinMaxGradient(color, Color.white);
        main.gravityModifier = 0.35f;
        main.stopAction = ParticleSystemStopAction.Destroy;

        var emission = ps.emission;
        emission.enabled = false;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.25f;

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient fadeGrad = new Gradient();
        fadeGrad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(color, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        colorOverLifetime.color = fadeGrad;

        ParticleSystemRenderer psr = pObj.GetComponent<ParticleSystemRenderer>();
        psr.material = spriteDefaultMat;
        psr.sortingLayerName = vfxSortingLayer;
        psr.sortingOrder = vfxSortingOrder;

        // Play()를 호출해 두어야 입자 소멸 후 StopAction.Destroy가 정상 동작함
        ps.Play();
        ps.Emit(count);
    }

    private void SpawnFloatingStar(Vector3 pos, Color color, float scale, float lifetime)
    {
        StartCoroutine(CoFloatingStar(pos, color, scale, lifetime));
    }

    private IEnumerator CoFloatingStar(Vector3 startPos, Color color, float maxScale, float lifetime)
    {
        GameObject starObj = new GameObject("PrismStarSparkle");
        starObj.transform.position = startPos;

        SpriteRenderer sr = starObj.AddComponent<SpriteRenderer>();
        sr.sprite = starSprite;
        sr.color = color;
        sr.sortingLayerName = vfxSortingLayer;
        sr.sortingOrder = vfxSortingOrder;

        float elapsed = 0f;
        while (elapsed < lifetime)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / lifetime);

            starObj.transform.position = startPos + Vector3.up * (0.45f * t);
            float pulse = Mathf.Sin(t * Mathf.PI) * maxScale;
            starObj.transform.localScale = Vector3.one * pulse;

            Color c = color;
            c.a = 1f - t;
            sr.color = c;

            yield return null;
        }

        Destroy(starObj);
    }

    private Gradient BuildRainbowGradient(float alpha)
    {
        Gradient grad = new Gradient();
        grad.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1f, 0.28f, 0.32f), 0.0f),
                new GradientColorKey(new Color(1f, 0.85f, 0.22f), 0.25f),
                new GradientColorKey(new Color(0.28f, 0.95f, 0.55f), 0.50f),
                new GradientColorKey(new Color(0.25f, 0.78f, 1.0f), 0.75f),
                new GradientColorKey(new Color(0.78f, 0.35f, 1.0f), 1.0f)
            },
            new[]
            {
                new GradientAlphaKey(alpha * 0.2f, 0.0f),
                new GradientAlphaKey(alpha, 0.5f),
                new GradientAlphaKey(alpha * 0.2f, 1.0f)
            }
        );
        return grad;
    }

    private Sprite CreatePixelBlockSprite()
    {
        Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        Color[] cols = new Color[16];
        for (int i = 0; i < cols.Length; i++) cols[i] = Color.white;
        tex.SetPixels(cols);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 16f);
    }

    private Sprite CreatePixelStarSprite()
    {
        // 7x7 도트 4각 반짝임(✦) 패턴
        int size = 7;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
        Color clear = new Color(1f, 1f, 1f, 0f);
        Color[] pixels = new Color[size * size];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = clear;

        int mid = 3;
        for (int i = 0; i < size; i++)
        {
            pixels[mid * size + i] = Color.white; // 가로 십자
            pixels[i * size + mid] = Color.white; // 세로 십자
        }
        // 중앙 코어 확장
        pixels[(mid - 1) * size + (mid - 1)] = new Color(1f, 1f, 1f, 0.7f);
        pixels[(mid - 1) * size + (mid + 1)] = new Color(1f, 1f, 1f, 0.7f);
        pixels[(mid + 1) * size + (mid - 1)] = new Color(1f, 1f, 1f, 0.7f);
        pixels[(mid + 1) * size + (mid + 1)] = new Color(1f, 1f, 1f, 0.7f);

        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
    }
}