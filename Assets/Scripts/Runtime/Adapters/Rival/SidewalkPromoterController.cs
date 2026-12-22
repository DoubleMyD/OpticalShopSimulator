using System.Globalization;
using Blocks.Gameplay.Core;
using OpticalShop.Adapters.Composition;
using OpticalShop.Application.UI;
using UnityEngine;

namespace OpticalShop.Adapters.Rival
{
    /// <summary>
    /// 3D LuxOptic Corp Sidewalk Promoter / Sign-Spinner standing outside on the public sidewalk
    /// during Morning/Open phases when deployed (GDD §§8, 20.6).
    /// Informational IInteractable only: dismissed via Shady Contact ($100 in Laptop Hub) or 3 Super Deals.
    /// Never carves the NavMesh so customer flow into the shop remains unobstructed.
    /// </summary>
    [DisallowMultipleComponent]
    public class SidewalkPromoterController : MonoBehaviour, IInteractable
    {
        [Header("Visual References")]
        [SerializeField] private GameObject _visualRoot;
        [SerializeField] private Collider _interactionCollider;
        [SerializeField] private Transform _signPropTransform;

        [Header("Cosmetic Sign Motion")]
        [SerializeField] private float _signWaveSpeed = 2.4f;
        [SerializeField] private float _signWaveAngleDegrees = 18f;

        private Quaternion _initialSignLocalRotation = Quaternion.identity;
        private bool _signRotationCaptured;
        private float _waveTime;
        private int _currentSuperDealCount;

        public bool IsPromoterVisible { get; private set; }
        public int CurrentSuperDealCount => _currentSuperDealCount;

        public InteractionTriggerMode TriggerMode => InteractionTriggerMode.OnButtonPress;
        public int Priority => 1;
        public bool UseProximityDetection => false;

        public string InteractionPromptText => string.Format(
            CultureInfo.InvariantCulture,
            UiStringKeys.PromptSidewalkPromoterInfoFormat,
            _currentSuperDealCount);

        private void Awake()
        {
            EnsureReferences();
            CaptureSignRotation();
        }

        private void Update()
        {
            if (!IsPromoterVisible || _signPropTransform == null)
                return;

            if (GameCompositionRoot.Instance != null && GameCompositionRoot.Instance.IsPaused)
                return;

            _waveTime += Time.deltaTime * _signWaveSpeed;
            float angle = Mathf.Sin(_waveTime) * _signWaveAngleDegrees;
            _signPropTransform.localRotation = _initialSignLocalRotation * Quaternion.Euler(0f, 0f, angle);
        }

        public void Configure(GameObject visualRoot, Collider interactionCollider = null, Transform signPropTransform = null)
        {
            _visualRoot = visualRoot;
            _interactionCollider = interactionCollider;
            _signPropTransform = signPropTransform;
            EnsureReferences();
            CaptureSignRotation();
        }

        public void SetPromoterState(bool visible, int superDealCount)
        {
            EnsureReferences();
            CaptureSignRotation();

            IsPromoterVisible = visible;
            _currentSuperDealCount = Mathf.Max(0, superDealCount);

            if (_visualRoot != null)
            {
                _visualRoot.SetActive(visible);
            }

            if (_interactionCollider != null)
            {
                _interactionCollider.enabled = visible;
            }

            if (!visible && _signPropTransform != null)
            {
                _waveTime = 0f;
                _signPropTransform.localRotation = _initialSignLocalRotation;
            }
        }

        public bool CanBeFocused(GameObject interactor)
        {
            if (!enabled || !gameObject.activeInHierarchy || !IsPromoterVisible)
                return false;

            return GameCompositionRoot.Instance == null || !GameCompositionRoot.Instance.IsPaused;
        }

        // Informational target only — dismissed via Laptop Hub ($100) or 3 Super Deals (GDD §8).
        public bool CanInteract(GameObject interactor) => false;
        public void Interact(GameObject interactor) { }
        public void InteractionFailed(GameObject interactor) { }

        private void EnsureReferences()
        {
            if (_interactionCollider == null)
                _interactionCollider = GetComponent<Collider>();
        }

        private void CaptureSignRotation()
        {
            if (_signRotationCaptured || _signPropTransform == null)
                return;

            _initialSignLocalRotation = _signPropTransform.localRotation;
            _signRotationCaptured = true;
        }
    }
}
