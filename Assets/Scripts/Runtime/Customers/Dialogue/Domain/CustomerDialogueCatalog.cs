using System.Collections.Generic;
using OpticalShop.Application.UI;
using OpticalShop.Domain.Common;
using UnityEngine;

namespace Blocks.Gameplay.Customers.Dialogue
{
    /// <summary>
    /// ScriptableObject repository containing natural dialogue line variations
    /// indexed by RequestType and CustomerMoodState (GDD §20.14 English source keys via UiStringKeys).
    /// </summary>
    [CreateAssetMenu(fileName = "CustomerDialogueCatalog", menuName = "OpticalShop/Customers/Customer Dialogue Catalog")]
    public class CustomerDialogueCatalog : ScriptableObject
    {
        [System.Serializable]
        public struct DialogueTemplateGroup
        {
            public RequestType RequestType;
            [Tooltip("Templates for Content/Neutral customers (>40% patience). Uses {service}, {frame}, {lens} tags.")]
            public string[] PoliteTemplates;
            [Tooltip("Templates for Impatient customers (15-40% patience).")]
            public string[] ImpatientTemplates;
            [Tooltip("Templates for Angry customers (<15% patience).")]
            public string[] AngryTemplates;
        }

        [SerializeField] private List<DialogueTemplateGroup> templates = new();

        [Header("Fallback Defaults")]
        [SerializeField] private string defaultFrameLine = UiStringKeys.CustomerDialogueDefaultOptical;
        [SerializeField] private string defaultRepairLine = UiStringKeys.CustomerDialogueDefaultRepair;

        public string GetDialogueTemplate(RequestType type, CustomerMoodState mood, IRandomProvider randomProvider = null)
        {
            var group = templates.Find(g => g.RequestType == type);
            string[] pool = mood switch
            {
                CustomerMoodState.Angry => group.AngryTemplates,
                CustomerMoodState.Impatient => group.ImpatientTemplates,
                _ => group.PoliteTemplates
            };

            if (pool != null && pool.Length > 0)
            {
                int index = randomProvider != null ? randomProvider.Next(0, pool.Length) : 0;
                return pool[index];
            }

            return type switch
            {
                RequestType.FrameSale => string.IsNullOrEmpty(defaultFrameLine) ? UiStringKeys.CustomerDialogueDefaultOptical : defaultFrameLine,
                RequestType.RepairJob => string.IsNullOrEmpty(defaultRepairLine) ? UiStringKeys.CustomerDialogueDefaultRepair : defaultRepairLine,
                _ => UiStringKeys.CustomerDialogueDefaultGreeting
            };
        }
    }
}
