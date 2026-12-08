using UnityEngine;
using TMPro;

// Chopping board. Put something that needs prep on it, wait, then pick up the cut version.
public class PrepBoard : StationInteractable
{
    [SerializeField] private float foodSize = 0.3f;   // the food gets scaled to about this many units across
    [SerializeField] private float labelHeight = 0.3f; // how far above the board the text floats

    private RecipeData recipe;   // the uncut ingredient on the board
    private float timer;
    private bool shownDone;
    private Vector3 spot;        // the middle of the top of the board, in the world
    private GameObject foodModel;
    private TextMeshPro label;
    private AudioSource chop;  

    public bool IsEmpty => recipe == null;
    private bool IsDone => recipe != null && timer >= recipe.prepTime;

    private void Reset()
    {
        station = Station.Prep;
    }

    protected override void Awake()
    {
        base.Awake();

        // Food and label are NOT children of the board, so a squashed board can't squash them too
        Collider col = GetComponentInChildren<Collider>();
        Bounds top = col != null ? col.bounds : new Bounds(transform.position, Vector3.zero);
        spot = new Vector3(top.center.x, top.max.y, top.center.z);

        label = CreateLabel();
        label.gameObject.SetActive(false);
        chop = GetComponent<AudioSource>();
    }

    private void OnDestroy()
    {
        if (foodModel != null) Destroy(foodModel);
        if (label != null) Destroy(label.gameObject);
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
        if (chop != null) chop.Play();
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
            ShowModel(recipe.prepResult); // the chopped version replaces the whole one
            if (chop != null) chop.Stop();
        }

        if (IsDone)
        {
            label.text = "Done! Click to pick up";
            label.color = new Color(0.45f, 1f, 0.45f);
        }
        else
        {
            int percent = Mathf.FloorToInt(100f * timer / recipe.prepTime);
            int secondsLeft = Mathf.CeilToInt(recipe.prepTime - timer);
            label.text = $"Chopping... {percent}% ({secondsLeft}s)";
            label.color = new Color(1f, 0.85f, 0.3f);
        }

        // Face the camera so it's readable from the Prep view
        Camera cam = StationCameraController.Instance != null ? StationCameraController.Instance.Camera : Camera.main;
        if (cam != null) label.transform.rotation = cam.transform.rotation;
    }

    private void ShowModel(RecipeData shown)
    {
        if (foodModel != null) Destroy(foodModel);
        if (shown == null || shown.rawModel == null) return;

        foodModel = Instantiate(shown.rawModel);
        foreach (Collider c in foodModel.GetComponentsInChildren<Collider>()) Destroy(c); // the board handles clicks
        FitOnBoard(foodModel);
    }

    private void FitOnBoard(GameObject model)
    {
        model.transform.position = spot;
        Bounds bounds = WorldBounds(model);
        float largest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        if (largest > 0.0001f) model.transform.localScale *= foodSize / largest;

        // Sit it on top of the board instead of halfway inside it
        bounds = WorldBounds(model);
        model.transform.position += new Vector3(
            spot.x - bounds.center.x,
            spot.y - bounds.min.y,
            spot.z - bounds.center.z);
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
        var obj = new GameObject("Prep Label"); // no parent, on purpose
        obj.transform.position = spot + Vector3.up * labelHeight;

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