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

        [Header("Collision Settings (Retraction)")]
        [Tooltip("Layers that block the held object from passing through (e.g., Default, Environment). MUST exclude Player layer!")]
        [SerializeField] private LayerMask obstacleLayers = ~0;

        [Tooltip("Radius of the spherecast used to prevent clipping. Increase if the item still clips slightly.")]
        [SerializeField] private float collisionRadius = 0.15f;

        [Tooltip("Minimum distance the object can be pulled towards the camera to prevent clipping into the view.")]
        [SerializeField] private float minHoldDistance = 0.5f;

        [Tooltip("If true, crushing the item against a wall drops it. If false, it stops retracting and clips the wall instead of the camera.")]
        [SerializeField] private bool dropIfCrushed = false;

        [Header("References")]
        [Tooltip("InteractionAddon component on the same player object — used to read current focus for use-target validation")]
        [SerializeField] private InteractionAddon interactionAddon;

        [Header("Game Events")]
        [Tooltip("Event raised when interaction button pressed — triggers pickup/drop logic if holding pickable item")]
        [SerializeField] private GameEvent onInteractPressed;

        [Tooltip("Event raised when secondary interaction button pressed — always drops/throws held object")]
        [SerializeField] private GameEvent onSecondaryActionPressed;

        [Tooltip("Event raised to drop the currently held object without throwing it")]
        [SerializeField] private GameEvent onDropPressed;

        #endregion

        #region State Fields


        private GameObject heldObj = null;
        private Rigidbody heldRb = null;
        private Collider heldCol = null;
        private Camera cam = null;
        private Transform mainTransform = null;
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
        }

        public void OnPlayerSpawn()
        {
            if (onInteractPressed != null) onInteractPressed.RegisterListener(HandleInteractionInput);
            if (onSecondaryActionPressed != null) onSecondaryActionPressed.RegisterListener(HandleSecondaryAction);
            if (onDropPressed != null) onDropPressed.RegisterListener(HandleDropAction);
        }

        public void OnPlayerDespawn()
        {
            if (onInteractPressed != null) onInteractPressed.UnregisterListener(HandleInteractionInput);
            if (onSecondaryActionPressed != null) onSecondaryActionPressed.UnregisterListener(HandleSecondaryAction);
            if (onDropPressed != null) onDropPressed.UnregisterListener(HandleDropAction);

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
            DoDropObject(this.throwForce);
        }

        private void HandleDropAction()
        {
            if (heldObj != null)
            {
                DoDropObject(0f); // Drop with 0 force
                return;
            }

            // Hands empty: [F] picks up the currently focused pickable object (GDD §5)
            IInteractable focused = interactionAddon?.CurrentFocusedInteractable;
            if (focused is IPickableItem pickable &&
                pickable.CanBePickedUp &&
                pickable.CanInteract(gameObject))
            {
                TryPickUp(pickable);
            }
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

            // Re-enable collider just in case the object goes to an object pool
            if (heldCol != null) heldCol.enabled = true;

            heldObj = null;
            HeldItem = null;
            heldRb = null;
            heldCol = null;
        }

        /// <summary>
        /// Removes the item from the player's hand without deactivating or destroying it.
        /// Use this when transferring an item to a shelf, bowl, or NPC.
        /// </summary>
        public void TransferItem()
        {
            if (HeldItem == null) return;

            // Call the cleanup hook to reset internal item state (e.g., _isHeld = false)
            HeldItem.OnDestroy();

            // Unparent the object from the player's hand
            GameObject obj = (HeldItem as MonoBehaviour)?.gameObject;
            if (obj != null)
            {
                obj.transform.SetParent(null);
            }

            // Clear the internal reference
            heldObj = null;
            heldRb = null;
            heldCol = null;
            HeldItem = null;

            // Add any other logic your script uses when hands become empty 
            // (e.g., updating animations, firing events, hiding hand UI)
        }

        /// <summary>
        /// Called by a PickableObject (via IInteractable) when the player interacts with it.
        /// </summary>
        public void TryPickUp(IPickableItem pickable)
        {
            if (heldObj != null)
            {
                DoDropObject(0f);
            }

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

            if (heldCol != null)
            {
                heldCol.enabled = false;
            }

            if (heldRb != null)
            {
                if (!heldRb.isKinematic)
                {
                    heldRb.linearVelocity = Vector3.zero;
                    heldRb.angularVelocity = Vector3.zero;
                }
                heldRb.isKinematic = true;
                heldRb.useGravity = false;
            }

            // Parent to the player locally
            heldObj.transform.SetParent(transform);
        }

        private void DoDropObject(float appliedForce)
        {
            if (heldObj == null) return;
            if (!heldObj.activeInHierarchy) return;

            if (cam != null)
            {
                Vector3 rayOrigin = cam.transform.position;
                Vector3 rayDir = heldObj.transform.position - rayOrigin;
                float currentDist = rayDir.magnitude;

                if (currentDist > 0.01f)
                {
                    rayDir.Normalize();
                    // Check if there is an obstacle between the camera and the object's current position
                    if (Physics.SphereCast(rayOrigin, collisionRadius, rayDir, out RaycastHit hit, currentDist, obstacleLayers, QueryTriggerInteraction.Ignore))
                    {
                        // Pull the object back behind the wall contact point with a small safety offset
                        float safeDistance = Mathf.Max(hit.distance - 0.05f, 0.1f);
                        heldObj.transform.position = rayOrigin + rayDir * safeDistance;
                    }
                }
            }

            // Unparent from player back to world space
            heldObj.transform.SetParent(null);

            // Re-enable collisions when dropped
            if (heldCol != null)
            {
                heldCol.enabled = true;
            }

            // Restore full rigidbody simulation: disable kinematic flag, re-enable gravity
            if (heldRb != null)
            {
                heldRb.isKinematic = false;
                heldRb.useGravity = true;
                // Throw object using camera forward (player's look direction), scaled by item mass and throw multiplier
                if (appliedForce > 0f)
                {
                    Vector3 throwDir = cam != null ? cam.transform.forward : mainTransform.forward;
                    heldRb.AddForce(HeldItem.ThrowForce * heldRb.mass * appliedForce * throwDir, ForceMode.Impulse);
                }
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

            // Restore collisions
            if (heldCol != null) heldCol.enabled = true;
            if (heldRb != null) heldRb.isKinematic = false;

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
            Vector3 idealTargetPos = cam.ViewportToWorldPoint(new Vector3(vp.x, vp.y, holdDistanceFromCamera));

            // 2. APPLY OPTION 2 OFFSET: Transform the item's local offset into world space 
            // based on the camera's rotation so large items shift left/back/down intentionally.
            if (HeldItem != null)
            {
                Vector3 worldOffset = cam.transform.TransformDirection(HeldItem.HoldPositionOffset);
                idealTargetPos += worldOffset;
            }

            Vector3 rayOrigin = cam.transform.position;
            Vector3 rayDir = idealTargetPos - rayOrigin;
            float maxDist = rayDir.magnitude;
            rayDir.Normalize();

            Vector3 finalTargetPos = idealTargetPos;

            // 4. Cast a sphere forward to detect tables/walls
            if (Physics.SphereCast(rayOrigin, collisionRadius, rayDir, out RaycastHit hit, maxDist, obstacleLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.distance < minHoldDistance)
                {
                    if (dropIfCrushed)
                    {
                        // The player smashed the item into a wall, force drop it
                        ForceDropObject();
                        return;

                    }
                    else
                    {
                        // Soft Clamp: Enforce the minimum distance to protect the camera view
                        finalTargetPos = rayOrigin + rayDir * minHoldDistance;
                    }
                }
                else
                {
                    // Normal behavior: Pull the target position back to where the sphere hit the wall
                    finalTargetPos = rayOrigin + rayDir * hit.distance;
                }
            }

            // Smooth interpolation toward targets
            float t = Mathf.Min(holdSmoothness * Time.deltaTime, 1f);
            smoothHoldPos = Vector3.Lerp(smoothHoldPos, finalTargetPos, t);

            heldObj.transform.position = smoothHoldPos;

            // Billboard: face the camera so item is always readable
            Vector3 targetLook = cam.transform.position - heldObj.transform.position;
            if (targetLook.sqrMagnitude > 0.001f)
                smoothLookTarget = Vector3.Lerp(smoothLookTarget, targetLook, t);
            // Apply look rotation combined with the item's custom rotation offset
            Quaternion baseRotation = Quaternion.LookRotation(smoothLookTarget, cam.transform.up);
            if (HeldItem != null)
            {
                heldObj.transform.rotation = baseRotation * HeldItem.HoldRotationOffset;
            }
            else
            {
                heldObj.transform.rotation = baseRotation;
            }
        }

        #endregion Core Pickup/Drop Logic
    }
}