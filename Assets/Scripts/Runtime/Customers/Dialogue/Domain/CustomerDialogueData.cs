using System.Collections.Generic;
using UnityEngine;

namespace Blocks.Gameplay.Customers.Dialogue
{
    /// <summary>
    /// Value object representing a player response choice option.
    /// </summary>
    [System.Serializable]
    public struct DialogueChoice
    {
        public string Text;
        public DialogueActionType ActionType;
        public bool IsEnabled;
        public string DisabledTooltip;
        public KeyCode ShortcutKey;

        public DialogueChoice(string text, DialogueActionType actionType, bool isEnabled = true, string disabledTooltip = null, KeyCode shortcutKey = KeyCode.None)
        {
            Text = text;
            ActionType = actionType;
            IsEnabled = isEnabled;
            DisabledTooltip = disabledTooltip;
            ShortcutKey = shortcutKey;
        }
    }

    /// <summary>
    /// Composite dialogue data packet passed to presentation layer for rendering.
    /// </summary>
    public class CustomerDialogueData
    {
        public string SpeakerName;
        public string FormattedDialogueText; // Rich text with enlightened keywords
        public string HighlightedKeyword;    // Core keyword extracted for quick badge recognition
        public RequestType RequestType;
        public CustomerMoodState Mood;
        public List<DialogueChoice> Choices = new();
    }
}

