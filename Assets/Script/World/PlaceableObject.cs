using UnityEngine;

public class PlaceableObject : MonoBehaviour
{
    [Header("Break & Drop Settings")]
    public ItemData itemData;            // 부서졌을 때 바닥에 떨어질 아이템
    public int maxHealth = 6;            // 횃불: 1 / 작업대·상자: 6~8 권장
    public int requiredMiningPower = 1;  // 1이면 맨손·모든 곡괭이로 철거 가능

    [HideInInspector] public Vector2Int gridPos;

    private int currentHealth;
    private SpriteRenderer spriteRenderer;
    private Color originalColor = Color.white;

    private void Awake()
    {
        currentHealth = maxHealth;
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer != null) originalColor = spriteRenderer.color;
    }

    private void Start()
    {
        // 씬에 미리 배치된 오브젝트(작업대 등)도 타일 좌표에 자동 등록
        gridPos = new Vector2Int(Mathf.FloorToInt(transform.position.x), Mathf.FloorToInt(transform.position.y));
        ChunkManager cm = FindAnyObjectByType<ChunkManager>();
        if (cm != null && cm.GetPlacedObjectAt(gridPos) == null)
        {
            cm.RegisterPlacedObject(gridPos, gameObject);
        }
    }

    // 체력이 0 이하가 되어 파괴되면 true 반환
    public bool TakeDamage(int damage)
    {
        if (damage < requiredMiningPower) return false;

        currentHealth -= damage;
        if (currentHealth > 0)
        {
            if (spriteRenderer != null)
            {
                float ratio = (float)currentHealth / maxHealth;
                spriteRenderer.color = Color.Lerp(originalColor * 0.5f, originalColor, ratio);
            }
            return false;
        }

        return true;
    }

    public void OnBroken(ChunkManager cm)
    {
        // 1) 상자라면 안에 들어 있던 모든 아이템을 먼저 바닥에 드롭
        if (TryGetComponent(out Chest chest))
        {
            chest.DropAllItems(cm, transform.position);
        }

        // 2) 작업대가 열려 있는 상태에서 부서졌다면 제작 UI 닫기
        if (TryGetComponent(out Workbench _) && CraftingUI.Instance != null && CraftingUI.Instance.IsOpen)
        {
            CraftingUI.Instance.Close();
        }

        // 3) 설치물 본체 아이템 1개 바닥에 드롭
        if (cm != null && itemData != null)
        {
            cm.SpawnDroppedItem(transform.position, itemData, 1);
        }
    }
}