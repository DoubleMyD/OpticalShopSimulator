using OpticalShop.Adapters.Composition;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Economy;
using UnityEngine;

namespace Blocks.Gameplay.Inventory
{
    public class DeliverySpawner : MonoBehaviour
    {
        [SerializeField] private DeliveryBox _deliveryBoxPrefab;
        [SerializeField] private Transform _spawnPoint;

        private void OnEnable()
        {
            GameCompositionRoot.Instance?.EventBus?.Subscribe<DeliveryArrivedDomainEvent>(OnDeliveryArrived);
        }

        private void OnDisable()
        {
            GameCompositionRoot.Instance?.EventBus?.Unsubscribe<DeliveryArrivedDomainEvent>(OnDeliveryArrived);
        }

        private void OnDeliveryArrived(DeliveryArrivedDomainEvent evt) => SpawnBoxes();

        private void SpawnBoxes()
        {
            IInventoryService inv = GameCompositionRoot.Instance?.Inventory;
            if (inv == null || _deliveryBoxPrefab == null || _spawnPoint == null) return;

            var manifests = inv.BuildBoxedDeliveryManifests();
            for (int i = 0; i < manifests.Count; i++)
            {
                var manifest = manifests[i];
                Vector3 spawnPos = _spawnPoint.position + new Vector3(Random.Range(-0.5f, 0.5f), 0, Random.Range(-0.5f, 0.5f));
                DeliveryBox spawnedBox = Instantiate(_deliveryBoxPrefab, spawnPos, Quaternion.identity);
                if (spawnedBox != null)
                {
                    spawnedBox.AssignContents(
                        manifest.ItemId,
                        manifest.Quantity,
                        manifest.IsCutterHeadBox,
                        isTrackedInInventoryBoxedPool: true);
                }
            }
        }

        [ContextMenu("Force Spawn Delivery Box")]
        public void ForceSpawnDeliveryBox()
        {
            // Trigger the full flow: transit→boxed → DeliveryArrivedDomainEvent → spawn.
            // If no inventory service, manually spawn a single box for manual testing.
            IInventoryService inv = GameCompositionRoot.Instance?.Inventory;
            if (inv != null && inv.GetInTransitQuantities().Count > 0)
                inv.ProcessDeliveriesImmediate();
            else if (inv != null)
                Debug.Log("[DeliverySpawner] No in-transit items to deliver. Purchase something first or add stock.");
            else if (_deliveryBoxPrefab != null && _spawnPoint != null)
            {
                Debug.LogWarning("[DeliverySpawner] No inventory service found. Manually spawning one box for testing.");
                Instantiate(_deliveryBoxPrefab, _spawnPoint.position, Quaternion.identity);
            }
        }
    }
}
