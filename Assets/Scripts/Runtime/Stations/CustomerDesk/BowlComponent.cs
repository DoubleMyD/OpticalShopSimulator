using System.Collections.Generic;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Pickup;
using Blocks.Gameplay.Stations.Placement;
using OpticalShop.Adapters.Audio;
using OpticalShop.Adapters.Composition;
using OpticalShop.Application.Ports;
using UnityEngine;

namespace Blocks.Gameplay.Stations.CustomerDesk
{
    [RequireComponent(typeof(ItemReceptacle))]
    [RequireComponent(typeof(AreaDropTargeter))]
    public class BowlComponent : MonoBehaviour, IInteractable
    {
        [Header("Interaction Settings")]
        [SerializeField] protected InteractionTriggerMode triggerMode = InteractionTriggerMode.OnButtonPress;
        [SerializeField] protected int priority = 0;
        [SerializeField] protected string promptText = "Drop Item";
        [SerializeField] protected string fullPromptText = "Bowl Full";
        [SerializeField] protected bool useProximityDetection = true;

        [Header("Sounds")]
        [Tooltip("Legacy SoundDef refs, unused since 06 rewired onto SoundCueId (CoinPick/BillPick).")]
        [SerializeField] private SoundDef correctItemSound;
        [SerializeField] private SoundDef wrongItemSound;
        [SerializeField] private Transform soundSource;

        private ItemReceptacle m_receptacle;
        private readonly Dictionary<string, int> m_collectedItems = new();

        public bool IsFull => m_receptacle != null && m_receptacle.IsFull;
        public ItemReceptacle Receptacle => m_receptacle;
        public IReadOnlyDictionary<string, int> CollectedItems => m_collectedItems;

        public event System.Action<string, bool> OnItemCollectionChanged;
        public event System.Action<GameObject> OnPlayerCheckInInteraction;

        private void Awake()
        {
            if (soundSource == null) soundSource = transform;
            m_receptacle = GetComponent<ItemReceptacle>();

            m_receptacle.OnItemPlaced += HandleItemPlaced;
            m_receptacle.OnItemRemoved += HandleItemRemoved;
            m_receptacle.OnWrongItemPlaced += HandleWrongItemPlaced;
        }

        private void OnDestroy()
        {
            if (m_receptacle != null)
            {
                m_receptacle.OnItemPlaced -= HandleItemPlaced;
                m_receptacle.OnItemRemoved -= HandleItemRemoved;
                m_receptacle.OnWrongItemPlaced -= HandleWrongItemPlaced;
            }
        }

        private void HandleItemPlaced(ItemSlot slot, GameObject itemObj)
        {
            if (string.IsNullOrEmpty(slot.ItemId)) return;
            m_collectedItems[slot.ItemId] = m_collectedItems.GetValueOrDefault(slot.ItemId) + 1;
            GameCompositionRoot.Instance?.AudioPort.PlayCue(SoundCueId.CoinPick, 1f, soundSource.position, null);
            OnItemCollectionChanged?.Invoke(slot.ItemId, true);
        }

        private void HandleItemRemoved(ItemSlot slot, GameObject itemObj)
        {
            if (string.IsNullOrEmpty(slot.ItemId) || !m_collectedItems.ContainsKey(slot.ItemId)) return;

            m_collectedItems[slot.ItemId]--;
            if (m_collectedItems[slot.ItemId] <= 0) m_collectedItems.Remove(slot.ItemId);

            OnItemCollectionChanged?.Invoke(slot.ItemId, false);
        }

        private void HandleWrongItemPlaced(GameObject itemObj, string itemId, string reason)
        {
            GameCompositionRoot.Instance?.AudioPort.PlayCue(SoundCueId.BillPick, 1f, soundSource.position, null);
        }

        public void DestroyItemInSlot(ItemSlot slot)
        {
            GameObject obj = slot.PlacedObject;
            slot.Clear();
            if (obj != null) Destroy(obj);
        }

        public void ResyncCollectedItems()
        {
            m_collectedItems.Clear();
            foreach (var slot in m_receptacle.Slots)
            {
                if (!slot.IsOccupied || string.IsNullOrEmpty(slot.ItemId)) continue;
                m_collectedItems[slot.ItemId] = m_collectedItems.GetValueOrDefault(slot.ItemId) + 1;
            }
        }

        #region IInteractable Implementation
        public InteractionTriggerMode TriggerMode => triggerMode;
        public int Priority => priority;
        public string InteractionPromptText => IsFull ? fullPromptText : promptText;
        public bool UseProximityDetection => useProximityDetection;

        public bool CanBeFocused(GameObject interactor)
        {
            var pickup = interactor.GetComponent<PickupAddon>();
            GameObject heldObj = (pickup?.HeldItem as MonoBehaviour)?.gameObject;
            return heldObj != null;
        }

        public bool CanInteract(GameObject interactor) => true;

        public void Interact(GameObject interactor)
        {
            var pickup = interactor.GetComponent<PickupAddon>();
            GameObject heldObj = (pickup?.HeldItem as MonoBehaviour)?.gameObject;

            if (heldObj != null && m_receptacle.TryPlaceItem(heldObj, -1, allowWrongItemPlacement: true))
            {
                pickup.TransferItem();
                return;
            }

            // Route non-drop interactions to the station for NPC check-ins
            OnPlayerCheckInInteraction?.Invoke(interactor);
        }

        public void InteractionFailed(GameObject interactor) { }
        #endregion
    }
}