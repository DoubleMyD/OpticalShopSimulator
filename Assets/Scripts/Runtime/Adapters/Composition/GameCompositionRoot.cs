using System;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Economy;
using Blocks.Gameplay.Stations;
using OpticalShop.Adapters.Animations;
using OpticalShop.Adapters.Audio;
using OpticalShop.Adapters.Events;
using OpticalShop.Adapters.Inventory;
using OpticalShop.Adapters.Persistence;
using OpticalShop.Adapters.Repositories;
using OpticalShop.Adapters.Rival;
using OpticalShop.Adapters.Services;
using OpticalShop.Adapters.UI;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UseCases.Customers;
using OpticalShop.Application.UseCases.DayCycle;
using OpticalShop.Application.UseCases.Economy;
using OpticalShop.Application.UseCases.Persistence;
using OpticalShop.Application.UseCases.Rival;
using OpticalShop.Application.UseCases.Stations;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Persistence;
using OpticalShop.Domain.Rival;
using UnityEngine;
using DomainItemCategory = OpticalShop.Domain.Economy.ItemCategory;

namespace OpticalShop.Adapters.Composition
{
    /// <summary>
    /// Scene-level Composition Root per Uncle Bob Clean Architecture.
    /// Wires pure C# domain aggregates, repositories, ports, and application use cases
    /// into the Unity lifecycle without static God singletons.
    /// Attached to the Core_Director or equivalent manager GameObject.
    /// </summary>
    public class GameCompositionRoot : MonoBehaviour
    {
        public static GameCompositionRoot Instance { get; private set; }

        [Header("Audio Configuration")]
        [SerializeField] private AudioSource _audioSource;
        [SerializeField] private AudioCueDatabase _audioCueDatabase;

        [Header("Economy Configuration (wayfinder 09)")]
        [Tooltip("SO asset catalog (SItemCatalog) — single source of truth for products. Adopted into CatalogRegistry before repos construct.")]
        [SerializeField] private SItemCatalog _itemCatalog;

        [Header("UI Iconography (UI-007)")]
        [Tooltip("Unified UI icon catalog combining SItemCatalog, SFurnitureItemDefinition, supplementary entries, and fallback sprite.")]
        [SerializeField] private UiItemIconCatalog _uiItemIconCatalog;

        [Header("Event Bus Debugging")]
        [SerializeField] private bool _logDomainEvents = false;

        [Header("Determinism & Simulation Debugging")]
        [SerializeField] private bool _useFixedSeed = false;
        [SerializeField] private int _debugSeed = 0;

        [Header("Day Cycle & UI References (IMP-013)")]
        [SerializeField] private bool _autoInitializeDay1StarterBoxesOnStart = false;
        [Tooltip("Enables live Morning incoming rival attacks (Graffiti & Sidewalk Promoter) starting Day 2 (GDD §§8, 20.6, RIV-001).")]
        [SerializeField] private bool _enableLiveIncomingRivalAttacks = true;
        [SerializeField] private LaptopHubViewAdapter _laptopHubView;
        [SerializeField] private FpsHudViewAdapter _fpsHudView;
        [SerializeField] private PauseMenuViewAdapter _pauseMenuView;
        [SerializeField] private SettingsViewAdapter _settingsView;
        [SerializeField] private EndOfDaySummaryViewAdapter _endOfDaySummaryView;
        [SerializeField] private Day1ChecklistViewAdapter _day1ChecklistView;
        [SerializeField] private OnboardingTipsViewAdapter _onboardingTipsView;
        [SerializeField] private BuyoutEndingViewAdapter _buyoutEndingView;
        [SerializeField] private MorningRivalAttackController _morningRivalAttackController;

        /// <summary>14 (wayfinder): clean animation adapter template on the customer prefab —
        /// copied onto each spawned customer and bound to its domain-event identity.</summary>
        [SerializeField] private CustomerAnimationAdapter _customerAnimationAdapterTemplate;

        // Repositories
        public IDayCycleRepository DayCycleRepository { get; private set; }
        public IWalletRepository WalletRepository { get; private set; }
        public IReputationRepository ReputationRepository { get; private set; }
        public IPricingRepository PricingRepository { get; private set; }
        public IRivalShopRepository RivalRepository { get; private set; }
        public ICustomerRepository CustomerRepository { get; private set; }
        public IShopProgressionRepository ShopProgressionRepository { get; private set; }

