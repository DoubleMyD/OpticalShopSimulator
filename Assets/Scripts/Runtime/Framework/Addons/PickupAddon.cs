using System;
using System.Collections;
using Blocks.Gameplay.Core;
using UnityEngine;

namespace Blocks.Gameplay.Pickup
{
    public class PickupAddon : MonoBehaviour, IPlayerAddon
    {
        #region Serialized Fields

        [Header("Physics Settings")]
        [Tooltip("Force applied when dropping object in throw direction")]
        [SerializeField] private float throwForce = 5f;

        [Header("Hold Position Settings")]
        [Tooltip("Distance from camera Z-plane to place held object at screen position")]
        [Range(0.05f, 5f)][SerializeField] private float holdDistanceFromCamera = 3f;

        [Tooltip("Screen position in viewport space (0-1). Default (0.85, 0.15) = bottom-right corner")]
        [SerializeField] private Vector2 holdViewportPosition = new Vector2(0.85f, 0.15f);

        [Tooltip("Smoothing speed for camera-relative hold position. Higher = snappier, lower = smoother but laggy")]
        [Range(0.1f, 60f)][SerializeField] private float holdSmoothness = 30f;

        [Header("References")]
        [Tooltip("InteractionAddon component on the same player object — used to read current focus for use-target validation")]
        [SerializeField] private InteractionAddon interactionAddon;

        [Header("Game Events")]
        [Tooltip("Event raised when interaction button pressed — triggers pickup/drop logic if holding pickable item")]
        [SerializeField] private GameEvent onInteractPressed;

        [Tooltip("Event raised when secondary interaction button pressed — always drops/throws held object")]
        [SerializeField] private GameEvent onSecondaryActionPressed;

        #endregion

        #region State Fields

        private GameObject heldObj = null;
        private Rigidbody heldRb = null;
        private Collider heldCol = null;
        private Camera cam = null;
        private Transform mainTransform = null;
        private Collider playerCollider = null;
        private Transform holdAnchor = null; // Hidden helper for initial OnPickup placement only — LateUpdate overrides immediately

        private Vector3 smoothHoldPos = Vector3.zero; // Smoothed world position toward camera-relative target
        private Vector3 smoothLookTarget = Vector3.forward; // Smoothed billboard look-at target direction

        #endregion

        public IPickableItem HeldItem { get; private set; }

        #region IPlayerAddon Implementation Methods

        public void Initialize(GameObject player)
        {
            mainTransform = player.transform;
            cam = Camera.main;
            playerCollider = GetComponent<Collider>();
        }

        public void OnPlayerSpawn()
        {
            if (onInteractPressed != null) onInteractPressed.RegisterListener(HandleInteractionInput);
            if (onSecondaryActionPressed != null) onSecondaryActionPressed.RegisterListener(HandleSecondaryAction);
        }

        public void OnPlayerDespawn()
        {
            if (onInteractPressed != null) onInteractPressed.UnregisterListener(HandleInteractionInput);
            if (onSecondaryActionPressed != null) onSecondaryActionPressed.UnregisterListener(HandleSecondaryAction);
            ForceDropObject();

            // Clean up temporary hold anchor GameObject
            if (holdAnchor != null) Destroy(holdAnchor.gameObject);
            holdAnchor = null;
        }

        #endregion

        #region Core Pickup/Drop Logic

        private void HandleInteractionInput()
        {
            if (heldObj == null || HeldItem == null) return;

            // Primary action: try use on focused target only. No auto-drop — use a separate button to throw/drop the item.
            IInteractable focused = interactionAddon?.CurrentFocusedInteractable;
            if (focused != null)
            {
                bool consumed = HeldItem.OnUse(gameObject);
                if (consumed)
                {
                    return; // item consumed by target
                }
                // Target didn't consume item — do nothing. Player can use secondary action to throw/drop.
            }
        }

        private void HandleSecondaryAction()
        {
            if (heldObj == null) return;
            DoDropObject();
        }

        /// <summary>
        /// Called by interactable targets (e.g., DoorController) to notify that a held item was consumed/used successfully.
        /// Prevents auto-drop in HandleInteractionInput when the target interaction already handled the item.
        /// </summary>
        public void OnItemUsedSuccessfully()
        {
            // Clear all references to prevent race condition with simultaneous pickup/drop logic.
            // Called by interactable targets (e.g., DoorController) when they consume the held item.
            if (heldObj != null && heldObj.activeInHierarchy)
                heldObj.SetActive(false);


            heldObj = null;
            HeldItem = null;
            heldRb = null;
            heldCol = null;
        }

