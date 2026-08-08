using System.Collections;
using System.Collections.Generic;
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


        [Header("Routing Settings")]
        [SerializeField] private StationComponent[] availableStations;
        [SerializeField] private Transform queuePoint;

        [Header("Desk Station Queue")]
        [SerializeField] private Transform deskQueueMarker; // Fallback for CustomerDeskStation queue position

        [SerializeField] private int currentReputationLevel = 1; // Mocked until Economy integration

        private Coroutine spawnCoroutine;
        private Queue<GameObject> pool = new Queue<GameObject>();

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
                float interval = baseSpawnInterval / Mathf.Max(1, currentReputationLevel * 0.5f);
                // Bouncer sabotage logic can multiply interval here
                yield return new WaitForSeconds(interval);

                SpawnCustomer();
            }
        }

        private void SpawnCustomer()
        {
            StationComponent targetStation = null;
            bool deskHasActiveRequest = false;

            if (availableStations != null)
            {
                foreach (var station in availableStations)
                {
                    if (station == null) continue;

                    // Check bowl busy status for CustomerDeskStation
                    var bowl = station.GetComponent<BowlComponent>();
                    if (bowl != null && bowl.IsBusy)
                    {
                        deskHasActiveRequest = true;
                        continue; // Skip this desk, try next station
                    }

                    if (station.TryReserve())
                    {
                        targetStation = station;
                        break;
                    }
                }
            }

            if (targetStation == null)
            {
                return;
            }

            GameObject customerObj = null;

            if (pool.Count > 0)
            {
                customerObj = pool.Dequeue();
                customerObj.transform.position = spawnPoint.position;
                customerObj.SetActive(true);
                customerObj.GetComponent<CustomerStateMachine>()?.Restart(targetStation, queuePoint);
                // Re-randomize palette on reuse so returning customers look different
                customerObj.GetComponent<CustomerVisuals>()?.RandomizePalette();
            }
            else
            {
                if (customerPrefab != null && spawnPoint != null)
                {
                    customerObj = Instantiate(customerPrefab, spawnPoint.position, spawnPoint.rotation);
                    customerObj.GetComponent<CustomerVisuals>()?.RandomizePalette();
                }
            }

            if (customerObj != null)
            {
                // Initialize visuals before FSM Start() triggers first state
                var visuals = customerObj.GetComponent<CustomerVisuals>();
                if (visuals != null)
                {
                    var animator = customerObj.GetComponent<Animator>();
                    if (animator && animator.runtimeAnimatorController != null)
                        visuals.Initialize(animator.runtimeAnimatorController);
                }

                var fsm = customerObj.GetComponent<CustomerStateMachine>();
                if (fsm != null && pool.Count == 0)
                {
                    fsm.InitializeForStation(targetStation, queuePoint);

                    // Generate customer request based on current reputation level
                    int repLevel = EconomyManager.Instance != null ? EconomyManager.Instance.ReputationLevel : 1;
                    if (repLevel < 1) repLevel = 1;

                    CustomerRequest request = CustomerRequestGenerator.Generate(repLevel);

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

                    // Set active request on bowl if this desk has one
                    var bowl = targetStation.GetComponent<BowlComponent>();
                    if (bowl != null)
                    {
                        bowl.StationRef = targetStation;
                        bowl.SetActiveRequest(request);
                    }

                    fsm.TransitionTo<SpawnState>();
                }

                // --- Billboard Setup ---
                var billboard = customerObj.GetComponentInChildren<CustomerBillboardRoot>(true);
                if (billboard != null)
                {
                    billboard.Initialize();
                }
            }
        }

        /// <summary>
        /// Called by Exit states to reuse the NPC.
        /// </summary>
        public void ReturnToPool(GameObject customerObj)
        {
            customerObj.SetActive(false);
            pool.Enqueue(customerObj);
        }
    }
}
