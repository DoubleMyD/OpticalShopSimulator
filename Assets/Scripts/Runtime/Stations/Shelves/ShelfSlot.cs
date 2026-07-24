using Blocks.Gameplay.Core;
using Blocks.Gameplay.Inventory;
using Blocks.Gameplay.UI.BoxInterface;
using UnityEngine;

namespace Blocks.Gameplay.Stations.Shelves
{
    public class ShelfSlot : MonoBehaviour, IInteractable
    {
        [Header("Interaction Settings")]
        [SerializeField] private InteractionTriggerMode _triggerMode = InteractionTriggerMode.OnButtonPress;
        [SerializeField] private int _priority = 1;
        [SerializeField] private string _interactionPromptText = "Place Item";
        [SerializeField] private bool _useProximityDetection = false;

        public InteractionTriggerMode TriggerMode => _triggerMode;
        public int Priority => _priority;
        public string InteractionPromptText => _interactionPromptText;
        public bool UseProximityDetection => _useProximityDetection;

        private GameObject _visualMesh;
        private string _stockedItemId;

        public bool CanBeFocused(GameObject interactor)
        {
            // Can only interact if the slot is empty and player has selected an item to unpack
            if (!string.IsNullOrEmpty(_stockedItemId)) return false;


            if (BoxInterfaceController.Instance == null) return false;

            return true;
        }


        public bool CanInteract(GameObject interactor)
        {
            return !string.IsNullOrEmpty(BoxInterfaceController.Instance.SelectedItemId);
        }

        public void Interact(GameObject interactor)
        {
            string itemId = BoxInterfaceController.Instance.SelectedItemId;


            if (InventoryManager.Instance.TryStockShelf(itemId))
            {
                _stockedItemId = itemId;

                // In a full implementation, we'd look up the SItemDefinition via itemId
                // and instantiate its previewPrefab here.

                Debug.Log($"Stocked {itemId} on shelf.");

                // Inform the UI to refresh in case we just placed the last of that item

                BoxInterfaceController.Instance.RefreshUI();
            }
        }

        public void ClearSlot()
        {
            _stockedItemId = null;
            if (_visualMesh != null)
            {
                Destroy(_visualMesh);
                _visualMesh = null;
            }
        }




        public void InteractionFailed(GameObject interactor)
        {
            Debug.Log("[ShelfSlot] Interaction failed");
        }

    }
}
