using UnityEngine;
using TMPro;

// Chopping board. Put something that needs prep on it, wait, then pick up the cut version.
// Works like GrillSlot: click with full hands to put down, click with empty hands to pick up.
public class PrepBoard : StationInteractable
{
    [SerializeField] private float foodSize = 0.3f;
    [SerializeField] private float labelHeight = 0.3f;

    private RecipeData recipe;   // the uncut ingredient on the board
    private float timer;
    private bool shownDone;
    private GameObject foodModel;
    private TextMeshPro label;

    public bool IsEmpty => recipe == null;
    private bool IsDone => recipe != null && timer >= recipe.prepTime;

    private void Reset()
    {
        // Cook is the closest existing view. Switch to a Prep station once the camera has one.
        station = Station.Cook;
    }

    protected override void Awake()
    {
        base.Awake();
        label = CreateLabel();
        label.gameObject.SetActive(false);
    }

    public override void OnClicked()
    {
        PlayerHands hands = PlayerHands.Instance;
        if (hands == null) return;

        if (IsEmpty) PutDown(hands);
        else PickUp(hands);
    }

    private void PutDown(PlayerHands hands)
    {
        if (hands.IsEmpty)
        {
            CafeHUD.ShowMessage("Grab something from the fridge first.");
            return;
        }
        if (!hands.Recipe.needsPrep || hands.Recipe.prepResult == null)
        {
            CafeHUD.ShowMessage($"The {hands.Description} doesn't need cutting.");
            return;
        }

        recipe = hands.Recipe;
        timer = 0f;
        shownDone = false;
        hands.Clear();
        ShowModel(recipe);
        label.gameObject.SetActive(true);
    }

    private void PickUp(PlayerHands hands)
    {
        if (!hands.IsEmpty)
        {
            CafeHUD.ShowMessage($"Your hands are full! You're holding a {hands.Description}.");
            return;
        }
        if (!IsDone)
        {
            CafeHUD.ShowMessage("Still chopping...");
            return;
        }

        hands.PickUp(recipe.prepResult, CookLevel.Cooked); // prepped items never need the grill
        CafeHUD.ShowMessage($"Picked up {hands.Description}.");
        recipe = null;
        timer = 0f;
        if (foodModel != null) Destroy(foodModel);
        label.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (IsEmpty) return;

        timer += Time.deltaTime;
        if (IsDone && !shownDone)
        {
            shownDone = true;
            ShowModel(recipe.prepResult);
        }

        label.text = IsDone
            ? "Done! Click to pick up"
            : $"Chopping... {Mathf.FloorToInt(100f * timer / recipe.prepTime)}%";
        label.color = IsDone ? new Color(0.45f, 1f, 0.45f) : new Color(1f, 0.85f, 0.3f);

        Camera cam = StationCameraController.Instance != null ? StationCameraController.Instance.Camera : Camera.main;
        if (cam != null) label.transform.rotation = cam.transform.rotation;
    }

    private void ShowModel(RecipeData shown)
    {
        if (foodModel != null) Destroy(foodModel);
        if (shown == null || shown.rawModel == null) return;

        foodModel = Instantiate(shown.rawModel, transform);
        foreach (Collider c in foodModel.GetComponentsInChildren<Collider>()) Destroy(c); // the board handles clicks
        FitOnBoard(foodModel);
    }

    private void FitOnBoard(GameObject model)
    {
        model.transform.localPosition = Vector3.zero;
        Bounds bounds = WorldBounds(model);
        float largest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        if (largest > 0.0001f) model.transform.localScale *= foodSize / largest;

        bounds = WorldBounds(model);
        model.transform.position += new Vector3(
            transform.position.x - bounds.center.x,
            transform.position.y - bounds.min.y,
            transform.position.z - bounds.center.z);
    }

    private static Bounds WorldBounds(GameObject model)
    {
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return new Bounds(model.transform.position, Vector3.zero);
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);
        return bounds;
    }

    private TextMeshPro CreateLabel()
    {
        var obj = new GameObject("Prep Label");
        obj.transform.SetParent(transform, false);
        obj.transform.localPosition = Vector3.up * labelHeight;

        TextMeshPro text = obj.AddComponent<TextMeshPro>();
        text.fontSize = foodSize * 2f;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.outlineWidth = 0.2f;
        text.outlineColor = Color.black;
        text.rectTransform.sizeDelta = new Vector2(foodSize * 6f, foodSize);
        return text;
    }
}
