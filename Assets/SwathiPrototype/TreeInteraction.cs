using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace OregonVR.SwathiPrototype
{

    public class TreeInteraction : MonoBehaviour
    {
        [Header("Plant Information")]
        [Tooltip("Unique per species. Two trees of the same species share one ID.")]
        public string plantId = "jacaranda";
        public string commonName = "Jacaranda";
        public string latinName = "Jacaranda mimosifolia";

        [TextArea(3, 6)]
        public string treeDescription = "This is a tree";

        [Header("Interaction Settings")]
        public float interactionDistance = 10f;

        // ---- Shared by every plant in the scene (static) ----
        static readonly HashSet<string> discovered = new HashSet<string>();
        static int totalSpecies;
        static TreeInteraction openCard;   // the plant whose card is open right now
        static TreeInteraction hudOwner;   // one plant draws the crosshair + counter
        static GUIStyle panelStyle;        // solid background for the card + counter

        // Clears progress each time you press Play
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetStatics()
        {
            discovered.Clear();
            totalSpecies = 0;
            openCard = null;
            hudOwner = null;
            panelStyle = null;
        }

        private Camera playerCamera;
        private bool lookingAtTree = false;
        private bool wasNew = false;

        void Start()
        {
            playerCamera = Camera.main;
            if (playerCamera == null)
                Debug.LogError("TreeInteraction: No MainCamera found!");

            if (hudOwner == null) hudOwner = this;
            if (totalSpecies == 0) CountSpecies();
        }

        // Total = number of different plantIds in the scene
        static void CountSpecies()
        {
            var ids = new HashSet<string>();
            foreach (var t in FindObjectsByType<TreeInteraction>(FindObjectsSortMode.None))
                ids.Add(t.plantId);
            totalSpecies = ids.Count;
        }

        void Update()
        {
            if (playerCamera == null)
                return;

            // ray from the center of the camera
            Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
            lookingAtTree = false;

            if (Physics.Raycast(ray, out RaycastHit hit, interactionDistance))
            {
                lookingAtTree = hit.transform == transform || hit.transform.IsChildOf(transform);
            }

            // click the tree to open its card (click again to close)
            if (lookingAtTree && ClickPressed())
                ToggleCard();

            // esc closes the card
            if (openCard == this && EscapePressed())
                CloseCard();
        }

        // The project uses the Input System package only (Player Settings ->
        // Active Input Handling), where the legacy Input class throws.
        static bool ClickPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
            return Input.GetMouseButtonDown(0);
#endif
        }

        static bool EscapePressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }

        // ---- Selection state (public so tests and a future VR selector can drive it) ----
        public bool IsCardOpen => openCard == this;
        public bool LastSelectionWasNew => wasNew;
        public static int DiscoveredCount => discovered.Count;

        public void ToggleCard()
        {
            if (openCard == this) CloseCard();
            else OpenCard();
        }

        public void CloseCard()
        {
            if (openCard == this) openCard = null;
        }

        public void OpenCard()
        {
            // Add() returns true only the first time this species is found
            wasNew = discovered.Add(plantId);
            openCard = this;
            Debug.Log($"Selected {commonName} | new: {wasNew} | found {discovered.Count}/{totalSpecies}");
        }

        // Builds a solid-colour box style (only once)
        static GUIStyle PanelStyle()
        {
            if (panelStyle == null || panelStyle.normal.background == null)
            {
                var tex = new Texture2D(1, 1);
                tex.SetPixel(0, 0, new Color(0.1f, 0.12f, 0.1f, 1f)); // R, G, B, opacity (1 = solid)
                tex.Apply();

                panelStyle = new GUIStyle(GUI.skin.box);
                panelStyle.normal.background = tex;
                panelStyle.normal.textColor = Color.white;
                panelStyle.fontStyle = FontStyle.Bold;
            }
            return panelStyle;
        }

        void OnGUI()
        {
            float centerX = Screen.width / 2f;
            float centerY = Screen.height / 2f;

            // crosshair + progress counter (drawn once, not once per tree)
            if (hudOwner == this)
            {
                GUI.Box(new Rect(20, 20, 200, 30), $"Species found: {discovered.Count}/{totalSpecies}", PanelStyle());

                if (openCard == null)
                    GUI.Label(new Rect(centerX - 5, centerY - 10, 30, 30), "+");
            }

            // prompt while looking at this plant
            if (lookingAtTree && openCard == null)
            {
                GUI.Box(new Rect(centerX - 120, centerY + 35, 240, 40), "Click to Identify Plant");
            }

            // info card
            if (openCard == this)
            {
                GUI.Box(new Rect(centerX - 200, centerY - 120, 400, 240), "Plant Information", PanelStyle());

                GUI.Label(new Rect(centerX - 175, centerY - 95, 350, 25),
                    wasNew ? "<b>New species added to your field guide!</b>" : "Already found");

                GUI.Label(new Rect(centerX - 175, centerY - 65, 350, 40),
                    $"<b>{commonName}</b>\n<i>{latinName}</i>");

                GUI.Label(new Rect(centerX - 175, centerY - 20, 350, 80), treeDescription);

                GUI.Label(new Rect(centerX - 175, centerY + 65, 350, 25),
                    $"Species found: {discovered.Count}/{totalSpecies}");

                GUI.Label(new Rect(centerX - 175, centerY + 90, 350, 25), "Press ESC or click again to close");
            }
        }
    }
}
