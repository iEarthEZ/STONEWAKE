using System.Collections;
using UnityEngine;

[CreateAssetMenu(fileName="newtileclass", menuName="Tile Class")]
public class TileClass : ScriptableObject
{
    public string tileName;
    public TileClass wallVarient;
    public Sprite[] tileSprites;
    public bool inBackground = false;
    public TileClass tileDrop;
    public ItemClass.ToolType toolToBreak;
    public float miningTime = 1f;
    public bool naturallyPlaced = true;
    public bool isStackable;

    public void Init(TileClass tile, bool isNaturallyPlace)
    {
        tileName = tile.tileName;
        wallVarient = tile.wallVarient;
        tileSprites = tile.tileSprites;
        inBackground = tile.inBackground;
        tileDrop = tile.tileDrop;
        isStackable = tile.isStackable;
        toolToBreak = tile.toolToBreak;
        naturallyPlaced = tile.naturallyPlaced;
    }
}
