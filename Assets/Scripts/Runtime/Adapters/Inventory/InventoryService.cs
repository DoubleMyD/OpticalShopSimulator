using System;
using System.Collections.Generic;
using System.Linq;
using OpticalShop.Adapters.Events;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Adapters.Inventory
{
    /// <summary>Quantity snapshot returned by the pool queries (the legacy InventoryStack
    /// equivalent — Adapters cannot reference Assembly-CSharp types).</summary>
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
    /// Clean inventory service replacing the legacy InventoryManager singleton
    /// (wayfinder 08). Plain C#, GCR-resolved, three quantity pools — boxed /
    /// in-transit / on-shelf — with no per-item or per-box behavior to model, so
    /// no repository interface: the service IS the repository shape (07 pattern).
    ///
    /// Changes publish on the domain bus (DeliveryArrivedDomainEvent); the service
    /// subscribes PhaseChangedDomainEvent itself — Morning promotes in-transit to
    /// boxed (same pattern as PhysicalStockAdapter). No OnShelfStockChanged-style
    /// static events (02 rule: one consumer, laptop UI polls instead).
    /// </summary>
    public class InventoryService
    {
        /// <summary>Publish target (typed as the port — Subscribe/Unsubscribe are
        /// bus-only, so GCR passes the concrete UnityDomainEventBus).</summary>
        private readonly IDomainEventBus _eventBus;
        private readonly UnityDomainEventBus _bus;

        private readonly Dictionary<string, int> _inTransit = new();
        private readonly Dictionary<string, int> _boxed = new();
        private readonly Dictionary<string, int> _onShelf = new();

        public InventoryService(IDomainEventBus eventBus)
        {
            _eventBus = eventBus;
            _bus = eventBus as UnityDomainEventBus;
        }

        /// <summary>Morning-phase trigger: promote in-transit to boxed, publish DeliveryArrivedDomainEvent.</summary>
        public void ProcessMorningDeliveries()
        {
            if (_inTransit.Count == 0) return;

            int boxCount = _inTransit.Count;
            int totalItems = _inTransit.Values.Sum();

            foreach (var kvp in _inTransit)
            {
                _boxed.TryGetValue(kvp.Key, out int current);
                _boxed[kvp.Key] = current + kvp.Value;
            }
            _inTransit.Clear();

            _eventBus?.Publish(new DeliveryArrivedDomainEvent(boxCount, totalItems));
        }

        /// <summary>Immediately promote all in-transit items (debug hotkey / editor window).</summary>
        public void ProcessDeliveriesImmediate()
        {
            if (_inTransit.Count == 0) return;
            ProcessMorningDeliveries();
        }

        // === Laptop Ordering API ===

        public bool OrderItems(string itemId, int quantity)
        {
            if (string.IsNullOrEmpty(itemId) || quantity <= 0) return false;
            _inTransit.TryGetValue(itemId, out int current);
            _inTransit[itemId] = current + quantity;
            return true;
        }

        // === Physical Shop Interaction API ===

        public List<InventoryPoolStack> GetBoxedItems() => _boxed.Select(kvp => new InventoryPoolStack(kvp.Key, kvp.Value)).ToList();

        public List<InventoryPoolStack> GetInTransitItems() => _inTransit.Select(kvp => new InventoryPoolStack(kvp.Key, kvp.Value)).ToList();

        public List<InventoryPoolStack> GetOnShelfItems() => _onShelf.Select(kvp => new InventoryPoolStack(kvp.Key, kvp.Value)).ToList();

        public int GetBoxedQuantity(string itemId) => _boxed.TryGetValue(itemId, out int qty) ? qty : 0;

        /// <summary>Drains all boxed stacks (used by bedtime floor-box safety sweep).</summary>
        public List<InventoryPoolStack> DrainBoxedItems()
        {
            var drained = _boxed.Select(kvp => new InventoryPoolStack(kvp.Key, kvp.Value)).ToList();
            _boxed.Clear();
            return drained;
        }

        /// <summary>Moves one boxed unit onto the shelf.</summary>
        public bool TryStockShelf(string itemId)
        {
            if (GetBoxedQuantity(itemId) <= 0) return false;

            _boxed[itemId]--;
            if (_boxed[itemId] <= 0)
                _boxed.Remove(itemId);

            _onShelf.TryGetValue(itemId, out int current);
            _onShelf[itemId] = current + 1;
            return true;
        }

        // === Customer API ===

        public bool HasStockOnShelf(string itemId) => _onShelf.TryGetValue(itemId, out int qty) && qty > 0;

        /// <summary>Consumes one unit from the shelf (sale path — never decrements via TryStockShelf).</summary>
        public bool ConsumeFromShelf(string itemId)
        {
            if (!HasStockOnShelf(itemId)) return false;

            _onShelf[itemId]--;
            if (_onShelf[itemId] <= 0)
                _onShelf.Remove(itemId);
            return true;
        }

        /// <summary>One physical box per item type (spawner heuristic, unchanged from legacy).</summary>
        public int GetTotalBoxCount() => _boxed.Count;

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
            if (evt.NewPhase == DayPhase.Morning)
                ProcessMorningDeliveries();
        }
    }
}