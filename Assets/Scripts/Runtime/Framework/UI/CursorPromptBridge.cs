using System;
using Blocks.Gameplay.Core;
using UnityEngine;

namespace OpticalShop.Adapters.UI
{
    /// <summary>
    /// Instance-scoped adapter-side bridge for cursor focus events with no static mutable event state.
    /// Lives in OpticalShop.Adapters alongside StringEvent/GameEvent SO types.
    /// Currently unused after REF-002 moved focus event wiring directly onto FpsHudViewAdapter,
    /// awaiting explicit deletion approval.
    /// </summary>
    public class CursorPromptBridge : MonoBehaviour
    {
        [Tooltip("StringEvent from InteractionAddon (prompt text on focus enter).")]
        [SerializeField] private StringEvent _onCursorFocusEnter;
        [Tooltip("GameEvent from InteractionAddon (focus exit).")]
        [SerializeField] private GameEvent _onCursorFocusExit;

        public event Action<string> FocusEnter;
        public event Action FocusExit;

        private void OnEnable()
        {
            _onCursorFocusEnter?.RegisterListener(OnFocusEnter);
            _onCursorFocusExit?.RegisterListener(OnFocusExit);
        }

        private void OnDisable()
        {
            _onCursorFocusEnter?.UnregisterListener(OnFocusEnter);
            _onCursorFocusExit?.UnregisterListener(OnFocusExit);
        }

        private void OnFocusEnter(string promptText) => FocusEnter?.Invoke(promptText);
        private void OnFocusExit() => FocusExit?.Invoke();
    }
}