        // Ports
        public UnityDomainEventBus EventBus { get; private set; }
        public IAudioPort AudioPort { get; private set; }
        public ISaveStoragePort SaveStoragePort { get; private set; }
        public IJsonSerializerPort JsonSerializerPort { get; private set; }
        public IRandomProvider RandomProvider { get; private set; }
        public ICatalogProvider CatalogProvider { get; private set; }
        public IWorkbenchSafetyService WorkbenchSafetyService { get; private set; }
        public UiFocusService UiFocusService { get; private set; }
        /// <summary>Station discovery service (wayfinder 07).</summary>
        public StationQueryService StationQuery { get; private set; }

        /// <summary>Inventory service (wayfinder 08) — replaces the legacy InventoryManager singleton.</summary>
        public InventoryService Inventory { get; private set; }
        public IInventoryService InventoryPort => Inventory;

        /// <summary>SO catalog lookup service (wayfinder 09) — replaces EconomyManager.GetCatalogEntry.</summary>
        public StationCatalog StationCatalog { get; private set; }

        /// <summary>Unified O(1) UI item icon resolver (UI-007).</summary>
        public UiItemIconResolver ItemIconResolver { get; private set; }

        /// <summary>Overrides the active UI item icon resolver (primarily for isolated test setups).</summary>
        public void SetItemIconResolver(UiItemIconResolver resolver)
        {
            ItemIconResolver = resolver;
        }

        // Day Cycle & Roster State
        public DailyRosterScheduler ActiveDailyRoster { get; private set; }
        public ShopCapacityTracker CapacityTracker { get; private set; }
        public bool EnableLiveIncomingRivalAttacks
        {
            get => _enableLiveIncomingRivalAttacks;
            set => _enableLiveIncomingRivalAttacks = value;
        }
        public bool IsPaused => DayCycleRepository?.GetDayCycle()?.IsPaused ?? false;
        public bool IsLensCutterOperating { get; private set; }
        public event Action<bool> OnLensCutterOperationStateChanged;

        // Day Cycle Use Cases
        public OpenShopUseCase OpenShopUseCase { get; private set; }
        public TickOperationalClockUseCase TickClockUseCase { get; private set; }
        public AdvanceDayUseCase AdvanceDayUseCase { get; private set; }
        public TriggerEarlyCloseUseCase TriggerEarlyCloseUseCase { get; private set; }
        public SleepAndAdvanceDayUseCase SleepAndAdvanceDayUseCase { get; private set; }

        // Economy Use Cases
        public ProcessSaleTransactionUseCase ProcessSaleUseCase { get; private set; }
        public UpdateProductPriceUseCase UpdatePriceUseCase { get; private set; }
        public GetEconomicStatusUseCase GetEconomicStatusUseCase { get; private set; }
        public PlaceFurnitureUseCase PlaceFurnitureUseCase { get; private set; }

        // Rival & Sabotage Use Cases
        public ExecuteNightSabotageUseCase SabotageUseCase { get; private set; }
        public AuthorizeNightSabotageUseCase AuthorizeSabotageUseCase { get; private set; }
        public CompleteNightSabotageUseCase CompleteSabotageUseCase { get; private set; }
        public HandleGuardCatchUseCase HandleGuardCatchUseCase { get; private set; }
        public PurchaseBuyoutDeedUseCase PurchaseBuyoutDeedUseCase { get; private set; }
        public DismissBouncerUseCase DismissBouncerUseCase { get; private set; }
        public CleanGraffitiUseCase CleanGraffitiUseCase { get; private set; }
        public ProcessOvernightRivalTurnUseCase OvernightRivalTurnUseCase { get; private set; }

        // Persistence Use Cases
        public SaveGameUseCase SaveGameUseCase { get; private set; }
        public LoadGameUseCase LoadGameUseCase { get; private set; }

        // Customer Use Cases
        public EvaluateCustomerPriceUseCase EvaluatePriceUseCase { get; private set; }
        public SpawnCustomerUseCase SpawnCustomerUseCase { get; private set; }
        public TickCustomerPatienceUseCase TickPatienceUseCase { get; private set; }
        public TransitionCustomerStateUseCase TransitionCustomerUseCase { get; private set; }

        /// <summary>Customer spawn/pool/routing orchestrator (wayfinder 10), resolved in Awake.</summary>
        private CustomerManager _customerManager;

        // Station Use Cases
        public ExecuteRepairMinigameUseCase RepairMinigameUseCase { get; private set; }
        public FinalizeCashRegisterCheckoutUseCase CheckoutUseCase { get; private set; }
        public ProcessLensCutProgressUseCase LensCutUseCase { get; private set; }

