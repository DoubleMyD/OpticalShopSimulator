using UnityEngine;
using Blocks.Gameplay.Pickup;
using System.Collections.Generic;

namespace Blocks.Gameplay.Core
{
    /// <summary>
    /// A Player Addon that manages picking up, carrying, and dropping items.
    /// </summary>
    public class PickupAddon : MonoBehaviour, IPlayerAddon
    {
        #region Fields & Properties

        [Header("Pickup Settings")]
        [Tooltip("The layer mask used for raycasting when finding the best item to pickup.")]
        [SerializeField] private LayerMask pickupLayer;

        [Tooltip("The maximum distance from the camera for raycast-based pickups.")]
        [SerializeField] private float pickupRaycastDistance = 5f;

        [Header("Listen To")]
        [Tooltip("GameEvent raised when the player presses the interaction button.")]
        [SerializeField] private GameEvent onInteractPressed;

        [Tooltip("GameEvent raised when the player presses the secondary action button (use).")]
        [SerializeField] private GameEvent onSecondaryActionPressed;

        public IPickableItem HeldItem { get; private set; }
        public GameObject HeldObject => heldObj;

        private Transform m_HoldPosition;
        private Camera m_MainCamera;
        private Camera m_UICamera;
        private GameObject heldObj;
        private readonly List<IPickableItem> m_AllPickables = new List<IPickableItem>();

        #endregion

        #region IPlayerAddon Implementation

        public void Initialize(GameObject playerObject)
        {
            // Player reference available via GetComponent<GameObject>() if needed
        }

        public void OnPlayerSpawn()
        {
            m_MainCamera = Camera.main;
            if (onInteractPressed != null) onInteractPressed.RegisterListener(HandleInteractionInput);
            if (onSecondaryActionPressed != null) onSecondaryActionPressed.RegisterListener(HandleSecondaryAction);
        }

        public void OnPlayerDespawn()
        {
            DropHeldItem();
            if (onInteractPressed != null) onInteractPressed.UnregisterListener(HandleInteractionInput);
            if (onSecondaryActionPressed != null) onSecondaryActionPressed.UnregisterListener(HandleSecondaryAction);
        }

        #endregion

        #region Public Methods

        public void TryPickUp(IPickableItem pickable)
        {
            if (HeldItem != null) return;
            if (pickable == null || !pickable.CanBePickedUp) return;

            GameObject obj = pickable.OnPickup(m_HoldPosition);
            heldObj = obj;
            HeldItem = pickable;

            // Set position to hold position's local space
            obj.transform.position = m_HoldPosition.position;
            obj.transform.rotation = m_HoldPosition.rotation;
        }

        public void DropHeldItem()
        {
            if (HeldItem == null || heldObj == null) return;

            HeldItem.OnDestroy();
            heldObj.transform.SetParent(null);
            heldObj = null;
            HeldItem = null;
        }

        #endregion

        #region Private Methods

        private void HandleInteractionInput()
        {
            if (HeldItem != null)
            {
                DropHeldItem();
                return;
            }

            IPickableItem bestPickup = FindBestPickable();
            if (bestPickup != null)
            {
                TryPickUp(bestPickup);
            }
        }

        private void HandleSecondaryAction()
        {
            if (HeldItem == null || m_MainCamera == null) return;

            bool handled = HeldItem.OnUse(gameObject);
            if (!handled)
            {
                DropHeldItem();
            }
        }

        private IPickableItem FindBestPickable()
        {
            if (m_MainCamera == null) return null;

            IPickableItem bestCandidate = null;
            float closestDistance = Mathf.Infinity;

            var allPickables = FindObjectsByType<PickableObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var pickable in allPickables)
            {
                IPickableItem pi = pickable;
                if (!pi.CanBePickedUp || !pi.CanInteract(gameObject)) continue;

                float dist = Vector3.Distance(transform.position, pickable.gameObject.transform.position);
                if (dist > pickupRaycastDistance) continue;

                int layerMask = 1 << pickable.gameObject.layer;
                if ((pickupLayer & layerMask) == 0) continue;

                if (dist < closestDistance)
                {
                    closestDistance = dist;
                    bestCandidate = pickable;
                }
            }

            return bestCandidate;
        }

        #endregion
    }
}
