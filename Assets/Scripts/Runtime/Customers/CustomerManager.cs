using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Customers.UI;
using Blocks.Gameplay.Inventory;
using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.CustomerDesk;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blocks.Gameplay.Customers
{
    public class CustomerManager : MonoBehaviour
    {
        public static CustomerManager Instance { get; private set; }

        [Header("Spawning Settings")]
        [SerializeField] private GameObject customerPrefab;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private float baseSpawnInterval = 10f;
        [SerializeField] private int maxConcurrentCustomers = 5;


        [Header("Routing Settings")]
        [Tooltip("The first station npc discovers is always the deskStation")]
        [SerializeField] private StationComponent[] availableStations;
        [Tooltip("After a customer completes an interaction, the NPC walks to this position before exiting. Set to empty if no queue is needed.")]
        [SerializeField] private Transform departurePoint;

        [Header("Customer Settings")]
        [InspectorDescription("Set global patience settings for all customers when spawned.\nOverrides the Patience Settings on the customer prefab", DescriptionStyle.Prominent)]
        [SerializeField] private float defaultCustomerPatience = 100f;

        [Tooltip("Base decay rate D_base (2.0 units/sec per GDD Section 6).")]
        [SerializeField] private float patienceDecayRate = 2.0f;

        [Header("Sabotage / External Multipliers (GDD Section 8)")]
        [Tooltip("True if rival bouncer is stationed outside suppressing spawn volume by 50%")]
        [SerializeField] private bool hasActiveBouncer = false;
        public bool HasActiveBouncer
        {
            get => hasActiveBouncer;
            set => hasActiveBouncer = value;
        }

        [Header("Debug Settings")]
        [SerializeField] private List<RequestType> allowedTypes = new List<RequestType>();

        private Coroutine spawnCoroutine;
        private int m_activeCount;
        private Queue<GameObject> pool = new Queue<GameObject>();

        public Transform DespawnPoint => departurePoint;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            // Subscribe to phase changes
            PhaseManager.OnPhaseChanged += HandlePhaseChanged;

            // If we start in an active phase (Open or any timed phase), kick off spawning immediately.
            if (PhaseManager.Instance != null && PhaseManager.Instance.CurrentPhase == Phase.Open)
            {
                spawnCoroutine = StartCoroutine(SpawnRoutine());
            }
        }

        private void OnDestroy()
        {
            PhaseManager.OnPhaseChanged -= HandlePhaseChanged;
        }

        private void HandlePhaseChanged(Phase newPhase)
        {
            if (newPhase == Phase.Open && spawnCoroutine == null)
                spawnCoroutine = StartCoroutine(SpawnRoutine());
            else if (newPhase != Phase.Open && spawnCoroutine != null)
            {
                StopCoroutine(spawnCoroutine);
                spawnCoroutine = null;
            }
        }

        private IEnumerator SpawnRoutine()
        {
            while (true)
            {
                float repLevel = EconomyManager.Instance != null ? EconomyManager.Instance.ReputationLevel : 1f;
                float interval = baseSpawnInterval / Mathf.Max(1f, repLevel * 0.5f);

                // GDD Section 8: Rival Bouncer reduces customer spawn volume by 50%
                if (hasActiveBouncer)
                {
                    interval *= 2.0f;
                }

                yield return new WaitForSeconds(interval);

                if (m_activeCount < maxConcurrentCustomers) SpawnCustomer();
            }
        }

        private void SpawnCustomer()
        {
            var targetDesk = GetAvailableDesk();
            if (targetDesk == null) return;

            var customerObj = InstantiateCustomer(out bool isFromPool);
            if (customerObj == null) return;

            m_activeCount++;
            InitializeCustomerSystems(customerObj, targetDesk, isFromPool);
            AssignCustomerRequest(customerObj);
            RouteCustomerToDesk(customerObj, targetDesk);
        }

        private CustomerDeskStation GetAvailableDesk()
        {
            if (StationRegistry.Instance == null) return null;


            var desks = StationRegistry.Instance.GetStationsOfType<CustomerDeskStation>().OfType<CustomerDeskStation>().ToList();
            if (desks.Count == 0) return null;

            return desks.FirstOrDefault(d => !d.IsDeskBusy) ?? desks[0];
        }

        private GameObject InstantiateCustomer(out bool isFromPool)
        {
            isFromPool = pool.Count > 0;
            GameObject customerObj;

            if (isFromPool)
            {
                customerObj = pool.Dequeue();
                customerObj.SetActive(true);

                // Warp the agent to the spawn point so NavMeshAgent updates its position
                var nav = customerObj.GetComponent<CustomerNavigator>();
                if (nav != null)
                {
                    nav.WarpTo(spawnPoint.position, spawnPoint.rotation);
                }
                else
                {
                    customerObj.transform.SetPositionAndRotation(spawnPoint.position, spawnPoint.rotation);
                }
            }
            else
            {
                customerObj = customerPrefab != null ? Instantiate(customerPrefab, spawnPoint.position, spawnPoint.rotation) : null;
            }

            customerObj?.GetComponent<CustomerVisuals>()?.RandomizePalette();
            return customerObj;
        }

        private void InitializeCustomerSystems(GameObject customerObj, CustomerDeskStation targetDesk, bool isFromPool)
        {
            var visuals = customerObj.GetComponent<CustomerVisuals>();
            var animator = customerObj.GetComponent<Animator>();
            if (visuals != null && animator?.runtimeAnimatorController != null)
                visuals.Initialize(animator.runtimeAnimatorController);

            customerObj.GetComponentInChildren<CustomerBillboardRoot>(true)?.Initialize();

            var patience = customerObj.GetComponent<CustomerPatience>();
            patience.SetDecayRate(patienceDecayRate);
            patience.SetMaxPatience(defaultCustomerPatience);

            var fsm = customerObj.GetComponent<CustomerStateMachine>();
            if (fsm != null)
            {
                if (isFromPool) fsm.Restart(targetDesk, departurePoint);
                else fsm.InitializeForStation(targetDesk, departurePoint);
            }

            var animAdapter = customerObj.GetComponent<OpticalShop.Adapters.Animations.CustomerAnimationAdapter>();
            var compRoot = OpticalShop.Adapters.Composition.GameCompositionRoot.Instance;
            if (animAdapter != null && compRoot != null)
            {
                var spawnResult = compRoot.SpawnCustomerUseCase.Execute();
                var domainCustomer = spawnResult.IsSuccess
                    ? spawnResult.Value
                    : OpticalShop.Domain.Customers.CustomerGenerator.GenerateCustomer(
                        compRoot.ReputationRepository.GetReputationEngine()?.CurrentLevel ?? 1);
                if (!spawnResult.IsSuccess)
                {
                    compRoot.CustomerRepository.AddCustomer(domainCustomer);
                }
                animAdapter.BindCustomer(domainCustomer.Id, compRoot.EventBus);
            }
        }

        private void AssignCustomerRequest(GameObject customerObj)
        {
            var fsm = customerObj.GetComponent<CustomerStateMachine>();
            if (fsm == null) return;

            int repLevel = EconomyManager.Instance != null ? Mathf.Max(1, EconomyManager.Instance.ReputationLevel) : 1;
            CustomerRequest request = allowedTypes.Count > 0
                ? CustomerRequestGenerator.Generate(repLevel, allowedTypes)
                : CustomerRequestGenerator.Generate(repLevel);

            EnrichRequestWithStockData(ref request);
            fsm.SetRequest(request);
        }

        private void EnrichRequestWithStockData(ref CustomerRequest request)
        {
            var inv = InventoryManager.Instance;
            var eco = EconomyManager.Instance;

            switch (request.Type)
            {
                case RequestType.FrameSale:
                    request.HasAllStock = inv != null && inv.HasStockOnShelf(request.FrameItemId) && inv.HasStockOnShelf(request.LensItemId);
                    request.ExpectedRevenue = (eco?.GetSalePrice(request.FrameItemId) ?? 0f) + (eco?.GetSalePrice(request.LensItemId) ?? 0f);
                    break;
                case RequestType.AccessoryPurchase:
                    request.HasAllStock = inv != null && inv.HasStockOnShelf(request.AccessoryItemId);
                    request.ExpectedRevenue = eco?.GetSalePrice(request.AccessoryItemId) ?? 0f;
                    break;
                case RequestType.RepairJob:
                    request.ExpectedRevenue = 25f;
                    break;
            }
        }

        private void RouteCustomerToDesk(GameObject customerObj, CustomerDeskStation targetDesk)
        {
            var fsm = customerObj.GetComponent<CustomerStateMachine>();
            if (fsm == null) return;

            if (!targetDesk.IsDeskBusy)
            {
                targetDesk.TryReserve();
                fsm.TransitionTo<NavigateToStationState>();
            }
            else
            {
                fsm.TransitionTo<QueueState>();
            }
        }

        /// <summary>
        /// Called by Exit states to reuse the NPC.
        /// </summary>
        public void ReturnToPool(GameObject customerObj)
        {
            m_activeCount--;
            customerObj.SetActive(false);
            pool.Enqueue(customerObj);
        }
    }
}
