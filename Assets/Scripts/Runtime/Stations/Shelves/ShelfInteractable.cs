using System.Collections.Generic;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Inventory;
using Blocks.Gameplay.Pickup;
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


            if (previewPrefab != null)
            {
                currentPreview = Instantiate(previewPrefab, transform);
                currentPreview.SetActive(false);
            }


            mainCam = Camera.main;
        }

        public bool CanBeFocused(GameObject interactor)
        {
            var pickup = interactor.GetComponent<PickupAddon>();
            return pickup != null && pickup.HeldItem is DeliveryBox;
        }

        public bool CanInteract(GameObject interactor)
        {
            bool slotOk = currentTargetSlotIndex != -1;
            bool uiOk = BoxInterfaceController.Instance != null;
            string selectedId = BoxInterfaceController.Instance?.SelectedItemId ?? "(none)";
            bool idOk = !string.IsNullOrEmpty(BoxInterfaceController.Instance.SelectedItemId);

            if (!slotOk || !uiOk || !idOk)
            {
                Debug.Log($"[ShelfInteractable.CanInteract] slotIndex={currentTargetSlotIndex}, uiExists={uiOk}, selectedId='{selectedId}'");
            }

            return slotOk && uiOk && idOk;
        }

        public void Interact(GameObject interactor)
        {
            Debug.Log($"[ShelfInteractable.Interact] called, slotIndex={currentTargetSlotIndex}, selectedId='{BoxInterfaceController.Instance?.SelectedItemId ?? "(null)"}'");

            if (currentTargetSlotIndex == -1)
            {
                Debug.Log("[ShelfInteractable.Interact] blocked: no valid slot");
                return;
            }


            if (BoxInterfaceController.Instance != null)
            {
                string itemId = BoxInterfaceController.Instance.SelectedItemId;

                var oldItemCount = InventoryManager.Instance.GetBoxedQuantity(itemId);
                Debug.Log($"[ShelfInteractable.Interact] itemId={itemId}, oldCount={oldItemCount}");


                BoxInterfaceController.Instance.ConsumeSelectedItem();

                var newItemCount = InventoryManager.Instance.GetBoxedQuantity(itemId);

                // If stock was successfully consumed
                if (newItemCount < oldItemCount)
                {
                    Debug.Log($"[ShelfInteractable.Interact] stock consumed, instantiating prefab at slot {currentTargetSlotIndex}");
                    if (EconomyManager.Instance != null)
                    {
                        var entry = EconomyManager.Instance.GetCatalogEntry(itemId);
                        if (entry != null && entry.previewPrefab != null)
                        {
                            placedItems[currentTargetSlotIndex] = Instantiate(entry.previewPrefab, slots[currentTargetSlotIndex].position, slots[currentTargetSlotIndex].rotation, transform);
                            Debug.Log($"[ShelfInteractable.Interact] prefab instantiated: {entry.previewPrefab.name}");
                        }
                        else
                        {
                            Debug.Log($"[ShelfInteractable.Interact] entry found but previewPrefab=null for itemId={itemId}");
                        }
                    }
                    else
                    {
                        Debug.Log("[ShelfInteractable.Interact] EconomyManager.Instance is null!");
                    }

                    // Re-evaluate preview
                    currentTargetSlotIndex = -1;
                    if (currentPreview != null) currentPreview.SetActive(false);
                }
                else
                {
                    Debug.Log($"[ShelfInteractable.Interact] stock NOT consumed (oldCount={oldItemCount} == newCount={newItemCount})");
                }
            }
        }

        public void InteractionFailed(GameObject interactor)
        {
            Debug.Log("[ShelfInteractable] Interaction failed");
        }

        private void Update()
        {
            if (mainCam == null || shelfCollider == null || BoxInterfaceController.Instance == null) return;

            // Only show preview if we have an active item selected

            if (string.IsNullOrEmpty(BoxInterfaceController.Instance.SelectedItemId))
            {
                HidePreview();
                return;
            }

            Ray ray = mainCam.ViewportPointToRay(new Vector3(0.5f, 0.4f, 0f));
            if (shelfCollider.Raycast(ray, out RaycastHit hit, 5f))
            {
                var pickup = FindAnyObjectByType<PickupAddon>();
                if (pickup != null && pickup.HeldItem is DeliveryBox)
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
