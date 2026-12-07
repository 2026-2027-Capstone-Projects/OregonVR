using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Put this on a World Space Canvas that holds the panel.
// Drag a Text (TMP) into Name Text. Everything (name, Latin name, status,
// description, counter) is shown in that ONE text box, so lines can never overlap.
// Description Text is optional; when layout is applied it is hidden.
public class PlantInfoPanel : MonoBehaviour
{
    public static PlantInfoPanel Instance { get; private set; }

    [Tooltip("The text box that shows the whole card.")]
    public TMP_Text nameText;

    [Tooltip("Optional. Hidden when Apply Layout is on, because Name Text shows everything.")]
    public TMP_Text descriptionText;

    [Tooltip("How far above the top of the plant the panel floats, in meters.")]
    public float heightAbovePlant = 0.3f;

    [Header("Layout (applied when Play starts)")]
    [Tooltip("Untick if you want to place things yourself in the editor.")]
    public bool applyLayout = true;

    [Tooltip("Optional: the dark background Panel. If empty, the first UI Image under the Canvas is used.")]
    public RectTransform background;

    public Vector2 panelSize = new Vector2(400f, 300f);
    public float fontSize = 18f;
    public float padding = 18f;

    public PlantInfo CurrentPlant { get; private set; }

    Camera viewCamera;
    static bool building;   // true while GetOrCreate() is making a panel in code

    // Returns the panel in the scene, or builds a simple one if there is none,
    // so you do not need to set up a Canvas by hand.
    public static PlantInfoPanel GetOrCreate()
    {
        if (Instance != null) return Instance;

        GameObject root = new GameObject("Plant Info Panel (auto)");
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        root.transform.localScale = Vector3.one * 0.0015f;  // 400 x 300 units = 0.6 m x 0.45 m

        GameObject bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(root.transform, false);
        bg.GetComponent<Image>().color = new Color(0.05f, 0.1f, 0.05f, 0.85f);

        GameObject textObject = new GameObject("Card Text", typeof(RectTransform));
        textObject.transform.SetParent(root.transform, false);
        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.color = Color.white;

        building = true;
        PlantInfoPanel panel = root.AddComponent<PlantInfoPanel>();   // runs Awake (hides it)
        building = false;

        panel.nameText = text;
        panel.background = bg.GetComponent<RectTransform>();
        panel.ApplyLayout();
        return panel;
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("There is more than one PlantInfoPanel; only the first one is used.");
            return;
        }
        Instance = this;

        if (applyLayout && !building)
        {
            ApplyLayout();
        }

        gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    // Used by PlantInfo (name + description only).
    public void Show(PlantInfo plant)
    {
        if (plant == null)
        {
            return;
        }
        ShowCard(plant.GetWorldBounds(), "<b>" + plant.plantName + "</b>", plant.description, null, null);
        CurrentPlant = plant;
    }

    // Used by TreeInteraction (name, description, status, counter).
    public void ShowCard(Bounds plantBounds, string title, string description, string status, string counter)
    {
        CurrentPlant = null;

        string card = "<align=center><size=140%>" + title + "</size></align>";
        if (!string.IsNullOrEmpty(status)) card += "\n\n" + status;
        if (!string.IsNullOrEmpty(description)) card += "\n\n" + description;
        if (!string.IsNullOrEmpty(counter)) card += "\n\n" + counter;

        if (nameText != null)
        {
            nameText.text = card;
        }
        else if (descriptionText != null)
        {
            descriptionText.text = card;
        }

        // Start just above the plant...
        Vector3 spot = plantBounds.center;
        float y = plantBounds.max.y + heightAbovePlant;

        if (viewCamera == null) viewCamera = Camera.main;
        if (viewCamera != null)
        {
            Vector3 eye = viewCamera.transform.position;

            // ...but never higher than eye level, so tall plants don't put it overhead,
            y = Mathf.Min(y, eye.y);

            // ...and on the viewer's side of the plant, so the plant doesn't hide it
            // (but never closer than 1.5 m to the viewer).
            Vector3 toEye = eye - plantBounds.center;
            toEye.y = 0f;
            float distance = toEye.magnitude;
            if (distance > 0.01f)
            {
                float push = Mathf.Max(plantBounds.extents.x, plantBounds.extents.z) + 0.3f;
                push = Mathf.Min(push, Mathf.Max(0f, distance - 1.5f));
                spot += (toEye / distance) * push;
            }
        }

        transform.position = new Vector3(spot.x, y, spot.z);

        gameObject.SetActive(true);
        FaceCamera();
    }

    public void Hide()
    {
        CurrentPlant = null;
        gameObject.SetActive(false);
    }

    // Sizes the panel, stretches the background behind it, and makes one
    // text box fill the panel, whatever the editor settings were.
    void ApplyLayout()
    {
        RectTransform canvasRect = transform as RectTransform;
        if (canvasRect != null)
        {
            canvasRect.sizeDelta = panelSize;
        }

        if (background == null)
        {
            Image image = GetComponentInChildren<Image>(true);
            if (image != null) background = image.rectTransform;
        }

        if (background != null)
        {
            if (background.parent != transform) background.SetParent(transform, false);
            background.anchorMin = Vector2.zero;
            background.anchorMax = Vector2.one;
            background.pivot = new Vector2(0.5f, 0.5f);
            background.offsetMin = Vector2.zero;
            background.offsetMax = Vector2.zero;
            background.localScale = Vector3.one;
            background.localRotation = Quaternion.identity;
            background.gameObject.SetActive(true);
            background.SetAsFirstSibling();   // drawn first = behind the text
        }

        TMP_Text main = nameText != null ? nameText : descriptionText;
        if (main == null)
        {
            Debug.LogWarning("PlantInfoPanel: drag a Text (TMP) into Name Text.");
            return;
        }

        if (descriptionText != null && descriptionText != main)
        {
            descriptionText.gameObject.SetActive(false);
        }

        if (main.transform.parent != transform) main.transform.SetParent(transform, false);
        main.transform.SetAsLastSibling();      // drawn last = on top of the background

        RectTransform r = main.rectTransform;
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.pivot = new Vector2(0.5f, 0.5f);
        r.offsetMin = new Vector2(padding, padding);
        r.offsetMax = new Vector2(-padding, -padding);
        r.localScale = Vector3.one;
        r.localRotation = Quaternion.identity;
        Vector3 p = r.localPosition;
        r.localPosition = new Vector3(p.x, p.y, 0f);

        main.gameObject.SetActive(true);
        main.enableAutoSizing = false;
        main.fontSize = fontSize;
        main.alignment = TextAlignmentOptions.TopLeft;
        main.overflowMode = TextOverflowModes.Overflow;
        main.richText = true;
    }

    void LateUpdate()
    {
        FaceCamera();
    }

    // Turn the panel so its front always faces the viewer.
    void FaceCamera()
    {
        if (viewCamera == null)
        {
            viewCamera = Camera.main;
        }
        if (viewCamera == null)
        {
            return;
        }

        Vector3 away = transform.position - viewCamera.transform.position;
        if (away.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(away, Vector3.up);
        }
    }
}