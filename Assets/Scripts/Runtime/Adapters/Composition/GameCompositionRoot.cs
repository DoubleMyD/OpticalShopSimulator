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
using OpticalShop.Adapters.Services;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using DomainItemCategory = OpticalShop.Domain.Economy.ItemCategory;
using OpticalShop.Application.UseCases.Customers;
using OpticalShop.Application.UseCases.DayCycle;
using OpticalShop.Application.UseCases.Economy;
using OpticalShop.Application.UseCases.Persistence;
using OpticalShop.Application.UseCases.Rival;
using OpticalShop.Application.UseCases.Stations;
using UnityEngine;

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

        [Header("Event Bus Debugging")]
        [SerializeField] private bool _logDomainEvents = false;

        [Header("Determinism & Simulation Debugging")]
        [SerializeField] private bool _useFixedSeed = false;
        [SerializeField] private int _debugSeed = 0;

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
        /// <summary>Station discovery service (wayfinder 07).</summary>
        public StationQueryService StationQuery { get; private set; }

        /// <summary>Inventory service (wayfinder 08) — replaces the legacy InventoryManager singleton.</summary>
        public InventoryService Inventory { get; private set; }
        public IInventoryService InventoryPort => Inventory;

        /// <summary>SO catalog lookup service (wayfinder 09) — replaces EconomyManager.GetCatalogEntry.</summary>
        public StationCatalog StationCatalog { get; private set; }

        // Day Cycle Use Cases
        public OpenShopUseCase OpenShopUseCase { get; private set; }
        public TickOperationalClockUseCase TickClockUseCase { get; private set; }
        public AdvanceDayUseCase AdvanceDayUseCase { get; private set; }

        // Economy Use Cases
        public ProcessSaleTransactionUseCase ProcessSaleUseCase { get; private set; }
        public UpdateProductPriceUseCase UpdatePriceUseCase { get; private set; }
        public GetEconomicStatusUseCase GetEconomicStatusUseCase { get; private set; }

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

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            _customerManager = UnityEngine.Object.FindFirstObjectByType<CustomerManager>();
            InitializeCompositionRoot();
        }

        /// <summary>Typed accessor for the CustomerManager registered in Awake (wayfinder 10).</summary>
        public CustomerManager CustomerManager => _customerManager;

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

            StationQuery = new StationQueryService();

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
            WorkbenchSafetyService = new WorkbenchSafetyAdapter(Inventory, ShopProgressionRepository);

            // 3. Day Cycle Use Cases
            OpenShopUseCase = new OpenShopUseCase(DayCycleRepository, EventBus, AudioPort);
            TickClockUseCase = new TickOperationalClockUseCase(DayCycleRepository, EventBus);
            AdvanceDayUseCase = new AdvanceDayUseCase(DayCycleRepository, EventBus);

            // 4. Economy Use Cases
            ProcessSaleUseCase = new ProcessSaleTransactionUseCase(WalletRepository, ReputationRepository, EventBus, AudioPort, DayCycleRepository);
            UpdatePriceUseCase = new UpdateProductPriceUseCase(PricingRepository, EventBus);
            GetEconomicStatusUseCase = new GetEconomicStatusUseCase(WalletRepository, ReputationRepository, CatalogProvider);

            // 5. Rival & Sabotage Use Cases
            AuthorizeSabotageUseCase = new AuthorizeNightSabotageUseCase(RivalRepository, ReputationRepository, EventBus);
            CompleteSabotageUseCase = new CompleteNightSabotageUseCase(RivalRepository, WalletRepository, EventBus, AudioPort);
            HandleGuardCatchUseCase = new HandleGuardCatchUseCase(RivalRepository, WalletRepository, ReputationRepository, EventBus, AudioPort, RandomProvider);
            PurchaseBuyoutDeedUseCase = new PurchaseBuyoutDeedUseCase(RivalRepository, WalletRepository, ReputationRepository, EventBus, AudioPort, ShopProgressionRepository);
            SabotageUseCase = new ExecuteNightSabotageUseCase(RivalRepository, WalletRepository, ReputationRepository, RandomProvider, EventBus, AudioPort);
            DismissBouncerUseCase = new DismissBouncerUseCase(RivalRepository, WalletRepository, EventBus, AudioPort);
            CleanGraffitiUseCase = new CleanGraffitiUseCase(RivalRepository, EventBus, AudioPort);
            OvernightRivalTurnUseCase = new ProcessOvernightRivalTurnUseCase(RivalRepository, RandomProvider, EventBus, CatalogProvider);

            // 6. Persistence Use Cases
            SaveGameUseCase = new SaveGameUseCase(
                DayCycleRepository, WalletRepository, ReputationRepository, PricingRepository, RivalRepository,
                WorkbenchSafetyService, SaveStoragePort, JsonSerializerPort, EventBus, ShopProgressionRepository, Inventory
            );
            LoadGameUseCase = new LoadGameUseCase(
                DayCycleRepository, WalletRepository, ReputationRepository, PricingRepository, RivalRepository,
                SaveStoragePort, JsonSerializerPort, EventBus, ShopProgressionRepository, Inventory
            );

            // 7. Customer Use Cases
            EvaluatePriceUseCase = new EvaluateCustomerPriceUseCase(CustomerRepository, PricingRepository, ReputationRepository, EventBus, CatalogProvider);
            SpawnCustomerUseCase = new SpawnCustomerUseCase(CustomerRepository, ReputationRepository, DayCycleRepository, EventBus, RandomProvider);
            TickPatienceUseCase = new TickCustomerPatienceUseCase(CustomerRepository, ReputationRepository, EventBus);
            TransitionCustomerUseCase = new TransitionCustomerStateUseCase(CustomerRepository, EventBus);

            // 8. Station Use Cases
            RepairMinigameUseCase = new ExecuteRepairMinigameUseCase(WalletRepository, ReputationRepository, EventBus, AudioPort, DayCycleRepository);
            CheckoutUseCase = new FinalizeCashRegisterCheckoutUseCase(ProcessSaleUseCase, CustomerRepository, AudioPort, EventBus, DayCycleRepository);
            LensCutUseCase = new ProcessLensCutProgressUseCase(AudioPort);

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

        public void InitializeDay1StarterBoxes()
        {
            Inventory?.InitializeDay1StarterBoxes();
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
                    dayCycle.Tick(dayCycle.OperationalTimerRemaining + 1f, 0);
                    break;
                case DayPhase.Night:
                    AdvanceDayUseCase.Execute();
                    break;
            }
        }

        private void Update()
        {
            if (!IsInitialized) return;

            // Automatically ticks the 480s operational timer & 60s closing grace period during Open Phase (GDD Section 2)
            int activeCustomers = CustomerRepository?.ActiveCount ?? 0;
            TickClockUseCase.Execute(Time.deltaTime, activeCustomers);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
            Inventory?.Detach();
            EventBus?.Clear();
        }
    }
}
