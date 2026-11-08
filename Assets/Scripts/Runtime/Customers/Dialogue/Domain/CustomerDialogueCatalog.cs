using System.Collections.Generic;
using UnityEngine;

namespace Blocks.Gameplay.Customers.Dialogue
{
    /// <summary>
    /// ScriptableObject repository containing natural dialogue line variations
    /// indexed by RequestType and CustomerMoodState.
    /// </summary>
    [CreateAssetMenu(fileName = "CustomerDialogueCatalog", menuName = "OpticalShop/Customers/Customer Dialogue Catalog")]
    public class CustomerDialogueCatalog : ScriptableObject
    {
        [System.Serializable]
        public struct DialogueTemplateGroup
        {
            public RequestType RequestType;
            [Tooltip("Templates for Content/Neutral customers (>40% patience). Uses {service}, {frame}, {lens}, {accessory} tags.")]
            public string[] PoliteTemplates;
            [Tooltip("Templates for Impatient customers (15-40% patience).")]
            public string[] ImpatientTemplates;
            [Tooltip("Templates for Angry customers (<15% patience).")]
            public string[] AngryTemplates;
        }

        [SerializeField] private List<DialogueTemplateGroup> templates = new();

        [Header("Fashion Frame Templates (GDD D22)")]
        [SerializeField] private string[] fashionFrameTemplates = new string[]
        {
            "Hello! I don't need corrective lenses, but I'd love to buy a pair of {frame} as fashion glasses.",
            "Hi there! I love these {frame} frames. Can I get them with standard non-prescription clear lenses?",
            "Good day! Just looking for some style today — I want to purchase these {frame} frames directly."
        };

        [Header("Fallback Defaults")]
        [SerializeField] private string defaultExamLine = "Hello doctor! My vision has been blurry recently. Could I please get an {service}?";
        [SerializeField] private string defaultFrameLine = "Hi! I would like to get a pair of {frame} fitted with {lens} lenses.";
        [SerializeField] private string defaultRepairLine = "Excuse me, one of my frame hinges is broken. Could you please {service} them for me?";
        [SerializeField] private string defaultAccessoryLine = "Hello! I am running out of supplies, do you have any {accessory} available?";

        public string GetDialogueTemplate(RequestType type, CustomerMoodState mood, bool isFashionFrame)
        {
            if (type == RequestType.FrameSale && isFashionFrame && fashionFrameTemplates != null && fashionFrameTemplates.Length > 0)
            {
                return fashionFrameTemplates[Random.Range(0, fashionFrameTemplates.Length)];
            }

            var group = templates.Find(g => g.RequestType == type);
            string[] pool = mood switch
            {
                CustomerMoodState.Angry => group.AngryTemplates,
                CustomerMoodState.Impatient => group.ImpatientTemplates,
                _ => group.PoliteTemplates
            };

            if (pool != null && pool.Length > 0)
            {
                return pool[Random.Range(0, pool.Length)];
            }

            // Fallbacks
            return type switch
            {
                RequestType.SnellenTest => defaultExamLine,
                RequestType.FrameSale => defaultFrameLine,
                RequestType.RepairJob => defaultRepairLine,
                RequestType.AccessoryPurchase => defaultAccessoryLine,
                _ => "Hello! How can you help me today?"
            };
        }
    }
}

