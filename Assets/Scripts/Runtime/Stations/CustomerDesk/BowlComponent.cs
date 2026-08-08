using System.Collections.Generic;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Inventory;
using UnityEngine;

namespace Blocks.Gameplay.Stations.CustomerDesk
{
    /// <summary>Drop zone at CustomerDeskStation. Detects dropped items via trigger, tracks collection against ActiveRequest, fires CompletePurchase when all needed items present.</summary>
    public class BowlComponent : MonoBehaviour, IInteractable
    {
        [Header("Bowl Settings")]
        [SerializeField] float bowlRadius = 0.5f;
        [SerializeField] Transform bowlCenter;

        [Header("References")]
        [SerializeField] Collider triggerCollider;

        // Reference to the parent station (set by CustomerManager or DeskRequestDisplay at init)
        [HideInInspector] public Stations.StationComponent StationRef;

        public CustomerRequest ActiveRequest { get; private set; }
        private readonly Dictionary<string, int> m_collectedItems = new();
        public bool IsBusy => ActiveRequest != null;
        public int CollectedCount => m_collectedItems.Count;

        public event System.Action<string> BowlItemAdded;
        public event System.Action CompletePurchase;

        private void Awake()
        {
            if (bowlCenter == null) bowlCenter = transform;
            if (triggerCollider != null) triggerCollider.isTrigger = true;
        }

        private void Update()
        {
            CheckForDroppedItems();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.isTrigger || !IsBusy || ActiveRequest == null) return;
            string itemId = GetItemIdFromCollider(other);
            if (itemId != null && TryRegisterItem(itemId)) BowlItemAdded?.Invoke(itemId);
        }

        private void CheckForDroppedItems()
        {
            Collider[] hits = new Collider[10];
            int count = Physics.OverlapSphereNonAlloc(bowlCenter.position, bowlRadius, hits, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (hits[i].isTrigger) continue;
                string itemId = GetItemIdFromCollider(hits[i]);
                if (itemId != null && IsBusy && TryRegisterItem(itemId)) BowlItemAdded?.Invoke(itemId);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(bowlCenter.position, bowlRadius);
        }

        public bool CanBeFocused(GameObject interactor) => IsBusy;
        public bool CanInteract(GameObject interactor) => IsBusy;
        public void Interact(GameObject interactor) { }

        /// <summary>Try to register a dropped item against the active request. Returns true if accepted.</summary>
        public bool TryRegisterItem(string itemId)
        {
            if (ActiveRequest == null) return false;

            if (ActiveRequest.Type == RequestType.FrameSale)
            {
                bool isFrame = itemId == ActiveRequest.FrameItemId && !m_collectedItems.ContainsKey(ActiveRequest.FrameItemId);
                bool isLens = itemId == ActiveRequest.LensItemId && !m_collectedItems.ContainsKey(ActiveRequest.LensItemId);
                if (!isFrame && !isLens) return false;
                string matchedId = isFrame ? ActiveRequest.FrameItemId : ActiveRequest.LensItemId;
                m_collectedItems[matchedId] = 1;
                BowlItemAdded?.Invoke(matchedId);
            }
            else if (ActiveRequest.Type == RequestType.AccessoryPurchase)
            {
                if (itemId != ActiveRequest.AccessoryItemId || m_collectedItems.ContainsKey(itemId)) return false;
                m_collectedItems[itemId] = 1;
                BowlItemAdded?.Invoke(itemId);
            }

            CheckCompletion();
            return true;
        }

        private void CheckCompletion()
        {
            bool complete = false;
            if (ActiveRequest.Type == RequestType.FrameSale)
                complete = m_collectedItems.ContainsKey(ActiveRequest.FrameItemId) && m_collectedItems.ContainsKey(ActiveRequest.LensItemId);
            else if (ActiveRequest.Type == RequestType.AccessoryPurchase)
                complete = m_collectedItems.ContainsKey(ActiveRequest.AccessoryItemId);

            if (complete) CompletePurchase?.Invoke();
        }

        /// <summary>Accept a GameObject into the bowl and register its itemId. Returns true if accepted.</summary>
        public bool TryRegisterObject(GameObject obj)
        {
            string itemId = GetItemIdFromObject(obj);
            return !string.IsNullOrEmpty(itemId) && TryRegisterItem(itemId);
        }

        /// <summary>Clear active request and all collected items. Called when NPC leaves or new customer arrives.</summary>
        public void ClearRequest()
        {
            ActiveRequest = null;
            m_collectedItems.Clear();
        }

        /// <summary>Set the active request without clearing collected items.</summary>
        public void SetActiveRequest(CustomerRequest request)
        {
            ActiveRequest = request;
            m_collectedItems.Clear();
        }

        /// <summary>Process auto-purchase when all items are collected. Call from CompletePurchase event subscriber.</summary>
        public bool ProcessAutoComplete()
        {
            if (ActiveRequest == null || StationRef == null) return false;

            bool handled = false;

            switch (ActiveRequest.Type)
            {
                case RequestType.FrameSale:
                    if (InventoryManager.Instance != null)
                    {
                        InventoryManager.Instance.TryStockShelf(ActiveRequest.FrameItemId);
                        InventoryManager.Instance.TryStockShelf(ActiveRequest.LensItemId);
                    }
                    if (EconomyManager.Instance != null)
                    {
                        float total = EconomyManager.Instance.GetSalePrice(ActiveRequest.FrameItemId)
                                    + EconomyManager.Instance.GetSalePrice(ActiveRequest.LensItemId);
                        ItemCategory cat = GetCategory(ActiveRequest.FrameItemId);
                        EconomyManager.Instance.AddMoney(total, cat, ActiveRequest.FrameItemId);
                    }
                    handled = true;
                    break;

                case RequestType.AccessoryPurchase:
                    if (InventoryManager.Instance != null)
                        InventoryManager.Instance.TryStockShelf(ActiveRequest.AccessoryItemId);

                    if (EconomyManager.Instance != null)
                    {
                        float price = EconomyManager.Instance.GetSalePrice(ActiveRequest.AccessoryItemId);
                        ItemCategory cat = GetCategory(ActiveRequest.AccessoryItemId);
                        EconomyManager.Instance.AddMoney(price, cat, ActiveRequest.AccessoryItemId);
                    }
                    handled = true;
                    break;
            }

            if (handled)
            {
                StationRef.CompleteInteraction(true);
                ClearRequest();
            }

            return handled;
        }

        private ItemCategory GetCategory(string itemId)
        {
            var entry = EconomyManager.Instance?.GetCatalogEntry(itemId);
            return entry?.category ?? ItemCategory.Other;
        }

        private string GetItemIdFromCollider(Collider col)
        {
            if (col == null || col.gameObject == null) return null;
            var tag = col.gameObject.GetComponentInChildren<ItemIdTag>();
            if (tag != null && !string.IsNullOrEmpty(tag.ItemId)) return tag.ItemId;
            return null;
        }

        private string GetItemIdFromObject(GameObject obj) => GetItemIdFromCollider(obj.GetComponent<Collider>());
    }
}
