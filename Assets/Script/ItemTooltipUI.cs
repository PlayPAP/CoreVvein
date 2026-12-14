using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class ItemTooltipUI : MonoBehaviour
{
    public static ItemTooltipUI Instance { get; private set; }

    [Header("UI References")]
    [SerializeField] private RectTransform tooltipRect;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text infoText;

    [Header("Position Settings")]
    [SerializeField] private Vector2 cursorOffset = new Vector2(18f, -18f);
    [SerializeField] private float screenPadding = 12f;

    private Canvas parentCanvas;
    private CanvasGroup canvasGroup;

    private void Awake()
    {
        Instance = this;
        if (tooltipRect == null) tooltipRect = GetComponent<RectTransform>();
        parentCanvas = GetComponentInParent<Canvas>();

        // 툴팁 박스가 마우스 이벤트를 가로채 깜빡이는 현상 방지
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;

        Hide();
    }

    private void Update()
    {
        if (gameObject.activeSelf)
        {
            FollowMouse();
        }
    }

    public void Show(ItemData item, int count = 1)
    {
        if (item == null)
        {
            Hide();
            return;
        }

        gameObject.SetActive(true);

        if (nameText != null)
        {
            nameText.text = count > 1 ? $"{item.itemName} (x{count})" : item.itemName;
        }

        if (infoText != null)
        {
            infoText.text = BuildDetailText(item);
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(tooltipRect);
        FollowMouse();
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    private void FollowMouse()
    {
        if (tooltipRect == null) return;

        float scale = parentCanvas != null ? parentCanvas.scaleFactor : 1f;
        Vector2 size = tooltipRect.rect.size * scale;
        Vector2 pos = (Vector2)Input.mousePosition + cursorOffset;

        // 오른쪽 화면 밖으로 넘어가면 커서 왼쪽으로 반전
        if (pos.x + size.x > Screen.width - screenPadding)
        {
            pos.x = Input.mousePosition.x - size.x - Mathf.Abs(cursorOffset.x);
        }

        // 아래쪽 화면 밖으로 넘어가면 커서 위쪽으로 반전
        if (pos.y - size.y < screenPadding)
        {
            pos.y = Input.mousePosition.y + size.y + Mathf.Abs(cursorOffset.y);
        }

        tooltipRect.position = pos;
    }

    private string BuildDetailText(ItemData item)
    {
        string typeLabel = GetItemTypeLabel(item.itemType);
        string details = $"<color=#BDBDBD>{typeLabel}</color>";

        if (item.itemType == ItemType.Pickaxe || item.itemType == ItemType.Drill || item.itemType == ItemType.Hammer)
        {
            details += $"\n채광력: <color=#FFE082>{item.miningPower}</color>";
            if (item.mineInterval > 0f)
            {
                details += $"\n채광 간격: {item.mineInterval:0.##}초";
            }

            if (item.itemType == ItemType.Hammer || item.hammerAreaType != HammerAreaType.None)
            {
                string areaLabel = item.hammerAreaType switch
                {
                    HammerAreaType.TShape4 => "전방 3칸 + 1칸",
                    HammerAreaType.Box3x2 => "3×2칸 (6칸)",
                    HammerAreaType.Box3x3 => "3×3칸 (9칸)",
                    _ => "단일 칸"
                };
                details += $"\n채광 범위: <color=#80DEEA>{areaLabel}</color>";
            }
        }
        else if (item.itemType == ItemType.Accessory)
        {
            details += BuildAccessoryStatLine("시야 반경", item.visionBonus, isPercent: false);
            details += BuildAccessoryStatLine("채광 속도", item.miningSpeedBonus, isPercent: true);
            details += BuildAccessoryStatLine("이동 속도", item.moveSpeedBonus, isPercent: true);
        }

        if (!string.IsNullOrWhiteSpace(item.description))
        {
            details += $"\n<color=#E0E0E0>{item.description}</color>";
        }

        return details;
    }

    private string BuildAccessoryStatLine(string label, float value, bool isPercent)
    {
        if (Mathf.Approximately(value, 0f)) return string.Empty;

        string colorHex = value > 0f ? "#81C784" : "#EF5350";
        string sign = value > 0f ? "+" : "";
        string formatted = isPercent
            ? $"{sign}{value * 100f:0.#}%"
            : $"{sign}{value:0.##}";

        return $"\n{label}: <color={colorHex}>{formatted}</color>";
    }

    private string GetItemTypeLabel(ItemType type)
    {
        return type switch
        {
            ItemType.Pickaxe => "도구 · 곡괭이",
            ItemType.Drill => "도구 · 드릴",
            ItemType.Hammer => "도구 · 망치",
            ItemType.Accessory => "장신구 · 고대 유물",
            _ => "자원 / 설치 아이템"
        };
    }
}