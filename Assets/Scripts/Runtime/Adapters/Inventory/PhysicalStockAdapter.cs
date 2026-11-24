using System;
using OpticalShop.Adapters.Composition;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using UnityEngine;

namespace OpticalShop.Adapters.Inventory
{
    /// <summary>
    /// Adapter bridging pure C# Catalog & Economy domain with the physical 3D inventory system
    /// (Delivery Boxes outside shop, unboxing, and shelf slot grid snapping per GDD Section 2 & 14.1).
    /// </summary>
    public class PhysicalStockAdapter : MonoBehaviour
    {
        public static PhysicalStockAdapter Instance { get; private set; }

        [Header("Delivery Spawning Configuration")]
        [SerializeField] private Transform _deliveryDropZone;
        [SerializeField] private GameObject _deliveryBoxPrefab;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            var eventBus = GameCompositionRoot.Instance?.EventBus;
            if (eventBus != null)
            {
                eventBus.Subscribe<PhaseChangedDomainEvent>(OnPhaseChanged);
            }
        }

        private void OnDestroy()
        {
            var eventBus = GameCompositionRoot.Instance?.EventBus;
            if (eventBus != null)
            {
                eventBus.Unsubscribe<PhaseChangedDomainEvent>(OnPhaseChanged);
            }
            if (Instance == this) Instance = null;
        }

        private void OnPhaseChanged(PhaseChangedDomainEvent evt)
        {
            // When day advances to Morning Phase, deliver in-transit boxes to storefront drop zone
            if (evt.NewPhase == DayPhase.Morning)
            {
                ProcessMorningDeliveries();
            }
        }

        public void ProcessMorningDeliveries()
        {
            Debug.Log("[PhysicalStockAdapter] Morning Phase started. Spawning delivery boxes at storefront.");

            if (_deliveryDropZone != null && _deliveryBoxPrefab != null)
            {
                Vector3 spawnPos = _deliveryDropZone.position + new Vector3(UnityEngine.Random.Range(-0.5f, 0.5f), 0f, UnityEngine.Random.Range(-0.5f, 0.5f));
                Instantiate(_deliveryBoxPrefab, spawnPos, Quaternion.identity);
            }

            GameCompositionRoot.Instance?.EventBus?.Publish(new DeliveryArrivedDomainEvent(1, 10));
        }

        public void RecordShelfItemPlacement(string productId, int slotIndex)
        {
            Debug.Log($"[PhysicalStockAdapter] Item '{productId}' placed onto display shelf slot {slotIndex}.");
            GameCompositionRoot.Instance?.EventBus?.Publish(new ItemPlacedOnShelfDomainEvent(productId, slotIndex));
        }
    }
}
