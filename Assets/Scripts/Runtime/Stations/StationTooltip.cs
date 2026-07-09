using UnityEngine;
using UnityEngine.UI;
using Blocks.Gameplay.Core;

namespace Blocks.Gameplay.Stations
{
    /// <summary>
    /// Singleton component that manages a world-space tooltip canvas.
    /// Listens to InteractionAddon.OnFocusEnter events and displays the prompt text
    /// as a tooltip near the bottom of the screen (crosshair position).
    /// Shows only when there is a non-empty prompt.
    /// </summary>
    public class StationTooltip : MonoBehaviour
    {
        public static StationTooltip Instance { get; private set; }

        [Header("UI References")]
        [SerializeField] private Text promptTextComponent;
        [SerializeField] private float yOffset = -80f; // offset below screen center / crosshair

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            gameObject.SetActive(false); // hidden by default, shown on focus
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

        private void OnFocusEnter(string prompt)
        {
            if (string.IsNullOrEmpty(prompt)) return;

            promptTextComponent.text = prompt;
            UpdatePosition();
            gameObject.SetActive(true);
        }

        private void OnFocusExit()
        {
            gameObject.SetActive(false);
        }

        private void UpdatePosition()
        {
            // Position at screen center + Y offset (crosshair area)
            var screenCenter = new Vector3(Screen.width / 2f, Screen.height / 2f + yOffset, 0f);
            transform.position = Camera.main.ScreenToWorldPoint(new Vector3(screenCenter.x, screenCenter.y, Camera.main.nearClipPlane + 0.1f));
        }
    }
}
