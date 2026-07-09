using UnityEngine;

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
            if (!_isDragging) return;

            Vector2 currentMouse = Input.mousePosition;
            float deltaSensitivity = (currentMouse - _lastMousePos).magnitude * sensitivity;
            float direction = Mathf.Sign(currentMouse.x - _lastMousePos.x); // left/right drag

            _currentDiopter = Mathf.Clamp(_currentDiopter + deltaSensitivity * direction, minDiopter, maxDiopter);

            EyeTestSession.Active?.UpdateCurrentValue(_currentDiopter);

            _lastMousePos = currentMouse;
        }

        private void OnMouseDown()
        {
            if (EyeTestSession.Active == null) return; // no active session

            Ray mouseRay = Camera.main.ScreenPointToRay(Input.mousePosition);
            if (!Physics.Raycast(mouseRay, out RaycastHit hit, 10f, dialRaycastLayers))
                return;

            if (hit.collider.gameObject != gameObject) return;

            _isDragging = true;
            _lastMousePos = Input.mousePosition;
        }

        private void OnMouseUp()
        {
            if (!_isDragging) return;
            _isDragging = false;

            // Signal completion — player released the dial
            var ticket = EyeTestSession.Active.Complete(_currentDiopter);
            EyeTestSession.Active.End();

            // Restore player input (called by ExamChairStation.CompleteEyeTest)
            var fps = FindAnyObjectByType<CFirstPersonController>();
            if (fps != null) fps.SetInputEnabled(true);

            // Notify the station to trigger economy/rep effects
            OnDialReleased?.Invoke(ticket);

            Debug.Log($"[PhoropterDial] Eye test complete: Myopia={ticket.MyopiaValue:F1}, Perfect={ticket.PerfectFit}");
        }

    }
}
