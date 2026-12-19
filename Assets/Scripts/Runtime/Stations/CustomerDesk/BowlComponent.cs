using System.Collections.Generic;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Pickup;
using Blocks.Gameplay.Stations.LensCutter;
using Blocks.Gameplay.Stations.Placement;
using OpticalShop.Application.UI;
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
        [SerializeField] protected string promptText = UiStringKeys.PromptDeskDropGlasses;
        [SerializeField] protected string fullPromptText = "Delivery Tray Full";
        [SerializeField] protected bool useProximityDetection = false;

        [Header("Sounds")]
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
        }

        public void DestroyItemInSlot(ItemSlot slot)
        {
            GameObject obj = slot.PlacedObject;
            slot.Clear();
            if (obj != null)
            {
                obj.SetActive(false);
                Destroy(obj);
            }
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
        public string InteractionPromptText => IsFull
                    ? fullPromptText
                    : (string.IsNullOrWhiteSpace(promptText) || promptText == "Drop Item"
                        ? UiStringKeys.PromptDeskDropGlasses
                        : promptText);        // Desk delivery tray requires line-of-sight raycast and must never steal focus via proximity sphere
        public bool UseProximityDetection => false;

        public bool CanBeFocused(GameObject interactor)
        {
            return CanAcceptHeldGlasses(interactor, out _, out _);
        }

        public bool CanInteract(GameObject interactor)
        {
            return CanAcceptHeldGlasses(interactor, out _, out _);
        }

        public void Interact(GameObject interactor)
        {
            if (interactor == null) return;

            var pickup = interactor.GetComponent<PickupAddon>();
            if (pickup == null || pickup.HeldItem == null)
            {
                OnPlayerCheckInInteraction?.Invoke(interactor);
                return;
            }

            if (!CanAcceptHeldGlasses(interactor, out pickup, out var glasses))
                return;

            if (m_receptacle.TryPlaceItem(glasses.gameObject, -1, allowWrongItemPlacement: false))
            {
                pickup.TransferItem();
            }
        }

        public void InteractionFailed(GameObject interactor)
        {
            if (IsFull)
            {
                Debug.Log($"[BowlComponent:{gameObject.name}] Interaction failed: Delivery tray is full.");
            }
        }

        private bool CanAcceptHeldGlasses(GameObject interactor, out PickupAddon pickup, out GlassesItem glasses)
        {
            pickup = null;
            glasses = null;

            if (interactor == null || m_receptacle == null || m_receptacle.IsFull)
                return false;

            pickup = interactor.GetComponent<PickupAddon>();
            if (pickup == null || pickup.HeldItem == null)
                return false;

            glasses = pickup.HeldItem as GlassesItem
                ?? (pickup.HeldItem as MonoBehaviour)?.GetComponent<GlassesItem>();
            if (glasses == null)
                return false;

            var filter = m_receptacle.GetFilter();
            if (filter != null)
            {
                var (itemId, rootObj) = ItemReceptacle.GetItemIdFromObject(glasses.gameObject);
                if (!filter.CanAcceptItem(rootObj, itemId, -1, out _))
                    return false;
            }

            return true;
        }
        #endregion
    }
}