        public bool IsInitialized { get; private set; }
        public SessionLaunchMode ActiveLaunchMode { get; private set; } = SessionLaunchMode.DirectEditorStart;
        public Result<SaveSlotMetadata> LastStartupLoadResult { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            _customerManager = UnityEngine.Object.FindAnyObjectByType<CustomerManager>();
            InitializeCompositionRoot();

            var hotkeyRouter = GetComponent<GlobalHotkeyRouter>();
            if (hotkeyRouter == null)
            {
                hotkeyRouter = gameObject.AddComponent<GlobalHotkeyRouter>();
            }
            hotkeyRouter.Bind(this);
        }

        private void Start()
        {
            var launchMode = SessionLaunchContext.Consume(out string launchSlotKey, out ISaveStoragePort storageOverride);
            ActiveLaunchMode = launchMode;

            if (storageOverride != null)
            {
                ConfigureSaveStorage(storageOverride);
            }

            switch (launchMode)
            {
                case SessionLaunchMode.NewGame:
                    InitializeDay1StarterBoxes();
                    break;

                case SessionLaunchMode.Continue:
                    LastStartupLoadResult = LoadGameUseCase.Execute(launchSlotKey);
                    if (LastStartupLoadResult.IsFailure)
                    {
                        Debug.LogWarning($"[GameCompositionRoot] Continue launch failed for slot '{launchSlotKey}': {LastStartupLoadResult.Error}");
                    }
                    break;

                case SessionLaunchMode.DirectEditorStart:
                default:
                    if (_autoInitializeDay1StarterBoxesOnStart
                        && DayCycleRepository?.GetDayCycle()?.CurrentDay == 1
                        && DayCycleRepository?.GetDayCycle()?.CurrentPhase == DayPhase.Morning)
                    {
                        InitializeDay1StarterBoxes();
                    }
                    break;
            }
        }

        /// <summary>Typed accessor for the CustomerManager registered in Awake (wayfinder 10).</summary>
        public CustomerManager CustomerManager => _customerManager;
        public LaptopHubViewAdapter LaptopHubView => ResolveLaptopHub();
        public PauseMenuViewAdapter PauseMenuView => ResolvePauseMenu();
        public SettingsViewAdapter SettingsView => ResolveSettingsView();
        public EndOfDaySummaryViewAdapter EndOfDaySummaryView => ResolveEndOfDaySummaryView();
        public Day1ChecklistViewAdapter Day1ChecklistView => ResolveDay1ChecklistView();
        public OnboardingTipsViewAdapter OnboardingTipsView => ResolveOnboardingTipsView();
        public BuyoutEndingViewAdapter BuyoutEndingView => ResolveBuyoutEndingView();
        public MorningRivalAttackController MorningRivalAttackController => ResolveMorningRivalAttackController();
        public event Action<SleepAndAdvanceDayResult> OnDaySleepCompleted;

        /// <summary>14 (wayfinder): attach the animation adapter template to a freshly spawned customer
        /// and bind it to the FSM's domain-event identity. No-op when no template is set (test scenes).</summary>
        public void BindCustomerAnimationAdapter(UnityEngine.GameObject customer)
        {
            if (customer == null || _customerAnimationAdapterTemplate == null) return;

            var fsm = customer.GetComponent<CustomerStateMachine>();
            if (fsm == null) return;

            var adapter = customer.GetComponent<CustomerAnimationAdapter>();
            if (adapter == null)
                adapter = UnityEngine.Object.Instantiate(_customerAnimationAdapterTemplate, customer.transform);

            adapter.BindCustomer(fsm.CustomerId, EventBus);
        }

