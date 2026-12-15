using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class InventoryTrashSlot : MonoBehaviour, IPointerClickHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Visuals")]
    [SerializeField] private Image trashIconImage;
    [SerializeField] private Sprite defaultTrashSprite;
    [SerializeField] private TMP_Text countText;
    [SerializeField] private Color emptyTint = Color.white;
    [SerializeField] private Color filledTint = new Color(1f, 0.8f, 0.8f, 1f);
    [SerializeField] private float hoverScale = 1.12f;

    private ItemData lastTrashedItem;
    private int lastTrashedCount;
    private Vector3 baseScale;

    private void Awake()
    {
        if (trashIconImage == null) trashIconImage = GetComponent<Image>();
        baseScale = transform.localScale;
    }

    private void Start()
    {
        RefreshVisual();
    }

    private void OnDisable()
    {
        transform.localScale = baseScale;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (InventoryManager.Instance == null) return;

        InventorySlot held = InventoryManager.Instance.heldSlot;

        // 1) 마우스에 아이템을 집어 든 상태로 휴지통 클릭 -> 버리기
        if (held != null && !held.IsEmpty && held.item != null)
        {
            TrashHeldItem(held);
            return;
        }

        // 2) 빈손으로 휴지통 클릭 -> 방금 버린 아이템 복구
        if (lastTrashedItem != null)
        {
            int leftover = InventoryManager.Instance.AddItem(lastTrashedItem, lastTrashedCount, false);
            if (leftover == 0)
            {
                lastTrashedItem = null;
                lastTrashedCount = 0;
            }
            else
            {
                lastTrashedCount = leftover;
            }

            if (SFXManager.Instance != null) SFXManager.Instance.PlayPickup();
            RefreshVisual();
            ItemTooltipUI.Instance?.Hide();
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerPress == gameObject || InventoryManager.Instance == null) return;

        InventorySlot held = InventoryManager.Instance.heldSlot;
        if (held != null && !held.IsEmpty && held.item != null)
        {
            TrashHeldItem(held);
        }
    }

    private void TrashHeldItem(InventorySlot held)
    {
        lastTrashedItem = held.item;
        lastTrashedCount = held.count;

        InventoryManager.Instance.ClearHeldSlot();
        RefreshVisual();

        if (SFXManager.Instance != null)
        {
            SFXManager.Instance.PlayMineBreak();
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        transform.localScale = baseScale * hoverScale;

        if (ItemTooltipUI.Instance != null && lastTrashedItem != null)
        {
            ItemTooltipUI.Instance.Show(lastTrashedItem, lastTrashedCount);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        transform.localScale = baseScale;
        ItemTooltipUI.Instance?.Hide();
    }

    private void RefreshVisual()
    {
        if (trashIconImage != null)
        {
            trashIconImage.preserveAspect = true;
            if (lastTrashedItem != null && lastTrashedItem.icon != null)
            {
                trashIconImage.sprite = lastTrashedItem.icon;
                trashIconImage.color = filledTint;
            }
            else
            {
                trashIconImage.sprite = defaultTrashSprite;
                trashIconImage.color = emptyTint;
            }
        }

        if (countText != null)
        {
            countText.text = (lastTrashedItem != null && lastTrashedCount > 1) ? lastTrashedCount.ToString() : "";
        }
    }
}