using System;
using System.Collections.Generic;
using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.Events;
using OpticalShop.Application.UI;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Persistence;
using OpticalShop.Domain.Rival;
using OpticalShop.Domain.Stations.Cutter;
using UnityEngine;
using UnityEngine.UIElements;

namespace OpticalShop.Adapters.UI
{
    /// <summary>
    /// Dedicated non-modal Unity UI Toolkit adapter for /OnboardingTipsUIDocument (Sort Order = 12 in Inspector).
    /// Binds declarative OnboardingTips.uxml to the pure C# IOnboardingTipsView contract without mutating
    /// UiFocusService, Time.timeScale, or UIDocument.sortingOrder (GDD §20.12, UI-006).
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class OnboardingTipsViewAdapter : MonoBehaviour, IOnboardingTipsView
    {
        [Header("Display Timing")]
        [SerializeField] private float _displayDurationSeconds = OnboardingTipsPresenter.DEFAULT_DISPLAY_DURATION_SECONDS;

        private UIDocument _uiDocument;
        private OnboardingTipsPresenter _presenter;
        private UnityDomainEventBus _subscribedBus;
        private bool _isStandalone;
        private bool _isUiWired;

        // Declarative UXML references (zero procedural VisualElement creation)
        private VisualElement _root;
        private VisualElement _card;
        private Label _lblBadge;
        private Label _lblQueue;
        private Label _lblTitle;
        private Label _lblBody;
        private Label _lblFooter;
        private VisualElement _progressFill;

        public OnboardingTipsPresenter Presenter => _presenter;
        public OnboardingTipToastViewModel CurrentViewModel { get; private set; }
        public bool IsTipVisible => _presenter != null && _presenter.IsVisible;
        public string ActiveTipId => _presenter?.ActiveTipId ?? string.Empty;

        private void Awake()
        {
            _uiDocument = GetComponent<UIDocument>();
        }

        private void Start()
        {
            EnsureInitialized();
        }

        private void OnEnable()
        {
            if (_presenter != null && !_isStandalone)
            {
                SubscribeToEventBus(GameCompositionRoot.Instance?.EventBus);
            }
        }

        private void OnDisable()
        {
            UnsubscribeFromEventBus();
            _isUiWired = false;
        }

        private void OnDestroy()
        {
            UnsubscribeFromEventBus();
        }

        private void Update()
        {
            if (!_isStandalone && _presenter == null && GameCompositionRoot.Instance != null && GameCompositionRoot.Instance.IsInitialized)
            {
                EnsureInitialized();
            }

            if (!_isUiWired && _uiDocument != null && _uiDocument.rootVisualElement != null)
            {
                BindVisualTree(_uiDocument.rootVisualElement);
                if (CurrentViewModel != null)
                {
                    Render(CurrentViewModel);
                }
            }

            if (_presenter != null && _presenter.IsVisible)
            {
                bool isPaused = GameCompositionRoot.Instance != null && GameCompositionRoot.Instance.IsPaused;
                if (!isPaused)
                {
                    _presenter.Tick(Time.deltaTime);
                    UpdateProgressFill(_presenter.RemainingDisplaySeconds);
                }
            }
        }

        public void InitializeStandalone(OnboardingTipsPresenter presenter)
        {
            UnsubscribeFromEventBus();
            _isStandalone = true;
            _presenter = presenter ?? throw new ArgumentNullException(nameof(presenter));
            EnsureUiBound();

            if (_presenter.CurrentViewModel != null)
            {
                Render(_presenter.CurrentViewModel);
            }
        }

        public void EnsureInitialized()
        {
            if (_uiDocument == null)
            {
                _uiDocument = GetComponent<UIDocument>();
            }

            EnsureUiBound();

            if (_isStandalone)
                return;

            var gcr = GameCompositionRoot.Instance;
            if (gcr == null || !gcr.IsInitialized || gcr.ShopProgressionRepository == null)
                return;

            if (_presenter == null)
            {
                _presenter = new OnboardingTipsPresenter(
                    this,
                    gcr.ShopProgressionRepository,
                    _displayDurationSeconds);
            }

            SubscribeToEventBus(gcr.EventBus);
        }

        public void BindVisualTree(VisualElement root)
        {
            if (root == null)
            {
                ClearElementReferences();
                _progressFill = null;
                _isUiWired = false;
                return;
            }

            _root = root.Q<VisualElement>("onboarding-tips-root");
            _card = root.Q<VisualElement>("onboarding-tip-card");
            _lblBadge = root.Q<Label>("lbl-onboarding-badge");
            _lblQueue = root.Q<Label>("lbl-onboarding-queue");
            _lblTitle = root.Q<Label>("lbl-onboarding-title");
            _lblBody = root.Q<Label>("lbl-onboarding-body");
            _lblFooter = root.Q<Label>("lbl-onboarding-footer");
            _progressFill = root.Q<VisualElement>("onboarding-tip-progress-fill");

            _isUiWired = true;
        }

        public void Render(OnboardingTipToastViewModel vm)
        {
            CurrentViewModel = vm;
            if (vm == null)
                return;

            EnsureUiBound();

            SetElementVisible(_card, vm.IsVisible);

            if (_lblBadge != null) _lblBadge.text = vm.BadgeText ?? string.Empty;
            if (_lblTitle != null) _lblTitle.text = vm.TitleText ?? string.Empty;
            if (_lblBody != null) _lblBody.text = vm.BodyText ?? string.Empty;
            if (_lblFooter != null) _lblFooter.text = vm.FooterHintText ?? string.Empty;

            bool hasQueueBadge = vm.IsVisible && !string.IsNullOrEmpty(vm.QueueBadgeText);
            SetElementVisible(_lblQueue, hasQueueBadge);
            if (_lblQueue != null) _lblQueue.text = vm.QueueBadgeText ?? string.Empty;

            UpdateProgressFill(vm.IsVisible ? vm.RemainingSeconds : 0f);
        }

        private void UpdateProgressFill(float remainingSeconds)
        {
            if (_progressFill == null)
                return;

            float duration = _displayDurationSeconds > 0.1f
                ? _displayDurationSeconds
                : OnboardingTipsPresenter.DEFAULT_DISPLAY_DURATION_SECONDS;

            float pct = Mathf.Clamp01(remainingSeconds / duration) * 100f;
            _progressFill.style.width = Length.Percent(pct);
        }

        public bool TryTriggerTip(string tipId)
        {
            EnsureInitialized();
            return _presenter != null && _presenter.TryTriggerTip(tipId);
        }

        public void DismissCurrentTip()
        {
            EnsureInitialized();
            _presenter?.DismissCurrentTip();
        }

        public IReadOnlyList<HelpTipEntryViewModel> BuildHelpCatalog()
        {
            EnsureInitialized();
            if (_presenter != null)
            {
                return _presenter.BuildHelpCatalog();
            }

            return OnboardingTipCatalog.BuildHelpEntries(
                GameCompositionRoot.Instance?.ShopProgressionRepository?.GetProgression());
        }

        private void SubscribeToEventBus(UnityDomainEventBus bus)
        {
            if (bus == null || _subscribedBus == bus)
                return;

            UnsubscribeFromEventBus();

            _subscribedBus = bus;
            _subscribedBus.Subscribe<ReputationChangedDomainEvent>(OnReputationChanged);
            _subscribedBus.Subscribe<LensCutStartedDomainEvent>(OnLensCutStarted);
            _subscribedBus.Subscribe<IncomingAttackTriggeredDomainEvent>(OnIncomingAttackTriggered);
            _subscribedBus.Subscribe<CustomerExitedDomainEvent>(OnCustomerExited);
            _subscribedBus.Subscribe<CustomerPatienceDepletedDomainEvent>(OnCustomerPatienceDepleted);
            _subscribedBus.Subscribe<ItemOrderedDomainEvent>(OnItemOrdered);
            _subscribedBus.Subscribe<CustomerPriceEvaluatedDomainEvent>(OnCustomerPriceEvaluated);
            _subscribedBus.Subscribe<SabotageAuthorizedDomainEvent>(OnSabotageAuthorized);
            _subscribedBus.Subscribe<GuidedPromptsToggledDomainEvent>(OnGuidedPromptsToggled);
            _subscribedBus.Subscribe<GameLoadedDomainEvent>(OnGameLoaded);
        }

        private void UnsubscribeFromEventBus()
        {
            if (_subscribedBus == null)
                return;

            _subscribedBus.Unsubscribe<ReputationChangedDomainEvent>(OnReputationChanged);
            _subscribedBus.Unsubscribe<LensCutStartedDomainEvent>(OnLensCutStarted);
            _subscribedBus.Unsubscribe<IncomingAttackTriggeredDomainEvent>(OnIncomingAttackTriggered);
            _subscribedBus.Unsubscribe<CustomerExitedDomainEvent>(OnCustomerExited);
            _subscribedBus.Unsubscribe<CustomerPatienceDepletedDomainEvent>(OnCustomerPatienceDepleted);
            _subscribedBus.Unsubscribe<ItemOrderedDomainEvent>(OnItemOrdered);
            _subscribedBus.Unsubscribe<CustomerPriceEvaluatedDomainEvent>(OnCustomerPriceEvaluated);
            _subscribedBus.Unsubscribe<SabotageAuthorizedDomainEvent>(OnSabotageAuthorized);
            _subscribedBus.Unsubscribe<GuidedPromptsToggledDomainEvent>(OnGuidedPromptsToggled);
            _subscribedBus.Unsubscribe<GameLoadedDomainEvent>(OnGameLoaded);
            _subscribedBus = null;
        }

        private void OnReputationChanged(ReputationChangedDomainEvent evt) => _presenter?.HandleReputationChanged(evt);
        private void OnLensCutStarted(LensCutStartedDomainEvent evt) => _presenter?.HandleLensCutStarted(evt);
        private void OnIncomingAttackTriggered(IncomingAttackTriggeredDomainEvent evt) => _presenter?.HandleIncomingAttackTriggered(evt);
        private void OnCustomerExited(CustomerExitedDomainEvent evt) => _presenter?.HandleCustomerExited(evt);
        private void OnCustomerPatienceDepleted(CustomerPatienceDepletedDomainEvent evt) => _presenter?.HandleCustomerPatienceDepleted(evt);
        private void OnItemOrdered(ItemOrderedDomainEvent evt) => _presenter?.HandleItemOrdered(evt);
        private void OnCustomerPriceEvaluated(CustomerPriceEvaluatedDomainEvent evt) => _presenter?.HandleCustomerPriceEvaluated(evt);
        private void OnSabotageAuthorized(SabotageAuthorizedDomainEvent evt) => _presenter?.HandleSabotageAuthorized(evt);
        private void OnGuidedPromptsToggled(GuidedPromptsToggledDomainEvent evt)
        {
            if (evt != null)
            {
                _presenter?.HandleGuidedPromptsToggled(evt.SkipGuidedPrompts);
            }
        }
        private void OnGameLoaded(GameLoadedDomainEvent evt) => _presenter?.HandleGameLoaded();

        private void EnsureUiBound()
        {
            if (!_isUiWired && _uiDocument != null && _uiDocument.rootVisualElement != null)
            {
                BindVisualTree(_uiDocument.rootVisualElement);
            }
        }

        private void ClearElementReferences()
        {
            _root = null;
            _card = null;
            _lblBadge = null;
            _lblQueue = null;
            _lblTitle = null;
            _lblBody = null;
            _lblFooter = null;
        }

        private static void SetElementVisible(VisualElement element, bool visible)
        {
            element?.EnableInClassList(UIConstants.HiddenClass, !visible);
        }
    }
}