        private void InitializeCompositionRoot()
        {
            // 1. Ports & Adapters
            EventBus = new UnityDomainEventBus(_logDomainEvents);
            var audioAdapter = new UnityAudioAdapter(_audioSource != null ? _audioSource : GetComponent<AudioSource>());
            if (_audioCueDatabase != null)
            {
                _audioCueDatabase.PopulateAdapter(audioAdapter);
            }
            AudioPort = audioAdapter;
            SaveStoragePort = new LocalLowSaveStorageAdapter();
            JsonSerializerPort = new JsonSerializerAdapter();
            RandomProvider = _useFixedSeed ? new DefaultRandomProvider(_debugSeed) : new DefaultRandomProvider();

            // 09 / WF-002: SO catalog is the single source of truth for retail SKUs. Populate() BEFORE
            // any repository constructs (PricingMatrix ctor seeds prices from CatalogProvider). SO ids
            // (frame_plastic_square …) merge without erasing non-retail domain items (testina_*, buyout_deed).
            if (_itemCatalog != null)
            {
                var defs = _itemCatalog.items;
                var catalogItems = new System.Collections.Generic.List<ProductItem>();
                if (defs != null)
                {
                    foreach (var def in defs)
                    {
                        if (def == null) continue;
                        decimal baseCost = Math.Round((decimal)def.baseCost, 2, MidpointRounding.AwayFromZero);
                        decimal suggestedRetail = (decimal)def.suggestedRetail;
                        int tier = def.tier > 0 ? def.tier : 1;
                        int requiredRepLevel = def.requiredRepLevel > 0 ? def.requiredRepLevel : 1;
                        catalogItems.Add(new ProductItem(
                            def.itemId,
                            def.displayName,
                            MapCategory(def.category),
                            tier,
                            baseCost,
                            suggestedRetail,
                            requiredRepLevel));
                    }
                }
                CatalogRegistry.Populate(catalogItems);
                CatalogProvider = new InMemoryCatalogProvider(CatalogRegistry.AllItems.Values);

                var stationCatalog = new StationCatalog();
                stationCatalog.Populate(defs);
                StationCatalog = stationCatalog;
            }
            else
            {
                CatalogRegistry.ResetToDefaults();
                CatalogProvider = new InMemoryCatalogProvider(CatalogRegistry.AllItems.Values);
            }

            ItemIconResolver = new UiItemIconResolver(_uiItemIconCatalog, _itemCatalog);
            StationQuery = new StationQueryService();
            UiFocusService = new UiFocusService(inputHandlerResolver: () => FindAnyObjectByType<CInputHandler>());

            // InventoryService (08): created here, subscribes PhaseChanged itself;
            // released when the bus is cleared in OnDestroy.
            Inventory = new InventoryService(EventBus);
            Inventory.Attach();

            // 2. Repositories
            DayCycleRepository = new InMemoryDayCycleRepository();
            WalletRepository = new InMemoryWalletRepository();
            ReputationRepository = new InMemoryReputationRepository();
            PricingRepository = new InMemoryPricingRepository(catalogProvider: CatalogProvider);
            RivalRepository = new InMemoryRivalShopRepository();
            CustomerRepository = new InMemoryCustomerRepository();
            ShopProgressionRepository = new InMemoryShopProgressionRepository();
            WorkbenchSafetyService = new WorkbenchSafetyAdapter(Inventory, ShopProgressionRepository, CatalogProvider);
            CapacityTracker = new ShopCapacityTracker(ShopProgressionRepository.GetProgression().SeatingExpansions);

            // 3. Customer & Day Cycle Use Cases
            // 4. Economy Use Cases
            // 5. Rival & Sabotage Use Cases
            // 6. Persistence & Bed Sequence Use Cases
            // 7. Remaining Customer Use Cases
            // 8. Station Use Cases
            WireAllUseCases();

            EventBus.Subscribe<GameLoadedDomainEvent>(OnGameLoaded);
            EventBus.Subscribe<BouncerDismissedDomainEvent>(OnBouncerDismissed);

            IsInitialized = true;
            Debug.Log("[GameCompositionRoot] Clean Architecture Core successfully initialized.");
        }

        /// <summary>
        /// Maps the legacy per-item global ItemCategory (from SO assets) to the clean broad ItemCategory
        /// (wayfinder 09 decision 4). Legacy enum is quarantined by this ticket — the int is baked in,
        /// so the mapping is written out explicitly; values not in the list fall back to Special.
        /// </summary>
        private static DomainItemCategory MapCategory(global::ItemCategory legacyCategory)
        {
            switch (legacyCategory)
            {
                case global::ItemCategory.FramePlastic:
                case global::ItemCategory.FrameMetal:
                case global::ItemCategory.FramePremiumAcetate:
                    return DomainItemCategory.Frame;
                case global::ItemCategory.LensClear:
                case global::ItemCategory.LensBlueCut:
                case global::ItemCategory.LensPhotochromic:
                    return DomainItemCategory.Lens;
                case global::ItemCategory.AccessoryMicrofiberCloth:
                case global::ItemCategory.AccessoryCleaningSpray:
                case global::ItemCategory.AccessoryCase:
                    return DomainItemCategory.Accessory;
                default: // RepairJob, SabotagePenalty, Other
                    return DomainItemCategory.Special;
            }
        }

