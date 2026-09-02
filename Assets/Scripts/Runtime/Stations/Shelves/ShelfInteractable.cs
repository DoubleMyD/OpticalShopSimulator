using Blocks.Gameplay.Core;
using Blocks.Gameplay.Stations.Placement;
using UnityEngine;

namespace Blocks.Gameplay.Stations.Shelves
{
    /// <summary>
    /// ShelfInteractable — Retail display shelf for stocking and showcasing eyewear and accessories.
    /// 
    /// WHY THIS IS REFACTORED:
    /// Composes ItemReceptacle, RaycastSlotTargeter, and DeliveryBoxUnboxProvider from the Placement framework.
    /// Eliminates hundreds of lines of duplicate raycasting, unparenting polling, and physics handling
    /// while preserving all serialized fields and IInteractable contracts.
    /// </summary>
    [RequireComponent(typeof(ItemReceptacle))]
    [RequireComponent(typeof(RaycastSlotTargeter))]
    [RequireComponent(typeof(DeliveryBoxUnboxProvider))]
    public class ShelfInteractable : MonoBehaviour, IInteractable
    {
        [Header("Interaction Settings")]
        [SerializeField] private InteractionTriggerMode _triggerMode = InteractionTriggerMode.OnButtonPress;
        [SerializeField] private int _priority = 1;
        [SerializeField] private string _interactionPromptText = "Place Item";
        [SerializeField] private bool _useProximityDetection = false;

        public InteractionTriggerMode TriggerMode => _triggerMode;
        public int Priority => _priority;
        public string InteractionPromptText => _interactionPromptText;
        public bool UseProximityDetection => _useProximityDetection;

        private ItemReceptacle m_receptacle;
        private RaycastSlotTargeter m_slotTargeter;
        private DeliveryBoxUnboxProvider m_unboxProvider;

        public ItemReceptacle Receptacle => m_receptacle;
        public RaycastSlotTargeter SlotTargeter => m_slotTargeter;

        private void Awake()
        {
            m_receptacle = GetComponent<ItemReceptacle>();
            m_slotTargeter = GetComponent<RaycastSlotTargeter>();
            m_unboxProvider = GetComponent<DeliveryBoxUnboxProvider>();
        }

        private void Start()
        {
            // TEST SPAWN: Read the ShelfSlotPreview on slots and spawn test prefabs if they exist
            if (m_receptacle != null)
            {
                var slots = m_receptacle.Slots;
                for (int i = 0; i < slots.Count; i++)
                {
                    Transform anchor = slots[i].SlotAnchor;
                    if (anchor != null)
                    {
                        var preview = anchor.GetComponent<ShelfSlotPreview>();
                        if (preview != null && preview.testItemPrefab != null)
                        {
                            var inst = Instantiate(preview.testItemPrefab, anchor.position, anchor.rotation, anchor);
                            m_receptacle.TryPlaceItem(inst, i);
                        }
                    }
                }
            }
        }

        #region IInteractable Forwarding

        public bool CanBeFocused(GameObject interactor)
        {
            return m_slotTargeter != null && m_slotTargeter.CanBeFocused(interactor);
        }

        public bool CanInteract(GameObject interactor)
        {
            return m_slotTargeter != null && m_slotTargeter.CanInteract(interactor);
        }

        public void Interact(GameObject interactor)
        {
            m_slotTargeter?.Interact(interactor);
        }

        public void InteractionFailed(GameObject interactor)
        {
            m_slotTargeter?.InteractionFailed(interactor);
        }

        #endregion
    }
}
