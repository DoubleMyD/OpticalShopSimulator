using System.Collections.Generic;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Inventory;
using Blocks.Gameplay.Pickup;
using Blocks.Gameplay.Stations.CustomerDesk;
using Blocks.Gameplay.UI.BoxInterface;
using UnityEngine;

namespace Blocks.Gameplay.Stations.Shelves
{
    public class ShelfInteractable : MonoBehaviour, IInteractable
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

        [Header("Shelf Settings")]
        [SerializeField] private Transform[] slots;
        [SerializeField] private GameObject previewPrefab;
        [SerializeField] private Collider shelfCollider;

        private GameObject[] placedItems;
        private GameObject currentPreview;
        private int currentTargetSlotIndex = -1;
        private Camera mainCam;

        private void Start()
        {
            if (slots == null) slots = new Transform[0];
            placedItems = new GameObject[slots.Length];

            // TEST SPAWN: Read the ShelfSlotPreview on slots and spawn test prefabs if they exist
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null)
                {
                    var preview = slots[i].GetComponent<ShelfSlotPreview>();
                    if (preview != null && preview.testItemPrefab != null)
                    {
                        var inst = Instantiate(preview.testItemPrefab, slots[i].position, slots[i].rotation, slots[i]);
                        if (inst.TryGetComponent<Rigidbody>(out var rb)) rb.isKinematic = true;
                        placedItems[i] = inst;
                    }
                }
            }

            if (previewPrefab != null)
            {
                currentPreview = Instantiate(previewPrefab, transform);
                currentPreview.SetActive(false);
            }


            mainCam = Camera.main;
        }

        // --- Helper Methods to Decouple Interactions ---
        private bool IsHoldingDeliveryBox(PickupAddon pickup) => pickup != null && pickup.HeldItem is DeliveryBox;


        private bool IsHoldingValidItem(PickupAddon pickup)
        {
            if (pickup == null || pickup.HeldItem == null) return false;
            GameObject heldObj = (pickup.HeldItem as MonoBehaviour)?.gameObject;
            if (heldObj.GetComponent<ItemDataProxy>() == null)
            {
                Debug.Log("[ShelfInteractable] No ItemDataProxy component found on " + heldObj.name);
            }
            return heldObj != null && heldObj.GetComponent<ItemDataProxy>() != null;
        }

        public bool CanBeFocused(GameObject interactor)
        {
            var pickup = interactor.GetComponent<PickupAddon>();
            return IsHoldingDeliveryBox(pickup) || IsHoldingValidItem(pickup);
        }

        public bool CanInteract(GameObject interactor)
        {
            var pickup = interactor.GetComponent<PickupAddon>();

            bool slotOk = currentTargetSlotIndex != -1 && placedItems[currentTargetSlotIndex] == null;
            Debug.Log("[ShelfInteractable] CanInteract slotOk: " + slotOk);
            if (!slotOk) return false;

            if (IsHoldingDeliveryBox(pickup))
            {
                bool uiOk = BoxInterfaceController.Instance != null;
                Debug.Log("[ShelfInteractable] CanInteract uiOk: " + uiOk);
                bool idOk = !string.IsNullOrEmpty(BoxInterfaceController.Instance?.SelectedItemId);
                Debug.Log("[ShelfInteractable] CanInteract idOk: " + idOk);
                return uiOk && idOk;
            }
            else if (IsHoldingValidItem(pickup))
            {
                Debug.Log("[ShelfInteractable] CanInteract validItem: true");
                return true;

            }
            Debug.Log("[ShelfInteractable] CanInteract false");

            return false;
        }

        public void Interact(GameObject interactor)
        {
            if (currentTargetSlotIndex == -1 || placedItems[currentTargetSlotIndex] != null) return;

            var pickup = interactor.GetComponent<PickupAddon>();

            if (IsHoldingDeliveryBox(pickup))
            {
                if (BoxInterfaceController.Instance != null)
                {
                    string itemId = BoxInterfaceController.Instance.SelectedItemId;
                    var oldItemCount = InventoryManager.Instance.GetBoxedQuantity(itemId);

                    BoxInterfaceController.Instance.ConsumeSelectedItem();

                    var newItemCount = InventoryManager.Instance.GetBoxedQuantity(itemId);

                    // If stock was successfully consumed
                    if (newItemCount < oldItemCount)
                    {
                        if (EconomyManager.Instance != null)
                        {
                            var entry = EconomyManager.Instance.GetCatalogEntry(itemId);
                            if (entry != null && entry.previewPrefab != null)
                            {
                                placedItems[currentTargetSlotIndex] = Instantiate(entry.previewPrefab, slots[currentTargetSlotIndex].position, slots[currentTargetSlotIndex].rotation, transform);
                            }
                        }


                        currentTargetSlotIndex = -1;
                        if (currentPreview != null) currentPreview.SetActive(false);
                    }
                }
            }
            else if (IsHoldingValidItem(pickup))
            {
                // Direct Physical Placement
                GameObject heldObj = (pickup.HeldItem as MonoBehaviour).gameObject;
                pickup.TransferItem(); // Cleanly transfer the item without deactivating it

                heldObj.transform.SetParent(slots[currentTargetSlotIndex]);
                heldObj.transform.position = slots[currentTargetSlotIndex].position;
                heldObj.transform.rotation = slots[currentTargetSlotIndex].rotation;

                // Disable physics so it sits neatly on the shelf
                if (heldObj.TryGetComponent<Rigidbody>(out var rb)) rb.isKinematic = true;
                if (heldObj.TryGetComponent<Collider>(out var col)) col.enabled = true; // Make sure we can interact with it later

                placedItems[currentTargetSlotIndex] = heldObj;
                currentTargetSlotIndex = -1;
                if (currentPreview != null) currentPreview.SetActive(false);
            }
        }

        public void InteractionFailed(GameObject interactor)
        {
            Debug.Log("[ShelfInteractable] Interaction failed");
        }

        private void Update()
        {
            if (mainCam == null || shelfCollider == null) return;

            // Automatically free slots if their items were picked up (unparented)
            for (int i = 0; i < slots.Length; i++)
            {
                if (placedItems[i] != null && placedItems[i].transform.parent != slots[i])
                {
                    placedItems[i] = null;
                }
            }

            var pickup = FindAnyObjectByType<PickupAddon>();
            bool hasBox = IsHoldingDeliveryBox(pickup);
            bool hasItem = IsHoldingValidItem(pickup);

            if (!hasBox && !hasItem)
            {
                HidePreview();
                return;
            }

            // If we have a delivery box, ensure an item is selected
            if (hasBox && (BoxInterfaceController.Instance == null || string.IsNullOrEmpty(BoxInterfaceController.Instance.SelectedItemId)))
            {
                HidePreview();
                return;
            }

            // If player is currently focusing on an item (e.g., to pick it up off the shelf), hide placement preview
            var interactionAddon = pickup != null ? pickup.GetComponent<InteractionAddon>() : null;
            if (interactionAddon != null && interactionAddon.CurrentFocusedInteractable is PickableObject)
            {
                HidePreview();
                return;
            }

            // Use Physics.Raycast so placed items in front of the shelf block the preview raycast
            Ray ray = mainCam.ViewportPointToRay(new Vector3(0.5f, 0.4f, 0f));
            if (Physics.Raycast(ray, out RaycastHit hit, 5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            {
                if (hit.collider == shelfCollider)
                {
                    UpdatePreview(hit.point);
                    return;
                }
            }

            HidePreview();
        }

        private void UpdatePreview(Vector3 hitPoint)
        {
            float minDistance = float.MaxValue;
            int nearestIndex = -1;

            for (int i = 0; i < slots.Length; i++)
            {
                if (placedItems[i] != null) continue; // slot is already full

                float dist = Vector3.Distance(slots[i].position, hitPoint);
                if (dist < minDistance)
                {
                    minDistance = dist;
                    nearestIndex = i;
                }
            }

            currentTargetSlotIndex = nearestIndex;

            if (nearestIndex != -1 && currentPreview != null)
            {
                currentPreview.SetActive(true);
                currentPreview.transform.position = slots[nearestIndex].position;
                currentPreview.transform.rotation = slots[nearestIndex].rotation;
            }
            else
            {
                HidePreview();
            }
        }

        private void HidePreview()
        {
            currentTargetSlotIndex = -1;
            if (currentPreview != null)
            {
                currentPreview.SetActive(false);
            }
        }
    }
}
