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

        public void OnDragStart(IDraggable target)
        {
            Debug.Log($"[DiopterHandler] OnDragStart. isEnabled={isEnabled}, EyeTestSession.Active={EyeTestSession.Active != null}");

            // Why both checks: isEnabled gates manual toggling (e.g. during transitions);
            // EyeTestSession.Active gates on mini-game session state set by ExamChairStation.
            if (!isEnabled || EyeTestSession.Active == null)
            {
                _canDrag = false;
                string reason = !isEnabled ? "isEnabled=false" : "EyeTestSession.Active==null";
                Debug.LogWarning($"[DiopterHandler] Drag REJECTED: {reason}");
                return;
            }

            _currentDiopter = 0f; // reset to neutral before accumulating deltas
            _canDrag = true;
            Debug.Log("[DiopterHandler] Drag ACCEPTED.");
        }

        public bool OnDrag(IDraggable target, Vector3 delta)
        {
            Debug.Log($"[DiopterHandler] OnDrag. _canDrag={_canDrag}, delta.x={delta.x:F3}");

            if (!_canDrag) return false; // rejected in OnDragStart — cancel remaining handlers

            float prev = _currentDiopter;
            // Why delta.x only: phoropter dial maps horizontal drag to diopter changes, not 2D rotation.
            float deltaContrib = delta.x * sensitivity;
            _currentDiopter = Mathf.Clamp(
                _currentDiopter + deltaContrib,
                minDiopter, maxDiopter);

            Debug.Log($"[DiopterHandler] {prev:F2} -> {_currentDiopter:F2} (deltaContrib={deltaContrib:F3})");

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
