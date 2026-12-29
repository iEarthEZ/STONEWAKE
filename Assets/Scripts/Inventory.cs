using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

public class Inventory : MonoBehaviour
{
    public int stackLimit = 64;

    public ToolClass start_stone_Pickaxe;
    public ToolClass start_iron_Pickaxe;
    public ToolClass start_gold_Pickaxe;
    public ToolClass start_Axe;

    public Vector2 inventoryOffset;
    public Vector2 hotbarOffset;

    public Vector2 multiplier;

    public GameObject inventoryUI;
    public GameObject hotbarUI;
    public GameObject inventorySlotPrefab;

    [Header("Crafting")]
    public Transform craftingGridParent;
    public Transform craftingOutputParent;

    public InventorySlot[,] craftingSlots;
    public GameObject[,] craftingUiSlots;

    public InventorySlot craftingOutputSlot;
    public GameObject craftingOutputUiSlot;

    public CraftingRecipe[] craftingRecipes;

    private CraftingRecipe currentCraftingRecipe;
    private Vector2Int currentCraftingOffset;

    [Header("Held Item")]
    private InventorySlot heldItem;

    private List<InventorySlotUI> distributionTargets = new List<InventorySlotUI>();

    private bool isDistributing;

    private PointerEventData.InputButton distributionButton;

    private GameObject heldItemUI;
    private RectTransform heldItemRect;
    private Image heldItemImage;
    private TextMeshProUGUI heldItemQuantityText;
    private Canvas uiCanvas;

    public bool HasHeldItem
    {
        get { return heldItem != null && heldItem.quantity > 0; }
    }

    public int inventoryWidth;
    public int inventoryHeight;

    public InventorySlot[,] inventorySlots;
    public InventorySlot[] hotbarSlots;

    public GameObject[,] uiSlots;
    public GameObject[] hotbarUiSlots; 

    void Start()
    {
        inventorySlots = new InventorySlot[inventoryWidth, inventoryHeight];
        uiSlots = new GameObject[inventoryWidth, inventoryHeight];
        hotbarSlots = new InventorySlot[inventoryWidth];
        hotbarUiSlots = new GameObject[inventoryWidth];

        craftingSlots = new InventorySlot[3, 3];
        craftingUiSlots = new GameObject[3, 3];

        SetupUI();
        SetupHeldItemUI();
        UpdateInventoryUI();
        Add(new ItemClass(start_stone_Pickaxe));
        Add(new ItemClass(start_iron_Pickaxe));
        Add(new ItemClass(start_gold_Pickaxe));
        Add(new ItemClass(start_Axe));
    }

    void LateUpdate()
    {
        UpdateHeldItemUI();
    }


