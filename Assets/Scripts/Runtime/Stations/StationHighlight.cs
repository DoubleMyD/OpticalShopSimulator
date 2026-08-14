using UnityEngine;
using Blocks.Gameplay.Core;

namespace Blocks.Gameplay.Stations
{
    /// <summary>
    /// Component added to station prefabs. Toggles the QuickOutline Outline component
    /// when InteractionAddon focuses/unfocuses this object.
    /// On focus enter: enables outline with white color, 0.1 width.
    /// On focus exit: disables outline.
    /// </summary>
    [RequireComponent(typeof(Outline))]
    public class StationHighlight : MonoBehaviour
    {
        private Outline outline;

        [Header("Highlight Settings")]
        [SerializeField] private Color highlightColor = Color.white;
        [SerializeField] private float highlightWidth = 0.1f;

        private void Awake()
        {
            outline = GetComponent<Outline>();
        }

        private void OnEnable()
        {
            var interactionAddon = FindAnyObjectByType<InteractionAddon>();
            if (interactionAddon == null) return;

            interactionAddon.OnFocusEnter?.RegisterListener(OnFocusEnter);
            interactionAddon.OnFocusExit?.RegisterListener(OnFocusExit);
        }

        private void OnDisable()
        {
            var interactionAddon = FindAnyObjectByType<InteractionAddon>();
            if (interactionAddon == null) return;

            interactionAddon.OnFocusEnter?.UnregisterListener(OnFocusEnter);
            interactionAddon.OnFocusExit?.UnregisterListener(OnFocusExit);
        }

        private void OnFocusEnter(string promptText)
        {
            // Only highlight if this station is the focused one
            if (promptText != string.Empty)
            {
                EnableHighlight();
            }
        }

        private void OnFocusExit()
        {
            DisableHighlight();
        }

        private void EnableHighlight()
        {
            if (outline == null) return;
            outline.enabled = true;
            outline.OutlineColor = highlightColor;
            outline.OutlineWidth = highlightWidth;
        }

        private void DisableHighlight()
        {
            if (outline == null) return;
            outline.enabled = false;
        }
    }
}
