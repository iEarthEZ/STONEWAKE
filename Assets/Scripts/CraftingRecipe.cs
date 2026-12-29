using System;
using UnityEngine;

[System.Serializable]
public class CraftingIngredient
{
    public TileClass tile;
    public ToolClass tool;

    [Min(1)]
    public int quantity = 1;

    public bool IsEmpty
    {
        get
        {
            return tile == null && tool == null;
        }
    }

    public string ItemName
    {
        get
        {
            if (tile != null)
                return tile.tileName;

            if (tool != null)
                return tool.name;

            return "";
        }
    }
}


[CreateAssetMenu(
    fileName = "NewCraftingRecipe",
    menuName = "Crafting/Recipe"
)]
public class CraftingRecipe : ScriptableObject
{
    [Header("Ingredients (Left to Right, Top to Bottom)")]

    public CraftingIngredient[] ingredients =
        new CraftingIngredient[9];

    [Header("Crafting Output")]

    public TileClass outputTile;

    public ToolClass outputTool;

    [Min(1)]
    public int outputQuantity = 1;


    private void OnValidate()
    {
        if (ingredients == null || ingredients.Length != 9)
        {
            Array.Resize(ref ingredients, 9);
        }

        for (int i = 0; i < ingredients.Length; i++)
        {
            if (ingredients[i] == null)
            {
                ingredients[i] = new CraftingIngredient();
            }

            if (!ingredients[i].IsEmpty)
            {
                ingredients[i].quantity =
                    Mathf.Max(1, ingredients[i].quantity);
            }
        }

        outputQuantity = Mathf.Max(1, outputQuantity);
    }
}