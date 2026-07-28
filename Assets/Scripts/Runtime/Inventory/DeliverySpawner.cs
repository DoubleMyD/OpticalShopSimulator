using UnityEngine;

namespace Blocks.Gameplay.Inventory
{
    public class DeliverySpawner : MonoBehaviour
    {
        [SerializeField] private DeliveryBox _deliveryBoxPrefab;
        [SerializeField] private Transform _spawnPoint;

        private void Start()
        {
            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.OnMorningDeliveriesProcessed += SpawnBoxes;
            }
        }

        private void OnDestroy()
        {
            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.OnMorningDeliveriesProcessed -= SpawnBoxes;
            }
        }

        private void SpawnBoxes()
        {
            int boxesToSpawn = InventoryManager.Instance.GetTotalBoxCount();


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
            // Trigger the full flow: transit→boxed → event → spawn.
            // If no InventoryManager, manually spawn a single box for manual testing.
            if (InventoryManager.Instance != null && InventoryManager.Instance.GetInTransitItems().Count > 0)
                InventoryManager.Instance.ProcessDeliveriesImmediate();
            else if (InventoryManager.Instance != null)
                Debug.Log("[DeliverySpawner] No in-transit items to deliver. Purchase something first or add stock via InventoryManager.");
            else
            {
                Debug.LogWarning("[DeliverySpawner] No InventoryManager found. Manually spawning one box for testing.");
                Instantiate(_deliveryBoxPrefab, _spawnPoint.position, Quaternion.identity);
            }

        }
    }
}
