using System.Collections.Generic;
using UnityEngine;

// The salad bowl. Drop the chopped ingredients in; once everything is in, the bowl turns into the salad.
// Click it again with empty hands to take the salad.
public class SaladBowl : StationInteractable
{
    [Tooltip("The finished dish the player picks up")]
    [SerializeField] private RecipeData saladRecipe;
    [Tooltip("The chopped ingredients that go in (for example Chopped Tomato and Chopped Lettuce)")]
    [SerializeField] private RecipeData[] ingredients;

    private readonly HashSet<RecipeData> added = new HashSet<RecipeData>();
    private Renderer[] bowlRenderers;
    private Bounds bowlBounds;
    private GameObject saladModel;

    private bool IsComplete => ingredients != null && ingredients.Length > 0 && added.Count == ingredients.Length;

    private void Reset()
    {
        station = Station.Prep;
    }

    protected override void Awake()
    {
        base.Awake();
        bowlRenderers = GetComponentsInChildren<Renderer>();
        bowlBounds = bowlRenderers.Length > 0 ? bowlRenderers[0].bounds : new Bounds(transform.position, Vector3.zero);
        foreach (Renderer r in bowlRenderers) bowlBounds.Encapsulate(r.bounds);
    }

    private void OnDestroy()
    {
        if (saladModel != null) Destroy(saladModel);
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

        if (IsComplete)
        {
            ShowSalad(true);
            CafeHUD.ShowMessage("The salad is ready! Click the bowl to pick it up.");
        }
        else
        {
            CafeHUD.ShowMessage($"Added {held.DisplayName} ({added.Count}/{ingredients.Length}).");
        }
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
        ShowSalad(false);
        CafeHUD.ShowMessage($"Picked up a {hands.Description}. Serve it!");
    }

    // true = hide the bowl and show the salad in its place, false = back to just the bowl
    private void ShowSalad(bool show)
    {
        foreach (Renderer r in bowlRenderers) r.enabled = !show; // the collider stays, so it can still be clicked

        if (saladModel != null) Destroy(saladModel);
        if (!show || saladRecipe.rawModel == null) return;

        saladModel = Instantiate(saladRecipe.rawModel, Vector3.zero, transform.rotation);
        foreach (Collider c in saladModel.GetComponentsInChildren<Collider>()) Destroy(c);
        FitOverBowl(saladModel);
    }

    private void FitOverBowl(GameObject model)
    {
        // Make it about as wide as the bowl was
        Bounds bounds = WorldBounds(model);
        float modelWidth = Mathf.Max(bounds.size.x, bounds.size.z);
        float bowlWidth = Mathf.Max(bowlBounds.size.x, bowlBounds.size.z);
        if (modelWidth > 0.0001f && bowlWidth > 0.0001f) model.transform.localScale *= bowlWidth / modelWidth;

        // Same spot and same base as the bowl
        bounds = WorldBounds(model);
        model.transform.position += new Vector3(
            bowlBounds.center.x - bounds.center.x,
            bowlBounds.min.y - bounds.min.y,
            bowlBounds.center.z - bounds.center.z);
    }

    private static Bounds WorldBounds(GameObject model)
    {
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(model.transform.position, Vector3.zero);
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);
        return bounds;
    }
}