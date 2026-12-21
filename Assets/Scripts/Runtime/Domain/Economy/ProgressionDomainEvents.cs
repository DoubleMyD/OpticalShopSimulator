using System;
using OpticalShop.Domain.Common;

namespace OpticalShop.Domain.Economy
{
    /// <summary>
    /// Domain event raised whenever the player toggles "Skip Guided Prompts" from the Pause Menu (GDD §2.1, UI-004).
    /// Pure C# — zero UnityEngine references.
    /// </summary>
    public class GuidedPromptsToggledDomainEvent : IDomainEvent
    {
        public bool SkipGuidedPrompts { get; }
        public DateTime OccurredOnUtc { get; } = DateTime.UtcNow;

        public GuidedPromptsToggledDomainEvent(bool skipGuidedPrompts)
        {
            SkipGuidedPrompts = skipGuidedPrompts;
        }
    }
}