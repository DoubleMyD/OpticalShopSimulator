using System;
using System.Collections.Generic;
using UnityEngine;

namespace OpticalShop.Adapters.UI
{
    /// <summary>
    /// Instance-scoped modal focus stack owning input map switching, cursor visibility/lock state,
    /// and hierarchical [Esc] handling across overlapping UI panels.
    /// </summary>
    public sealed class UiFocusService
    {
        private sealed class FocusEntry
        {
            public object Owner { get; }
            public CInputHandler.InputState State { get; set; }
            public Action OnEscape { get; set; }

            public FocusEntry(object owner, CInputHandler.InputState state, Action onEscape)
            {
                Owner = owner;
                State = state;
                OnEscape = onEscape;
            }
        }

        private readonly List<FocusEntry> _stack = new List<FocusEntry>();
        private readonly Func<CInputHandler> _inputHandlerResolver;
        private readonly Action<CInputHandler.InputState> _inputStateApplier;
        private readonly Action<bool> _cursorLockApplier;
        private CInputHandler _cachedInputHandler;

        public bool HasActiveFocus => _stack.Count > 0;
        public int FocusDepth => _stack.Count;
        public object ActiveOwner => _stack.Count > 0 ? _stack[_stack.Count - 1].Owner : null;
        public CInputHandler.InputState CurrentInputState { get; private set; } = CInputHandler.InputState.Player;
        public bool IsCursorLocked { get; private set; } = true;
        public bool IsCursorVisible => !IsCursorLocked;

        public UiFocusService(CInputHandler inputHandler = null, Func<CInputHandler> inputHandlerResolver = null)
        {
            _cachedInputHandler = inputHandler;
            _inputHandlerResolver = inputHandlerResolver;
            _inputStateApplier = ApplyToInputHandler;
            _cursorLockApplier = ApplyUnityCursorState;
        }

        public UiFocusService(Action<CInputHandler.InputState> inputStateApplier, Action<bool> cursorLockApplier)
        {
            _inputStateApplier = inputStateApplier;
            _cursorLockApplier = cursorLockApplier;
        }

        public void PushFocus(object owner, CInputHandler.InputState state = CInputHandler.InputState.UI, Action onEscape = null)
        {
            if (owner == null)
            {
                throw new ArgumentNullException(nameof(owner));
            }

            for (int i = 0; i < _stack.Count; i++)
            {
                if (ReferenceEquals(_stack[i].Owner, owner))
                {
                    _stack[i].State = state;
                    _stack[i].OnEscape = onEscape;
                    ApplyEffectiveState();
                    return;
                }
            }

            _stack.Add(new FocusEntry(owner, state, onEscape));
            ApplyEffectiveState();
        }

        public void PopFocus(object owner)
        {
            if (owner == null)
            {
                return;
            }

            for (int i = _stack.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(_stack[i].Owner, owner))
                {
                    _stack.RemoveAt(i);
                    ApplyEffectiveState();
                    return;
                }
            }
        }

        public bool TryHandleEscape()
        {
            if (_stack.Count == 0)
            {
                return false;
            }

            var top = _stack[_stack.Count - 1];
            if (top.OnEscape == null)
            {
                return false;
            }

            top.OnEscape.Invoke();
            return true;
        }

        public void Clear()
        {
            if (_stack.Count == 0)
            {
                return;
            }

            _stack.Clear();
            ApplyEffectiveState();
        }

        private void ApplyEffectiveState()
        {
            CInputHandler.InputState targetState;
            if (_stack.Count == 0)
            {
                targetState = CInputHandler.InputState.Player;
            }
            else
            {
                targetState = _stack[_stack.Count - 1].State;
                if (targetState == CInputHandler.InputState.Player)
                {
                    // Prevent a background world-space Player overlay from stealing UI/Minigame input
                    // or locking the cursor while another modal remains open underneath.
                    for (int i = _stack.Count - 2; i >= 0; i--)
                    {
                        if (_stack[i].State != CInputHandler.InputState.Player)
                        {
                            targetState = _stack[i].State;
                            break;
                        }
                    }
                }
            }

            bool shouldLockCursor = targetState == CInputHandler.InputState.Player;
            CurrentInputState = targetState;
            IsCursorLocked = shouldLockCursor;

            _inputStateApplier?.Invoke(targetState);
            _cursorLockApplier?.Invoke(shouldLockCursor);
        }

        private void ApplyToInputHandler(CInputHandler.InputState state)
        {
            if (_cachedInputHandler == null && _inputHandlerResolver != null)
            {
                _cachedInputHandler = _inputHandlerResolver.Invoke();
            }

            _cachedInputHandler?.SwitchInputState(state);
        }

        private static void ApplyUnityCursorState(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
