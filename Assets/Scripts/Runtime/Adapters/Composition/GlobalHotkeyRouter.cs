using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace OpticalShop.Adapters.Composition
{
    /// <summary>
    /// Polls global keyboard hotkeys ([Esc] focus/pause toggle and [T] early close)
    /// and delegates execution to <see cref="GameCompositionRoot"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public class GlobalHotkeyRouter : MonoBehaviour
    {
        [SerializeField] private GameCompositionRoot _compositionRoot;

        private Func<bool> _isReadyProvider;
        private Func<bool> _isPausedProvider;
        private Func<bool> _isEarlyCloseEligibleProvider;
        private Action _onEscapePressed;
        private Action _onEarlyClosePressed;

        private void Awake()
        {
            if (_compositionRoot == null)
            {
                _compositionRoot = GetComponent<GameCompositionRoot>();
            }
        }

        /// <summary>Binds this router to a live <see cref="GameCompositionRoot"/> and clears delegate overrides.</summary>
        public void Bind(GameCompositionRoot compositionRoot)
        {
            _compositionRoot = compositionRoot;
            _isReadyProvider = null;
            _isPausedProvider = null;
            _isEarlyCloseEligibleProvider = null;
            _onEscapePressed = null;
            _onEarlyClosePressed = null;
        }

        /// <summary>Binds explicit delegate handlers for unit testing without scene dependencies.</summary>
        public void BindHandlers(
            Func<bool> isReadyProvider,
            Func<bool> isPausedProvider,
            Func<bool> isEarlyCloseEligibleProvider,
            Action onEscapePressed,
            Action onEarlyClosePressed)
        {
            _isReadyProvider = isReadyProvider;
            _isPausedProvider = isPausedProvider;
            _isEarlyCloseEligibleProvider = isEarlyCloseEligibleProvider;
            _onEscapePressed = onEscapePressed;
            _onEarlyClosePressed = onEarlyClosePressed;
        }

        /// <summary>
        /// Evaluates hotkey edge inputs for the current frame with [Esc] taking precedence over [T].
        /// Returns true when an action was dispatched.
        /// </summary>
        public bool ProcessHotkeys(bool escapePressedThisFrame, bool earlyClosePressedThisFrame)
        {
            if (!IsReady())
            {
                return false;
            }

            if (escapePressedThisFrame)
            {
                if (_onEscapePressed != null)
                {
                    _onEscapePressed.Invoke();
                }
                else
                {
                    ResolveCompositionRoot()?.HandleEscapePressed();
                }
                return true;
            }

            if (!IsPaused() && earlyClosePressedThisFrame && IsEarlyCloseEligible())
            {
                if (_onEarlyClosePressed != null)
                {
                    _onEarlyClosePressed.Invoke();
                }
                else
                {
                    ResolveCompositionRoot()?.TryTriggerEarlyClose();
                }
                return true;
            }

            return false;
        }

        private void Update()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb == null)
            {
                return;
            }

            ProcessHotkeys(kb.escapeKey.wasPressedThisFrame, kb.tKey.wasPressedThisFrame);
#endif
        }

        private bool IsReady()
        {
            if (_isReadyProvider != null)
            {
                return _isReadyProvider.Invoke();
            }

            var root = ResolveCompositionRoot();
            return root != null && root.IsInitialized;
        }

        private bool IsPaused()
        {
            if (_isPausedProvider != null)
            {
                return _isPausedProvider.Invoke();
            }

            var root = ResolveCompositionRoot();
            return root != null && root.IsPaused;
        }

        private bool IsEarlyCloseEligible()
        {
            if (_isEarlyCloseEligibleProvider != null)
            {
                return _isEarlyCloseEligibleProvider.Invoke();
            }

            var root = ResolveCompositionRoot();
            return root != null && root.IsEarlyCloseEligible();
        }

        private GameCompositionRoot ResolveCompositionRoot()
        {
            if (_compositionRoot == null)
            {
                _compositionRoot = GetComponent<GameCompositionRoot>() ?? GameCompositionRoot.Instance;
            }

            return _compositionRoot;
        }
    }
}