    void UpdateHeldItemUI()
    {
        if (heldItemUI == null)
            return;

        if (!HasHeldItem)
        {
            heldItemUI.SetActive(false);
            return;
        }

        heldItemUI.SetActive(true);
        heldItemUI.transform.SetAsLastSibling();

        heldItemImage.sprite = heldItem.item.sprite;
        heldItemImage.enabled = true;
        heldItemImage.color = Color.white;

        if (heldItem.item.itemType == ItemClass.ItemType.block &&
            heldItem.item.tile.inBackground)
        {
            heldItemImage.color = new Color(0.5f, 0.5f, 0.5f);
        }

        heldItemQuantityText.text = heldItem.quantity.ToString();
        heldItemQuantityText.enabled = heldItem.quantity > 1;

        RectTransform canvasRect =
            uiCanvas.transform as RectTransform;

        Camera uiCamera =
            uiCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : uiCanvas.worldCamera;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            Input.mousePosition,
            uiCamera,
            out Vector2 localPosition))
        {
            heldItemRect.anchoredPosition = localPosition;
        }
    }

    void SetupUI()
    {
        // setup inventory
        for (int x = 0; x < inventoryWidth; x++)
        {
            for (int y = 0; y < inventoryHeight; y++)
            {
                GameObject inventorySlot = Instantiate(inventorySlotPrefab, inventoryUI.transform.GetChild(0).transform);
                inventorySlot.GetComponent<RectTransform>().localPosition = new Vector3((x * multiplier.x) + inventoryOffset.x, (y * multiplier.y) + inventoryOffset.y);
                uiSlots[x, y] = inventorySlot;
                inventorySlots[x, y] = null;

                InventorySlotUI slotUI =
                inventorySlot.AddComponent<InventorySlotUI>();

                slotUI.Initialize(this, InventorySlotUI.SlotType.Inventory, x, y);
            }
        }

        // setup hotbar
        for (int x = 0; x < inventoryWidth; x++)
        {
            GameObject hotbarSlot = Instantiate(inventorySlotPrefab, hotbarUI.transform.GetChild(0).transform);
            hotbarSlot.GetComponent<RectTransform>().localPosition = new Vector3((x * multiplier.x) + hotbarOffset.x, hotbarOffset.y);
            hotbarUiSlots[x] = hotbarSlot;
            hotbarSlots[x] = null;
        }

        // Setup crafting grid
        for (int y = 0; y < 3; y++)
        {
            for (int x = 0; x < 3; x++)
            {
                GameObject craftingSlot = Instantiate(inventorySlotPrefab, craftingGridParent);

                craftingUiSlots[x, y] = craftingSlot;

                InventorySlotUI slotUI = craftingSlot.AddComponent<InventorySlotUI>();

                slotUI.Initialize(this, InventorySlotUI.SlotType.Crafting, x, y);

                ClearSlotVisual(craftingSlot);
            }
        }

        // Setup crafting output
        craftingOutputUiSlot = Instantiate(inventorySlotPrefab, craftingOutputParent);

        ClearSlotVisual(craftingOutputUiSlot);

        InventorySlotUI outputSlotUI = craftingOutputUiSlot.GetComponent<InventorySlotUI>();

        if (outputSlotUI == null)
        {
            outputSlotUI = craftingOutputUiSlot.AddComponent<InventorySlotUI>();
        }

        outputSlotUI.Initialize(this, InventorySlotUI.SlotType.Output, -1, -1);
    }

    bool AreSameItem(ItemClass a, ItemClass b)
    {
        if (a == null || b == null)
            return false;

        if (a.itemType != b.itemType)
            return false;

        if (a.itemType == ItemClass.ItemType.block)
            return a.tile == b.tile;

        if (a.itemType == ItemClass.ItemType.tool)
            return a.tool == b.tool;

        return false;
    }

    public void HandleSlotClick(InventorySlotUI clickedSlot, PointerEventData.InputButton button)
    {
        if (clickedSlot == null)
            return;

        bool leftClick = button == PointerEventData.InputButton.Left;
        bool rightClick = button == PointerEventData.InputButton.Right;

        // Handle crafting output
        if (clickedSlot.slotType == InventorySlotUI.SlotType.Output)
        {
            if (leftClick && !HasHeldItem)
                CraftItem();

            return;
        }

        InventorySlot slotData = GetSlotData(clickedSlot);

        // PICK UP ITEMS
        if (!HasHeldItem)
        {
            if (slotData == null)
                return;

            if (leftClick)
            {
                heldItem = slotData;
                SetSlotData(clickedSlot, null);
            }
            else if (rightClick)
            {
                // Pick up half, rounded up.
                int amount = (slotData.quantity + 1) / 2;

                heldItem = new InventorySlot
                {
                    item = slotData.item,
                    quantity = amount,
                    position = new Vector2Int(-1, -1)
                };

                slotData.quantity -= amount;

                if (slotData.quantity <= 0)
                    SetSlotData(clickedSlot, null);
            }
        }

        // PLACE OR MERGE ITEMS
        else
        {
            // Empty destination
            if (slotData == null)
            {
                if (leftClick)
                {
                    SetSlotData(clickedSlot, heldItem);
                    heldItem = null;
                }
                else if (rightClick)
                {
                    InventorySlot placedItem = new InventorySlot
                    {
                        item = heldItem.item,
                        quantity = 1
                    };

                    SetSlotData(clickedSlot, placedItem);

                    heldItem.quantity--;

                    if (heldItem.quantity <= 0)
                        heldItem = null;
                }
            }

            // Matching stack
            else if (AreSameItem(heldItem.item, slotData.item) &&
                    heldItem.item.isStackable &&
                    slotData.item.isStackable)
            {
                int available = Mathf.Max(
                    0,
                    stackLimit - slotData.quantity
                );

                int amount = leftClick
                    ? Mathf.Min(available, heldItem.quantity)
                    : Mathf.Min(available, 1);

                slotData.quantity += amount;
                heldItem.quantity -= amount;

                if (heldItem.quantity <= 0)
                    heldItem = null;
            }

            // Different items: left-click swaps them.
            else if (leftClick)
            {
                SetSlotData(clickedSlot, heldItem);
                heldItem = slotData;
            }
        }

        // Refresh everything.
        UpdateInventoryUI();
        UpdateCraftingUI();
        UpdateHeldItemUI();
    }

    void ClearSlotVisual(GameObject slotUI)
    {
        Image itemImage = slotUI.transform.GetChild(0).GetComponent<Image>();

        itemImage.sprite = null;
        itemImage.enabled = false;

        TextMeshProUGUI quantityText =
            slotUI.transform.GetChild(1).GetComponent<TextMeshProUGUI>();

        quantityText.text = "0";
        quantityText.enabled = false;
    }

    void SetupHeldItemUI()
    {
        uiCanvas = inventoryUI.GetComponentInParent<Canvas>();

        if (uiCanvas == null)
        {
            Debug.LogError("Inventory Canvas not found!");
            return;
        }

        heldItemUI = Instantiate(
            inventorySlotPrefab,
            uiCanvas.transform
        );

        heldItemUI.name = "Held Item Cursor";

        heldItemRect =
            heldItemUI.GetComponent<RectTransform>();

        heldItemRect.anchorMin = new Vector2(0.5f, 0.5f);
        heldItemRect.anchorMax = new Vector2(0.5f, 0.5f);
        heldItemRect.pivot = new Vector2(0.5f, 0.5f);

        Image backgroundImage = heldItemUI.GetComponent<Image>();

        if (backgroundImage != null)
            backgroundImage.enabled = false;

        CanvasGroup group = heldItemUI.GetComponent<CanvasGroup>();

        if (group == null)
            group = heldItemUI.AddComponent<CanvasGroup>();

        group.blocksRaycasts = false;
        group.interactable = false;

        heldItemImage =
            heldItemUI.transform.GetChild(0).GetComponent<Image>();

        heldItemQuantityText =
            heldItemUI.transform.GetChild(1)
            .GetComponent<TextMeshProUGUI>();

        heldItemImage.raycastTarget = false;
        heldItemQuantityText.raycastTarget = false;

        heldItemUI.SetActive(false);
    }

    void UpdateCraftingUI()
    {
        for (int x = 0; x < 3; x++)
        {
            for (int y = 0; y < 3; y++)
            {
                GameObject slotUI = craftingUiSlots[x, y];

                if (craftingSlots[x, y] == null)
                {
                    ClearSlotVisual(slotUI);
                }
                else
                {
                    ItemClass item = craftingSlots[x, y].item;

                    Image itemImage =
                        slotUI.transform.GetChild(0).GetComponent<Image>();

                    itemImage.enabled = true;
                    itemImage.sprite = item.sprite;
                    itemImage.color = Color.white;

                    if (item.itemType == ItemClass.ItemType.block)
                    {
                        if (item.tile.inBackground)
                        {
                            itemImage.color =
                                new Color(0.5f, 0.5f, 0.5f);
                        }
                    }

                    TextMeshProUGUI quantityText =
                        slotUI.transform.GetChild(1)
                        .GetComponent<TextMeshProUGUI>();

                    quantityText.text =
                        craftingSlots[x, y].quantity.ToString();

                    quantityText.enabled = true;
                }
            }
        }

        // Check for a matching crafting recipe

        craftingOutputSlot = null;
        currentCraftingRecipe = null;
        currentCraftingOffset = Vector2Int.zero;

        if (CraftingSystem.TryGetMatch(
            craftingSlots,
            craftingRecipes,
            out CraftingRecipe recipe,
            out Vector2Int offset))
        {
            currentCraftingRecipe = recipe;
            currentCraftingOffset = offset;

            // Create the output item
            ItemClass outputItem;

            if (recipe.outputTile != null)
            {
                outputItem = new ItemClass(recipe.outputTile);
            }
            else
            {
                outputItem = new ItemClass(recipe.outputTool);
            }

            craftingOutputSlot = new InventorySlot
            {
                item = outputItem,
                quantity = recipe.outputQuantity,
                position = new Vector2Int(-1, -1)
            };

            // Display the output sprite
            Image outputImage =
                craftingOutputUiSlot.transform.GetChild(0)
                .GetComponent<Image>();

            outputImage.enabled = true;
            outputImage.sprite = outputItem.sprite;
            outputImage.color = Color.white;

            if (outputItem.itemType == ItemClass.ItemType.block &&
                outputItem.tile.inBackground)
            {
                outputImage.color =
                    new Color(0.5f, 0.5f, 0.5f);
            }

            // Display output quantity
            TextMeshProUGUI outputQuantity =
                craftingOutputUiSlot.transform.GetChild(1)
                .GetComponent<TextMeshProUGUI>();

            outputQuantity.text =
                recipe.outputQuantity.ToString();

            outputQuantity.enabled = true;
        }
        else
        {
            ClearSlotVisual(craftingOutputUiSlot);
        }
    }

    public bool CraftItem()
    {
        if (currentCraftingRecipe == null ||
            craftingOutputSlot == null)
        {
            return false;
        }

        // Verify that the recipe still matches.
        if (!CraftingSystem.TryGetMatch(
            craftingSlots,
            craftingRecipes,
            out CraftingRecipe matchedRecipe,
            out Vector2Int matchedOffset))
        {
            UpdateCraftingUI();
            return false;
        }

        if (matchedRecipe != currentCraftingRecipe ||
            matchedOffset != currentCraftingOffset)
        {
            UpdateCraftingUI();
            return false;
        }

        ItemClass outputItem = craftingOutputSlot.item;
        int outputQuantity = craftingOutputSlot.quantity;

        // Check inventory capacity BEFORE consuming ingredients.
        if (!CanAdd(outputItem, outputQuantity))
            return false;

        int minX = 3;
        int minY = 3;

        // Find the recipe's top-left occupied position.
        for (int i = 0; i < 9; i++)
        {
            CraftingIngredient ingredient =
                currentCraftingRecipe.ingredients[i];

            if (ingredient == null || ingredient.IsEmpty)
                continue;

            int x = i % 3;
            int y = i / 3;

            minX = Mathf.Min(minX, x);
            minY = Mathf.Min(minY, y);
        }

        if (minX == 3 || minY == 3)
            return false;

        // Add the output to inventory.
        if (!Add(outputItem, outputQuantity))
            return false;

        // Consume the required ingredients.
        for (int i = 0; i < 9; i++)
        {
            CraftingIngredient ingredient =
                currentCraftingRecipe.ingredients[i];

            if (ingredient == null || ingredient.IsEmpty)
                continue;

            int recipeX = i % 3;
            int recipeY = i / 3;

            int craftingX =
                recipeX - minX + matchedOffset.x;

            int craftingY =
                recipeY - minY + matchedOffset.y;

            InventorySlot slot =
                craftingSlots[craftingX, craftingY];

            slot.quantity -= ingredient.quantity;

            if (slot.quantity <= 0)
            {
                craftingSlots[craftingX, craftingY] = null;
            }
        }

        // Refresh the crafting grid and output.
        UpdateCraftingUI();

        return true;
    }

    void UpdateInventoryUI()
    {
        // update inventory
        for (int x = 0; x < inventoryWidth; x++)
        {
            for (int y = 0; y < inventoryHeight; y++)
            {
                if (inventorySlots[x, y] == null)
                {
                    uiSlots[x, y].transform.GetChild(0).GetComponent<Image>().sprite = null;
                    uiSlots[x, y].transform.GetChild(0).GetComponent<Image>().enabled = false;
                    
                    uiSlots[x, y].transform.GetChild(1).GetComponent<TextMeshProUGUI>().text = "0";
                    uiSlots[x, y].transform.GetChild(1).GetComponent<TextMeshProUGUI>().enabled = false;
                }
                else
                {
                    uiSlots[x, y].transform.GetChild(0).GetComponent<Image>().enabled = true;
                    uiSlots[x, y].transform.GetChild(0).GetComponent<Image>().sprite = inventorySlots[x, y].item.sprite;

                    if (inventorySlots[x, y].item.itemType == ItemClass.ItemType.block)
                    {
                        if (inventorySlots[x, y].item.tile.inBackground)
                            uiSlots[x, y].transform.GetChild(0).GetComponent<Image>().color = new Color(0.5f, 0.5f, 0.5f);
                        else
                            uiSlots[x, y].transform.GetChild(0).GetComponent<Image>().color = Color.white;
                    }

                    uiSlots[x, y].transform.GetChild(1).GetComponent<TextMeshProUGUI>().text = inventorySlots[x, y].quantity.ToString();
                    uiSlots[x, y].transform.GetChild(1).GetComponent<TextMeshProUGUI>().enabled = true;
                }
            }
        }

        // update hotbar
        for (int x = 0; x < inventoryWidth; x++)
        {
            if (inventorySlots[x, inventoryHeight - 1] == null)
            {
                hotbarUiSlots[x].transform.GetChild(0).GetComponent<Image>().sprite = null;
                hotbarUiSlots[x].transform.GetChild(0).GetComponent<Image>().enabled = false;
                
                hotbarUiSlots[x].transform.GetChild(1).GetComponent<TextMeshProUGUI>().text = "0";
                hotbarUiSlots[x].transform.GetChild(1).GetComponent<TextMeshProUGUI>().enabled = false;
            }
            else
            {
                hotbarUiSlots[x].transform.GetChild(0).GetComponent<Image>().enabled = true;
                hotbarUiSlots[x].transform.GetChild(0).GetComponent<Image>().sprite = inventorySlots[x, inventoryHeight - 1].item.sprite;

                if (inventorySlots[x, inventoryHeight - 1].item.itemType == ItemClass.ItemType.block)
                {
                    if (inventorySlots[x, inventoryHeight - 1].item.tile.inBackground)
                        hotbarUiSlots[x].transform.GetChild(0).GetComponent<Image>().color = new Color(0.5f, 0.5f, 0.5f);
                    else
                        hotbarUiSlots[x].transform.GetChild(0).GetComponent<Image>().color = Color.white;
                }

                hotbarUiSlots[x].transform.GetChild(1).GetComponent<TextMeshProUGUI>().text = inventorySlots[x, inventoryHeight - 1].quantity.ToString();
                hotbarUiSlots[x].transform.GetChild(1).GetComponent<TextMeshProUGUI>().enabled = true;
            }
        }
    }

    public InventorySlot GetSlotData(InventorySlotUI slot)
    {
        if (slot.slotType == InventorySlotUI.SlotType.Inventory)
        {
            return inventorySlots[slot.slotX, slot.slotY];
        }

        if (slot.slotType == InventorySlotUI.SlotType.Crafting)
        {
            return craftingSlots[slot.slotX, slot.slotY];
        }

        return null;
    }


    void SetSlotData(InventorySlotUI slot, InventorySlot data)
    {
        if (slot.slotType == InventorySlotUI.SlotType.Inventory)
        {
            inventorySlots[slot.slotX, slot.slotY] = data;
        }
        else if (slot.slotType == InventorySlotUI.SlotType.Crafting)
        {
            craftingSlots[slot.slotX, slot.slotY] = data;
        }

        if (data != null)
        {
            data.position = new Vector2Int(slot.slotX, slot.slotY);
        }
    }


    public void MoveItem(InventorySlotUI source, InventorySlotUI target)
    {
        if (source == null || target == null || source == target)
            return;

        InventorySlot sourceData = GetSlotData(source);

        if (sourceData == null)
            return;

        InventorySlot targetData = GetSlotData(target);

        // Move or swap the items
        SetSlotData(source, targetData);
        SetSlotData(target, sourceData);

        // Refresh both interfaces
        UpdateInventoryUI();
        UpdateCraftingUI();
    }

    public bool Add(ItemClass item)
    {
        return Add(item, 1);
    }


    public bool CanAdd(ItemClass item, int quantity)
    {
        if (item == null || quantity <= 0)
            return false;

        int remaining = quantity;
        int effectiveStackLimit = Mathf.Max(1, stackLimit);
        int emptySlots = 0;

        for (int y = inventoryHeight - 1; y >= 0; y--)
        {
            for (int x = 0; x < inventoryWidth; x++)
            {
                InventorySlot slot = inventorySlots[x, y];

                if (slot == null)
                {
                    emptySlots++;
                    continue;
                }

                if (item.isStackable &&
                    slot.item != null &&
                    slot.item.itemName == item.itemName &&
                    slot.quantity < effectiveStackLimit)
                {
                    int available =
                        effectiveStackLimit - slot.quantity;

                    remaining -= Mathf.Min(available, remaining);

                    if (remaining <= 0)
                        return true;
                }
            }
        }

        if (item.isStackable)
            return emptySlots * effectiveStackLimit >= remaining;

        return emptySlots >= remaining;
    }


    public bool Add(ItemClass item, int quantity)
    {
        if (!CanAdd(item, quantity))
            return false;

        int remaining = quantity;
        int effectiveStackLimit = Mathf.Max(1, stackLimit);

        // First, fill existing stacks.
        if (item.isStackable)
        {
            for (int y = inventoryHeight - 1; y >= 0; y--)
            {
                for (int x = 0; x < inventoryWidth; x++)
                {
                    InventorySlot slot = inventorySlots[x, y];

                    if (slot != null &&
                        slot.item != null &&
                        slot.item.itemName == item.itemName &&
                        slot.quantity < effectiveStackLimit)
                    {
                        int amount = Mathf.Min(
                            effectiveStackLimit - slot.quantity,
                            remaining
                        );

                        slot.quantity += amount;
                        remaining -= amount;

                        if (remaining <= 0)
                        {
                            UpdateInventoryUI();
                            return true;
                        }
                    }
                }
            }
        }

        // Create new stacks in empty slots.
        while (remaining > 0)
        {
            bool placed = false;

            for (int y = inventoryHeight - 1; y >= 0; y--)
            {
                for (int x = 0; x < inventoryWidth; x++)
                {
                    if (inventorySlots[x, y] == null)
                    {
                        int amount = item.isStackable
                            ? Mathf.Min(effectiveStackLimit, remaining)
                            : 1;

                        inventorySlots[x, y] = new InventorySlot
                        {
                            item = item,
                            position = new Vector2Int(x, y),
                            quantity = amount
                        };

                        remaining -= amount;
                        placed = true;
                        break;
                    }
                }

                if (placed)
                    break;
            }

            if (!placed)
                return false;
        }

        UpdateInventoryUI();
        return true;
    }

    public Vector2Int Contains(ItemClass item)
    {
        for (int y = inventoryHeight - 1; y >= 0; y--)
        {
            for (int x = 0; x < inventoryWidth; x++)
            {
                if (inventorySlots[x, y] != null)
                {
                    if (inventorySlots[x, y].item.itemName == item.itemName)
                    {
                        if (item.isStackable && inventorySlots[x, y].quantity < stackLimit)
                            return new Vector2Int(x, y);
                    }
                }
            }
        }
        return Vector2Int.one * -1;
    }

    public bool Remove(ItemClass item)
    {
        for (int y = inventoryHeight - 1; y >= 0; y--)
        {
            for (int x = 0; x < inventoryWidth; x++)
            {
                if (inventorySlots[x, y] != null)
                {
                    if (inventorySlots[x, y].item.itemName == item.itemName)
                    {
                        inventorySlots[x, y].quantity -= 1;
                        if (inventorySlots[x, y].quantity == 0)
                            inventorySlots[x, y] = null;


                        UpdateInventoryUI();
                        return true;
                    }
                }
            }
        }

        return false;
    }

    public bool BeginDistributionDrag(InventorySlotUI firstSlot, PointerEventData.InputButton button)
    {
        if (!HasHeldItem || firstSlot == null)
            return false;

        if (button != PointerEventData.InputButton.Left &&
            button != PointerEventData.InputButton.Right)
        {
            return false;
        }

        isDistributing = true;
        distributionButton = button;

        distributionTargets.Clear();

        // The slot where dragging started is included.
        AddDistributionTarget(firstSlot);

        return true;
    }


    public void AddDistributionTarget(InventorySlotUI target)
    {
        if (!isDistributing || !HasHeldItem || target == null)
            return;

        if (target.Owner != this)
            return;

        if (target.slotType == InventorySlotUI.SlotType.Output)
            return;

        // Don't count the same slot more than once.
        if (distributionTargets.Contains(target))
            return;

        distributionTargets.Add(target);
    }


    public void EndDistributionDrag()
    {
        if (!isDistributing)
            return;

        isDistributing = false;

        if (!HasHeldItem)
        {
            distributionTargets.Clear();
            return;
        }

        List<InventorySlotUI> validTargets =
            new List<InventorySlotUI>();

        List<int> capacities = new List<int>();

        int maxStack = heldItem.item.isStackable
            ? Mathf.Max(1, stackLimit)
            : 1;

        // Determine which selected slots can accept the item.
        foreach (InventorySlotUI target in distributionTargets)
        {
            InventorySlot existingSlot = GetSlotData(target);

            int available;

            if (existingSlot == null)
            {
                available = maxStack;
            }
            else if (
                heldItem.item.isStackable &&
                existingSlot.item != null &&
                existingSlot.item.isStackable &&
                AreSameItem(heldItem.item, existingSlot.item))
            {
                available = Mathf.Max(
                    0,
                    maxStack - existingSlot.quantity
                );
            }
            else
            {
                // Different item or non-stackable occupied slot.
                continue;
            }

            if (available <= 0)
                continue;

            validTargets.Add(target);
            capacities.Add(available);
        }

        int remaining = heldItem.quantity;

        if (distributionButton == PointerEventData.InputButton.Right)
        {
            // RIGHT DRAG: One item per selected slot.

            for (int i = 0; i < validTargets.Count; i++)
            {
                if (remaining <= 0)
                    break;

                ApplyDistribution(
                    validTargets[i],
                    1
                );

                remaining--;
            }
        }
        else if (distributionButton == PointerEventData.InputButton.Left)
        {
            // LEFT DRAG: Distribute evenly.

            for (int i = 0; i < validTargets.Count; i++)
            {
                if (remaining <= 0)
                    break;

                int slotsLeft = validTargets.Count - i;

                int amount = Mathf.CeilToInt(
                    (float)remaining / slotsLeft
                );

                amount = Mathf.Min(amount, capacities[i]);

                if (amount <= 0)
                    continue;

                ApplyDistribution(
                    validTargets[i],
                    amount
                );

                remaining -= amount;
            }
        }

        // Keep anything that could not be distributed.
        if (remaining <= 0)
        {
            heldItem = null;
        }
        else
        {
            heldItem.quantity = remaining;
        }

        distributionTargets.Clear();

        UpdateInventoryUI();
        UpdateCraftingUI();
        UpdateHeldItemUI();
    }


    void ApplyDistribution(
        InventorySlotUI target,
        int amount)
    {
        InventorySlot existingSlot = GetSlotData(target);

        if (existingSlot == null)
        {
            InventorySlot newSlot = new InventorySlot
            {
                item = heldItem.item,
                quantity = amount,
                position = new Vector2Int(
                    target.slotX,
                    target.slotY
                )
            };

            SetSlotData(target, newSlot);
        }
        else
        {
            existingSlot.quantity += amount;
        }
    }
}
