using UnityEngine;

public static class CraftingSystem
{
    public static bool TryGetMatch(
        InventorySlot[,] craftingSlots,
        CraftingRecipe[] recipes,
        out CraftingRecipe matchedRecipe,
        out Vector2Int matchedOffset)
    {
        matchedRecipe = null;
        matchedOffset = Vector2Int.zero;

        if (craftingSlots == null ||
            craftingSlots.GetLength(0) != 3 ||
            craftingSlots.GetLength(1) != 3 ||
            recipes == null)
        {
            return false;
        }

        foreach (CraftingRecipe recipe in recipes)
        {
            if (!IsRecipeValid(
                recipe,
                out int minX,
                out int minY,
                out int maxX,
                out int maxY))
            {
                continue;
            }

            int recipeWidth = maxX - minX + 1;
            int recipeHeight = maxY - minY + 1;

            for (int offsetY = 0;
                 offsetY <= 3 - recipeHeight;
                 offsetY++)
            {
                for (int offsetX = 0;
                     offsetX <= 3 - recipeWidth;
                     offsetX++)
                {
                    if (MatchesAtOffset(
                        craftingSlots,
                        recipe,
                        minX,
                        minY,
                        maxX,
                        maxY,
                        offsetX,
                        offsetY))
                    {
                        matchedRecipe = recipe;
                        matchedOffset =
                            new Vector2Int(offsetX, offsetY);

                        return true;
                    }
                }
            }
        }

        return false;
    }


    private static bool IsRecipeValid(
        CraftingRecipe recipe,
        out int minX,
        out int minY,
        out int maxX,
        out int maxY)
    {
        minX = 3;
        minY = 3;
        maxX = -1;
        maxY = -1;

        if (recipe == null ||
            recipe.ingredients == null ||
            recipe.ingredients.Length != 9)
        {
            return false;
        }

        // A recipe must have exactly one output type.
        if ((recipe.outputTile == null) ==
            (recipe.outputTool == null))
        {
            return false;
        }

        for (int i = 0; i < 9; i++)
        {
            CraftingIngredient ingredient =
                recipe.ingredients[i];

            if (ingredient == null || ingredient.IsEmpty)
                continue;

            // An ingredient cannot be both a tile and a tool.
            if (ingredient.tile != null &&
                ingredient.tool != null)
            {
                return false;
            }

            if (ingredient.quantity < 1)
                return false;

            int x = i % 3;
            int y = i / 3;

            minX = Mathf.Min(minX, x);
            minY = Mathf.Min(minY, y);
            maxX = Mathf.Max(maxX, x);
            maxY = Mathf.Max(maxY, y);
        }

        // Reject recipes without ingredients.
        return maxX >= 0 && maxY >= 0;
    }


    private static bool MatchesAtOffset(
        InventorySlot[,] craftingSlots,
        CraftingRecipe recipe,
        int minX,
        int minY,
        int maxX,
        int maxY,
        int offsetX,
        int offsetY)
    {
        for (int y = 0; y < 3; y++)
        {
            for (int x = 0; x < 3; x++)
            {
                int recipeX = x - offsetX + minX;
                int recipeY = y - offsetY + minY;

                CraftingIngredient expected = null;

                if (recipeX >= minX &&
                    recipeX <= maxX &&
                    recipeY >= minY &&
                    recipeY <= maxY)
                {
                    expected = recipe.ingredients[
                        recipeY * 3 + recipeX
                    ];
                }

                InventorySlot actual = craftingSlots[x, y];

                bool expectsItem =
                    expected != null && !expected.IsEmpty;

                // Empty recipe positions must be empty.
                if (!expectsItem)
                {
                    if (actual != null)
                        return false;

                    continue;
                }

                // Required ingredient must exist.
                if (actual == null || actual.item == null)
                    return false;

                // Check required quantity.
                if (actual.quantity < expected.quantity)
                    return false;

                // Check item identity.
                if (!ItemMatches(expected, actual.item))
                    return false;
            }
        }

        return true;
    }


    private static bool ItemMatches(
        CraftingIngredient ingredient,
        ItemClass item)
    {
        if (ingredient.tile != null)
        {
            return item.itemType == ItemClass.ItemType.block &&
                   item.tile == ingredient.tile;
        }

        if (ingredient.tool != null)
        {
            return item.itemType == ItemClass.ItemType.tool &&
                   item.tool == ingredient.tool;
        }

        return false;
    }
}