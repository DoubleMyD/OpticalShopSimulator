using System;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;

namespace Blocks.Gameplay.Inventory
{
    public class InventoryManager : MonoBehaviour
    {
        public static InventoryManager Instance { get; private set; }

        // The three state pools
        private Dictionary<string, int> _inTransit = new Dictionary<string, int>();
        private Dictionary<string, int> _boxed = new Dictionary<string, int>();
        private Dictionary<string, int> _onShelf = new Dictionary<string, int>();

        public event Action OnMorningDeliveriesProcessed;
        public event Action<string, int> OnShelfStockChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        // === Laptop Ordering API ===

        public bool OrderItems(string itemId, int quantity)
        {
            if (_inTransit.ContainsKey(itemId))
                _inTransit[itemId] += quantity;
            else
                _inTransit[itemId] = quantity;
            return true;
        }

        /// <summary>Immediately promote all in-transit items to boxed and trigger delivery spawn.</summary>
        public void ProcessDeliveriesImmediate()
        {
            if (_inTransit.Count == 0) return;
            ProcessMorningDeliveries();
        }

        // === Morning Phase Delivery ===

        public void ProcessMorningDeliveries()
        {
            if (_inTransit.Count == 0) return;

            foreach (var kvp in _inTransit)
            {
                if (_boxed.ContainsKey(kvp.Key))
                    _boxed[kvp.Key] += kvp.Value;
                else
                    _boxed[kvp.Key] = kvp.Value;
            }
            _inTransit.Clear();

            OnMorningDeliveriesProcessed?.Invoke();
        }

        // === Physical Shop Interaction API ===

        public List<InventoryStack> GetBoxedItems()
        {
            return _boxed.Select(kvp => new InventoryStack(kvp.Key, kvp.Value)).ToList();
        }

        public List<InventoryStack> GetInTransitItems()
        {
            return _inTransit.Select(kvp => new InventoryStack(kvp.Key, kvp.Value)).ToList();
        }

        public List<InventoryStack> GetOnShelfItems()
        {
            return _onShelf.Select(kvp => new InventoryStack(kvp.Key, kvp.Value)).ToList();
        }

        public int GetBoxedQuantity(string itemId)
        {
            return _boxed.TryGetValue(itemId, out int qty) ? qty : 0;
        }

        public bool TryStockShelf(string itemId)
        {
            if (GetBoxedQuantity(itemId) > 0)
            {
                _boxed[itemId]--;
                if (_boxed[itemId] <= 0)
                    _boxed.Remove(itemId);

                if (_onShelf.ContainsKey(itemId))
                    _onShelf[itemId]++;
                else
                    _onShelf[itemId] = 1;
                
                OnShelfStockChanged?.Invoke(itemId, _onShelf[itemId]);
                return true;
            }
            return false;
        }

        // === Customer API ===

        public bool HasStockOnShelf(string itemId)
        {
            return _onShelf.TryGetValue(itemId, out int qty) && qty > 0;
        }

        public bool ConsumeFromShelf(string itemId)
        {
            if (HasStockOnShelf(itemId))
            {
                _onShelf[itemId]--;
                if (_onShelf[itemId] <= 0)
                    _onShelf.Remove(itemId);
                    
                OnShelfStockChanged?.Invoke(itemId, _onShelf.TryGetValue(itemId, out int remaining) ? remaining : 0);
                return true;
            }
            return false;
        }

        public int GetTotalBoxCount()
        {
            // Simple logic for the spawner: how many physical boxes should appear?
            // E.g., one physical box per 10 items, or one box per item type. Let's do 1 box per item type for now.
            return _boxed.Count;
        }
    }
}
