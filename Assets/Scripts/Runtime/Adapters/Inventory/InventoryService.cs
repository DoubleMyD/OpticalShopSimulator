using System;
using System.Collections.Generic;
using System.Linq;
using OpticalShop.Adapters.Events;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Stations.Cutter;

namespace OpticalShop.Adapters.Inventory
{
    /// <summary>Quantity snapshot returned by pool queries.</summary>
    public struct InventoryPoolStack
    {
        public string ItemId { get; }
        public int Quantity { get; }

        public InventoryPoolStack(string itemId, int quantity)
        {
            ItemId = itemId;
            Quantity = quantity;
        }
    }

    /// <summary>
    /// Unified inventory service implementing <see cref="IInventoryService"/> across all Master GDD §§2.1, 4, 7.2, 12,
    /// D17, D19, and 20.1 pools: InTransit, Boxed, OnShelf, Backroom, ImpulseRack, and ReservedOrders (Cutter Tray).
    /// </summary>
    public class InventoryService : IInventoryService
    {
        private sealed class ShelfSlotState
        {
            public string ShelfId;
            public int SlotIndex;
            public string ItemId;
            public int Quantity;
        }

        private sealed class ReservedOrderEntry
        {
            public string OrderId;
            public string FrameItemId;
            public string LensItemId;
            public bool FrameReservedFromShelf;
            public bool LensReservedFromShelf;
            public bool IsFrameConsumed;
            public bool IsLensConsumed;
            public int SpareLensRetriesUsed;

            public ReservedOrderStock ToSnapshot()
            {
                return new ReservedOrderStock(
                    OrderId,
                    FrameItemId,
                    LensItemId,
                    FrameReservedFromShelf,
                    LensReservedFromShelf,
                    IsFrameConsumed,
                    IsLensConsumed,
                    SpareLensRetriesUsed);
            }
        }

        private readonly IDomainEventBus _eventBus;
        private readonly UnityDomainEventBus _bus;
        private MorningTransitionResult _pendingEventDrivenMorningResult;

        private readonly Dictionary<string, int> _inTransit = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _boxed = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<string, ShelfSlotState> _shelfSlots = new Dictionary<string, ShelfSlotState>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _backroom = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly int[] _impulseRack = new int[InventoryPoolRules.IMPULSE_RACK_SLOT_COUNT];
        private readonly Dictionary<string, ReservedOrderEntry> _reservedOrders = new Dictionary<string, ReservedOrderEntry>(StringComparer.Ordinal);

        private bool _day1StarterInitialized;

        public InventoryService(IDomainEventBus eventBus)
        {
            _eventBus = eventBus;
            _bus = eventBus as UnityDomainEventBus;
        }

        // === InTransit (Order cap: max 50 units/SKU/night; no shipping fee) ===

        public bool OrderItems(string itemId, int quantity)
        {
            _pendingEventDrivenMorningResult = null;
            if (string.IsNullOrWhiteSpace(itemId) || quantity <= 0)
                return false;

            _inTransit.TryGetValue(itemId, out int current);
            if (current + quantity > InventoryPoolRules.MAX_NIGHTLY_ORDER_PER_SKU)
                return false;

            _inTransit[itemId] = current + quantity;
            return true;
        }

        public int GetInTransitQuantity(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId))
                return 0;