        private void WireAllUseCases()
        {
            OpenShopUseCase = new OpenShopUseCase(DayCycleRepository, EventBus, AudioPort, ReputationRepository);
            TickPatienceUseCase = new TickCustomerPatienceUseCase(CustomerRepository, ReputationRepository, EventBus, DayCycleRepository);
            TickClockUseCase = new TickOperationalClockUseCase(
                DayCycleRepository,
                EventBus,
                CustomerRepository,
                ReputationRepository,
                WorkbenchSafetyService,
                Inventory,
                AudioPort,
                TickPatienceUseCase,
                RivalRepository);
            AdvanceDayUseCase = new AdvanceDayUseCase(DayCycleRepository, EventBus);
            TriggerEarlyCloseUseCase = new TriggerEarlyCloseUseCase(DayCycleRepository, EventBus, ReputationRepository, AudioPort, RivalRepository);

            ProcessSaleUseCase = new ProcessSaleTransactionUseCase(WalletRepository, ReputationRepository, EventBus, AudioPort, DayCycleRepository, ShopProgressionRepository);
            UpdatePriceUseCase = new UpdateProductPriceUseCase(PricingRepository, EventBus);
            GetEconomicStatusUseCase = new GetEconomicStatusUseCase(WalletRepository, ReputationRepository, CatalogProvider);
            PlaceFurnitureUseCase = new PlaceFurnitureUseCase(DayCycleRepository, WalletRepository, ShopProgressionRepository, EventBus);

            AuthorizeSabotageUseCase = new AuthorizeNightSabotageUseCase(RivalRepository, ReputationRepository, EventBus);
            CompleteSabotageUseCase = new CompleteNightSabotageUseCase(RivalRepository, WalletRepository, EventBus, AudioPort);
            HandleGuardCatchUseCase = new HandleGuardCatchUseCase(RivalRepository, WalletRepository, ReputationRepository, EventBus, AudioPort, RandomProvider);
            PurchaseBuyoutDeedUseCase = new PurchaseBuyoutDeedUseCase(RivalRepository, WalletRepository, ReputationRepository, EventBus, AudioPort, ShopProgressionRepository);
            SabotageUseCase = new ExecuteNightSabotageUseCase(RivalRepository, WalletRepository, ReputationRepository, RandomProvider, EventBus, AudioPort);
            DismissBouncerUseCase = new DismissBouncerUseCase(RivalRepository, WalletRepository, EventBus, AudioPort);
            CleanGraffitiUseCase = new CleanGraffitiUseCase(RivalRepository, EventBus, AudioPort);
            OvernightRivalTurnUseCase = new ProcessOvernightRivalTurnUseCase(RivalRepository, RandomProvider, EventBus, CatalogProvider);

            WirePersistenceAndSleepUseCases();

            EvaluatePriceUseCase = new EvaluateCustomerPriceUseCase(CustomerRepository, PricingRepository, ReputationRepository, EventBus, CatalogProvider);
            SpawnCustomerUseCase = new SpawnCustomerUseCase(CustomerRepository, ReputationRepository, DayCycleRepository, EventBus, RandomProvider, CatalogProvider, CapacityTracker);
            TransitionCustomerUseCase = new TransitionCustomerStateUseCase(CustomerRepository, EventBus, ReputationRepository, CatalogProvider);

            RepairMinigameUseCase = new ExecuteRepairMinigameUseCase(WalletRepository, ReputationRepository, EventBus, AudioPort, DayCycleRepository);
            CheckoutUseCase = new FinalizeCashRegisterCheckoutUseCase(ProcessSaleUseCase, CustomerRepository, AudioPort, EventBus, DayCycleRepository, Inventory, DismissBouncerUseCase);
            LensCutUseCase = new ProcessLensCutProgressUseCase(AudioPort, EventBus);
        }

        private void WirePersistenceAndSleepUseCases()
        {
            SaveGameUseCase = new SaveGameUseCase(
                DayCycleRepository, WalletRepository, ReputationRepository, PricingRepository, RivalRepository,
                WorkbenchSafetyService, SaveStoragePort, JsonSerializerPort, EventBus, ShopProgressionRepository, Inventory
            );
            LoadGameUseCase = new LoadGameUseCase(
                DayCycleRepository, WalletRepository, ReputationRepository, PricingRepository, RivalRepository,
                SaveStoragePort, JsonSerializerPort, EventBus, ShopProgressionRepository, Inventory
            );
            SleepAndAdvanceDayUseCase = new SleepAndAdvanceDayUseCase(
                DayCycleRepository,
                WalletRepository,
                ReputationRepository,
                RivalRepository,
                ShopProgressionRepository,
                WorkbenchSafetyService,
                Inventory,
                OvernightRivalTurnUseCase,
                AdvanceDayUseCase,
                SaveGameUseCase,
                CatalogProvider,
                AudioPort,
                activeRosterCountsProvider: () =>
                {
                    if (ActiveDailyRoster == null)
                        return null;

                    if (ActiveDailyRoster.IsRosterFullySpawned || ActiveDailyRoster.IsServiceWindowClosed)
                    {
                        return (ActiveDailyRoster.ActualSpawnedOpticalCount, ActiveDailyRoster.ActualSpawnedRepairCount);
                    }

                    return (
                        Math.Max(0, ActiveDailyRoster.BaselineOpticalCount - ActiveDailyRoster.SuppressedOpticalCount),
                        Math.Max(0, ActiveDailyRoster.BaselineRepairCount - ActiveDailyRoster.DroppedRepairCount));
                });
        }

