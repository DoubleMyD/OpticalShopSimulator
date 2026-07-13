using System.Collections.Generic;
using Blocks.Gameplay.Core;
using UnityEngine;

namespace Blocks.Gameplay.Stations
{
    /// <summary>
    /// Attach to the 3D dial mesh on the phoropter. Enables click-and-drag rotation that maps
    /// to diopter values (-10 to +10). Reports changes via EyeTestSession static events.
    /// Uses the Drag Framework (IDraggable) with DiopterHandler for diopter domain logic.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class PhoropterDial : MonoBehaviour, IDraggable, ITeleport
    {
        [Header("Drag Configuration")]
        [Tooltip("Drag handlers to attach to this object. Add components that implement IDragHandler (e.g., DiopterHandler).")]
        [SerializeField] private List<DragHandlerWrapper> _handlerWrappers;

        [Header("Events")]
        [SerializeField] private bool isDialEnabled = false;

        // Why kept: old input system used this as a public trigger; removing it would break external scripts.
        // Legacy hook — no longer called by any active flow.
        private void OnInteractionDetected() { }

        private readonly List<IDragHandler> _cachedHandlers = new();
        public IReadOnlyList<IDragHandler> Handlers => _cachedHandlers;

        [SerializeField] private DiopterHandler _diopterHandler;

        public static event System.Action<PrescriptionTicket> OnDialReleased;

        private void Awake()
        {
            foreach (var wrapper in _handlerWrappers)
            {
                if (wrapper.Handler != null)
                {
                    _cachedHandlers.Add(wrapper.Handler);
                }
            }

            if (_diopterHandler != null)
            {
                // Why callbacks: decouples PhoropterDial from DragManager's GameEvent system.
                _diopterHandler.OnDragUpdated += OnDiopterUpdated;
                _diopterHandler.OnDragEnded += HandleDragEnded;
            }
        }

        private void OnDestroy()
        {
            if (_diopterHandler != null)
            {
                _diopterHandler.OnDragUpdated -= OnDiopterUpdated;
                _diopterHandler.OnDragEnded -= HandleDragEnded;
            }
        }

        private void OnDiopterUpdated(float value)
        {
            Debug.Log($"[PhoropterDial] OnDiopterUpdated({value:F2}). EyeTestSession.Active={EyeTestSession.Active != null}");
            EyeTestSession.Active?.UpdateCurrentValue(value);
        }

        private void HandleDragEnded()
        {
            CompleteDrag();
        }

        private void CompleteDrag()
        {
            // Why null guard: session could be destroyed externally mid-drag.
            var active = EyeTestSession.Active;
            if (active == null) return;

            // Why read from handler: _diopterHandler owns the accumulated state after drag ends,
            // PhoropterDial no longer tracks a local _currentDiopter field.
            var ticket = active.Complete(_diopterHandler.CurrentDiopter);
            active.End();

            //TODO: may be not necessary since we change input map when eyeTestSession Start
            var fps = FindAnyObjectByType<CPlayerController>();
            if (fps != null) fps.SetInputEnabled(true);

            OnDialReleased?.Invoke(ticket);

            Debug.Log($"[PhoropterDial] Eye test complete: Myopia={ticket.MyopiaValue:F1}, Perfect={ticket.PerfectFit}");
        }

        public void SetDialEnabled(bool enabled)
        {
            // Why forward to handler: drag gating now lives in DiopterHandler, not PhoropterDial.
            isDialEnabled = enabled;
            if (_diopterHandler != null)
                _diopterHandler.IsEnabled = enabled;
        }

        public void ApplyDragPosition(Vector3 delta) => transform.position += delta;
        public void ApplyDragRotation(Quaternion delta) => transform.rotation *= delta;

        public void SetPosition(Vector3 position) => transform.position = position;
        public void SetRotation(Quaternion rotation) => transform.rotation = rotation;

#if UNITY_EDITOR
        private void OnValidate()
        {
            foreach (var wrapper in _handlerWrappers)
            {
                if (wrapper != null && !wrapper.IsValid)
                {
                    Debug.LogError($"[PhoropterDial] Assigned object in wrapper does not implement IDragHandler!", this);
                }
            }
        }
#endif

    }

}
