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

        private readonly List<IDragHandler> _cachedHandlers = new();
        public IReadOnlyList<IDragHandler> Handlers => _cachedHandlers;

        [SerializeField] private DiopterHandler _diopterHandler;
        private SnellenTestSession _boundSession;

        private void Awake()
        {
            foreach (var wrapper in _handlerWrappers)
            {
                if (wrapper.Handler != null)
                {
                    _cachedHandlers.Add(wrapper.Handler);
                }
            }

            if (_cachedHandlers.Count == 0)
            {
                Debug.LogError("[PhoropterDial] No handlers cached! Dial will NOT process drags.", this);
            }

            if (_diopterHandler != null)
            {
                // Why callbacks: decouples PhoropterDial from DragManager's GameEvent system.
                _diopterHandler.OnDragUpdated += OnDiopterUpdated;
                _diopterHandler.OnDragEnded += HandleDragEnded;
            }
            else
            {
                Debug.LogError("[PhoropterDial] _diopterHandler reference is NULL!", this);
            }
        }

        private void OnDestroy()
        {
            UnbindSession();
            if (_diopterHandler != null)
            {
                _diopterHandler.OnDragUpdated -= OnDiopterUpdated;
                _diopterHandler.OnDragEnded -= HandleDragEnded;
            }
        }

        public void BindSession(SnellenTestSession session)
        {
            _boundSession = session;
            _diopterHandler?.BindSession(session);
            SetDialEnabled(session != null);
        }

        public void UnbindSession()
        {
            _boundSession = null;
            _diopterHandler?.UnbindSession();
            SetDialEnabled(false);
        }

        private void OnDiopterUpdated(float value)
        {
            _boundSession?.UpdateCurrentValue(value);
        }

        private void HandleDragEnded()
        {
            // Why no-op: auto-complete removed; user must explicitly confirm or cancel.
            // This method exists only to satisfy the event subscription.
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