        private void OnGameLoaded(GameLoadedDomainEvent evt)
        {
            var wallet = WalletRepository?.GetWallet();
            var rep = ReputationRepository?.GetReputationEngine();
            SyncSeatingCapacityFromProgression();
            SleepAndAdvanceDayUseCase?.ResetDayBaselines(wallet?.History.Count ?? 0, rep?.CurrentXP ?? 0);
        }

        public System.Collections.Generic.IReadOnlyList<Guid> SyncSeatingCapacityFromProgression()
        {
            int expansions = ShopProgressionRepository?.GetProgression()?.SeatingExpansions ?? 0;
            var promoted = CapacityTracker != null
                ? CapacityTracker.SetPurchasedSeatingExpansions(expansions)
                : Array.Empty<Guid>();

            _customerManager?.SyncSeatingExpansions(expansions, promoted);
            return promoted;
        }

        public void SetAudioPort(IAudioPort audioPort)
        {
            AudioPort = audioPort ?? throw new ArgumentNullException(nameof(audioPort));
            WireAllUseCases();
        }

        public void SetRandomProvider(IRandomProvider randomProvider)
        {
            RandomProvider = randomProvider ?? throw new ArgumentNullException(nameof(randomProvider));
            WireAllUseCases();
        }

        private void OnBouncerDismissed(BouncerDismissedDomainEvent evt)
        {
            ActiveDailyRoster?.SetPromoterActive(false);
        }

        /// <summary>
        /// Replaces the persistence storage adapter (e.g. isolated temp folder in tests)
        /// and rebinds SaveGameUseCase, LoadGameUseCase, and SleepAndAdvanceDayUseCase.
        /// </summary>
        public void ConfigureSaveStorage(ISaveStoragePort storagePort)
        {
            if (storagePort == null)
                throw new ArgumentNullException(nameof(storagePort));

            SaveStoragePort = storagePort;
            WirePersistenceAndSleepUseCases();
        }

        public void SetActiveDailyRoster(DailyRosterScheduler roster)
        {
            ActiveDailyRoster = roster;
        }

        public void InitializeDay1StarterBoxes()
        {
            Inventory?.InitializeDay1StarterBoxes();
        }

        public int GetActiveUnfinishedCustomerCount()
        {
            int domainUnfinished = 0;
            var activeCustomers = CustomerRepository?.GetActiveCustomers();
            if (activeCustomers != null)
            {
                for (int i = 0; i < activeCustomers.Count; i++)
                {
                    if (activeCustomers[i] != null && !activeCustomers[i].IsFinished)
                        domainUnfinished++;
                }
            }

            int sceneActive = _customerManager != null ? _customerManager.ActiveCustomerCount : 0;
            return Math.Max(domainUnfinished, sceneActive);
        }

        public bool HasActiveStationInteraction()
        {
            if (IsLensCutterOperating)
                return true;

            if (StationQuery == null)
                return false;

            foreach (var station in StationQuery.GetActiveStations())
            {
                if (station != null && station.LifecycleState == StationLifecycleState.InService)
                    return true;
            }

            return false;
        }

        public void SetLensCutterOperating(bool isOperating)
        {
            if (IsLensCutterOperating == isOperating)
                return;

            IsLensCutterOperating = isOperating;
            OnLensCutterOperationStateChanged?.Invoke(isOperating);
        }

        public void TickDomainCustomerPatience(float deltaTime, bool hasActiveGraffiti = false, bool hasBoxClutterInLane = false)
        {
            if (!IsInitialized || IsPaused || deltaTime <= 0f)
                return;

            var dayCycle = DayCycleRepository?.GetDayCycle();
            bool isClosingGrace = dayCycle != null && dayCycle.IsGraceWindowActive;
            TickPatienceUseCase?.Execute(deltaTime, IsLensCutterOperating, hasActiveGraffiti, hasBoxClutterInLane, isClosingGrace);
        }

