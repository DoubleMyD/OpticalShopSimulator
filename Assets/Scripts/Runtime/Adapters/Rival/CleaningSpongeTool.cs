using Blocks.Gameplay.Pickup;
using OpticalShop.Application.UI;
using UnityEngine;

namespace OpticalShop.Adapters.Rival
{
    /// <summary>
    /// Pickable storefront Cleaning Sponge tool ([F] pick up / drop) used with [Hold LMB]
    /// to scrub exterior rival graffiti decals per Master GDD §§5, 8, and 20.6.
    /// </summary>
    [DisallowMultipleComponent]
    public class CleaningSpongeTool : PickableObject
    {
        [Header("Bucket Rest Anchor")]
        [SerializeField] private Transform _bucketRestAnchor;
        [SerializeField] private float _nearBucketThreshold = 0.75f;

        private bool _isCurrentlyHeld;
        private Vector3 _initialPosition;
        private Quaternion _initialRotation;
        private Transform _initialParent;
        private bool _initialPoseCaptured;

        public bool IsHeld => _isCurrentlyHeld;

        public bool IsNearBucket
        {
            get
            {
                Vector3 anchorPos = _bucketRestAnchor != null ? _bucketRestAnchor.position : _initialPosition;
                return Vector3.Distance(transform.position, anchorPos) <= Mathf.Max(0.15f, _nearBucketThreshold);
            }
        }

        public override string InteractionPromptText => UiStringKeys.PromptPickUpSponge;

        private void Awake()
        {
            CaptureInitialPoseIfNeeded();
        }

        public void SetBucketRestAnchor(Transform restAnchor)
        {
            _bucketRestAnchor = restAnchor;
            CaptureInitialPoseIfNeeded();
        }

        public override GameObject OnPickup(Transform holdPosition)
        {
            CaptureInitialPoseIfNeeded();
            _isCurrentlyHeld = true;
            return base.OnPickup(holdPosition);
        }

        public override void OnDestroy()
        {
            _isCurrentlyHeld = false;
            base.OnDestroy();
        }

        /// <summary>
        /// Safely detaches the sponge from the player's hand (if held) and docks it cleanly in the bucket.
        /// </summary>
        public void ReturnToBucket(PickupAddon playerPickupAddon = null)
        {
            CaptureInitialPoseIfNeeded();

            if (_isCurrentlyHeld)
            {
                var pickup = playerPickupAddon != null
                    ? playerPickupAddon
                    : FindAnyObjectByType<PickupAddon>();

                if (pickup != null && ReferenceEquals(pickup.HeldItem, this))
                {
                    pickup.TransferItem();
                }
                else
                {
                    OnDestroy();
                }
            }

            if (_bucketRestAnchor != null)
            {
                transform.SetParent(_bucketRestAnchor.parent, worldPositionStays: true);
                transform.SetPositionAndRotation(_bucketRestAnchor.position, _bucketRestAnchor.rotation);
            }
            else
            {
                transform.SetParent(_initialParent, worldPositionStays: true);
                transform.SetPositionAndRotation(_initialPosition, _initialRotation);
            }

            var col = GetComponent<Collider>();
            if (col != null)
            {
                col.enabled = true;
            }

            var rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                if (!rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
                rb.isKinematic = true;
                rb.useGravity = false;
            }
        }

        private void CaptureInitialPoseIfNeeded()
        {
            if (_initialPoseCaptured)
                return;

            _initialPosition = transform.position;
            _initialRotation = transform.rotation;
            _initialParent = transform.parent;
            _initialPoseCaptured = true;
        }
    }
}
