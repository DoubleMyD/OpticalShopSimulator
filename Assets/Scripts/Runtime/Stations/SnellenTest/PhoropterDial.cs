using UnityEngine;
using UnityEngine.InputSystem;

namespace Blocks.Gameplay.Stations
{
    /// <summary>
    /// Attach to the 3D dial mesh on the phoropter. Enables click-and-drag rotation that maps
    /// to diopter values (-10 to +10). Reports changes via EyeTestSession static events.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class PhoropterDial : MonoBehaviour
    {
        [Header("Dial Settings")]
        [SerializeField] private float minDiopter = -10f;
        [SerializeField] private float maxDiopter = 10f;
        [SerializeField] private float sensitivity = 0.5f; // diopters per pixel of drag
        [SerializeField] private LayerMask dialRaycastLayers;

        private bool _isDragging;
        private Vector2 _lastMousePos;
        private float _currentDiopter;

        public static event System.Action<PrescriptionTicket> OnDialReleased;

        private void Awake()
        {
            _currentDiopter = 0f; // neutral starting point
        }

        private void Update()
        {
            // Start drag on mouse press (only when not already dragging)
            if (!_isDragging && Mouse.current.leftButton.wasPressedThisFrame)
            {
                Ray mouseRay = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
                if (!Physics.Raycast(mouseRay, out RaycastHit hit, 10f, dialRaycastLayers))
                    return;

                if (hit.collider.gameObject != gameObject) return;

                if (EyeTestSession.Active == null) return;

                _isDragging = true;
                _lastMousePos = Mouse.current.position.ReadValue();
            }

            if (!_isDragging) return;

            Vector2 currentMouse = Mouse.current.position.ReadValue();
            float deltaSensitivity = (currentMouse - _lastMousePos).magnitude * sensitivity;
            float direction = Mathf.Sign(currentMouse.x - _lastMousePos.x); // left/right drag

            _currentDiopter = Mathf.Clamp(_currentDiopter + deltaSensitivity * direction, minDiopter, maxDiopter);

            EyeTestSession.Active?.UpdateCurrentValue(_currentDiopter);

            _lastMousePos = currentMouse;

            // End drag on mouse release
            if (Mouse.current.leftButton.wasReleasedThisFrame && _isDragging)
            {
                _isDragging = false;
                CompleteDrag();
            }
        }

        private void CompleteDrag()
        {
            _isDragging = false;

            // Signal completion — player released the dial
            var ticket = EyeTestSession.Active.Complete(_currentDiopter);
            EyeTestSession.Active.End();

            // Restore player input (called by ExamChairStation.CompleteEyeTest)
            var fps = FindAnyObjectByType<CPlayerController>();
            if (fps != null) fps.SetInputEnabled(true);

            // Notify the station to trigger economy/rep effects
            OnDialReleased?.Invoke(ticket);

            Debug.Log($"[PhoropterDial] Eye test complete: Myopia={ticket.MyopiaValue:F1}, Perfect={ticket.PerfectFit}");
        }

    }
}
