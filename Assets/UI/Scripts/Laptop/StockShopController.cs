using System;
using System.Collections.Generic;
using System.Linq;
using Blocks.Gameplay.Core;
using OpticalShop.Adapters.Composition;
using OpticalShop.Domain.Economy;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blocks.Gameplay.UI.Laptop
{
    /// <summary>
    /// Bridges the item catalog, reputation system, and inventory to provide a live list
    /// of purchasable shop items. UI only subscribes to OnItemsChanged — it never queries
    /// the catalog or wallet directly.
    ///
    /// In MVP pattern this class IS the controller: owns model data, evaluates availability,
    /// pushes changes via event. View rendering is delegated to ItemCardElement — the controller
    /// creates cards and calls SetData(), never touches raw Q() selectors itself.
    /// In MVP pattern this class IS the controller for optical stock.
    /// </summary>
    public class StockShopController : MonoBehaviour
    {
        [SerializeField] private ShopAppView _view;               // Hosts the shop UI panel — queries elements from this root
        [SerializeField] private SItemCatalog _itemCatalog;            // Single source of truth for all purchasable items



        private ReputationManager _repManager;                         // Cached during Start to avoid repeated static lookups
        private HashSet<UnlockType> _nextLevelUnlocks = new();        // Precomputed unlocks at rep+1 for Preview gating
        private List<ShopItemModel> _items = new();                   // Current shop state — immutable from outside
        private bool _panelVisible;                                   // DeliveryArrived refresh only while the shop panel is open

        // === Active Filter State ===

        private ItemCategory? _activeFilter;                           // Null = show all; set by chip click to narrow item list

        // === Model Types ===

        /// <summary>State machine for card rendering: Available=buyable, Preview=greyed+lockIcon, Locked=hidden.</summary>
        public enum AvailabilityState { Available, Preview, Locked }

        public bool IsViewVisible => _view.IsVisible;

        [Serializable]
        public struct ShopItemModel
        {
            public string ItemId;                // Key into _itemCatalog and the inventory pools
            public string DisplayName;           // Label shown on card
            public float BaseCost;               // Wallet deduction amount
            public ItemCategory Category;        // Wallet transaction tracking / UI badge
            public int OwnedQuantity;            // Quantity in boxed inventory (updated after purchase)
            public AvailabilityState State;      // Drives card appearance and button interactivity
        }

        /// <summary>Flat view-model row for the sidebar inventory list.
        /// Pre-merged across all 3 pools so the view has no dependency on the inventory service.</summary>
        public struct InventoryDisplayRow
        {
            public string DisplayName;
            public int InTransit;
            public int Boxed;
            public int OnShelf;
        }

        // === Unity Lifecycle ===

        private void Start()
        {
            _repManager = EconomyManager.Instance?.ReputationManager;

            _view.OnBuyRequested += HandleBuyClicked;
            _view.OnFilterRequested += OnFilterChipped;

            if (_repManager != null)
                _repManager.OnLevelUp += OnRepLevelChanged;  // Subscribe for live availability updates on level-up

            // 08: deliveries arrive via the bus; shelf stock changes refresh by polling (OnShelfStockChanged dropped — one consumer).
            GameCompositionRoot.Instance?.EventBus?.Subscribe<DeliveryArrivedDomainEvent>(OnDeliveryArrived);
        }

        private void OnDestroy()
        {
            if (_repManager != null)
                _repManager.OnLevelUp -= OnRepLevelChanged;  // Prevent memory leak / stale subscriptions

            GameCompositionRoot.Instance?.EventBus?.Unsubscribe<DeliveryArrivedDomainEvent>(OnDeliveryArrived);
        }

        private void OnDeliveryArrived(DeliveryArrivedDomainEvent evt)
        {
            if (!_panelVisible) return;  // Only refresh the visible panel; ShowShop() evaluates on open
            EvaluateAndNotify();
        }




        /// <summary>Render full shop view from current model state. Replaces filter chips + cards — called on every OnItemsChanged event.</summary>
        private void RenderShop()
        {
            RenderFilterChips();  // Build filter chips from catalog unlock types before rendering item cards

            List<ShopItemModel> itemsToRender = _activeFilter.HasValue
                ? _items.Where(i => i.Category == _activeFilter.Value).ToList()  // Apply active category filter — LINQ where instead of manual loop for readability
                : _items;                                                 // Null filter means show all unlocked + preview items

            int currentRep = _repManager != null ? _repManager.CurrentLevel : 0;
            _view.RenderItems(itemsToRender, currentRep);

            float balance = EconomyManager.Instance?.WalletBalance ?? 0f;
            _view.RenderSidebar(balance, BuildInventoryRows());  // Keep sidebar in sync with every shop refresh
        }

        /// <summary>Merge all 3 inventory pools into flat display rows keyed by item ID.
        /// Resolves display names from the catalog — falls back to raw ID if item not found.</summary>
        private List<InventoryDisplayRow> BuildInventoryRows()
        {
            var rows = new List<InventoryDisplayRow>();
            var inv = GameCompositionRoot.Instance?.Inventory;
            if (inv == null) return rows;

            var inTransit = inv.GetInTransitItems();
            var boxed = inv.GetBoxedItems();
            var onShelf = inv.GetOnShelfItems();

            // Union of all IDs that appear in any pool
            var allIds = new HashSet<string>();
            foreach (var s in inTransit) allIds.Add(s.ItemId);
            foreach (var s in boxed) allIds.Add(s.ItemId);
            foreach (var s in onShelf) allIds.Add(s.ItemId);

            foreach (string id in allIds)
            {
                string name = _itemCatalog?.items
                    .FirstOrDefault(i => i.itemId == id)?.displayName ?? id;

                rows.Add(new InventoryDisplayRow
                {
                    DisplayName = name,
                    InTransit = inTransit.FirstOrDefault(s => s.ItemId == id).Quantity,
                    Boxed = boxed.FirstOrDefault(s => s.ItemId == id).Quantity,
                    OnShelf = onShelf.FirstOrDefault(s => s.ItemId == id).Quantity,
                });
            }

            return rows;
        }

        // === Filter Chips ===

        /// <summary>Extracts unique unlockable categories from catalog, creates filter chips for unlocked + preview ones.</summary>
        private void RenderFilterChips()
        {
            HashSet<UnlockType> visibleUnlocks = GetVisibleUnlocks();  // Precompute which unlocks to show (unlocked + preview only)
            if (visibleUnlocks.Count == 0) return;  // Nothing unlockable yet — no chips needed

            // Group catalog items by unique UnlockType, skip None (always available — no chip needed)
            HashSet<UnlockType> uniqueUnlocks = _itemCatalog.items
                .Where(i => i.requiredUnlock != UnlockType.None)
                .Select(i => i.requiredUnlock)
                .Distinct()
                .Where(u => visibleUnlocks.Contains(u))  // Only show unlocks that are either unlocked or previewable
                .ToHashSet();

            _view.RenderFilters(uniqueUnlocks, _itemCatalog, _repManager, _activeFilter);
        }

        /// <summary>Return unlocks visible as chips: already unlocked (clickable) + preview at next rep level (greyed).</summary>
        private HashSet<UnlockType> GetVisibleUnlocks()
        {
            var visible = new HashSet<UnlockType>();
            if (_repManager == null) return visible;

            // Rebuild unlocked set from reputation table — _unlockedFeatures is private on ReputationManager
            for (int i = 0; i < _repManager.Table.levels.Length; i++)
            {
                var level = _repManager.Table.levels[i];
                if (level.level <= _repManager.CurrentLevel)  // Levels at or below current rep are unlocked
                    foreach (var u in level.unlocks) visible.Add(u);

                if (level.level > _repManager.CurrentLevel) break;  // Tables ordered by level — no need to scan further
            }

            foreach (var unlock in _nextLevelUnlocks)  // Preview unlocks at next rep level
                visible.Add(unlock);

            return visible;
        }

        /// <summary>Handle filter chip click — set active category and re-render shop items.</summary>
        private void OnFilterChipped(ItemCategory category)  // Strongly typed enum from chip — no parsing needed
        {
            _activeFilter = _activeFilter == category ? null : category;  // Toggle: click same chip again clears filter

            RenderShop();  // Re-render chips + items with new filter state applied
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
            var inv = GameCompositionRoot.Instance?.Inventory;

            foreach (SGlassesItemDefinition item in _itemCatalog.items)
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

            // Always update items and re-render. Inventory changes (like in-transit or shelf stock)
            // require the sidebar to update, even if the item catalog availability states haven't changed.
            _items = newItems;
            RenderShop();
        }

        /// <summary>Short-circuit: skip reputation table scan when already at max level.</summary>
        private bool HasNextRep(int currentRep, SReputationTable table) =>
            currentRep < table.levels[table.levels.Length - 1].level;

        /// <summary>Factory — keeps ShopItemModel construction consistent across EvaluateAndNotify and future extensions.</summary>
        private ShopItemModel CreateModel(SGlassesItemDefinition item, int owned, AvailabilityState state) =>
            new() { ItemId = item.itemId, DisplayName = item.displayName, BaseCost = item.baseCost, Category = item.category, OwnedQuantity = owned, State = state };

        // === Buy Handler ===

        /// <summary>Route from UI card click → TryOrderItem → re-render on success. Separates view callback from business logic.</summary>
        private void HandleBuyClicked(ShopItemModel item)
        {
            bool result = TryOrderItem(item);  // Execute purchase — controller owns the business logic, view just triggers it
            if (result) RenderShop();  // Re-render on success — reflects updated owned quantities and wallet balance
        }

        // === Visibility ===

        public void ShowShop()
        {
            _panelVisible = true;
            EvaluateAndNotify();
            _view.ShowInventorySidebar();
        }

        public void HideShop()
        {
            _panelVisible = false;
            _view.ClearShop();
            _view.ClearFilters();
        }

        /// <summary>Atomic purchase flow: deduct money → add to inventory. Rejects if either step fails — no partial mutation.</summary>
        public bool TryOrderItem(ShopItemModel item)
        {
            if (item.State != AvailabilityState.Available) return false;  // Block Preview/Locked purchases at UI layer too

            EconomyManager econ = EconomyManager.Instance;
            var inv = GameCompositionRoot.Instance?.Inventory;
            if (econ == null || inv == null) return false;

            // Spend first — wallet check is the cheap/fail-fast gate; OrderItems does NOT call Spend internally
            if (!econ.Spend(item.BaseCost, item.Category, $"Order: {item.DisplayName}"))
                return false;

            bool success = inv.OrderItems(item.ItemId, 1);
            if (!success) return false;

            // 08 decision 6: ordering publishes ItemOrderedDomainEvent on the bus.
            GameCompositionRoot.Instance?.EventBus?.Publish(new ItemOrderedDomainEvent(item.ItemId, 1, (decimal)item.BaseCost, false));

            int idx = _items.FindIndex(x => x.ItemId == item.ItemId);
            if (idx >= 0)
            {
                var copy = _items[idx];  // Struct assignment — list indexer returns a value copy
                copy.OwnedQuantity = inv.GetBoxedQuantity(item.ItemId);
                _items[idx] = copy;       // Reassign to persist the update
            }

            RenderShop();  // Push updated quantity to UI
            return true;
        }
    }
}
