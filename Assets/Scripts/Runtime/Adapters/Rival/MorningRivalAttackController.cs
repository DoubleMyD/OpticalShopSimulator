using System;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Pickup;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.Events;
using OpticalShop.Adapters.UI;
using OpticalShop.Application.UI;
using OpticalShop.Application.UseCases.Rival;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Persistence;
using OpticalShop.Domain.Rival;
using OpticalShop.Domain.Stations.CashRegister;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OpticalShop.Adapters.Rival
{
    /// <summary>
    /// Scene-level Unity adapter orchestrating 3D Morning/Open Rival Attacks in OpticalShop.unity:
    /// - 3-4 Exterior Graffiti decals + Sponge &amp; Bucket ([F] equip + [Hold LMB] ~5s total scrub)
    /// - LuxOptic Corp Sidewalk Promoter NPC (visible Morning/Open, hidden on dismissal or Night)
    /// Syncs reactively with GameCompositionRoot.EventBus and exposes deterministic TickScrub for tests.
    /// </summary>
    [DisallowMultipleComponent]
    public class MorningRivalAttackController : MonoBehaviour
    {
        [Header("3D Scene References")]
        [SerializeField] private GraffitiDecalTarget[] _graffitiDecals = Array.Empty<GraffitiDecalTarget>();
        [SerializeField] private CleaningSpongeTool _cleaningSponge;
        [SerializeField] private SpongeBucketStation _spongeBucket;
        [SerializeField] private SidewalkPromoterController _sidewalkPromoter;

        [Header("Optional Runtime Overrides")]
        [SerializeField] private InteractionAddon _playerInteractionAddon;
        [SerializeField] private PickupAddon _playerPickupAddon;
        [SerializeField] private CInputHandler _inputHandler;
        [SerializeField] private bool _readHardwareMouseInput = true;

        private GraffitiScrubSession _scrubSession;
        private UnityDomainEventBus _subscribedBus;
        private bool[] _decalActiveMask = Array.Empty<bool>();
        private bool _isExecutingScrubTick;
        private int _activeScrubTargetIndex = -1;

        public GraffitiScrubSession ScrubSession => _scrubSession;
        public MorningAttackVisualState CurrentVisualState { get; private set; }
        public GraffitiDecalTarget[] GraffitiDecals => _graffitiDecals;
        public CleaningSpongeTool CleaningSponge => _cleaningSponge;
        public SpongeBucketStation SpongeBucket => _spongeBucket;
        public SidewalkPromoterController SidewalkPromoter => _sidewalkPromoter;

        public int ActiveVisibleDecalCount
        {
            get
            {
                int count = 0;
                if (_graffitiDecals == null)
                    return 0;

                for (int i = 0; i < _graffitiDecals.Length; i++)
                {
                    if (_graffitiDecals[i] != null && _graffitiDecals[i].IsDecalActive)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public bool ReadHardwareMouseInput
        {
            get => _readHardwareMouseInput;
            set => _readHardwareMouseInput = value;
        }

        private void Awake()
        {
            EnsureDecalMaskSized();
        }

        private void Start()
        {
            EnsureInitialized();
            RefreshVisualState();
        }

        private void OnEnable()
        {
            var gcr = GameCompositionRoot.Instance;
            if (gcr != null && gcr.IsInitialized)
            {
                EnsureInitialized();
                RefreshVisualState();
            }
        }

        private void OnDisable()
        {
            UnsubscribeFromEventBus();
        }

        public void ConfigureForTest(
            GraffitiDecalTarget[] decals,
            CleaningSpongeTool sponge,
            SpongeBucketStation bucket,
            SidewalkPromoterController promoter,
            bool readHardwareMouseInput = false)
        {
            _graffitiDecals = decals ?? Array.Empty<GraffitiDecalTarget>();
            _cleaningSponge = sponge;
            _spongeBucket = bucket;
            _sidewalkPromoter = promoter;
            _readHardwareMouseInput = readHardwareMouseInput;
            EnsureDecalMaskSized();
            EnsureInitialized();
            RefreshVisualState();
        }

        public void EnsureInitialized()
        {
            EnsureDecalMaskSized();

            var gcr = GameCompositionRoot.Instance;
            if (gcr == null || !gcr.IsInitialized)
                return;

            if (_scrubSession == null && gcr.CleanGraffitiUseCase != null && gcr.RivalRepository != null && gcr.DayCycleRepository != null)
            {
                _scrubSession = new GraffitiScrubSession(
                    gcr.CleanGraffitiUseCase,
                    gcr.RivalRepository,
                    gcr.DayCycleRepository);
            }

            SubscribeToEventBus(gcr.EventBus);
        }

        private void Update()
        {
            var gcr = GameCompositionRoot.Instance;
            if (gcr == null || !gcr.IsInitialized)
                return;

            if (_scrubSession == null || _subscribedBus != gcr.EventBus)
            {
                EnsureInitialized();
                RefreshVisualState();
            }

            if (!_readHardwareMouseInput)
                return;

            bool canProcessInput = !gcr.IsPaused
                && (gcr.UiFocusService == null
                    || (gcr.UiFocusService.CurrentInputState == CInputHandler.InputState.Player && gcr.UiFocusService.IsCursorLocked))
                && IsPlayerInputActive();

            if (!canProcessInput)
            {
                if (gcr.IsPaused)
                {
                    _scrubSession?.Tick(0f, -1, false, false, isPaused: true);
                }
                else
                {
                    CancelScrubVisuals();
                }
                return;
            }

            var interaction = ResolveInteractionAddon();
            var pickup = ResolvePickupAddon();
            bool isHoldingSponge = pickup != null && pickup.HeldItem is CleaningSpongeTool;
            int focusedDecalIndex = -1;

            if (interaction != null && interaction.IsEnabled && interaction.CurrentFocusedInteractable is GraffitiDecalTarget target && target.IsDecalActive)
            {
                focusedDecalIndex = ResolveSlotIndexForTarget(target);
            }

            bool isHoldingLmb = Mouse.current != null && Mouse.current.leftButton.isPressed;
            TickScrub(Time.deltaTime, focusedDecalIndex, isHoldingLmb, isHoldingSponge);
        }

        /// <summary>
        /// Deterministic scrub tick usable from both Update() and automated EditMode/PlayMode tests.
        /// </summary>
        public GraffitiScrubTickResult TickScrub(
            float deltaTime,
            int targetDecalIndex,
            bool isHoldingPrimaryMouse,
            bool isHoldingSponge)
        {
            EnsureInitialized();
            if (_scrubSession == null)
                return GraffitiScrubTickResult.Idle(0);

            var gcr = GameCompositionRoot.Instance;
            bool isPaused = gcr != null && gcr.IsPaused;

            int validIndex = (targetDecalIndex >= 0
                && targetDecalIndex < _graffitiDecals.Length
                && _graffitiDecals[targetDecalIndex] != null
                && _graffitiDecals[targetDecalIndex].IsDecalActive)
                ? targetDecalIndex
                : -1;

            _isExecutingScrubTick = true;
            _activeScrubTargetIndex = validIndex;
            GraffitiScrubTickResult result;
            try
            {
                result = _scrubSession.Tick(
                    deltaTime,
                    validIndex,
                    isHoldingPrimaryMouse,
                    isHoldingSponge,
                    isPaused);
            }
            finally
            {
                _isExecutingScrubTick = false;
                _activeScrubTargetIndex = -1;
            }

            if (result.CompletedDecal)
            {
                if (result.CompletedDecalIndex >= 0 && result.CompletedDecalIndex < _decalActiveMask.Length)
                {
                    _decalActiveMask[result.CompletedDecalIndex] = false;
                }

                ClearAllDecalProgress();
                RefreshVisualState();
                return result;
            }

            ApplyScrubProgressToDecals(result.IsScrubbing ? result.ActiveDecalIndex : -1, result.NormalizedProgress);
            return result;
        }

        public void RefreshVisualState()
        {
            EnsureDecalMaskSized();

            var gcr = GameCompositionRoot.Instance;
            var rival = gcr?.RivalRepository?.GetRivalShop();
            var dayCycle = gcr?.DayCycleRepository?.GetDayCycle();

            int slotCount = _graffitiDecals != null ? _graffitiDecals.Length : 0;
            CurrentVisualState = MorningAttackVisualState.Evaluate(rival, dayCycle, slotCount);

            _scrubSession?.SyncBatchFromCurrentState();

            ReconcileDecalMask(CurrentVisualState.VisibleGraffitiDecalCount);
            ApplyDecalMask();

            if (_spongeBucket != null)
            {
                _spongeBucket.SetHighlightActive(CurrentVisualState.IsSpongeHighlighted);
            }

            if (_sidewalkPromoter != null)
            {
                _sidewalkPromoter.SetPromoterState(
                    CurrentVisualState.IsSidewalkPromoterVisible,
                    CurrentVisualState.PromoterSuperDealCount);
            }
        }

        public void ResetSpongeToBucket()
        {
            if (_cleaningSponge != null)
            {
                _cleaningSponge.ReturnToBucket(ResolvePickupAddon());
            }
        }

        private void OnIncomingAttackTriggered(IncomingAttackTriggeredDomainEvent evt)
        {
            RefreshVisualState();
        }

        private void OnGraffitiCleaned(GraffitiCleanedDomainEvent evt)
        {
            if (_isExecutingScrubTick
                && _activeScrubTargetIndex >= 0
                && _activeScrubTargetIndex < _decalActiveMask.Length)
            {
                _decalActiveMask[_activeScrubTargetIndex] = false;
            }

            RefreshVisualState();

            if (evt != null && evt.RemainingGraffitiCount == 0)
            {
                ResolveHudView()?.ShowToastNotification(UiStringKeys.HudGraffitiCleanedToast, "success");
            }
        }

        private void OnBouncerDismissed(BouncerDismissedDomainEvent evt)
        {
            RefreshVisualState();

            if (evt != null)
            {
                string msg = evt.DismissedBySuperDeals
                    ? UiStringKeys.HudPromoterDismissedDealsToast
                    : UiStringKeys.HudPromoterDismissedShadyToast;
                ResolveHudView()?.ShowToastNotification(msg, "success");
            }
        }

        private void OnPhaseChanged(PhaseChangedDomainEvent evt)
        {
            CancelScrubVisuals();
            RefreshVisualState();
        }

        private void OnDayAdvanced(DayAdvancedDomainEvent evt)
        {
            CancelScrubVisuals();
            ResetSpongeToBucket();
            RefreshVisualState();
        }

        private void OnGameLoaded(GameLoadedDomainEvent evt)
        {
            _scrubSession?.Reset();
            ClearAllDecalProgress();
            ResetSpongeToBucket();
            RefreshVisualState();
        }

        private void OnSaleCompleted(SaleCompletedDomainEvent evt)
        {
            RefreshVisualState();
        }

        private void SubscribeToEventBus(UnityDomainEventBus bus)
        {
            if (bus == null || _subscribedBus == bus)
                return;

            UnsubscribeFromEventBus();

            _subscribedBus = bus;
            _subscribedBus.Subscribe<IncomingAttackTriggeredDomainEvent>(OnIncomingAttackTriggered);
            _subscribedBus.Subscribe<GraffitiCleanedDomainEvent>(OnGraffitiCleaned);
            _subscribedBus.Subscribe<BouncerDismissedDomainEvent>(OnBouncerDismissed);
            _subscribedBus.Subscribe<PhaseChangedDomainEvent>(OnPhaseChanged);
            _subscribedBus.Subscribe<DayAdvancedDomainEvent>(OnDayAdvanced);
            _subscribedBus.Subscribe<GameLoadedDomainEvent>(OnGameLoaded);
            _subscribedBus.Subscribe<SaleCompletedDomainEvent>(OnSaleCompleted);
        }

        private void UnsubscribeFromEventBus()
        {
            if (_subscribedBus == null)
                return;

            _subscribedBus.Unsubscribe<IncomingAttackTriggeredDomainEvent>(OnIncomingAttackTriggered);
            _subscribedBus.Unsubscribe<GraffitiCleanedDomainEvent>(OnGraffitiCleaned);
            _subscribedBus.Unsubscribe<BouncerDismissedDomainEvent>(OnBouncerDismissed);
            _subscribedBus.Unsubscribe<PhaseChangedDomainEvent>(OnPhaseChanged);
            _subscribedBus.Unsubscribe<DayAdvancedDomainEvent>(OnDayAdvanced);
            _subscribedBus.Unsubscribe<GameLoadedDomainEvent>(OnGameLoaded);
            _subscribedBus.Unsubscribe<SaleCompletedDomainEvent>(OnSaleCompleted);
            _subscribedBus = null;
        }

        private void EnsureDecalMaskSized()
        {
            int targetLen = _graffitiDecals != null ? _graffitiDecals.Length : 0;
            if (_decalActiveMask == null || _decalActiveMask.Length != targetLen)
            {
                _decalActiveMask = new bool[targetLen];
            }
        }

        private void ReconcileDecalMask(int desiredVisibleCount)
        {
            int currentCount = 0;
            for (int i = 0; i < _decalActiveMask.Length; i++)
            {
                if (_decalActiveMask[i])
                    currentCount++;
            }

            if (currentCount < desiredVisibleCount)
            {
                for (int i = 0; i < _decalActiveMask.Length && currentCount < desiredVisibleCount; i++)
                {
                    if (!_decalActiveMask[i])
                    {
                        _decalActiveMask[i] = true;
                        currentCount++;
                    }
                }
            }
            else if (currentCount > desiredVisibleCount)
            {
                for (int i = _decalActiveMask.Length - 1; i >= 0 && currentCount > desiredVisibleCount; i--)
                {
                    if (_decalActiveMask[i])
                    {
                        _decalActiveMask[i] = false;
                        currentCount--;
                    }
                }
            }
        }

        private void ApplyDecalMask()
        {
            if (_graffitiDecals == null)
                return;

            for (int i = 0; i < _graffitiDecals.Length; i++)
            {
                var decal = _graffitiDecals[i];
                if (decal != null)
                {
                    decal.SetDecalActive(i < _decalActiveMask.Length && _decalActiveMask[i]);
                }
            }
        }

        private void ApplyScrubProgressToDecals(int activeIndex, float normalizedProgress)
        {
            if (_graffitiDecals == null)
                return;

            for (int i = 0; i < _graffitiDecals.Length; i++)
            {
                var decal = _graffitiDecals[i];
                if (decal == null)
                    continue;

                decal.SetScrubProgress(i == activeIndex ? normalizedProgress : 0f);
            }
        }

        private void CancelScrubVisuals()
        {
            _scrubSession?.CancelActiveScrub();
            ClearAllDecalProgress();
        }

        private void ClearAllDecalProgress()
        {
            ApplyScrubProgressToDecals(-1, 0f);
        }

        private int ResolveSlotIndexForTarget(GraffitiDecalTarget target)
        {
            if (target == null || _graffitiDecals == null)
                return -1;

            for (int i = 0; i < _graffitiDecals.Length; i++)
            {
                if (ReferenceEquals(_graffitiDecals[i], target))
                    return i;
            }

            return -1;
        }

        private bool IsPlayerInputActive()
        {
            if (_inputHandler == null)
                _inputHandler = FindAnyObjectByType<CInputHandler>();

            return _inputHandler == null || _inputHandler.CurrentState == CInputHandler.InputState.Player;
        }

        private InteractionAddon ResolveInteractionAddon()
        {
            if (_playerInteractionAddon == null)
                _playerInteractionAddon = FindAnyObjectByType<InteractionAddon>();
            return _playerInteractionAddon;
        }

        private PickupAddon ResolvePickupAddon()
        {
            if (_playerPickupAddon == null)
                _playerPickupAddon = FindAnyObjectByType<PickupAddon>();
            return _playerPickupAddon;
        }

        private static FpsHudViewAdapter ResolveHudView()
        {
            return FindAnyObjectByType<FpsHudViewAdapter>(FindObjectsInactive.Include);
        }
    }
}
