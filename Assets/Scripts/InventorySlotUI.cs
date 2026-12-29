using System.Collections.Generic;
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

    public Inventory Owner
    {
        get { return inventory; }
    }

    public SlotType slotType;
    public int slotX;
    public int slotY;

    private Image itemImage;
    private RectTransform itemImageRect;

    private Canvas canvas;
    private CanvasGroup canvasGroup;

    private Vector2 originalAnchoredPosition;
    private Color originalColor;
    private bool originalRaycastTarget;
    private bool originalBlocksRaycasts;

    private bool isDistributionDragging;
    private bool isOutputDragging;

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

        itemImage =
            transform.GetChild(0).GetComponent<Image>();

        itemImageRect = itemImage.rectTransform;

        canvas = GetComponentInParent<Canvas>();

        canvasGroup = GetComponent<CanvasGroup>();

        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
    }


    public void OnPointerClick(PointerEventData eventData)
    {
        if (inventory == null)
            return;

        inventory.HandleSlotClick(this, eventData.button);
    }


    public void OnBeginDrag(PointerEventData eventData)
    {
        if (inventory == null)
            return;

        // Handle crafting output dragging separately.
        if (slotType == SlotType.Output)
        {
            if (inventory.craftingOutputSlot == null)
                return;

            if (canvas == null)
                return;

            originalAnchoredPosition =
                itemImageRect.anchoredPosition;

            originalColor = itemImage.color;
            originalRaycastTarget = itemImage.raycastTarget;
            originalBlocksRaycasts = canvasGroup.blocksRaycasts;

            itemImage.raycastTarget = false;
            canvasGroup.blocksRaycasts = false;

            Color dragColor = originalColor;
            dragColor.a = 0.6f;

            itemImage.color = dragColor;

            isOutputDragging = true;

            return;
        }

        // Normal inventory/crafting distribution.
        isDistributionDragging =
            inventory.BeginDistributionDrag(this, eventData.button);
    }


    public void OnDrag(PointerEventData eventData)
    {
        // Output dragging.
        if (isOutputDragging)
        {
            RectTransform canvasRect =
                canvas.transform as RectTransform;

            if (RectTransformUtility.ScreenPointToWorldPointInRectangle(
                canvasRect,
                eventData.position,
                eventData.pressEventCamera,
                out Vector3 worldPosition))
            {
                itemImageRect.position = worldPosition;
            }

            return;
        }

        // Stack distribution.
        if (!isDistributionDragging)
            return;

        if (EventSystem.current == null)
            return;

        List<RaycastResult> results =
            new List<RaycastResult>();

        EventSystem.current.RaycastAll(eventData, results);

        foreach (RaycastResult result in results)
        {
            InventorySlotUI target =
                result.gameObject.GetComponentInParent<InventorySlotUI>();

            if (target == null)
                continue;

            if (target.Owner != inventory)
                continue;

            if (target.slotType == SlotType.Output)
                continue;

            inventory.AddDistributionTarget(target);

            // Only the first valid slot under the pointer.
            break;
        }
    }


    public void OnEndDrag(PointerEventData eventData)
    {
        // Finish stack distribution.
        if (isDistributionDragging)
        {
            inventory.EndDistributionDrag();

            isDistributionDragging = false;
        }

        // Restore output slot after dragging.
        if (isOutputDragging)
        {
            itemImageRect.anchoredPosition =
                originalAnchoredPosition;

            itemImage.color = originalColor;
            itemImage.raycastTarget = originalRaycastTarget;

            canvasGroup.blocksRaycasts =
                originalBlocksRaycasts;

            isOutputDragging = false;
        }
    }


    public void OnDrop(PointerEventData eventData)
    {
        if (inventory == null)
            return;

        if (slotType != SlotType.Inventory)
            return;

        if (eventData.pointerDrag == null)
            return;

        InventorySlotUI draggedSlot =
            eventData.pointerDrag.GetComponent<InventorySlotUI>();

        if (draggedSlot == null)
            return;

        if (draggedSlot.slotType == SlotType.Output)
        {
            inventory.CraftItem();
        }
    }
}