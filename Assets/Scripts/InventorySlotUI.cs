using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class InventorySlotUI : MonoBehaviour,
    IBeginDragHandler,
    IDragHandler,
    IEndDragHandler,
    IDropHandler,
    IPointerClickHandler
{
    public enum SlotType
    {
        Inventory,
        Crafting,
        Output
    }

    private Inventory inventory;

    public SlotType slotType;
    public int slotX;
    public int slotY;

    private Image itemImage;
    private RectTransform itemImageRect;

    private Vector2 originalAnchoredPosition;
    private Color originalColor;
    private bool originalRaycastTarget;

    private Canvas canvas;
    private bool isDragging;

    public void Initialize(
        Inventory inventory,
        SlotType slotType,
        int x,
        int y)
    {
        this.inventory = inventory;
        this.slotType = slotType;

        slotX = x;
        slotY = y;

        itemImage = transform.GetChild(0).GetComponent<Image>();
        itemImageRect = itemImage.rectTransform;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (inventory == null)
            return;

        if (slotType == SlotType.Output)
        {
            if (inventory.craftingOutputSlot == null)
                return;
        }
        else if (inventory.GetSlotData(this) == null)
        {
            return;
        }

        canvas = GetComponentInParent<Canvas>();

        if (canvas == null)
            return;

        originalAnchoredPosition = itemImageRect.anchoredPosition;
        originalColor = itemImage.color;
        originalRaycastTarget = itemImage.raycastTarget;

        itemImage.raycastTarget = false;

        Color dragColor = originalColor;
        dragColor.a = 0.6f;
        itemImage.color = dragColor;

        isDragging = true;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging)
            return;

        RectTransform canvasRect = canvas.transform as RectTransform;

        if (RectTransformUtility.ScreenPointToWorldPointInRectangle(
            canvasRect,
            eventData.position,
            eventData.pressEventCamera,
            out Vector3 worldPosition))
        {
            itemImageRect.position = worldPosition;
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isDragging)
            return;

        itemImageRect.anchoredPosition = originalAnchoredPosition;

        itemImage.color = originalColor;
        itemImage.raycastTarget = originalRaycastTarget;

        isDragging = false;
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (inventory == null || slotType == SlotType.Output)
            return;

        if (eventData.pointerDrag == null)
            return;

        InventorySlotUI draggedSlot =
            eventData.pointerDrag.GetComponent<InventorySlotUI>();

        if (draggedSlot == null)
            return;

        if (draggedSlot.inventory != inventory)
            return;

        // Collect the crafting output
        if (draggedSlot.slotType == SlotType.Output)
        {
            if (slotType == SlotType.Inventory)
                inventory.CraftItem();

            return;
        }

        if (draggedSlot == this)
            return;

        inventory.MoveItem(draggedSlot, this);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (slotType == SlotType.Output && inventory != null)
        {
            inventory.CraftItem();
        }
    }
}