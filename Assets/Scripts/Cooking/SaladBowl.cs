using System.Collections.Generic;
using UnityEngine;

// The salad bowl. Drop the chopped ingredients in; once everything is in, click it again to take the salad.
public class SaladBowl : StationInteractable
{
    [Tooltip("The finished dish the player picks up")]
    [SerializeField] private RecipeData saladRecipe;
    [Tooltip("The chopped ingredients that go in (for example Chopped Tomato and Chopped Lettuce)")]
    [SerializeField] private RecipeData[] ingredients;

    private readonly HashSet<RecipeData> added = new HashSet<RecipeData>();

    private bool IsComplete => ingredients != null && ingredients.Length > 0 && added.Count == ingredients.Length;

    private void Reset()
    {
        station = Station.Cook; // change to the Prep station once it exists
    }

    public override void OnClicked()
    {
        PlayerHands hands = PlayerHands.Instance;
        if (hands == null || saladRecipe == null) return;

        if (hands.IsEmpty) TakeSalad(hands);
        else AddIngredient(hands);
    }

    private void AddIngredient(PlayerHands hands)
    {
        RecipeData held = hands.Recipe;

        if (System.Array.IndexOf(ingredients, held) < 0)
        {
            CafeHUD.ShowMessage($"The {hands.Description} doesn't go in the salad.");
            return;
        }
        if (added.Contains(held))
        {
            CafeHUD.ShowMessage($"The bowl already has {held.DisplayName}.");
            return;
        }

        added.Add(held);
        hands.Clear();
        CafeHUD.ShowMessage(IsComplete
            ? "The salad is ready! Click the bowl to pick it up."
            : $"Added {held.DisplayName} ({added.Count}/{ingredients.Length}).");
    }

    private void TakeSalad(PlayerHands hands)
    {
        if (!IsComplete)
        {
            CafeHUD.ShowMessage($"The salad isn't done yet ({added.Count}/{ingredients.Length} ingredients).");
            return;
        }

        hands.PickUp(saladRecipe, CookLevel.Cooked);
        added.Clear();
        CafeHUD.ShowMessage($"Picked up a {hands.Description}. Serve it!");
    }
}