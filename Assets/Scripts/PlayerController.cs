using System.Collections;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    public int selectedSlotIndex = 0;
    public GameObject hotBarSelector;
    public GameObject holder;

    public Inventory inventory;
    public bool inventoryShowing = false;

    public ItemClass selectedItem;

    public int playerReach;
    public Vector2Int mousePos;
    public float moveSpeed;
    public float jumpForce;
    public bool onGround;

    private Rigidbody2D rb;
    private Animator anim;
    private float horizontal;
    public bool hit;
    public bool place;

    private float miningProgress = 0f;
    private Vector2Int miningTarget;
    private bool hasMiningTarget = false;

    public TerrainGeneration terrainGeneration;
    public SpriteRenderer miningCursor;

    [HideInInspector]
    public Vector2 spawnPos;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();

        inventory = GetComponent<Inventory>();
    }

    public void Spawn()
    {
        GetComponent<Transform>().position = spawnPos;
    }

    private void OnTriggerStay2D(Collider2D  col)
    {
        if(col.CompareTag("Ground"))
            onGround = true;
    }

    private void OnTriggerExit2D(Collider2D col)
    {
        if(col.CompareTag("Ground"))
            onGround = false;
    }

    private void FixedUpdate()
    {
        float jump = Input.GetAxisRaw("Jump");
        float vertical = Input.GetAxisRaw("Vertical");

        if (horizontal > 0)
            transform.localScale = new Vector3(-0.5f, 0.5f, 1);
        else if (horizontal < 0)
            transform.localScale = new Vector3(0.5f, 0.5f, 1);

        Vector2 movement = new Vector2(horizontal * moveSpeed, rb.velocity.y);

        if (vertical > 0.1f || jump > 0.1f)
        {
            if (onGround)
                movement.y = jumpForce;
        }

        rb.velocity = movement;
    }

    private void Update()
    {
        horizontal = Input.GetAxisRaw("Horizontal");
        // Update mouse position
        mousePos.x = Mathf.RoundToInt(Camera.main.ScreenToWorldPoint(Input.mousePosition).x - 0.5f);
        mousePos.y = Mathf.RoundToInt(Camera.main.ScreenToWorldPoint(Input.mousePosition).y - 0.5f);

        // Get mouse input
        hit = Input.GetMouseButton(0);
        place = Input.GetMouseButtonDown(1);

        UpdateMiningCursor();

        // scrolls through hotbar ui
        if (Input.GetAxis("Mouse ScrollWheel") < 0)
        {
            if (selectedSlotIndex < inventory.inventoryWidth - 1)
                selectedSlotIndex += 1;
        }
        else if (Input.GetAxis("Mouse ScrollWheel") > 0)
        {
            if (selectedSlotIndex > 0)
                selectedSlotIndex -= 1;
        }
        
        // set selected slot ui
        hotBarSelector.transform.position = inventory.hotbarUiSlots[selectedSlotIndex].transform.position;
        if (selectedItem != null)
        {
            holder.GetComponent<SpriteRenderer>().sprite = selectedItem.sprite;
            if (selectedItem.itemType == ItemClass.ItemType.block)
                holder.transform.localScale = new Vector3(1f, 1f, 1f);
            else
                holder.transform.localScale = new Vector3(1.2f, 1.2f, 1f);
        }
        else
            holder.GetComponent<SpriteRenderer>().sprite = null;

        // set selected item
        if (inventory.inventorySlots[selectedSlotIndex, inventory.inventoryHeight - 1] != null)
            selectedItem = inventory.inventorySlots[selectedSlotIndex, inventory.inventoryHeight - 1].item;
        else
            selectedItem = null;

        if (Input.GetKeyDown(KeyCode.E))
        {
            inventoryShowing = !inventoryShowing;
        }

        // Check player reach
        if (Vector2.Distance(transform.position, mousePos) <= playerReach)
        {
            if (place)
            {
                if (selectedItem != null)
                {
                    if (selectedItem.itemType == ItemClass.ItemType.block)
                    {
                        if(terrainGeneration.CheckTile(selectedItem.tile, mousePos.x, mousePos.y, false))
                            inventory.Remove(selectedItem);
                    }
                }
            }
        }

        if (Vector2.Distance(transform.position, mousePos) <= playerReach && hit)
        {
            if (!hasMiningTarget || miningTarget != mousePos)
            {
                miningTarget = mousePos;
                miningProgress = 0f;
                hasMiningTarget = true;
            }

            float miningDuration = terrainGeneration.GetMiningDuration(mousePos.x, mousePos.y, selectedItem);

            if (miningDuration < 0f)
            {
                ResetMining();
            }
            else
            {
                miningProgress += Time.deltaTime;

                terrainGeneration.ShowMiningCrack(mousePos.x, mousePos.y, miningProgress / miningDuration);

                if (miningProgress >= miningDuration)
                {
                    terrainGeneration.BreakTile(mousePos.x, mousePos.y, selectedItem);
                    ResetMining();
                }
            }
        }
        else
        {
            ResetMining();
        }

        inventory.inventoryUI.SetActive(inventoryShowing);

        // Update animations
        anim.SetFloat("horizontal", horizontal);
        anim.SetBool("hit", hit || place);
    }

    void ResetMining()
    {
        miningProgress = 0f;
        hasMiningTarget = false;
        terrainGeneration.ClearMiningCrack();
    }

    public void UpdateMiningCursor()
    {
        if (miningCursor == null || terrainGeneration == null)
            return;

        if (inventoryShowing)
        {
            miningCursor.enabled = false;
            return;
        }

        TileClass targetTile = terrainGeneration.GetTileFromWorld(mousePos.x, mousePos.y);

        if (targetTile == null)
        {
            miningCursor.enabled = false;
            return;
        }

        miningCursor.enabled = true;

        miningCursor.transform.position = new Vector3(mousePos.x + 0.5f, mousePos.y + 0.5f, 0f);

        bool inReach = Vector2.Distance(transform.position, mousePos) <= playerReach;

        miningCursor.color = inReach ? Color.white : Color.yellow;
    }
}
