using Blocks.Gameplay.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Blocks.Gameplay.UI
{
    public class CrosshairPointerDriver : MonoBehaviour
    {
        private InteractionAddon m_InteractionAddon;

        private void Start()
        {
            m_InteractionAddon = FindAnyObjectByType<InteractionAddon>();
        }

        private void Update()
        {
            if (Cursor.lockState == CursorLockMode.Locked && Mouse.current != null)
            {
                Vector2 centerScreen = m_InteractionAddon.ViewportCrosshairPosition;

                // Keep the input module pointer anchored to the screen crosshair
                Mouse.current.WarpCursorPosition(centerScreen);
            }
        }
    }
}