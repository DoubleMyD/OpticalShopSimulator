using System.Collections;
using System.Collections.Generic;
using Blocks.Gameplay.Customers.UI;
using Blocks.Gameplay.Stations;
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
            StationComponent freeStation = null;
            if (availableStations != null)
            {
                foreach (var station in availableStations)
                {
                    if (station != null && station.TryReserve())
                    {
                        freeStation = station;
                        break;
                    }
                }
            }

            if (freeStation == null)
            {
                Debug.Log("[CustomerManager] No free stations available. Skipping spawn.");
                return;
            }

            GameObject customerObj = null;

            if (pool.Count > 0)
            {
                customerObj = pool.Dequeue();
                customerObj.transform.position = spawnPoint.position;
                customerObj.SetActive(true);
                customerObj.GetComponent<CustomerStateMachine>()?.Restart(freeStation, queuePoint);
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
                    fsm.InitializeForStation(freeStation, queuePoint);
                }

                // --- Billboard Setup ---
                // Clean up old billboard if reusing from pool
                var oldBillboardGO = customerObj.transform.Find("CustomerBillboard")?.gameObject;
                if (oldBillboardGO != null)
                    Destroy(oldBillboardGO);

                var billboardGO = new GameObject("CustomerBillboard");
                billboardGO.transform.SetParent(customerObj.transform, false);
                var billboard = billboardGO.AddComponent<CustomerBillboardRoot>();

                billboard.Initialize();

                PatienceBarUI patienceUI = billboardGO.AddComponent<PatienceBarUI>();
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
