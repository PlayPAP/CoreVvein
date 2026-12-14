using UnityEngine;

public enum ItemType
{
    Resource,   // 광석, 주괴, 보석 등 재료
    Pickaxe,    // 곡괭이 (장착 시 채광력 증가)
    Drill,
    Hammer,
    Tool,       // 횃불, 랜턴, 밧줄 등 도구
    Block,      // 설치 가능한 블록
    Accessory   // 장신구 (고대 유물 등)
}

public enum HammerAreaType
{
    None,
    TShape4,    // 바로 앞 3칸 + 다음 칸 1칸 (4칸)
    Box3x2,     // 3x2칸 (6칸)
    Box3x3      // 3x3칸 (9칸)
}

[CreateAssetMenu(fileName = "NewItemData", menuName = "Inventory/Item Data")]
public class ItemData : ScriptableObject
{
    public string itemName = "새 아이템";
    public Sprite icon;                 // UI에 표시될 _x4 스프라이트 연결
    [TextArea(2, 4)] public string description;
    public ItemType itemType = ItemType.Resource;

    [Header("Stack Settings")]
    public bool isStackable = true;     // 곡괭이는 false, 광물/재료는 true
    public int maxStack = 99;

    [Header("Tool / Pickaxe Stats")]
    public int miningPower = 1;         // 곡괭이일 때 타일에 가하는 대미지
    
    [Header("Tool Settings")]
    public float mineInterval = 0.3f;
    public HammerAreaType hammerAreaType = HammerAreaType.None;
    public bool isPrismaticCorePickaxe = false;

    [Header("Accessory Stats")]
    public float visionBonus = 0f;
    public float miningSpeedBonus = 0f;
    public float moveSpeedBonus = 0f;
    
    public GameObject placeablePrefab;  // 설치형 아이템일 때만 프리팹 연결
}