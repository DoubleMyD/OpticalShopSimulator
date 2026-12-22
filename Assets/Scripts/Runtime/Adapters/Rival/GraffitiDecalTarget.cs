using System.Globalization;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Pickup;
using OpticalShop.Adapters.Composition;
using OpticalShop.Application.UI;
using OpticalShop.Application.UseCases.Rival;
using OpticalShop.Domain.DayCycle;
using UnityEngine;

namespace OpticalShop.Adapters.Rival
{
    /// <summary>
    /// Individual 3D storefront graffiti decal target scrubbed with the Cleaning Sponge ([Hold LMB])
    /// per Master GDD §§5, 8, and 20.6.
    /// </summary>
    [DisallowMultipleComponent]
    public class GraffitiDecalTarget : MonoBehaviour, IInteractable
    {
        private static readonly int BaseColorShaderId = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColorShaderId = Shader.PropertyToID("_Color");

        [Header("Decal Identity")]
        [SerializeField] private int _decalIndex;
        [SerializeField] private int _priority = 2;

        [Header("Visuals")]
        [SerializeField] private Renderer _decalRenderer;
        [SerializeField] private Collider _interactionCollider;
        [SerializeField] private Color _baseTint = new Color(0.92f, 0.22f, 0.42f, 1f);

        private MaterialPropertyBlock _propertyBlock;
        private Vector3 _initialLocalScale = Vector3.one;
        private bool _scaleCaptured;
        private PickupAddon _cachedPickupAddon;

        public int DecalIndex => _decalIndex;
        public bool IsDecalActive { get; private set; }
        public float ScrubProgress { get; private set; }

        public InteractionTriggerMode TriggerMode => InteractionTriggerMode.OnButtonPress;
        public int Priority => _priority;
        public bool UseProximityDetection => false;

        public string InteractionPromptText
        {
            get
            {
                var gcr = GameCompositionRoot.Instance;
                var phase = gcr?.DayCycleRepository?.GetDayCycle()?.CurrentPhase ?? DayPhase.Morning;
                if (!GraffitiScrubSession.IsCleaningPhaseAllowed(phase))
                {
                    return UiStringKeys.PromptScrubGraffitiNightClosed;
                }

                if (!IsPlayerHoldingSponge())
                {
                    return UiStringKeys.PromptScrubGraffitiNeedSponge;
                }

                if (ScrubProgress > 0.01f)
                {
                    int pct = Mathf.Clamp(Mathf.RoundToInt(ScrubProgress * 100f), 1, 100);
                    return string.Format(CultureInfo.InvariantCulture, UiStringKeys.PromptScrubGraffitiProgressFormat, pct);
                }

                return UiStringKeys.PromptScrubGraffitiReady;
            }
        }

        private void Awake()
        {
            EnsureReferences();
            CaptureInitialScale();
        }

        public void Configure(int decalIndex, Renderer decalRenderer = null, Collider interactionCollider = null)
        {
            _decalIndex = Mathf.Max(0, decalIndex);
            if (decalRenderer != null) _decalRenderer = decalRenderer;
            if (interactionCollider != null) _interactionCollider = interactionCollider;
            EnsureReferences();
            CaptureInitialScale();
        }

        public void SetDecalActive(bool active)
        {
            EnsureReferences();
            CaptureInitialScale();

            IsDecalActive = active;
            if (!active)
            {
                ScrubProgress = 0f;
            }

            if (_decalRenderer != null)
            {
                _decalRenderer.enabled = active;
            }

            if (_interactionCollider != null)
            {
                _interactionCollider.enabled = active;
            }

            ApplyVisualProgress();
        }

        public void SetScrubProgress(float normalizedProgress)
        {
            float clamped = Mathf.Clamp01(normalizedProgress);
            if (Mathf.Approximately(ScrubProgress, clamped))
                return;

            ScrubProgress = clamped;
            ApplyVisualProgress();
        }

        public bool CanBeFocused(GameObject interactor)
        {
            if (!enabled || !gameObject.activeInHierarchy || !IsDecalActive)
                return false;

            if (interactor != null && _cachedPickupAddon == null)
            {
                _cachedPickupAddon = interactor.GetComponent<PickupAddon>();
            }

            return GameCompositionRoot.Instance == null || !GameCompositionRoot.Instance.IsPaused;
        }

        // Scrubbing is driven continuously by [Hold LMB] in MorningRivalAttackController (GDD §5).
        public bool CanInteract(GameObject interactor) => false;
        public void Interact(GameObject interactor) { }
        public void InteractionFailed(GameObject interactor) { }

        private bool IsPlayerHoldingSponge()
        {
            if (_cachedPickupAddon == null)
            {
                _cachedPickupAddon = FindAnyObjectByType<PickupAddon>();
            }

            return _cachedPickupAddon != null && _cachedPickupAddon.HeldItem is CleaningSpongeTool;
        }

        private void EnsureReferences()
        {
            if (_decalRenderer == null)
                _decalRenderer = GetComponentInChildren<Renderer>(includeInactive: true);

            if (_interactionCollider == null)
                _interactionCollider = GetComponent<Collider>();

            if (_propertyBlock == null)
                _propertyBlock = new MaterialPropertyBlock();
        }

        private void CaptureInitialScale()
        {
            if (_scaleCaptured)
                return;

            _initialLocalScale = transform.localScale;
            _scaleCaptured = true;
        }

        private void ApplyVisualProgress()
        {
            if (!_scaleCaptured)
                return;

            float scaleFactor = Mathf.Lerp(1f, 0.72f, ScrubProgress);
            transform.localScale = _initialLocalScale * scaleFactor;

            if (_decalRenderer == null || _propertyBlock == null)
                return;

            Color faded = _baseTint;
            faded.a = Mathf.Lerp(1f, 0.25f, ScrubProgress);
            _decalRenderer.GetPropertyBlock(_propertyBlock);
            _propertyBlock.SetColor(BaseColorShaderId, faded);
            _propertyBlock.SetColor(LegacyColorShaderId, faded);
            _decalRenderer.SetPropertyBlock(_propertyBlock);
        }
    }
}
