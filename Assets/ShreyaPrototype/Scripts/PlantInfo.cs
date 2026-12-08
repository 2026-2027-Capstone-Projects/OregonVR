using UnityEngine;

// Put this on the top object of a plant (the one you dragged into the scene).
// Fill in the name and description in the Inspector.
public class PlantInfo : MonoBehaviour
{
    public string plantName = "Plant name";

    [TextArea(3, 8)]
    public string description = "A short description of this plant.";

    void Awake()
    {
        // Clicks only hit objects that have a collider.
        // If the plant has none, add a box that fits around the whole plant.
        if (GetComponentInChildren<Collider>() == null)
        {
            AddFittedBoxCollider();
        }
    }

    // Call this to show the panel for this plant.
    // The mouse script calls it now; a VR controller event can call it later.
    public void Select()
    {
        if (PlantInfoPanel.Instance != null)
        {
            PlantInfoPanel.Instance.Show(this);
        }
        else
        {
            Debug.LogWarning("No PlantInfoPanel in the scene, so there is nowhere to show plant info.");
        }
    }

    // World-space box around every visible part of the plant.
    public Bounds GetWorldBounds()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            return new Bounds(transform.position, Vector3.one);
        }

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }
        return bounds;
    }

    void AddFittedBoxCollider()
    {
        Bounds world = GetWorldBounds();
        BoxCollider box = gameObject.AddComponent<BoxCollider>();

        Vector3 scale = transform.lossyScale;
        box.center = transform.InverseTransformPoint(world.center);
        box.size = new Vector3(
            world.size.x / Mathf.Max(Mathf.Abs(scale.x), 0.0001f),
            world.size.y / Mathf.Max(Mathf.Abs(scale.y), 0.0001f),
            world.size.z / Mathf.Max(Mathf.Abs(scale.z), 0.0001f));
    }
}
