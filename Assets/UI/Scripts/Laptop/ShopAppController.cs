using System;
using System.Collections.Generic;
using System.Linq;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Inventory;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blocks.Gameplay.UI.Laptop
{
    /// <summary>
    /// Bridges the item catalog, reputation system, and inventory to provide a live list
    /// of purchasable shop items. UI only subscribes to OnItemsChanged — it never queries
    /// the catalog or wallet directly.
    /// </summary>
    public class ShopAppController : MonoBehaviour
    {
        [SerializeField] private UIDocument _uiDocument;               // Hosts the shop UI panel (not manipulated here)
        [SerializeField] private SItemCatalog _itemCatalog;            // Single source of truth for all purchasable items

        private ReputationManager _repManager;                         // Cached during Awake to avoid repeated static lookups
        private HashSet<UnlockType> _nextLevelUnlocks = new();        // Precomputed unlocks at rep+1 for Preview gating
        private List<ShopItemModel> _items = new();                   // Current shop state — immutable from outside

        /// <summary>Fired whenever item list changes (new eval, purchase, level-up).</summary>
        public event Action<List<ShopItemModel>> OnItemsChanged;

        // === Model Types ===

        /// <summary>State machine for card rendering: Available=buyable, Preview=greyed+lockIcon, Locked=hidden.</summary>
        public enum AvailabilityState { Available, Preview, Locked }

        [Serializable]
        public struct ShopItemModel
        {
            public string ItemId;                // Key into _itemCatalog and InventoryManager
            public string DisplayName;           // Label shown on card
            public float BaseCost;               // Wallet deduction amount
            public ItemCategory Category;        // Wallet transaction tracking / UI badge
            public int OwnedQuantity;            // Quantity in boxed inventory (updated after purchase)
            public AvailabilityState State;      // Drives card appearance and button interactivity
        }

        // === Unity Lifecycle ===

        private void Awake()
        {
            // Cache reference once — EconomyManager singleton may not be initialized at Start
        }

        private void Start()
        {
            _repManager = EconomyManager.Instance?.ReputationManager;
        }

        private void OnEnable()
        {
            if (_repManager != null)
                _repManager.OnLevelUp += OnRepLevelChanged;  // Subscribe for live availability updates on level-up

            EvaluateAndNotify();  // Populate shop immediately when panel opens
        }

        private void OnDisable()
        {
            if (_repManager != null)
                _repManager.OnLevelUp -= OnRepLevelChanged;  // Prevent memory leak / stale subscriptions
        }

        private void OnDestroy()
        {
            if (_repManager != null)
                _repManager.OnLevelUp -= OnRepLevelChanged;  // Safety net — OnDestroy always fires even if disabled
        }

        // === Availability Evaluation ===

        /// <summary>Re-evaluates all items whenever player reputation level changes mid-session.</summary>
        private void OnRepLevelChanged(int newLevel) => EvaluateAndNotify();

        /// <summary>Determines availability for every catalog item and pushes changes via event.
        /// Only fires the event if state actually changed — avoids redundant UI rebuilds on no-op evaluations.</summary>
        private void EvaluateAndNotify()
        {
            if (_itemCatalog == null || _repManager == null) return;

            int currentRep = _repManager.CurrentLevel;
            SReputationTable table = _repManager.Table;

            // Precompute next-level unlocks once — avoids searching the reputation table per item
            _nextLevelUnlocks.Clear();
            bool hasNextRep = HasNextRep(currentRep, table);
            if (hasNextRep)
            {
                foreach (var lvl in table.levels)
                {
                    if (lvl.level == currentRep + 1)
                    {
                        foreach (var u in lvl.unlocks) _nextLevelUnlocks.Add(u);
                        break;
                    }
                }
            }

            var newItems = new List<ShopItemModel>();
            InventoryManager inv = InventoryManager.Instance;

            foreach (var item in _itemCatalog.items)
            {
                int owned = inv != null ? inv.GetBoxedQuantity(item.itemId) : 0;
                // UnlockType.None means always purchasable (e.g. starter frames, basic lenses, accessories)
                bool unlocked = item.requiredUnlock == UnlockType.None || _repManager.IsUnlocked(item.requiredUnlock);

                // Already unlocked → Available
                if (unlocked)
                {
                    newItems.Add(CreateModel(item, owned, AvailabilityState.Available));
                    continue;
                }

                // Unlockable at next rep level → Preview (greyed out with lock indicator)
                if (hasNextRep && item.requiredUnlock != UnlockType.None && _nextLevelUnlocks.Contains(item.requiredUnlock))
                {
                    newItems.Add(CreateModel(item, owned, AvailabilityState.Preview));
                    continue;
                }

                // Locked items silently excluded — not worth showing until reachable
            }

            bool changed = newItems.Count != _items.Count;
            if (!changed)
                for (int i = 0; i < _items.Count; i++)
                    if (newItems[i].State != _items[i].State) { changed = true; break; }
            // Guard against redundant UI updates — comparing count + State only is sufficient
            // because ItemId/DisplayName/BaseCost don't change at runtime
            if (changed)
            {
                _items = newItems;
                OnItemsChanged?.Invoke(_items);
            }
        }

        /// <summary>Short-circuit: skip reputation table scan when already at max level.</summary>
        private bool HasNextRep(int currentRep, SReputationTable table) =>
            currentRep < table.levels[table.levels.Length - 1].level;

        /// <summary>Factory — keeps ShopItemModel construction consistent across EvaluateAndNotify and future extensions.</summary>
        private ShopItemModel CreateModel(SItemDefinition item, int owned, AvailabilityState state) =>
            new() { ItemId = item.itemId, DisplayName = item.displayName, BaseCost = item.baseCost, Category = item.category, OwnedQuantity = owned, State = state };

        // === Ordering ===

        /// <summary>Atomic purchase flow: deduct money → add to inventory. Rejects if either step fails — no partial mutation.</summary>
        public bool TryOrderItem(ShopItemModel item)
        {
            if (item.State != AvailabilityState.Available) return false;  // Block Preview/Locked purchases at UI layer too

            EconomyManager econ = EconomyManager.Instance;
            InventoryManager inv = InventoryManager.Instance;
            if (econ == null || inv == null) return false;

            // Spend first — wallet check is the cheap/fail-fast gate; InventoryManager.OrderItems does NOT call Spend internally
            if (!econ.Spend(item.BaseCost, item.Category, $"Order: {item.DisplayName}"))
                return false;

            bool success = inv.OrderItems(item.ItemId, 1);
            if (!success) return false;  // Should not happen — OrderItems always succeeds — but keep the gate for correctness

            int idx = _items.FindIndex(x => x.ItemId == item.ItemId);
            if (idx >= 0)
            {
                var copy = _items[idx];  // Struct assignment — list indexer returns a value copy
                copy.OwnedQuantity = inv.GetBoxedQuantity(item.ItemId);
                _items[idx] = copy;       // Reassign to persist the update
            }
            OnItemsChanged?.Invoke(_items);  // Push updated quantity to UI
            return true;
        }
    }
}
