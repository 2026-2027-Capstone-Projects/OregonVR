using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// VR version of TreeInteraction.
// Same plant fields and "field guide" counting as the desktop version, but:
//  - it opens from a VR controller: hook Select() to the plant's
//    XR Simple Interactable > Interactable Events > Select Entered;
//  - the card shows on the floating PlantInfoPanel (world space), which is
//    visible inside a headset; OnGUI screen overlays are not;
//  - Escape uses the new Input System, which this VR project uses.
public class TreeInteraction : MonoBehaviour
{
    [Header("Plant Information")]
    [Tooltip("Unique per species. Two trees of the same species share one ID.")]
    public string plantId = "jacaranda";
    public string commonName = "Jacaranda";
    public string latinName = "Jacaranda mimosifolia";

    [TextArea(3, 6)]
    public string treeDescription = "This is a tree";

    // ---- Shared by every plant in the scene ----
    static readonly HashSet<string> discovered = new HashSet<string>();
    static int totalSpecies;
    static TreeInteraction openCard;   // the plant whose card is open right now

    // Clears progress each time you press Play
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        discovered.Clear();
        totalSpecies = 0;
        openCard = null;
    }

    bool wasNew;

    void Start()
    {
        if (totalSpecies == 0) CountSpecies();

        if (GetComponentInChildren<Collider>() == null)
        {
            Debug.LogWarning($"TreeInteraction on {name}: no collider, so the controller cannot select it. Add a Box Collider or Mesh Collider.");
        }
    }

    // Total = number of different plantIds in the scene
    static void CountSpecies()
    {
        var ids = new HashSet<string>();
        foreach (var t in FindObjectsByType<TreeInteraction>(FindObjectsSortMode.None))
        {
            ids.Add(t.plantId);
        }
        totalSpecies = ids.Count;
    }

    // Hook this to XR Simple Interactable > Select Entered.
    // Selecting the same plant again closes its card.
    public void Select()
    {
        PlantInfoPanel panel = PlantInfoPanel.Instance;
        bool cardShowing = panel != null && panel.gameObject.activeSelf;

        if (openCard == this && cardShowing)
        {
            Close();
            return;
        }

        // Add() returns true only the first time this species is found
        wasNew = discovered.Add(plantId);
        openCard = this;
        Debug.Log($"Selected {commonName} | new: {wasNew} | found {discovered.Count}/{totalSpecies}");
        ShowCard();
    }

    public static void Close()
    {
        openCard = null;
        if (PlantInfoPanel.Instance != null)
        {
            PlantInfoPanel.Instance.Hide();
        }
    }

    void Update()
    {
        if (openCard == this && EscapePressed())
        {
            Close();
        }
    }

    void ShowCard()
    {
        // Uses the panel in the scene, or builds one if there is none.
        PlantInfoPanel panel = PlantInfoPanel.GetOrCreate();

        string title = $"<b>{commonName}</b>\n<i>{latinName}</i>";
        string status = wasNew ? "<b>New species added to your field guide!</b>" : "Already found";
        string counter = $"Species found: {discovered.Count}/{totalSpecies}";

        panel.ShowCard(GetWorldBounds(), title, treeDescription, status, counter);
        Debug.Log($"Card for {commonName}: panel at {panel.transform.position}, active: {panel.gameObject.activeInHierarchy}, plant box: {GetWorldBounds()}, camera at {(Camera.main != null ? Camera.main.transform.position.ToString() : "none")}");
    }

    Bounds GetWorldBounds()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            // No mesh (e.g. a Gaussian splat): use the collider's box instead.
            Collider col = GetComponentInChildren<Collider>();
            if (col != null) return col.bounds;
            return new Bounds(transform.position, Vector3.one);
        }

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }
        return bounds;
    }

    static bool EscapePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }
}
