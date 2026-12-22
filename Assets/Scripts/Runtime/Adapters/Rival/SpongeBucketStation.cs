using Blocks.Gameplay.Core;
using Blocks.Gameplay.Pickup;
using OpticalShop.Adapters.Composition;
using OpticalShop.Application.UI;
using UnityEngine;

namespace OpticalShop.Adapters.Rival
{
    /// <summary>
    /// Storefront Sponge &amp; Bucket station beside the entrance door (GDD §§5, 8).
    /// Yields focus to the docked sponge when empty-handed so [F] grabs the sponge directly,
    /// and accepts [E] to return/recall the sponge to the bucket.
    /// </summary>
    [DisallowMultipleComponent]
    public class SpongeBucketStation : MonoBehaviour, IInteractable
    {
        [Header("References")]
        [SerializeField] private CleaningSpongeTool _spongeTool;
        [SerializeField] private Transform _spongeRestAnchor;
        [SerializeField] private GameObject _highlightVisual;

        [Header("Interaction Settings")]
        [SerializeField] private int _priority = 1;

        public CleaningSpongeTool SpongeTool => _spongeTool;
        public Transform SpongeRestAnchor => _spongeRestAnchor;
        public bool IsHighlightActive { get; private set; }

        public InteractionTriggerMode TriggerMode => InteractionTriggerMode.OnButtonPress;
        public int Priority => _priority;
        public bool UseProximityDetection => false;
        public string InteractionPromptText => UiStringKeys.PromptReturnSpongeToBucket;

        private void Awake()
        {
            if (_spongeTool != null && _spongeRestAnchor != null)
            {
                _spongeTool.SetBucketRestAnchor(_spongeRestAnchor);
            }
        }

        public void Configure(CleaningSpongeTool spongeTool, Transform restAnchor, GameObject highlightVisual = null)
        {
            _spongeTool = spongeTool;
            _spongeRestAnchor = restAnchor;
            _highlightVisual = highlightVisual;

            if (_spongeTool != null && _spongeRestAnchor != null)
            {
                _spongeTool.SetBucketRestAnchor(_spongeRestAnchor);
            }
        }

        public void SetHighlightActive(bool active)
        {
            IsHighlightActive = active;
            if (_highlightVisual != null)
            {
                _highlightVisual.SetActive(active);
            }
        }

        public bool CanBeFocused(GameObject interactor)
        {
            if (!enabled || !gameObject.activeInHierarchy || _spongeTool == null)
                return false;

            if (GameCompositionRoot.Instance != null && GameCompositionRoot.Instance.IsPaused)
                return false;

            var pickup = interactor != null ? interactor.GetComponent<PickupAddon>() : null;
            if (pickup != null && ReferenceEquals(pickup.HeldItem, _spongeTool))
                return true;

            // Allow recalling a misplaced sponge via [E] if it was dropped away from the bucket.
            return !_spongeTool.IsHeld && !_spongeTool.IsNearBucket;
        }

        public bool CanInteract(GameObject interactor) => CanBeFocused(interactor);

        public void Interact(GameObject interactor)
        {
            if (_spongeTool == null)
                return;

            var pickup = interactor != null ? interactor.GetComponent<PickupAddon>() : null;
            _spongeTool.ReturnToBucket(pickup);
        }

        public void InteractionFailed(GameObject interactor) { }
    }
}
