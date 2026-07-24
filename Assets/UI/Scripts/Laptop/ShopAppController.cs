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
    ///
    /// In MVP pattern this class IS the controller: owns model data, evaluates availability,
    /// pushes changes via event. View rendering is delegated to ItemCardElement — the controller
    /// creates cards and calls SetData(), never touches raw Q() selectors itself.
    /// </summary>
    public class ShopAppController : MonoBehaviour
    {
        [SerializeField] private UIDocument _uiDocument;               // Hosts the shop UI panel — queries elements from this root
        [SerializeField] private SItemCatalog _itemCatalog;            // Single source of truth for all purchasable items

        // === Model Data ===

        private ReputationManager _repManager;                         // Cached during Start to avoid repeated static lookups
        private HashSet<UnlockType> _nextLevelUnlocks = new();        // Precomputed unlocks at rep+1 for Preview gating
        private List<ShopItemModel> _items = new();                   // Current shop state — immutable from outside

        /// <summary>Fired whenever item list changes (new eval, purchase, level-up). View subscribes to re-render.</summary>
        public event Action<List<ShopItemModel>> OnItemsChanged;

        // === View Elements ===

        [SerializeField] private VisualTreeAsset _itemCardUxml;        // UXML template cloned per item (ItemCard.uxml)
        private VisualElement _shopContainer;                          // Parent element where cards are placed
        private ScrollView _filterScrollView;                          // Hosts category filter chips — queried from root UXML

        // === Active Filter State ===

        private ItemCategory? _activeFilter;                           // Null = show all; set by chip click to narrow item list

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

        private void Start()
        {
            _repManager = EconomyManager.Instance?.ReputationManager;
        }

        private void OnEnable()
        {
            if (_uiDocument != null && _uiDocument.rootVisualElement != null) SetupView();  // Grab UI elements once per panel open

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

        // === View Setup ===

        /// <summary>Caches shop + filter containers from root UXML. Called once per panel open.</summary>
        private void SetupView()
        {
            _shopContainer = _uiDocument.rootVisualElement.Q<VisualElement>("ShopItemsContainer");  // Query the known parent element from UI Builder hierarchy for item cards
            if (_shopContainer != null) _shopContainer.Clear();  // Clear stale cards before first render — prevents duplicate entries on re-open

            _filterScrollView = _uiDocument.rootVisualElement.Q<ScrollView>("filterScrollView");  // Query filter chip container defined in ShopUXML.uxml
        }

        /// <summary>Render full shop view from current model state. Replaces filter chips + cards — called on every OnItemsChanged event.</summary>
        private void RenderShop()
        {
            if (_shopContainer == null || _itemCardUxml == null) return;  // Guard against missing UI reference or template (both set in Inspector)

            _shopContainer.Clear();  // Remove old cards before re-rendering — simple O(n) replacement instead of expensive diffing
            RenderFilterChips();  // Build filter chips from catalog unlock types before rendering item cards

            IEnumerable<ShopItemModel> itemsToRender = _activeFilter.HasValue
                ? _items.Where(i => i.Category == _activeFilter.Value)  // Apply active category filter — LINQ where instead of manual loop for readability
                : _items;                                                 // Null filter means show all unlocked + preview items

            foreach (ShopItemModel item in itemsToRender)
                CreateItemCard(item);  // Delegate all card rendering to ItemCardElement — controller only provides data + buy handler
        }

        /// <summary>Creates a single card from UXML and binds it to this shop instance.
        /// ItemCardElement owns its own UI elements (icon, name, price, button). Controller only supplies data and the buy callback.</summary>
        private void CreateItemCard(ShopItemModel item)
        {
            VisualElement cardWrapper = new VisualElement();  // Per-card container — keeps cloned DOM nodes scoped to this single item
            _shopContainer.Add(cardWrapper);                    // Add to DOM tree — ItemCardElement.CloneTree writes into this element as parent
            _itemCardUxml.CloneTree(cardWrapper);               // Instantiate card structure from UXML — UI Builder handles layout, styling

            ItemCardElement card = new ItemCardElement();       // Create the controller for this card's sub-UI
            card.BindTemplate(_itemCardUxml);                 // Wire internal references (icon, nameLabel, priceLabel, buyButton) after CloneTree

            bool canAfford = EconomyManager.Instance != null && EconomyManager.Instance.WalletBalance >= item.BaseCost;  // Wallet check before rendering determines initial button state
            card.SetData(item.DisplayName, (int)item.BaseCost, null, canAfford);  // Populate fields — ItemCardElement handles styling/animation internally

            switch (item.State)
            {
                case AvailabilityState.Available:
                    if (canAfford)
                        card.OnBuyClicked += () => HandleBuyClicked(item);  // Bind click callback — captured item creates closure per card instance
                    break;

                case AvailabilityState.Preview:
                    // ItemCardElement already greyed out the price via SetData(canAfford=false)
                    card.SetUnlockInfo($"unlocks at rep {_repManager.CurrentLevel + 1}");  // Delegated to view — keeps element access encapsulated
                    break;

                case AvailabilityState.Locked:
                    cardWrapper.style.display = DisplayStyle.None;  // Hide completely from DOM — more performant than opacity(0) and saves click processing
                    return;  // Skip remaining setup — this card is invisible
            }
        }

        // === Filter Chips ===

        /// <summary>Extracts unique unlockable categories from catalog, creates filter chips for unlocked + preview ones.</summary>
        private void RenderFilterChips()
        {
            if (_filterScrollView == null || _itemCatalog == null) return;  // No filter container or catalog — skip chip rendering

            _filterScrollView.Clear();  // Remove stale chips on every render — prevents duplicates from repeated evaluations

            HashSet<UnlockType> visibleUnlocks = GetVisibleUnlocks();  // Precompute which unlocks to show (unlocked + preview only)
            if (visibleUnlocks.Count == 0) return;  // Nothing unlockable yet — no chips needed

            // Group catalog items by unique UnlockType, skip None (always available — no chip needed)
            HashSet<UnlockType> uniqueUnlocks = _itemCatalog.items
                .Where(i => i.requiredUnlock != UnlockType.None)
                .Select(i => i.requiredUnlock)
                .Distinct()
                .Where(u => visibleUnlocks.Contains(u))  // Only show unlocks that are either unlocked or previewable
                .ToHashSet();

            foreach (UnlockType unlock in uniqueUnlocks)
            {
                string label = CategoryToChipLabel(unlock);  // Human-readable name from category mapping
                bool isUnlocked = _repManager.IsUnlocked(unlock);  // Check reputation manager directly — cleaner than tracking state locally
                _filterScrollView.Add(CreateFilterChip(label, unlock, isUnlocked));
            }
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

        /// <summary>Create a single FilterChipElement with label, category mapping, and click handler.</summary>
        private FilterChipElement CreateFilterChip(string label, UnlockType unlockType, bool isUnlocked)
        {
            ItemCategory sampleCat = _itemCatalog.items.First(i => i.requiredUnlock == unlockType).category;  // Pick first matching item as filter key — guaranteed to exist (validated by uniqueUnlocks filter above)

            FilterChipElement chip = new FilterChipElement();  // New chip instance per iteration
            chip.BindTemplate(_itemCardUxml, label, sampleCat);  // Bind chip with enum — no ToString/Parse needed

            chip.SetActive(isUnlocked);  // Active/unlocked chips get primary styling, preview chips stay greyed out

            chip.OnFilterClicked += (catId) => OnFilterChipped(catId);  // Bind click handler — triggers re-render with new active filter
            return chip;
        }

        /// <summary>Map UnlockType to human-readable chip label using predefined category names.</summary>
        private string CategoryToChipLabel(UnlockType unlock)
        {
            switch (unlock)
            {
                case UnlockType.MetalFrames: return "Metal Frames";
                case UnlockType.PremiumAcetate: return "Premium Acetate";
                case UnlockType.BlueCutLenses: return "Blue Cut Lenses";
                case UnlockType.PhotochromicLenses: return "Photochromic";
                default: return unlock.ToString();  // Fallback for any new unlock types — prevents null crashes
            }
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
            InventoryManager inv = InventoryManager.Instance;

            foreach (SItemDefinition item in _itemCatalog.items)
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
                OnItemsChanged?.Invoke(_items);  // Push model to view — view re-renders from full list each time
            }
        }

        /// <summary>Short-circuit: skip reputation table scan when already at max level.</summary>
        private bool HasNextRep(int currentRep, SReputationTable table) =>
            currentRep < table.levels[table.levels.Length - 1].level;

        /// <summary>Factory — keeps ShopItemModel construction consistent across EvaluateAndNotify and future extensions.</summary>
        private ShopItemModel CreateModel(SItemDefinition item, int owned, AvailabilityState state) =>
            new() { ItemId = item.itemId, DisplayName = item.displayName, BaseCost = item.baseCost, Category = item.category, OwnedQuantity = owned, State = state };

        // === Buy Handler ===

        /// <summary>Route from UI card click → TryOrderItem → re-render on success. Separates view callback from business logic.</summary>
        private void HandleBuyClicked(ShopItemModel item)
        {
            bool result = TryOrderItem(item);  // Execute purchase — controller owns the business logic, view just triggers it
            if (result) RenderShop();  // Re-render on success — reflects updated owned quantities and wallet balance
        }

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
