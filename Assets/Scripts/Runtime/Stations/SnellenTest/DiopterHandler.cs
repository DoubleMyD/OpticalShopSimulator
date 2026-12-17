using System;
using Blocks.Gameplay.Core;
using UnityEngine;

namespace Blocks.Gameplay.Stations
{
    /// <summary>
    /// Converts horizontal drag into diopter values for the phoropter eye test.
    /// Domain-specific handler — not a generic rotation handler, so kept outside Drag/Examples/.
    /// Why separate class: keeps PhoropterDial free of drag math and lets DiopterHandler
    /// gate on EyeTestSession.Active independently of the drag framework.
    /// Note: sensitivity unit is diopters per camera-world-unit (not pixels). Default 0.5f may need retuning.
    /// </summary>
    [DisallowMultipleComponent]
    public class DiopterHandler : MonoBehaviour, IDragHandler
    {
        [Header("Diopter Settings")]
        [SerializeField] private float sensitivity = 0.5f;
        [SerializeField] private float minDiopter = -10f;
        [SerializeField] private float maxDiopter = 10f;

        public bool IsEnabled { get => isEnabled; set => isEnabled = value; }
        [SerializeField] private bool isEnabled = true;

        // Why exposed: PhoropterDial reads final value in CompleteDrag after drag ends.
        public float CurrentDiopter => _currentDiopter;

        public event Action<float> OnDragUpdated;
        public event Action OnDragEnded;

        private float _currentDiopter;
        // Why separate field: OnDragStart/OnDragEnd are void — no return value to signal rejection.
        private bool _canDrag;
        private SnellenTestSession _boundSession;

        public void BindSession(SnellenTestSession session) => _boundSession = session;
        public void UnbindSession() => _boundSession = null;

        public void OnDragStart(IDraggable target)
        {
            if (!isEnabled || _boundSession == null || !_boundSession.IsActive)
            {
                _canDrag = false;
                return;
            }

            _currentDiopter = 0f; // reset to neutral before accumulating deltas
            _canDrag = true;
        }

        public bool OnDrag(IDraggable target, Vector3 delta)
        {
            if (!_canDrag) return false; // rejected in OnDragStart — cancel remaining handlers

            float prev = _currentDiopter;
            // Why delta.x only: phoropter dial maps horizontal drag to diopter changes, not 2D rotation.
            float deltaContrib = delta.x * sensitivity;
            _currentDiopter = Mathf.Clamp(
                _currentDiopter + deltaContrib,
                minDiopter, maxDiopter);

            // Why Approximately check: avoid spurious callbacks when clamp prevents any value change.
            if (!Mathf.Approximately(prev, _currentDiopter))
                OnDragUpdated?.Invoke(_currentDiopter);

            return true;
        }

        public void OnDragEnd(IDraggable target)
        {
            _canDrag = false;
            OnDragEnded?.Invoke();
        }
    }
}
