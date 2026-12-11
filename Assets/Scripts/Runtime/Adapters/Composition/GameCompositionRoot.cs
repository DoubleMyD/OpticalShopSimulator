using System;
using OpticalShop.Adapters.Animations;
using OpticalShop.Adapters.Audio;
using OpticalShop.Adapters.Events;
using OpticalShop.Adapters.Inventory;
using OpticalShop.Adapters.Persistence;
using OpticalShop.Adapters.Repositories;
using OpticalShop.Adapters.Services;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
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
        [SerializeField] private UnityEngine.Object _itemCatalog;  // SItemCatalog — held as UnityEngine.Object: Adapters can't reference Assembly-CSharp

        [Header("Event Bus Debugging")]
        [SerializeField] private bool _logDomainEvents = false;

        /// <summary>14 (wayfinder): clean animation adapter template on the customer prefab —
        /// copied onto each spawned customer and bound to its domain-event identity.
        /// Typed directly: Adapters→Adapters is same-assembly (unlike CustomerManager, which
        /// lives in Assembly-CSharp and must stay reflection-based).</summary>
        [SerializeField] private CustomerAnimationAdapter _customerAnimationAdapterTemplate;

        // Repositories
        public IDayCycleRepository DayCycleRepository { get; private set; }
        public IWalletRepository WalletRepository { get; private set; }
        public IReputationRepository ReputationRepository { get; private set; }
        public IPricingRepository PricingRepository { get; private set; }
        public IRivalShopRepository RivalRepository { get; private set; }
        public ICustomerRepository CustomerRepository { get; private set; }

        // Ports
        public UnityDomainEventBus EventBus { get; private set; }
        public IAudioPort AudioPort { get; private set; }
        public ISaveStoragePort SaveStoragePort { get; private set; }
        public IJsonSerializerPort JsonSerializerPort { get; private set; }
        public IRandomProvider RandomProvider { get; private set; }
        public IWorkbenchSafetyService WorkbenchSafetyService { get; private set; }
        /// <summary>Station discovery service (wayfinder 07). Held as object — the concrete
        /// StationQueryService lives in Assembly-CSharp (keyed on StationComponent), which
        /// Adapters cannot reference; Assembly-CSharp-side code casts it back.</summary>
        public object StationQuery { get; private set; }

        /// <summary>Inventory service (wayfinder 08) — replaces the legacy InventoryManager singleton.</summary>
        public InventoryService Inventory { get; private set; }

        /// <summary>SO catalog lookup service (wayfinder 09) — replaces EconomyManager.GetCatalogEntry.
        /// Held as object: StationCatalog lives in Assembly-CSharp (needs SGlassesItemDefinition),
        /// Adapters cannot reference it; Assembly-CSharp-side code casts it back.</summary>
        public object StationCatalog { get; private set; }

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

        /// <summary>Legacy spawn/pool/routing orchestrator (wayfinder 10). Registered in Awake from
        /// the same-GO component; consumers cast via `as CustomerManager`. Held as MonoBehaviour —
        /// CustomerManager lives in Assembly-CSharp, which this assembly cannot reference (07/09 shape).</summary>
        private UnityEngine.MonoBehaviour _customerManager;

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
            // 10: legacy customer orchestrator is its own scene GameObject; resolve it here
            // (wayfinder 07/08 pattern — no .Instance singleton). Type resolved via reflection —
            // CustomerManager lives in Assembly-CSharp, which this assembly cannot reference.
            var customerManagerType = System.Type.GetType("Blocks.Gameplay.Customers.CustomerManager, Assembly-CSharp");
            _customerManager = customerManagerType != null
                ? UnityEngine.Object.FindFirstObjectByType(customerManagerType) as UnityEngine.MonoBehaviour
                : null;
            InitializeCompositionRoot();
        }

        /// <summary>Typed accessor for the legacy CustomerManager registered in Awake (wayfinder 10).</summary>
        public UnityEngine.MonoBehaviour CustomerManager => _customerManager as UnityEngine.MonoBehaviour;

        /// <summary>14 (wayfinder): attach the animation adapter template to a freshly spawned customer
        /// and bind it to the FSM's domain-event identity. No-op when no template is set (test scenes).
        /// CustomerStateMachine type name is resolved via reflection — Assembly-CSharp dep would be
        /// circular (GCR lives in Adapters, FSM in Assembly-CSharp, 07/10 shape).</summary>
        public void BindCustomerAnimationAdapter(UnityEngine.GameObject customer)
        {
            if (customer == null || _customerAnimationAdapterTemplate == null) return;

            var fsmType = System.Type.GetType("Blocks.Gameplay.Customers.CustomerStateMachine, Assembly-CSharp");
            if (fsmType == null) return;
            var fsm = customer.GetComponent(fsmType) as UnityEngine.MonoBehaviour;
            if (fsm == null) return;

            var fsmIdProp = fsmType.GetProperty("CustomerId");
            var id = fsmIdProp != null ? (Guid)fsmIdProp.GetValue(fsm) : Guid.Empty;

            var adapter = customer.GetComponent<CustomerAnimationAdapter>();
            if (adapter == null)
                adapter = UnityEngine.Object.Instantiate(_customerAnimationAdapterTemplate, customer.transform);

            adapter.BindCustomer(id, EventBus);
        }

        private void InitializeCompositionRoot()
        {
            UnityEngine.Application.targetFrameRate = 10;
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
            RandomProvider = new DefaultRandomProvider();
            WorkbenchSafetyService = new WorkbenchSafetyAdapter();

            // 09: SO catalog is the single source of truth. Populate() BEFORE any repository constructs
            // (PricingMatrix ctor seeds prices from CatalogRegistry). SO ids (frame_plastic_square …) win;
            // code-only items (testina_*, buyout_deed) stay unless the catalog defines them.
            // Field is UnityEngine.Object (SItemCatalog lives in Assembly-CSharp) — read via reflection.
            if (_itemCatalog != null)
            {
                var catalogType = _itemCatalog.GetType();
                var itemsField = catalogType.GetField("items");
                var defs = itemsField?.GetValue(_itemCatalog) as System.Collections.IEnumerable;
                var catalogItems = new System.Collections.Generic.List<ProductItem>();
                if (defs != null)
                {
                    foreach (var def in defs)
                    {
                        if (def == null) continue;
                        var t = def.GetType();
                        string id = (string)t.GetField("itemId")?.GetValue(def);
                        string name = (string)t.GetField("displayName")?.GetValue(def);
                        float cost = (float)(t.GetField("baseCost")?.GetValue(def) ?? 0f);
                        float min = (float)(t.GetField("fairPriceMin")?.GetValue(def) ?? 0f);
                        float max = (float)(t.GetField("fairPriceMax")?.GetValue(def) ?? 0f);
                        int category = (int)(t.GetField("category")?.GetValue(def) ?? 0);
                        catalogItems.Add(new ProductItem(id, name, MapCategory(category), 1, (decimal)cost, (decimal)(min + max) * 0.5m));
                    }
                }
                CatalogRegistry.Populate(catalogItems);

                // Assembly-CSharp-side SO lookup service (StationCatalog) for consumers needing the
                // Unity-side definition (previewPrefab/uiSprite/requiredUnlock) — 07 object+cast shape.
                var stationCatalogType = System.Type.GetType("Blocks.Gameplay.Economy.StationCatalog, Assembly-CSharp");
                if (stationCatalogType != null)
                {
                    var stationCatalog = System.Activator.CreateInstance(stationCatalogType);
                    stationCatalogType.GetMethod("Populate").Invoke(stationCatalog, new object[] { defs });
                    StationCatalog = stationCatalog;
                }
            }

            // StationQuery: created here as object, wired from Assembly-CSharp (StationQueryBootstrap).
            var stationQueryType = System.Type.GetType("Blocks.Gameplay.Stations.StationQueryService, Assembly-CSharp");
            if (stationQueryType != null)
            {
                StationQuery = System.Activator.CreateInstance(stationQueryType);
            }

            // InventoryService (08): created here, subscribes PhaseChanged itself;
            // released when the bus is cleared in OnDestroy.
            Inventory = new InventoryService(EventBus);
            Inventory.Attach();

            // 2. Repositories
            DayCycleRepository = new InMemoryDayCycleRepository();
            WalletRepository = new InMemoryWalletRepository();
            ReputationRepository = new InMemoryReputationRepository();
            PricingRepository = new InMemoryPricingRepository();
            RivalRepository = new InMemoryRivalShopRepository();
            CustomerRepository = new InMemoryCustomerRepository();

            // 3. Day Cycle Use Cases
            OpenShopUseCase = new OpenShopUseCase(DayCycleRepository, EventBus, AudioPort);
            TickClockUseCase = new TickOperationalClockUseCase(DayCycleRepository, EventBus);
            AdvanceDayUseCase = new AdvanceDayUseCase(DayCycleRepository, EventBus);

            // 4. Economy Use Cases
            ProcessSaleUseCase = new ProcessSaleTransactionUseCase(WalletRepository, ReputationRepository, EventBus, AudioPort);
            UpdatePriceUseCase = new UpdateProductPriceUseCase(PricingRepository, EventBus);
            GetEconomicStatusUseCase = new GetEconomicStatusUseCase(WalletRepository, ReputationRepository);

            // 5. Rival & Sabotage Use Cases
            SabotageUseCase = new ExecuteNightSabotageUseCase(RivalRepository, WalletRepository, ReputationRepository, RandomProvider, EventBus, AudioPort);
            DismissBouncerUseCase = new DismissBouncerUseCase(RivalRepository, WalletRepository, EventBus, AudioPort);
            CleanGraffitiUseCase = new CleanGraffitiUseCase(RivalRepository, EventBus, AudioPort);
            OvernightRivalTurnUseCase = new ProcessOvernightRivalTurnUseCase(RivalRepository, RandomProvider, EventBus);

            // 6. Persistence Use Cases
            SaveGameUseCase = new SaveGameUseCase(
                DayCycleRepository, WalletRepository, ReputationRepository, PricingRepository, RivalRepository,
                WorkbenchSafetyService, SaveStoragePort, JsonSerializerPort, EventBus
            );
            LoadGameUseCase = new LoadGameUseCase(
                DayCycleRepository, WalletRepository, ReputationRepository, PricingRepository, RivalRepository,
                SaveStoragePort, JsonSerializerPort, EventBus
            );

            // 7. Customer Use Cases
            EvaluatePriceUseCase = new EvaluateCustomerPriceUseCase(CustomerRepository, PricingRepository, ReputationRepository, EventBus);
            SpawnCustomerUseCase = new SpawnCustomerUseCase(CustomerRepository, ReputationRepository, DayCycleRepository, EventBus);
            TickPatienceUseCase = new TickCustomerPatienceUseCase(CustomerRepository, ReputationRepository, EventBus);
            TransitionCustomerUseCase = new TransitionCustomerStateUseCase(CustomerRepository, EventBus);

            // 8. Station Use Cases
            RepairMinigameUseCase = new ExecuteRepairMinigameUseCase(WalletRepository, ReputationRepository, EventBus, AudioPort);
            CheckoutUseCase = new FinalizeCashRegisterCheckoutUseCase(ProcessSaleUseCase, CustomerRepository, AudioPort, EventBus);
            LensCutUseCase = new ProcessLensCutProgressUseCase(AudioPort);

            IsInitialized = true;
            Debug.Log("[GameCompositionRoot] Clean Architecture Core successfully initialized.");
        }

        /// <summary>
        /// Maps the legacy per-item global ItemCategory (from SO assets) to the clean broad ItemCategory
        /// (wayfinder 09 decision 4). Legacy enum is quarantined by this ticket — the int is baked in,
        /// so the mapping is written out explicitly; values not in the list fall back to Special.
        /// </summary>
        private static ItemCategory MapCategory(int legacyCategory)
        {
            switch (legacyCategory)
            {
                case 0:  // FramePlastic
                case 1:  // FrameMetal
                case 2:  // FramePremiumAcetate
                    return ItemCategory.Frame;
                case 3:  // LensClear
                case 4:  // LensBlueCut
                case 5:  // LensPhotochromic
                    return ItemCategory.Lens;
                case 6:  // AccessoryMicrofiberCloth
                case 7:  // AccessoryCleaningSpray
                case 8:  // AccessoryCase
                    return ItemCategory.Accessory;
                default: // RepairJob, SabotagePenalty, Other
                    return ItemCategory.Special;
            }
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
