using UnityEngine;

namespace Blocks.Gameplay.Inventory
{
    public class DeliverySpawner : MonoBehaviour
    {
        [SerializeField] private DeliveryBox _deliveryBoxPrefab;
        [SerializeField] private Transform _spawnPoint;

        private void OnEnable()
        {
            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.OnMorningDeliveriesProcessed += SpawnBoxes;
            }
        }

        private void OnDisable()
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
    }
}
