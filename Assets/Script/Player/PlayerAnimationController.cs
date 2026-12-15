using UnityEngine;

public class PlayerAnimationController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SpriteRenderer characterSprite;
    [SerializeField] private Animator animator;
    [SerializeField] private Camera mainCamera;

    [Header("Procedural Walk Animation (자식 스프라이트 사용 시 적용)")]
    [SerializeField] private float bobSpeed = 14f;
    [SerializeField] private float bobHeight = 0.08f;
    [SerializeField] private float squashAmount = 0.06f;

    public bool IsFacingRight { get; private set; } = true;
    public Vector2 LastMoveDir { get; private set; } = Vector2.down;

    private Rigidbody2D rb;
    private Vector3 lastPosition;
    private Vector3 baseSpriteLocalPos;
    private Vector3 baseSpriteScale;
    private float walkTimer;
    private bool isChildSprite;

    private bool hasMoveXParam;
    private bool hasMoveYParam;
    private bool hasIsMovingParam;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (characterSprite == null) characterSprite = GetComponentInChildren<SpriteRenderer>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (mainCamera == null) mainCamera = Camera.main;

        // SpriteRenderer가 Player 루트 자신이 아닌 자식 오브젝트에 있을 때만 위치/크기 바운스 적용
        isChildSprite = characterSprite != null && characterSprite.transform != transform;

        if (isChildSprite)
        {
            baseSpriteLocalPos = characterSprite.transform.localPosition;
            baseSpriteScale = characterSprite.transform.localScale;
        }

        CacheAnimatorParameters();
    }

    private void Start()
    {
        lastPosition = transform.position;
    }

    private void LateUpdate()
    {
        Vector3 delta = transform.position - lastPosition;
        Vector2 frameVelocity = Time.deltaTime > 0f ? (Vector2)(delta / Time.deltaTime) : Vector2.zero;
        lastPosition = transform.position;

        // Rigidbody2D 속도와 실제 좌표 이동량 중 유효한 값을 사용해 프레임 간 끊김 방지
        Vector2 velocity = (rb != null && rb.linearVelocity.sqrMagnitude > 0.01f)
            ? rb.linearVelocity
            : frameVelocity;

        bool isMoving = velocity.sqrMagnitude > 0.01f;
        if (isMoving)
        {
            LastMoveDir = velocity.normalized;
        }

        // 좌우 방향 판정: 좌클릭(채광/설치) 중에는 마우스 방향, 평소에는 이동 방향 기준
        if (Input.GetMouseButton(0) && mainCamera != null)
        {
            Vector3 mouseWorld = mainCamera.ScreenToWorldPoint(Input.mousePosition);
            float dx = mouseWorld.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.05f) IsFacingRight = dx > 0f;
        }
        else if (Mathf.Abs(velocity.x) > 0.05f)
        {
            IsFacingRight = velocity.x > 0f;
        }

        if (characterSprite != null)
        {
            characterSprite.flipX = !IsFacingRight;
            if (isChildSprite)
            {
                UpdateWalkBounce(isMoving);
            }
        }

        UpdateAnimator(isMoving);
    }

    private void UpdateWalkBounce(bool isMoving)
    {
        if (isMoving)
        {
            walkTimer += Time.deltaTime * bobSpeed;
            float sin = Mathf.Sin(walkTimer);
            float bounce = Mathf.Abs(sin) * bobHeight;
            float stretch = sin * squashAmount;

            characterSprite.transform.localPosition = baseSpriteLocalPos + new Vector3(0f, bounce, 0f);
            characterSprite.transform.localScale = new Vector3(
                baseSpriteScale.x * (1f - stretch * 0.5f),
                baseSpriteScale.y * (1f + stretch),
                baseSpriteScale.z
            );
        }
        else
        {
            walkTimer = 0f;
            characterSprite.transform.localPosition = Vector3.Lerp(
                characterSprite.transform.localPosition, baseSpriteLocalPos, Time.deltaTime * 15f);
            characterSprite.transform.localScale = Vector3.Lerp(
                characterSprite.transform.localScale, baseSpriteScale, Time.deltaTime * 15f);
        }
    }

    private void CacheAnimatorParameters()
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;

        foreach (AnimatorControllerParameter param in animator.parameters)
        {
            if (param.name == "MoveX") hasMoveXParam = true;
            else if (param.name == "MoveY") hasMoveYParam = true;
            else if (param.name == "IsMoving") hasIsMovingParam = true;
        }
    }

    private void UpdateAnimator(bool isMoving)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return;

        if (hasIsMovingParam) animator.SetBool("IsMoving", isMoving);
        if (hasMoveXParam) animator.SetFloat("MoveX", LastMoveDir.x);
        if (hasMoveYParam) animator.SetFloat("MoveY", LastMoveDir.y);
    }
}