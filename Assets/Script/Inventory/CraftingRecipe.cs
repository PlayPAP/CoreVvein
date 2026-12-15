using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewCraftingRecipe", menuName = "MiningGame/Crafting Recipe")]
public class CraftingRecipe : ScriptableObject
{
    [System.Serializable]
    public struct Ingredient
    {
        public ItemData item;
        public int amount;
    }

    public string recipeName;
    public List<Ingredient> ingredients = new List<Ingredient>();
    public ItemData resultItem;
    public int resultAmount = 1;
}