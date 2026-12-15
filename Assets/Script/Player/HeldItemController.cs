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

    [Header("Drill Vibration")]
    [SerializeField] private float drillThrustDistance = 0.06f;
    [SerializeField] private float drillVibrationSpeed = 60f;

    private Transform handPivot;
    private SpriteRenderer itemRenderer;
    private float swingTimer = -1f;
    private float drillActiveTimer = 0f;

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

        if (drillActiveTimer > 0f) drillActiveTimer -= Time.deltaTime;
        bool isDrilling = selected.itemType == ItemType.Drill && drillActiveTimer > 0f;

        float bob = (swingTimer >= 0f || isDrilling) ? 0f : Mathf.Sin(Time.time * floatSpeed) * floatAmplitude;
        float drillThrust = isDrilling ? Mathf.Sin(Time.time * drillVibrationSpeed) * drillThrustDistance * dirSign : 0f;

        handPivot.localPosition = new Vector3(holdOffset.x * dirSign + drillThrust, holdOffset.y + bob, 0f);
        handPivot.localScale = new Vector3(dirSign, 1f, 1f);

        if (characterSprite != null)
        {
            itemRenderer.sortingLayerID = characterSprite.sortingLayerID;
            itemRenderer.sortingOrder = characterSprite.sortingOrder + 1;
        }

        float currentAngle = isDrilling ? 0f : restAngle;
        if (!isDrilling && swingTimer >= 0f)
        {
            swingTimer += Time.deltaTime;
            float t = Mathf.Clamp01(swingTimer / swingDuration);
            float halfArc = swingArcAngle * 0.5f;

            if (t < 0.25f) currentAngle = halfArc;
            else if (t < 0.38f) currentAngle = 0f;
            else if (t < 0.82f) currentAngle = -halfArc;
            else currentAngle = restAngle;

            if (t >= 1f) swingTimer = -1f;
        }

        handPivot.localRotation = Quaternion.Euler(0f, 0f, currentAngle);
    }

    public void TriggerSwing()
    {
        drillActiveTimer = 0f;
        swingTimer = 0f;
    }

    public void TriggerDrill(float duration)
    {
        swingTimer = -1f;
        drillActiveTimer = Mathf.Max(drillActiveTimer, duration);
    }
}