        /// <summary>
        /// Called by a PickableObject (via IInteractable) when the player interacts with it.
        /// </summary>
        public void TryPickUp(IPickableItem pickable)
        {
            if (heldObj != null) { return; }

            GameObject obj = (pickable as MonoBehaviour)?.gameObject;
            if (obj == null) { return; }

            DoPickup(pickable, obj);
        }

        private void DoPickup(IPickableItem pickable, GameObject obj)
        {
            // Create hidden anchor for initial placement only — LateUpdate overrides position immediately after
            if (holdAnchor == null)
            {
                var go = new GameObject("_HoldAnchor");
                go.SetActive(false);
                holdAnchor = go.transform;
            }
            holdAnchor.position = obj.transform.position; // Prevent teleport: anchor must match object's current position
            heldObj = pickable.OnPickup(holdAnchor);

            // Initialize smoothed values to current position so no initial snap
            smoothHoldPos = heldObj.transform.position;
            smoothLookTarget = cam != null ? (cam.transform.position - heldObj.transform.position).normalized : Vector3.forward;
            HeldItem = pickable;

            if (heldObj == null)
            {
                return;
            }

            // Cache physics components for kinematic toggle and collision ignore during hold state
            heldRb = obj.GetComponent<Rigidbody>();
            heldCol = obj.GetComponent<Collider>();

            if (heldCol != null && playerCollider != null)
                Physics.IgnoreCollision(playerCollider, heldCol, true);

            if (heldRb != null)
            {
                heldRb.linearVelocity = Vector3.zero;
                heldRb.angularVelocity = Vector3.zero;
                heldRb.isKinematic = true;
                heldRb.useGravity = false;
            }

            // Parent to the player locally
            heldObj.transform.SetParent(transform);
        }

        private void DoDropObject()
        {
            if (heldObj == null) return;
            if (!heldObj.activeInHierarchy) return;

            // Unparent from player back to world space
            heldObj.transform.SetParent(null);

            // Re-enable collisions with scene objects after carrying phase
            if (heldCol != null && playerCollider != null) { Physics.IgnoreCollision(playerCollider, heldCol, false); }

            // Restore full rigidbody simulation: disable kinematic flag, re-enable gravity
            if (heldRb != null)
            {
                heldRb.isKinematic = false;
                heldRb.useGravity = true;
                // Throw object using camera forward (player's look direction), scaled by item mass and throw multiplier
                Vector3 throwDir = cam != null ? cam.transform.forward : mainTransform.forward;
                heldRb.AddForce(throwDir * this.throwForce * HeldItem.ThrowForce * heldRb.mass, ForceMode.Impulse);
            }

            if (heldObj.TryGetComponent<IPickableItem>(out var ip))
            {   // Call cleanup hook on IPickable contract if applicable
                ip.OnDestroy();
            }

            heldCol = null;
            heldRb = null;
            heldObj = null;
            HeldItem = null;
        }

        private void ForceDropObject()
        {
            if (heldObj != null)
                heldObj.transform.SetParent(null);

            if (heldCol != null && playerCollider != null)
                Physics.IgnoreCollision(playerCollider, heldCol, false);

            if (heldRb != null) { heldRb.isKinematic = false; }

            // Clear all cached references for next pickup cycle
            heldCol = null;
            heldRb = null;
            heldObj = null;
            HeldItem = null;
        }

        void LateUpdate()
        {
            if (heldObj == null || cam == null) return;

            // Compute camera-relative target position
            Vector2 vp = new Vector2(
                Mathf.Clamp01(holdViewportPosition.x),
                Mathf.Clamp01(holdViewportPosition.y));
            Vector3 targetPos = cam.ViewportToWorldPoint(new Vector3(vp.x, vp.y, holdDistanceFromCamera));

            // Smooth interpolation toward targets
            float t = Mathf.Min(holdSmoothness * Time.deltaTime, 1f);
            smoothHoldPos = Vector3.Lerp(smoothHoldPos, targetPos, t);

            heldObj.transform.position = smoothHoldPos;

            // Billboard: face the camera so item is always readable
            Vector3 targetLook = cam.transform.position - heldObj.transform.position;
            if (targetLook.sqrMagnitude > 0.001f)
                smoothLookTarget = Vector3.Lerp(smoothLookTarget, targetLook, t);
            heldObj.transform.LookAt(heldObj.transform.position + smoothLookTarget, cam.transform.up);
        }

        #endregion Core Pickup/Drop Logic
    }
}