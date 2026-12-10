using OpticalShop.Adapters.Composition;
using OpticalShop.Domain.Economy;
using UnityEngine;

namespace Blocks.Gameplay.Inventory
{
    public class DeliverySpawner : MonoBehaviour
    {
        [SerializeField] private DeliveryBox _deliveryBoxPrefab;
        [SerializeField] private Transform _spawnPoint;

        private void Start()
        {
            GameCompositionRoot.Instance?.EventBus?.Subscribe<DeliveryArrivedDomainEvent>(OnDeliveryArrived);
        }

        private void OnDestroy()
        {
            GameCompositionRoot.Instance?.EventBus?.Unsubscribe<DeliveryArrivedDomainEvent>(OnDeliveryArrived);
        }

        private void OnDeliveryArrived(DeliveryArrivedDomainEvent evt) => SpawnBoxes();

        private void SpawnBoxes()
        {
            var inv = GameCompositionRoot.Instance?.Inventory;
            if (inv == null) return;

            int boxesToSpawn = inv.GetTotalBoxCount();

            for (int i = 0; i < boxesToSpawn; i++)
            {
                // Simple spawn logic (add random offset in a real implementation to prevent exact overlaps)
                Vector3 spawnPos = _spawnPoint.position + new Vector3(Random.Range(-0.5f, 0.5f), 0, Random.Range(-0.5f, 0.5f));
                Instantiate(_deliveryBoxPrefab, spawnPos, Quaternion.identity);
            }
        }

        [ContextMenu("Force Spawn Delivery Box")]
        public void ForceSpawnDeliveryBox()
        {
            // Trigger the full flow: transit→boxed → DeliveryArrivedDomainEvent → spawn.
            // If no inventory service, manually spawn a single box for manual testing.
            var inv = GameCompositionRoot.Instance?.Inventory;
            if (inv != null && inv.GetInTransitItems().Count > 0)
                inv.ProcessDeliveriesImmediate();
            else if (inv != null)
                Debug.Log("[DeliverySpawner] No in-transit items to deliver. Purchase something first or add stock.");
            else
            {
                Debug.LogWarning("[DeliverySpawner] No inventory service found. Manually spawning one box for testing.");
                Instantiate(_deliveryBoxPrefab, _spawnPoint.position, Quaternion.identity);
            }
        }
    }
}