        public bool IsEarlyCloseEligible()
        {
            if (!IsInitialized || TriggerEarlyCloseUseCase == null)
                return false;

            if (ActiveDailyRoster == null || !ActiveDailyRoster.IsRosterFullySpawned)
                return false;

            var laptop = ResolveLaptopHub();
            if (laptop != null && laptop.IsVisible)
                return false;

            int activeCount = GetActiveUnfinishedCustomerCount();
            int exteriorCount = CapacityTracker?.ExteriorQueueCount ?? 0;
            bool stationActive = HasActiveStationInteraction();

            return TriggerEarlyCloseUseCase.CanExecute(
                isRosterFullySpawned: true,
                activeCustomerCount: activeCount,
                exteriorQueueCount: exteriorCount,
                isStationInteractionActive: stationActive);
        }

        public Result TryTriggerEarlyClose()
        {
            if (!IsInitialized || TriggerEarlyCloseUseCase == null)
                return Result.Failure("GameCompositionRoot is not initialized.");

            bool rosterSpawned = ActiveDailyRoster != null && ActiveDailyRoster.IsRosterFullySpawned;
            int activeCount = GetActiveUnfinishedCustomerCount();
            int exteriorCount = CapacityTracker?.ExteriorQueueCount ?? 0;
            bool stationActive = HasActiveStationInteraction();

            return TriggerEarlyCloseUseCase.Execute(rosterSpawned, activeCount, exteriorCount, stationActive);
        }

        public Result<SleepAndAdvanceDayResult> SleepInOfficeBed(string slotKey = "save_slot_01")
        {
            if (!IsInitialized || SleepAndAdvanceDayUseCase == null)
                return Result.Failure<SleepAndAdvanceDayResult>("GameCompositionRoot is not initialized.");

            var result = SleepAndAdvanceDayUseCase.Execute(slotKey, _enableLiveIncomingRivalAttacks);
            if (result.IsSuccess && result.Value != null)
            {
                ResolveEndOfDaySummaryView()?.ShowOvernightReport(result.Value);
                OnDaySleepCompleted?.Invoke(result.Value);
            }

            return result;
        }

        public void SetPaused(bool paused)
        {
            if (!IsInitialized)
                return;

            var dayCycle = DayCycleRepository?.GetDayCycle();
            if (dayCycle == null)
                return;

            dayCycle.SetPaused(paused);
            DayCycleRepository.SaveDayCycle(dayCycle);
            EventBus?.PublishAll(dayCycle.DomainEvents);
            dayCycle.ClearDomainEvents();

            Time.timeScale = paused ? 0f : 1f;

            var pauseMenu = ResolvePauseMenu();
            if (pauseMenu != null)
            {
                pauseMenu.SetPauseMenuVisible(paused);
            }
            else
            {
                var hud = ResolveFpsHud();
                if (hud != null)
                {
                    hud.SetPauseMenuVisible(paused);
                }
                else if (paused)
                {
                    UiFocusService?.PushFocus(this, CInputHandler.InputState.UI, () => SetPaused(false));
                }
                else
                {
                    UiFocusService?.PopFocus(this);
                }
            }
        }

        public void SetSkipGuidedPrompts(bool skip)
        {
            var progression = ShopProgressionRepository?.GetProgression();
            if (progression == null)
                return;

            progression.SetSkipGuidedPrompts(skip);
            ShopProgressionRepository.SaveProgression(progression);
            EventBus?.Publish(new GuidedPromptsToggledDomainEvent(skip));
        }

        public void HandleEscapePressed()
        {
            if (!IsInitialized)
                return;

            if (UiFocusService != null && UiFocusService.TryHandleEscape())
            {
                return;
            }

            if (IsPaused)
            {
                SetPaused(false);
                return;
            }

            SetPaused(true);
        }

        private LaptopHubViewAdapter ResolveLaptopHub()
        {
            if (_laptopHubView == null)
                _laptopHubView = FindAnyObjectByType<LaptopHubViewAdapter>(FindObjectsInactive.Include);
            return _laptopHubView;
        }

        private FpsHudViewAdapter ResolveFpsHud()
        {
            if (_fpsHudView == null)
                _fpsHudView = FindAnyObjectByType<FpsHudViewAdapter>(FindObjectsInactive.Include);
            return _fpsHudView;
        }

        private PauseMenuViewAdapter ResolvePauseMenu()
        {
            if (_pauseMenuView == null)
                _pauseMenuView = FindAnyObjectByType<PauseMenuViewAdapter>(FindObjectsInactive.Include);
            return _pauseMenuView;
        }

        private SettingsViewAdapter ResolveSettingsView()
        {
            if (_settingsView == null)
                _settingsView = FindAnyObjectByType<SettingsViewAdapter>(FindObjectsInactive.Include);
            return _settingsView;
        }

        private EndOfDaySummaryViewAdapter ResolveEndOfDaySummaryView()
        {
            if (_endOfDaySummaryView == null)
                _endOfDaySummaryView = FindAnyObjectByType<EndOfDaySummaryViewAdapter>(FindObjectsInactive.Include);
            return _endOfDaySummaryView;
        }

