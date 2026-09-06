using Blocks.Gameplay.Pickup;
using Blocks.Gameplay.Stations.CustomerDesk;
using UnityEngine;

namespace Blocks.Gameplay.Stations.LensCutter
{
    /// <summary>
    /// Pickable physical GameObject representing an assembled pair of optical glasses.
    /// Produced by the LensCutterStation and delivered to the CustomerDeskStation bowl.
    /// 
    /// WHY THIS COMPONENT EXISTS:
    /// Bridges the physical FPS interaction layer (PickableObject / IPickableItem) with the
    /// economic simulation layer (GlassesItemData, ItemDataProxy).
    /// </summary>
    [DisallowMultipleComponent]
    public class GlassesItem : PickableObject
    {
        [Header("Glasses Data")]
        [SerializeField] private GlassesItemData data;

        public GlassesItemData Data => data;

        /// <summary>
        /// Initializes the glasses item with the assembled frame, lens, and optical prescription properties.
        /// </summary>
        /// <param name="glassesData">The completed assembly data.</param>
        public void Initialize(GlassesItemData glassesData)
        {
            data = glassesData;

            // Ensure a dynamic ItemDataProxy is present for receptacle / bowl item identification
            var proxy = GetComponent<ItemDataProxy>();
            if (proxy == null)
            {
                proxy = gameObject.AddComponent<ItemDataProxy>();
            }

            // WHY: Bowl checks for assembled glasses by runtime ID, not catalogItemId.
            // Ponytail: keep; name alone won't suffice — bowl reads ItemId property from proxy.
            proxy.SetRuntimeId($"glasses_{glassesData.FrameItemId}_{glassesData.LensItemId}");

            gameObject.name = $"Glasses_{glassesData.FrameItemId}_{glassesData.LensItemId}";
        }

        /// <summary>
        /// Dynamic prompt text shown when the player looks at the glasses on a counter or in a machine tray.
        /// </summary>
        public override string InteractionPromptText => $"Pick Up {data.GetDisplayName()}";
    }
}