            return _inTransit.TryGetValue(itemId, out int qty) ? qty : 0;
        }

        public int GetRemainingNightlyOrderAllowance(string itemId)
        {
            return Math.Max(0, InventoryPoolRules.MAX_NIGHTLY_ORDER_PER_SKU - GetInTransitQuantity(itemId));
        }

        public IReadOnlyDictionary<string, int> GetInTransitQuantities()
        {
            return new Dictionary<string, int>(_inTransit, StringComparer.Ordinal);
        }

        public List<InventoryPoolStack> GetInTransitItems()
        {
            return _inTransit
                .OrderBy(kvp => kvp.Key, StringComparer.Ordinal)
                .Select(kvp => new InventoryPoolStack(kvp.Key, kvp.Value))
                .ToList();
        }

        // === Boxed ===

        public int GetBoxedQuantity(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId))
                return 0;

            return _boxed.TryGetValue(itemId, out int qty) ? qty : 0;
        }

        public IReadOnlyDictionary<string, int> GetBoxedQuantities()
        {
            return new Dictionary<string, int>(_boxed, StringComparer.Ordinal);
        }

        public List<InventoryPoolStack> GetBoxedItems()
        {
            return _boxed
                .OrderBy(kvp => kvp.Key, StringComparer.Ordinal)
                .Select(kvp => new InventoryPoolStack(kvp.Key, kvp.Value))
                .ToList();
        }

        public IReadOnlyList<DeliveryBoxManifest> BuildBoxedDeliveryManifests()
        {
            return BuildManifestsFromMap(_boxed);
        }

        public int GetTotalBoxCount()
        {
            return BuildBoxedDeliveryManifests().Count;
        }

        public bool TryTakeFromBoxed(string itemId, int quantity = 1)
        {
            if (string.IsNullOrWhiteSpace(itemId) || quantity <= 0)
                return false;

            if (!_boxed.TryGetValue(itemId, out int current) || current < quantity)
                return false;

            int remaining = current - quantity;
            if (remaining <= 0)
                _boxed.Remove(itemId);
            else
                _boxed[itemId] = remaining;

            return true;
        }

        public bool TryUnpackCutterHeadToRack(string itemId, ShopProgressionState progression)
        {
            if (progression == null || !InventoryPoolRules.IsCutterHeadItem(itemId))
                return false;

            if (!TryMapCutterHeadType(itemId, out var headType))
                return false;

            if (progression.SpareCutterHeads.Count >= InventoryPoolRules.MAX_CUTTER_HEAD_RACK_SLOTS)
                return false;

            if (!TryTakeFromBoxed(itemId, InventoryPoolRules.CUTTER_HEAD_UNITS_PER_BOX))
                return false;

            progression.AddSpareCutterHead(new TestinaHead(headType));
            return true;
        }

        /// <summary>Drains all boxed stacks (legacy helper retained for compatibility).</summary>
        public List<InventoryPoolStack> DrainBoxedItems()
        {
            var drained = GetBoxedItems();
            _boxed.Clear();
            return drained;
        }

        // === OnShelf (6 slots/unit, 10 units/slot) ===

        public int GetShelfQuantity(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId))
                return 0;

            int total = 0;
            foreach (var slot in _shelfSlots.Values)
            {
                if (string.Equals(slot.ItemId, itemId, StringComparison.Ordinal))
                    total += slot.Quantity;
            }
            return total;
        }

        public IReadOnlyList<ShelfSlotRecord> GetShelfSlots()
        {
            return _shelfSlots.Values
                .Where(s => s.Quantity > 0 && !string.IsNullOrWhiteSpace(s.ItemId))
                .OrderBy(s => s.ShelfId, StringComparer.Ordinal)
                .ThenBy(s => s.SlotIndex)
                .Select(s => new ShelfSlotRecord(s.ShelfId, s.SlotIndex, s.ItemId, s.Quantity))
                .ToList();
        }

        public List<InventoryPoolStack> GetOnShelfItems()
        {
            var grouped = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var slot in _shelfSlots.Values)
            {
                if (slot.Quantity <= 0 || string.IsNullOrWhiteSpace(slot.ItemId))
                    continue;

                grouped.TryGetValue(slot.ItemId, out int current);
                grouped[slot.ItemId] = current + slot.Quantity;
            }

            return grouped
                .OrderBy(kvp => kvp.Key, StringComparer.Ordinal)
                .Select(kvp => new InventoryPoolStack(kvp.Key, kvp.Value))
                .ToList();
        }

        public bool TryStockShelf(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId) || GetBoxedQuantity(itemId) <= 0)
                return false;

            var existingPartial = _shelfSlots.Values
                .Where(s => string.Equals(s.ItemId, itemId, StringComparison.Ordinal)
                            && s.Quantity < InventoryPoolRules.MAX_UNITS_PER_SHELF_SLOT)
                .OrderBy(s => s.ShelfId, StringComparer.Ordinal)
                .ThenBy(s => s.SlotIndex)
                .FirstOrDefault();

            if (existingPartial != null)
            {
                return TryStockShelfSlot(existingPartial.ShelfId, existingPartial.SlotIndex, itemId, 1, consumeFromBoxed: true);
            }

            for (int shelfNum = 1; shelfNum <= InventoryPoolRules.MAX_SHELF_UNITS; shelfNum++)
            {
                string shelfId = $"shelf_{shelfNum:D2}";
                for (int slotIdx = 0; slotIdx < InventoryPoolRules.SLOTS_PER_SHELF_UNIT; slotIdx++)
                {
                    string key = BuildShelfSlotKey(shelfId, slotIdx);
                    if (!_shelfSlots.ContainsKey(key))
                    {
                        return TryStockShelfSlot(shelfId, slotIdx, itemId, 1, consumeFromBoxed: true);
                    }
                }
            }

            return false;
        }

        public bool TryStockShelfSlot(string shelfId, int slotIndex, string itemId, int quantity = 1, bool consumeFromBoxed = true)
        {
            if (string.IsNullOrWhiteSpace(shelfId) || string.IsNullOrWhiteSpace(itemId) || quantity <= 0)
                return false;

            if (slotIndex < 0 || slotIndex >= InventoryPoolRules.SLOTS_PER_SHELF_UNIT)
                return false;

            string key = BuildShelfSlotKey(shelfId, slotIndex);
            if (_shelfSlots.TryGetValue(key, out var slot))
            {
                if (!string.Equals(slot.ItemId, itemId, StringComparison.Ordinal))
                    return false;

                if (slot.Quantity + quantity > InventoryPoolRules.MAX_UNITS_PER_SHELF_SLOT)
                    return false;
            }
            else if (quantity > InventoryPoolRules.MAX_UNITS_PER_SHELF_SLOT)
            {
                return false;
            }

            if (consumeFromBoxed && !TryTakeFromBoxed(itemId, quantity))
                return false;

            if (slot != null)
            {
                slot.Quantity += quantity;
            }
            else
            {
                _shelfSlots[key] = new ShelfSlotState
                {
                    ShelfId = shelfId,
                    SlotIndex = slotIndex,
                    ItemId = itemId,
                    Quantity = quantity
                };
            }

            _eventBus?.Publish(new ItemPlacedOnShelfDomainEvent(itemId, slotIndex));

            return true;
        }

        public bool TryAddToShelf(string itemId, int quantity, string shelfId = InventoryPoolRules.DEFAULT_SHELF_ID)
        {
            if (string.IsNullOrWhiteSpace(itemId) || string.IsNullOrWhiteSpace(shelfId) || quantity <= 0)
                return false;

            // Validate capacity before mutating any slot
            int capacityRemaining = 0;
            for (int i = 0; i < InventoryPoolRules.SLOTS_PER_SHELF_UNIT; i++)
            {
                string key = BuildShelfSlotKey(shelfId, i);
                if (!_shelfSlots.TryGetValue(key, out var existing))
                {
                    capacityRemaining += InventoryPoolRules.MAX_UNITS_PER_SHELF_SLOT;
                }
                else if (string.Equals(existing.ItemId, itemId, StringComparison.Ordinal))
                {
                    capacityRemaining += Math.Max(0, InventoryPoolRules.MAX_UNITS_PER_SHELF_SLOT - existing.Quantity);
                }
            }

            if (capacityRemaining < quantity)
                return false;

            int remainingToPlace = quantity;

            // Fill matching partial slots first
            for (int i = 0; i < InventoryPoolRules.SLOTS_PER_SHELF_UNIT && remainingToPlace > 0; i++)
            {
                string key = BuildShelfSlotKey(shelfId, i);
                if (_shelfSlots.TryGetValue(key, out var existing)
                    && string.Equals(existing.ItemId, itemId, StringComparison.Ordinal)
                    && existing.Quantity < InventoryPoolRules.MAX_UNITS_PER_SHELF_SLOT)
                {
                    int add = Math.Min(remainingToPlace, InventoryPoolRules.MAX_UNITS_PER_SHELF_SLOT - existing.Quantity);
                    existing.Quantity += add;
                    remainingToPlace -= add;
                }
            }

            // Fill empty slots next
            for (int i = 0; i < InventoryPoolRules.SLOTS_PER_SHELF_UNIT && remainingToPlace > 0; i++)
            {
                string key = BuildShelfSlotKey(shelfId, i);
                if (!_shelfSlots.ContainsKey(key))
                {
                    int add = Math.Min(remainingToPlace, InventoryPoolRules.MAX_UNITS_PER_SHELF_SLOT);
                    _shelfSlots[key] = new ShelfSlotState
                    {
                        ShelfId = shelfId,
                        SlotIndex = i,
                        ItemId = itemId,
                        Quantity = add
                    };
                    remainingToPlace -= add;
                }
            }

            bool placedAll = remainingToPlace == 0;
            if (placedAll)
            {
                _eventBus?.Publish(new ItemPlacedOnShelfDomainEvent(itemId, 0));
            }

            return placedAll;
        }

        public bool HasStockOnShelf(string itemId) => GetShelfQuantity(itemId) > 0;

        public bool ConsumeFromShelf(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId))
                return false;

            var targetSlot = _shelfSlots.Values
                .Where(s => string.Equals(s.ItemId, itemId, StringComparison.Ordinal) && s.Quantity > 0)
                .OrderBy(s => s.ShelfId, StringComparer.Ordinal)
                .ThenBy(s => s.SlotIndex)
                .FirstOrDefault();

            if (targetSlot == null)
                return false;

            targetSlot.Quantity--;
            if (targetSlot.Quantity <= 0)
            {
                _shelfSlots.Remove(BuildShelfSlotKey(targetSlot.ShelfId, targetSlot.SlotIndex));
            }

            return true;
        }

        // === Backroom (unlimited capacity) ===

        public int GetBackroomQuantity(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId))
                return 0;

            return _backroom.TryGetValue(itemId, out int qty) ? qty : 0;
        }

        public IReadOnlyDictionary<string, int> GetBackroomQuantities()
        {
            return new Dictionary<string, int>(_backroom, StringComparer.Ordinal);
        }

        public void AddToBackroom(string itemId, int quantity)
        {
            _pendingEventDrivenMorningResult = null;
            if (string.IsNullOrWhiteSpace(itemId) || quantity <= 0)
                return;

            _backroom.TryGetValue(itemId, out int current);
            _backroom[itemId] = current + quantity;
        }

        public bool TryConsumeFromBackroom(string itemId, int quantity = 1)
        {
            if (string.IsNullOrWhiteSpace(itemId) || quantity <= 0)
                return false;

            if (!_backroom.TryGetValue(itemId, out int current) || current < quantity)
                return false;

            int remaining = current - quantity;
            if (remaining <= 0)
                _backroom.Remove(itemId);
            else
                _backroom[itemId] = remaining;

            return true;
        }

        // === ImpulseRack (3 slots: acc_microfiber, acc_spray, acc_case; up to 10 units/slot) ===

        public int GetImpulseRackQuantity(string itemId)
        {
            if (!InventoryPoolRules.TryGetImpulseSlotIndex(itemId, out int slotIndex))
                return 0;

            return _impulseRack[slotIndex];
        }

        public IReadOnlyList<ImpulseRackSlotRecord> GetImpulseRackSlots()
        {
            var result = new List<ImpulseRackSlotRecord>(InventoryPoolRules.IMPULSE_RACK_SLOT_COUNT);
            for (int i = 0; i < InventoryPoolRules.IMPULSE_RACK_SLOT_COUNT; i++)
            {
                if (_impulseRack[i] <= 0)
                    continue;

                string itemId = InventoryPoolRules.GetImpulseItemIdForSlot(i);
                if (!string.IsNullOrEmpty(itemId))
                {
                    result.Add(new ImpulseRackSlotRecord(i, itemId, _impulseRack[i]));
                }
            }
            return result;
        }

        public bool TryStockImpulseRack(string itemId, int quantity = 1, bool consumeFromBoxed = true)
        {
            if (quantity <= 0 || !InventoryPoolRules.TryGetImpulseSlotIndex(itemId, out int slotIndex))
                return false;

            if (_impulseRack[slotIndex] + quantity > InventoryPoolRules.MAX_UNITS_PER_IMPULSE_SLOT)
                return false;

            if (consumeFromBoxed && !TryTakeFromBoxed(itemId, quantity))
                return false;

            _impulseRack[slotIndex] += quantity;

            _eventBus?.Publish(new ItemPlacedOnShelfDomainEvent(itemId, slotIndex));

            return true;
        }

        public bool TryConsumeImpulseAccessory(string itemId)
        {
            if (!InventoryPoolRules.TryGetImpulseSlotIndex(itemId, out int slotIndex))
                return false;

            if (_impulseRack[slotIndex] <= 0)
                return false;

            _impulseRack[slotIndex]--;
            return true;
        }

        public int AutoRefillImpulseRackFromBackroom()
        {
            int totalRefilled = 0;

            for (int slotIndex = 0; slotIndex < InventoryPoolRules.IMPULSE_RACK_SLOT_COUNT; slotIndex++)
            {
                string itemId = InventoryPoolRules.GetImpulseItemIdForSlot(slotIndex);
                if (string.IsNullOrEmpty(itemId))
                    continue;

                int space = InventoryPoolRules.MAX_UNITS_PER_IMPULSE_SLOT - _impulseRack[slotIndex];
                if (space <= 0)
                    continue;

                int backroomQty = GetBackroomQuantity(itemId);
                if (backroomQty <= 0)
                    continue;

                int moveQty = Math.Min(space, backroomQty);
                if (TryConsumeFromBackroom(itemId, moveQty))
                {
                    _impulseRack[slotIndex] += moveQty;
                    totalRefilled += moveQty;
                }
            }

            return totalRefilled;
        }

        // === Combined On-Hand Stock ===

        public int GetOnHandQuantity(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId))
                return 0;

            return GetShelfQuantity(itemId) + GetBackroomQuantity(itemId) + GetImpulseRackQuantity(itemId);
        }

        public bool HasOnHandStock(string itemId, int requiredQuantity = 1)
        {
            return requiredQuantity > 0 && GetOnHandQuantity(itemId) >= requiredQuantity;
        }

        // === Order Reservation, Shatter Retry & Cancel Release (GDD §§4, 7.2, D19) ===

        public Result<ReservedOrderStock> ReserveOrderForCutterTray(string orderId, string frameItemId, string lensItemId)
        {
            if (string.IsNullOrWhiteSpace(orderId))
                return Result.Failure<ReservedOrderStock>("Order ID cannot be empty.");
            if (string.IsNullOrWhiteSpace(frameItemId) || string.IsNullOrWhiteSpace(lensItemId))
                return Result.Failure<ReservedOrderStock>("Frame and lens SKUs are required for order reservation.");
            if (_reservedOrders.ContainsKey(orderId))
                return Result.Failure<ReservedOrderStock>($"Order '{orderId}' already has active reserved stock.");

            int framePoolCount = GetShelfQuantity(frameItemId) + GetBackroomQuantity(frameItemId);
            int lensPoolCount = GetShelfQuantity(lensItemId) + GetBackroomQuantity(lensItemId);

            if (string.Equals(frameItemId, lensItemId, StringComparison.Ordinal))
            {
                if (framePoolCount < 2)
                    return Result.Failure<ReservedOrderStock>($"Insufficient stock for '{frameItemId}' (need 2, have {framePoolCount}).");
            }
            else
            {
                if (framePoolCount < 1)
                    return Result.Failure<ReservedOrderStock>($"Out of stock for frame '{frameItemId}'.");
                if (lensPoolCount < 1)
                    return Result.Failure<ReservedOrderStock>($"Out of stock for lens '{lensItemId}'.");
            }

            TryConsumeShelfThenBackroom(frameItemId, out bool frameFromShelf);
            TryConsumeShelfThenBackroom(lensItemId, out bool lensFromShelf);

            var entry = new ReservedOrderEntry
            {
                OrderId = orderId,
                FrameItemId = frameItemId,
                LensItemId = lensItemId,
                FrameReservedFromShelf = frameFromShelf,
                LensReservedFromShelf = lensFromShelf,
                IsFrameConsumed = false,
                IsLensConsumed = false,
                SpareLensRetriesUsed = 0
            };

            _reservedOrders[orderId] = entry;
            return Result.Success(entry.ToSnapshot());
        }

        public bool TryGetReservedOrder(string orderId, out ReservedOrderStock reservation)
        {
            if (!string.IsNullOrWhiteSpace(orderId) && _reservedOrders.TryGetValue(orderId, out var entry))
            {
                reservation = entry.ToSnapshot();
                return true;
            }

            reservation = null;
            return false;
        }

        public IReadOnlyDictionary<string, ReservedOrderStock> GetReservedOrders()
        {
            var copy = new Dictionary<string, ReservedOrderStock>(_reservedOrders.Count, StringComparer.Ordinal);
            foreach (var kvp in _reservedOrders)
            {
                copy[kvp.Key] = kvp.Value.ToSnapshot();
            }
            return copy;
        }

        public Result TryDrawSpareLensForShatter(string orderId)
        {
            if (string.IsNullOrWhiteSpace(orderId) || !_reservedOrders.TryGetValue(orderId, out var entry))
                return Result.Failure($"Reserved order '{orderId}' was not found.");

            if (TryConsumeShelfThenBackroom(entry.LensItemId, out bool lensFromShelf))
            {
                entry.SpareLensRetriesUsed++;
                entry.IsLensConsumed = false;
                entry.LensReservedFromShelf = lensFromShelf;
                return Result.Success();
            }

            // No spare lens exists; the shattered lens in the tray is destroyed and cannot be returned on cancel.
            entry.IsLensConsumed = true;
            return Result.Failure($"No spare '{entry.LensItemId}' lens available in stock for retry.");
        }

        public Result CompleteReservedOrder(string orderId)
        {
            if (string.IsNullOrWhiteSpace(orderId) || !_reservedOrders.Remove(orderId))
                return Result.Failure($"Reserved order '{orderId}' was not found.");

            return Result.Success();
        }

        public Result CancelReservedOrder(string orderId, bool lensAlreadyDestroyed = false)
        {
            if (string.IsNullOrWhiteSpace(orderId) || !_reservedOrders.TryGetValue(orderId, out var entry))
                return Result.Failure($"Reserved order '{orderId}' was not found.");

            _reservedOrders.Remove(orderId);

            if (!entry.IsFrameConsumed)
            {
                AddToBackroom(entry.FrameItemId, 1);
            }

            if (!entry.IsLensConsumed && !lensAlreadyDestroyed)
            {
                AddToBackroom(entry.LensItemId, 1);
            }

            return Result.Success();
        }

        public int ReleaseAllReservedOrdersToStorage(out int releasedFrames, out int releasedLenses)
        {
            releasedFrames = 0;
            releasedLenses = 0;

            if (_reservedOrders.Count == 0)
                return 0;

            foreach (var orderId in _reservedOrders.Keys.OrderBy(k => k, StringComparer.Ordinal).ToList())
            {
                var entry = _reservedOrders[orderId];
                if (!entry.IsFrameConsumed)
                {
                    AddToBackroom(entry.FrameItemId, 1);
                    releasedFrames++;
                }

                if (!entry.IsLensConsumed)
                {
                    AddToBackroom(entry.LensItemId, 1);
                    releasedLenses++;
                }
            }

            _reservedOrders.Clear();
            return releasedFrames + releasedLenses;
        }

        // === Day Lifecycle ===

        public void InitializeDay1StarterBoxes()
        {
            if (_day1StarterInitialized)
                return;

            AddToBoxed(InventoryPoolRules.DAY1_STARTER_FRAME_ID, InventoryPoolRules.DAY1_STARTER_FRAME_QTY);
            AddToBoxed(InventoryPoolRules.DAY1_STARTER_LENS_ID, InventoryPoolRules.DAY1_STARTER_LENS_QTY);
            AddToBoxed(InventoryPoolRules.DAY1_STARTER_ACCESSORY_ID, InventoryPoolRules.DAY1_STARTER_ACCESSORY_QTY);

            _day1StarterInitialized = true;

            int totalUnits = InventoryPoolRules.DAY1_STARTER_FRAME_QTY
                             + InventoryPoolRules.DAY1_STARTER_LENS_QTY
                             + InventoryPoolRules.DAY1_STARTER_ACCESSORY_QTY;
            _eventBus?.Publish(new DeliveryArrivedDomainEvent(3, totalUnits));
        }

        public MorningTransitionResult ProcessMorningTransition()
        {
            if (_pendingEventDrivenMorningResult != null)
            {
                var pending = _pendingEventDrivenMorningResult;
                _pendingEventDrivenMorningResult = null;
                return pending;
            }

            return ProcessMorningTransitionCore();
        }

        private MorningTransitionResult ProcessMorningTransitionCore()
        {
            IReadOnlyList<DeliveryBoxManifest> deliveredBoxes = Array.Empty<DeliveryBoxManifest>();
            int deliveredUnits = 0;

            if (_inTransit.Count > 0)
            {
                deliveredBoxes = BuildManifestsFromMap(_inTransit);
                deliveredUnits = _inTransit.Values.Sum();

                foreach (var kvp in _inTransit)
                {
                    AddToBoxed(kvp.Key, kvp.Value);
                }
                _inTransit.Clear();

                _eventBus?.Publish(new DeliveryArrivedDomainEvent(deliveredBoxes.Count, deliveredUnits));
            }

            // Decision D17: Always refill Impulse Rack from Backroom at Morning start, even when no boxes arrive.
            int refilled = AutoRefillImpulseRackFromBackroom();

            return new MorningTransitionResult(
                deliveredBoxes.Count,
                deliveredUnits,
                refilled,
                deliveredBoxes);
        }

        public void ProcessMorningDeliveries()
        {
            ProcessMorningTransition();
        }

        public void ProcessDeliveriesImmediate()
        {
            if (_inTransit.Count == 0)
                return;

            var deliveredBoxes = BuildManifestsFromMap(_inTransit);
            int deliveredUnits = _inTransit.Values.Sum();

            foreach (var kvp in _inTransit)
            {
                AddToBoxed(kvp.Key, kvp.Value);
            }
            _inTransit.Clear();

            _eventBus?.Publish(new DeliveryArrivedDomainEvent(deliveredBoxes.Count, deliveredUnits));
        }

        public BedtimeSweepResult SweepBoxedToBackroom()
        {
            _pendingEventDrivenMorningResult = null;
            if (_boxed.Count == 0)
                return new BedtimeSweepResult(0, 0);

            int boxCount = BuildBoxedDeliveryManifests().Count;
            int totalUnits = 0;

            foreach (var kvp in _boxed)
            {
                if (string.IsNullOrWhiteSpace(kvp.Key) || kvp.Value <= 0)
                    continue;

                AddToBackroom(kvp.Key, kvp.Value);
                totalUnits += kvp.Value;
            }

            _boxed.Clear();
            return new BedtimeSweepResult(boxCount, totalUnits);
        }

        // === Persistence Sync ===

        public void CaptureToProgression(ShopProgressionState progression)
        {
            if (progression == null)
                return;

            progression.SetShelfSlots(GetShelfSlots());
            progression.SetBackroomCounts(_backroom);
            progression.SetImpulseRackSlots(GetImpulseRackSlots());

            // Persist InTransit plus any un-unpacked Morning Boxed units (e.g. when saving at Day N+1 Morning)
            var pendingAndBoxed = new Dictionary<string, int>(_inTransit, StringComparer.Ordinal);
            foreach (var kvp in _boxed)
            {
                if (string.IsNullOrWhiteSpace(kvp.Key) || kvp.Value <= 0)
                    continue;

                pendingAndBoxed.TryGetValue(kvp.Key, out int existing);
                pendingAndBoxed[kvp.Key] = existing + kvp.Value;
            }
            progression.SetPendingOrders(pendingAndBoxed);
        }

        public void RestoreFromProgression(ShopProgressionState progression)
        {
            _pendingEventDrivenMorningResult = null;
            _inTransit.Clear();
            _boxed.Clear();
            _shelfSlots.Clear();
            _backroom.Clear();
            Array.Clear(_impulseRack, 0, _impulseRack.Length);
            _reservedOrders.Clear();
            _day1StarterInitialized = false;

            if (progression == null)
                return;

            if (progression.ShelfSlots != null)
            {
                foreach (var s in progression.ShelfSlots)
                {
                    if (s == null || string.IsNullOrWhiteSpace(s.ItemId) || s.Quantity <= 0)
                        continue;

                    string shelfId = string.IsNullOrWhiteSpace(s.ShelfId) ? InventoryPoolRules.DEFAULT_SHELF_ID : s.ShelfId;
                    int slotIdx = Math.Max(0, Math.Min(InventoryPoolRules.SLOTS_PER_SHELF_UNIT - 1, s.SlotIndex));
                    int qty = Math.Min(InventoryPoolRules.MAX_UNITS_PER_SHELF_SLOT, s.Quantity);
                    TryStockShelfSlot(shelfId, slotIdx, s.ItemId, qty, consumeFromBoxed: false);
                }
            }

            if (progression.BackroomCounts != null)
            {
                foreach (var kvp in progression.BackroomCounts)
                {
                    if (!string.IsNullOrWhiteSpace(kvp.Key) && kvp.Value > 0)
                        _backroom[kvp.Key] = kvp.Value;
                }
            }

            if (progression.ImpulseRackSlots != null)
            {
                foreach (var slot in progression.ImpulseRackSlots)
                {
                    if (slot == null || string.IsNullOrWhiteSpace(slot.ItemId) || slot.Quantity <= 0)
                        continue;

                    if (InventoryPoolRules.TryGetImpulseSlotIndex(slot.ItemId, out int slotIndex))
                    {
                        _impulseRack[slotIndex] = Math.Min(InventoryPoolRules.MAX_UNITS_PER_IMPULSE_SLOT, slot.Quantity);
                    }
                }
            }

            if (progression.PendingOrders != null)
            {
                foreach (var kvp in progression.PendingOrders)
                {
                    if (!string.IsNullOrWhiteSpace(kvp.Key) && kvp.Value > 0)
                        _inTransit[kvp.Key] = kvp.Value;
                }
            }
        }

        // === Event Bus Wiring ===

        /// <summary>Wires the Morning-phase trigger. Idempotent.</summary>
        public void Attach()
        {
            _bus?.Subscribe<PhaseChangedDomainEvent>(OnPhaseChanged);
        }

        public void Detach()
        {
            _bus?.Unsubscribe<PhaseChangedDomainEvent>(OnPhaseChanged);
        }

        private void OnPhaseChanged(PhaseChangedDomainEvent evt)
        {
            if (evt == null)
                return;

            if (evt.NewPhase == DayPhase.Morning)
            {
                _pendingEventDrivenMorningResult = ProcessMorningTransitionCore();
            }
            else
            {
                _pendingEventDrivenMorningResult = null;
            }
        }

        // === Helpers ===

        private void AddToBoxed(string itemId, int quantity)
        {
            if (string.IsNullOrWhiteSpace(itemId) || quantity <= 0)
                return;

            _boxed.TryGetValue(itemId, out int current);
            _boxed[itemId] = current + quantity;
        }

        private bool TryConsumeShelfThenBackroom(string itemId, out bool consumedFromShelf)
        {
            if (ConsumeFromShelf(itemId))
            {
                consumedFromShelf = true;
                return true;
            }

            if (TryConsumeFromBackroom(itemId, 1))
            {
                consumedFromShelf = false;
                return true;
            }

            consumedFromShelf = false;
            return false;
        }

        private static string BuildShelfSlotKey(string shelfId, int slotIndex)
        {
            return $"{shelfId}::{slotIndex}";
        }

        private static IReadOnlyList<DeliveryBoxManifest> BuildManifestsFromMap(Dictionary<string, int> source)
        {
            var manifests = new List<DeliveryBoxManifest>();
            foreach (var kvp in source.OrderBy(k => k.Key, StringComparer.Ordinal))
            {
                if (string.IsNullOrWhiteSpace(kvp.Key) || kvp.Value <= 0)
                    continue;

                bool isCutterHead = InventoryPoolRules.IsCutterHeadItem(kvp.Key);
                int maxPerBox = isCutterHead
                    ? InventoryPoolRules.CUTTER_HEAD_UNITS_PER_BOX
                    : InventoryPoolRules.MAX_UNITS_PER_DELIVERY_BOX;

                int remaining = kvp.Value;
                while (remaining > 0)
                {
                    int chunk = Math.Min(remaining, maxPerBox);
                    manifests.Add(new DeliveryBoxManifest(kvp.Key, chunk, isCutterHead));
                    remaining -= chunk;
                }
            }
            return manifests;
        }

        private static bool TryMapCutterHeadType(string itemId, out TestinaType headType)
        {
            if (string.Equals(itemId, "testina_steel", StringComparison.Ordinal))
            {
                headType = TestinaType.Steel;
                return true;
            }

            if (string.Equals(itemId, "testina_carbide", StringComparison.Ordinal))
            {
                headType = TestinaType.Carbide;
                return true;
            }

            if (string.Equals(itemId, "testina_diamond", StringComparison.Ordinal))
            {
                headType = TestinaType.Diamond;
                return true;
            }

            headType = TestinaType.Steel;
            return false;
        }
    }
}
