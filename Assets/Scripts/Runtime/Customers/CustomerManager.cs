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
                StartSpawnCoroutine();
            }
        }

        private void OnDestroy()
        {
            PhaseManager.OnPhaseChanged -= HandlePhaseChanged;
        }

        private void HandlePhaseChanged(Phase newPhase)
        {
            if (newPhase == Phase.Open && spawnCoroutine == null)
            {
                StartSpawnCoroutine();
            }
            else if (newPhase != Phase.Open)
            {
                StopSpawnCoroutine();
            }
        }

        private void StartSpawnCoroutine()
        {
            if (spawnCoroutine == null)
            {
                spawnCoroutine = StartCoroutine(SpawnRoutine());
            }
        }

        private void StopSpawnCoroutine()
        {
            if (spawnCoroutine != null)
            {
                StopCoroutine(spawnCoroutine);
                spawnCoroutine = null;
            }
        }

        private IEnumerator SpawnRoutine()
        {
            while (true)
            {
                // Wait for the interval first
                float repLevel = EconomyManager.Instance != null ? EconomyManager.Instance.ReputationLevel : 1f;
                float interval = baseSpawnInterval / Mathf.Max(1f, repLevel * 0.5f);
                // Bouncer sabotage logic can multiply interval here
                yield return new WaitForSeconds(interval);

                // Enforce max concurrent customers cap
                if (m_activeCount >= maxConcurrentCustomers)
                    continue;

                SpawnCustomer();
            }
        }

        private void SpawnCustomer()
        {
            // Always target CustomerDeskStation via StationRegistry — no station iteration/fallback
            var desks = StationRegistry.Instance != null
                ? StationRegistry.Instance.GetStationsOfType<CustomerDeskStation>().Select(s => s as CustomerDeskStation).Where(d => d != null).ToList()
                : new List<CustomerDeskStation>();

            if (desks.Count == 0) return; // No desks exist in scene

            // Find first free desk, or pick first if all busy (NPC will queue)
            CustomerDeskStation targetDesk = null;
            foreach (var desk in desks)
            {
                if (!desk.IsDeskBusy())
                {
                    targetDesk = desk;
                    break;
                }
            }
            if (targetDesk == null) targetDesk = desks[0];

            GameObject customerObj = null;
            bool isFromPool = pool.Count > 0;

            if (isFromPool)
            {
                customerObj = pool.Dequeue();
                customerObj.transform.position = spawnPoint.position;
                customerObj.SetActive(true);
                // Re-randomize palette on reuse so returning customers look different
                customerObj.GetComponent<CustomerVisuals>()?.RandomizePalette();
            }
            else if (customerPrefab != null && spawnPoint != null)
            {
                customerObj = Instantiate(customerPrefab, spawnPoint.position, spawnPoint.rotation);
                customerObj.GetComponent<CustomerVisuals>()?.RandomizePalette();
            }

            if (customerObj == null) return;
            m_activeCount++;

            // 1. Initialize visuals before FSM Start() triggers first state
            var visuals = customerObj.GetComponent<CustomerVisuals>();
            if (visuals != null)
            {
                var animator = customerObj.GetComponent<Animator>();
                if (animator && animator.runtimeAnimatorController != null)
                    visuals.Initialize(animator.runtimeAnimatorController);
            }

            // 2. Initialize Billboard UI BEFORE resetting patience so events bind cleanly
            var billboard = customerObj.GetComponentInChildren<CustomerBillboardRoot>(true);
            if (billboard != null)
            {
                billboard.Initialize();
            }

            // 3. Reset patience BEFORE state transitions so ResetPatience() doesn't overwrite PauseDecay()
            var patience = customerObj.GetComponent<CustomerPatience>();
            patience?.ResetPatience();

            // 4. Initialize or Restart State Machine
            var fsm = customerObj.GetComponent<CustomerStateMachine>();
            if (fsm == null) return;

            if (isFromPool)
                fsm.Restart(targetDesk, departurePoint); // Handles AssignedStation + QueuePoint reset
            else
                fsm.InitializeForStation(targetDesk, departurePoint);

            // Generate customer request based on current reputation level
            int repLevel = EconomyManager.Instance != null ? Mathf.Max(1, EconomyManager.Instance.ReputationLevel) : 1;
            CustomerRequest request = allowedTypes.Count > 0
                ? CustomerRequestGenerator.Generate(repLevel, allowedTypes)
                : CustomerRequestGenerator.Generate(repLevel);

            // Pre-check stock for requests that need inventory
            if (request.Type == RequestType.FrameSale)
            {
                bool hasFrameStock = InventoryManager.Instance != null && InventoryManager.Instance.HasStockOnShelf(request.FrameItemId);
                bool hasLensStock = InventoryManager.Instance != null && InventoryManager.Instance.HasStockOnShelf(request.LensItemId);
                request.HasAllStock = hasFrameStock && hasLensStock;

                float framePrice = EconomyManager.Instance?.GetSalePrice(request.FrameItemId) ?? 0f;
                float lensPrice = EconomyManager.Instance?.GetSalePrice(request.LensItemId) ?? 0f;
                request.ExpectedRevenue = framePrice + lensPrice;
            }
            else if (request.Type == RequestType.AccessoryPurchase)
            {
                request.HasAllStock = InventoryManager.Instance != null && InventoryManager.Instance.HasStockOnShelf(request.AccessoryItemId);
                request.ExpectedRevenue = EconomyManager.Instance?.GetSalePrice(request.AccessoryItemId) ?? 0f;
            }
            else if (request.Type == RequestType.RepairJob)
            {
                request.ExpectedRevenue = 25f;
            }

            fsm.SetRequest(request);

            if (!targetDesk.IsDeskBusy())
            {
                // Desk free — NPC walks directly to counter, bowl pre-set for CheckItems interaction
                targetDesk.SetActiveRequest(request);
                var bowl = targetDesk.GetComponentInChildren<BowlComponent>();
                bowl?.SetActiveNPC(customerObj);
                fsm.TransitionTo<NavigateToStationState>();
            }
            else
            {
                // All desks busy — NPC queues at desk position, patience decays
                fsm.TransitionTo<QueueAtDeskState>();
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
