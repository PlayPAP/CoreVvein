using UnityEngine;

public class HeldItemController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerAnimationController playerAnim;
    [SerializeField] private SpriteRenderer characterSprite;

    [Header("Floating Position")]
    [SerializeField] private Vector2 holdOffset = new Vector2(0.36f, -0.04f);
    [SerializeField] private Vector2 itemTipOffset = new Vector2(0.16f, 0.10f);
    [SerializeField] private float itemScale = 0.72f;
    [SerializeField] private float floatAmplitude = 0.03f;
    [SerializeField] private float floatSpeed = 3.5f;

    [Header("Mining Swing (70° Rigid Snap)")]
    [SerializeField] private float swingArcAngle = 70f;
    [SerializeField] private float restAngle = -8f;
    [SerializeField] private float swingDuration = 0.18f;

    private Transform handPivot;
    private SpriteRenderer itemRenderer;
    private float swingTimer = -1f;

    private void Awake()
    {
        if (playerAnim == null) playerAnim = GetComponent<PlayerAnimationController>();
        if (characterSprite == null) characterSprite = GetComponentInChildren<SpriteRenderer>();

        GameObject pivotObj = new GameObject("HeldItemPivot");
        pivotObj.transform.SetParent(transform, false);
        handPivot = pivotObj.transform;

        GameObject visualObj = new GameObject("HeldItemSprite");
        visualObj.transform.SetParent(handPivot, false);
        visualObj.transform.localPosition = itemTipOffset;
        visualObj.transform.localScale = Vector3.one * itemScale;

        itemRenderer = visualObj.AddComponent<SpriteRenderer>();
        itemRenderer.enabled = false;
    }

    private void LateUpdate()
    {
        if (InventoryManager.Instance == null || itemRenderer == null) return;

        ItemData selected = InventoryManager.Instance.GetSelectedItem();
        if (selected == null || selected.icon == null)
        {
            itemRenderer.enabled = false;
            return;
        }

        itemRenderer.enabled = true;
        itemRenderer.sprite = selected.icon;

        bool facingRight = playerAnim != null ? playerAnim.IsFacingRight : true;
        float dirSign = facingRight ? 1f : -1f;

        // 채광 중에는 위아래 부유를 멈춰 손 위치 고정
        float bob = (swingTimer >= 0f) ? 0f : Mathf.Sin(Time.time * floatSpeed) * floatAmplitude;
        handPivot.localPosition = new Vector3(holdOffset.x * dirSign, holdOffset.y + bob, 0f);
        handPivot.localScale = new Vector3(dirSign, 1f, 1f);

        if (characterSprite != null)
        {
            itemRenderer.sortingLayerID = characterSprite.sortingLayerID;
            itemRenderer.sortingOrder = characterSprite.sortingOrder + 1;
        }

        // 70도 딱딱한 스냅 스윙 각도 계산
        float currentAngle = restAngle;
        if (swingTimer >= 0f)
        {
            swingTimer += Time.deltaTime;
            float t = Mathf.Clamp01(swingTimer / swingDuration);
            float halfArc = swingArcAngle * 0.5f; // +35° ~ -35° = 총 70°

            if (t < 0.25f)
            {
                // 1) 뒤로 딱 젖힌 상태로 고정 (+35°)
                currentAngle = halfArc;
            }
            else if (t < 0.38f)
            {
                // 2) 중간 각도 1프레임 스냅 (0°)
                currentAngle = 0f;
            }
            else if (t < 0.82f)
            {
                // 3) 아래로 내려찍고 타격 지점에서 딱 멈춤 (-35° 경직 유지)
                currentAngle = -halfArc;
            }
            else
            {
                // 4) 기본 각도로 복귀
                currentAngle = restAngle;
            }

            if (t >= 1f) swingTimer = -1f;
        }

        handPivot.localRotation = Quaternion.Euler(0f, 0f, currentAngle);
    }

    public void TriggerSwing()
    {
        swingTimer = 0f;
    }
}