using System;
using Blocks.Gameplay.Core;
using UnityEngine;

namespace OpticalShop.Adapters.UI
{
    /// <summary>
    /// 13 checklist 2: adapter-side bridge for cursor focus events.
    /// Lives in OpticalShop.Adapters alongside StringEvent/GameEvent SO types.
    /// InteractionAddon raises the SO events; FpsHudViewAdapter subscribes directly to
    /// the C# events below, keeping the HUD decoupled from the legacy SO event layer.
    /// Wire _onCursorFocusEnter/_onCursorFocusExit in the Inspector from InteractionAddon.
    /// </summary>
    public class CursorPromptBridge : MonoBehaviour
    {
        [Tooltip("StringEvent from InteractionAddon (prompt text on focus enter).")]
        [SerializeField] private StringEvent _onCursorFocusEnter;
        [Tooltip("GameEvent from InteractionAddon (focus exit).")]
        [SerializeField] private GameEvent _onCursorFocusExit;

        public static event Action<string> FocusEnter;
        public static event Action FocusExit;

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