        private Day1ChecklistViewAdapter ResolveDay1ChecklistView()
        {
            if (_day1ChecklistView == null)
                _day1ChecklistView = FindAnyObjectByType<Day1ChecklistViewAdapter>(FindObjectsInactive.Include);
            return _day1ChecklistView;
        }

        private OnboardingTipsViewAdapter ResolveOnboardingTipsView()
        {
            if (_onboardingTipsView == null)
                _onboardingTipsView = FindAnyObjectByType<OnboardingTipsViewAdapter>(FindObjectsInactive.Include);
            return _onboardingTipsView;
        }

        private BuyoutEndingViewAdapter ResolveBuyoutEndingView()
        {
            if (_buyoutEndingView == null)
                _buyoutEndingView = FindAnyObjectByType<BuyoutEndingViewAdapter>(FindObjectsInactive.Include);
            return _buyoutEndingView;
        }

        private MorningRivalAttackController ResolveMorningRivalAttackController()
        {
            if (_morningRivalAttackController == null)
                _morningRivalAttackController = FindAnyObjectByType<MorningRivalAttackController>(FindObjectsInactive.Include);
            return _morningRivalAttackController;
        }

        /// <summary>
        /// Advances the day cycle to the next phase (used by test scenes and debug hotkeys).
        /// Re-emits PhaseChangedDomainEvent so adapters (e.g. PhysicalStockAdapter) react.
        /// </summary>
        public void AdvanceDayPhase()
        {
            if (!IsInitialized) return;
            var dayCycle = DayCycleRepository.GetDayCycle();
            switch (dayCycle.CurrentPhase)
            {
                case DayPhase.Morning:
                    OpenShopUseCase.Execute();
                    break;
                case DayPhase.Open:
                    TickClockUseCase.Execute(dayCycle.OperationalTimerRemaining + DayCycle.CLOSING_GRACE_DURATION_SECONDS + 1f, 0);
                    break;
                case DayPhase.Night:
                    AdvanceDayUseCase.Execute();
                    break;
            }
        }

        private void Update()
        {
            if (!IsInitialized) return;

            if (IsPaused)
                return;

            // Automatically ticks the 480s operational timer & 60s closing grace period during Open Phase (GDD Section 2)
            int activeCustomers = GetActiveUnfinishedCustomerCount();
            TickClockUseCase.Execute(Time.deltaTime, activeCustomers);

            if (DayCycleRepository?.GetDayCycle()?.CurrentPhase == DayPhase.Open)
            {
                bool hasGraffiti = RivalRepository?.GetRivalShop()?.Attacks?.HasGraffiti ?? false;
                TickDomainCustomerPatience(Time.deltaTime, hasActiveGraffiti: hasGraffiti, hasBoxClutterInLane: false);
            }
        }

        private void OnDestroy()
        {
            IsLensCutterOperating = false;
            if (Time.timeScale == 0f)
            {
                Time.timeScale = 1f;
            }

            UiFocusService?.Clear();

            if (Instance == this)
            {
                Instance = null;
            }
            EventBus?.Unsubscribe<GameLoadedDomainEvent>(OnGameLoaded);
            EventBus?.Unsubscribe<BouncerDismissedDomainEvent>(OnBouncerDismissed);
            Inventory?.Detach();
            EventBus?.Clear();
        }




        [ContextMenu("Debug: Stock Day 1 Starter On Shelf & Impulse")]
        private void DebugStockDay1StarterDirectly()
        {
            if (Inventory == null) return;
            Inventory.TryAddToShelf(InventoryPoolRules.DAY1_STARTER_FRAME_ID, InventoryPoolRules.DAY1_STARTER_FRAME_QTY);
            Inventory.TryAddToShelf(InventoryPoolRules.DAY1_STARTER_LENS_ID, InventoryPoolRules.DAY1_STARTER_LENS_QTY);
            Inventory.AddToBackroom(InventoryPoolRules.DAY1_STARTER_ACCESSORY_ID, InventoryPoolRules.DAY1_STARTER_ACCESSORY_QTY);
            Inventory.AutoRefillImpulseRackFromBackroom();
            Debug.Log("[GameCompositionRoot] Day 1 starter stock placed directly on shelf/impulse.");
        }

        [ContextMenu("Debug: Spawn Day 1 Starter Boxes")]
        private void DebugSpawnDay1StarterBoxes()
        {
            InitializeDay1StarterBoxes();
            Debug.Log("[GameCompositionRoot] Day 1 starter boxes initialized & spawned.");
        }
    }
}
