using System;
using System.Collections.Generic;
using System.Linq;
using Blocks.Gameplay.Customers.UI;
using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.CustomerDesk;
using Blocks.Gameplay.Stations.LobbyChair;
using OpticalShop.Adapters.Composition;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.DayCycle;
using UnityEngine;
using DomainCustomer = OpticalShop.Domain.Customers.Customer;

namespace Blocks.Gameplay.Customers
{
    /// <summary>
    /// Tick-driven customer spawn &amp; pool orchestrator in OpticalShop.unity (Master GDD §§2.1, 6, 7.3, 15, 17 D18, 20.2).
    /// Replaces legacy WaitForSeconds SpawnRoutine &amp; fixed cap=4 with DailyRosterScheduler + ShopCapacityTracker (4 -> 6 -> 8).
    /// </summary>
    public class CustomerManager : MonoBehaviour
    {
        [Header("Spawning Settings")]
        [SerializeField] private GameObject customerPrefab;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private Transform exteriorQueuePoint;
        [SerializeField] private float exteriorQueueSpacing = 1.25f;
        [SerializeField] private float walkSpeedMetersPerSecond = 1.5f;

        [Header("Routing & Seating Capacity (4 -> 6 -> 8)")]
        [Tooltip("The first station an admitted customer visits is always the CustomerDeskStation.")]
        [SerializeField] private StationComponent[] availableStations;
        [SerializeField] private LobbyChairStation[] starterWaitingSeats;
        [SerializeField] private LobbyChairStation[] loungeWaitingSeats;
        [SerializeField] private LobbyChairStation[] luxurySofaWaitingSeats;

        [Tooltip("After a customer completes an interaction, the NPC walks to this position before exiting.")]
        [SerializeField] private Transform departurePoint;

        [Header("Customer Settings")]
        [SerializeField] private float defaultCustomerPatience = 100f;

        private readonly Queue<GameObject> m_pool = new Queue<GameObject>();
        private readonly Dictionary<Guid, CustomerStateMachine> m_activeByCustomerId = new Dictionary<Guid, CustomerStateMachine>();
        private readonly List<Guid> m_exteriorOrder = new List<Guid>();
        private IAudioPort m_audioPortOverride;

        public bool AutoTickInUpdate { get; set; } = true;
        public Transform DespawnPoint => departurePoint;
        public Transform ExteriorQueuePoint => exteriorQueuePoint != null ? exteriorQueuePoint : spawnPoint;
        public DailyRosterScheduler ActiveRoster => GameCompositionRoot.Instance?.ActiveDailyRoster;
        public ShopCapacityTracker CapacityTracker => GameCompositionRoot.Instance?.CapacityTracker;

        public int StoreCap => CapacityTracker?.StoreCap ?? ShopCapacityTracker.BASE_STORE_CAP;
        public int InteriorCustomerCount => CapacityTracker?.InteriorCount ?? 0;
        public int ExteriorQueueCount => CapacityTracker?.ExteriorQueueCount ?? 0;
        public int ActiveCustomerCount => m_activeByCustomerId.Count;

        public int ActiveWaitingSeatCount
        {
            get
            {
                int configuredCount = CountActiveSeats(starterWaitingSeats)
                                    + CountActiveSeats(loungeWaitingSeats)
                                    + CountActiveSeats(luxurySofaWaitingSeats);
                if (configuredCount > 0)
                    return configuredCount;

                var query = GameCompositionRoot.Instance?.StationQuery;
                if (query == null)
                    return 0;

                int count = 0;
                foreach (var station in query.GetStationsOfType<LobbyChairStation>())
                {
                    if (station != null && station.gameObject.activeInHierarchy && station.enabled)
                        count++;
                }
                return count;
            }
        }

        public bool HasActiveRepairCustomer
        {
            get
            {
                foreach (var fsm in m_activeByCustomerId.Values)
                {
                    if (fsm == null) continue;
                    var domainCustomer = fsm.DomainCustomer;
                    if (domainCustomer != null)
                    {
                        if (domainCustomer.IsActiveRepairCustomer)
                            return true;
                    }
                    else if (fsm.HasRequest && fsm.Request.Type == RequestType.RepairJob)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        public IReadOnlyCollection<CustomerStateMachine> ActiveCustomers => m_activeByCustomerId.Values;

        public void SetAudioPort(IAudioPort audioPort)
        {
            m_audioPortOverride = audioPort;
        }

        public void PlayCustomerCue(SoundCueId cueId)
        {
            ResolveAudioPort()?.PlayCue(cueId);
        }

        private void Start()
        {
            var gcr = GameCompositionRoot.Instance;
            if (gcr != null)
            {
                gcr.EventBus?.Subscribe<PhaseChangedDomainEvent>(HandlePhaseChanged);
                gcr.EventBus?.Subscribe<CustomerStateChangedDomainEvent>(HandleCustomerStateChanged);
                gcr.EventBus?.Subscribe<CustomerExitedDomainEvent>(HandleCustomerExited);

                gcr.SyncSeatingCapacityFromProgression();

                if (gcr.DayCycleRepository?.GetDayCycle()?.CurrentPhase == DayPhase.Open)
                {
                    BeginOpenShopRoster();
                }
            }
        }

        private void OnDestroy()
        {
            var gcr = GameCompositionRoot.Instance;
            if (gcr != null && gcr.EventBus != null)
            {
                gcr.EventBus.Unsubscribe<PhaseChangedDomainEvent>(HandlePhaseChanged);
                gcr.EventBus.Unsubscribe<CustomerStateChangedDomainEvent>(HandleCustomerStateChanged);
                gcr.EventBus.Unsubscribe<CustomerExitedDomainEvent>(HandleCustomerExited);
            }
        }

        private void Update()
        {
            if (!AutoTickInUpdate)
                return;

            var gcr = GameCompositionRoot.Instance;
            if (gcr == null || !gcr.IsInitialized || gcr.IsPaused)
                return;

            Tick(Time.deltaTime);
        }

        /// <summary>
        /// Explicit simulation tick driving finite Baseline Roster spawning and stand-aside progression.
        /// </summary>
        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
                return;

            var gcr = GameCompositionRoot.Instance;
            if (gcr == null || !gcr.IsInitialized || gcr.IsPaused)
                return;

            var dayCycle = gcr.DayCycleRepository?.GetDayCycle();
            if (dayCycle == null || dayCycle.CurrentPhase != DayPhase.Open)
                return;

            var progression = gcr.ShopProgressionRepository?.GetProgression();
            if (progression != null && CapacityTracker != null && progression.SeatingExpansions != CapacityTracker.PurchasedSeatingExpansions)
            {
                gcr.SyncSeatingCapacityFromProgression();
            }

            if (gcr.ActiveDailyRoster == null)
            {
                BeginOpenShopRoster();
            }

            var roster = gcr.ActiveDailyRoster;
            if (roster == null)
                return;

            var dueEntries = roster.Tick(deltaTime, HasActiveRepairCustomer);
            for (int i = 0; i < dueEntries.Count; i++)
            {
                SpawnCustomerFromEntry(dueEntries[i], roster.SnapshottedRepLevel);
            }

            RefreshStandAsideCustomers();
        }

        public void BeginOpenShopRoster()
        {
            var gcr = GameCompositionRoot.Instance;
            if (gcr == null || !gcr.IsInitialized)
                return;

            gcr.SyncSeatingCapacityFromProgression();

            var dayCycle = gcr.DayCycleRepository?.GetDayCycle();
            int dayNumber = dayCycle?.CurrentDay ?? 1;
            int repLevel = dayCycle != null && dayCycle.SnapshottedOpenRepLevel > 0
                ? dayCycle.SnapshottedOpenRepLevel
                : (gcr.ReputationRepository?.GetReputationEngine()?.CurrentLevel ?? 1);
            bool promoterActive = gcr.RivalRepository?.GetRivalShop()?.Attacks?.HasSidewalkPromoter ?? false;

            var roster = new DailyRosterScheduler(
                dayNumber,
                repLevel,
                gcr.RandomProvider,
                promoterInitiallyActive: promoterActive);

            gcr.SetActiveDailyRoster(roster);
        }

        public void SyncSeatingExpansions(int expansions, IReadOnlyList<Guid> promotedExteriorIds = null)
        {
            SetSeatGroupActive(starterWaitingSeats, true);
            SetSeatGroupActive(loungeWaitingSeats, expansions >= 1);
            SetSeatGroupActive(luxurySofaWaitingSeats, expansions >= 2);

            if (promotedExteriorIds != null)
            {
                for (int i = 0; i < promotedExteriorIds.Count; i++)
                {
                    PromoteExteriorCustomerToInterior(promotedExteriorIds[i]);
                }
            }
        }

        public bool TryGetExteriorQueueSlotTransform(GameObject customerObj, out Vector3 position, out Quaternion rotation)
        {
            Transform anchor = ExteriorQueuePoint;
            if (anchor == null)
            {
                position = customerObj != null ? customerObj.transform.position : Vector3.zero;
                rotation = Quaternion.identity;
                return false;
            }

            int index = 0;
            var fsm = customerObj != null ? customerObj.GetComponent<CustomerStateMachine>() : null;
            if (fsm != null)
            {
                int found = m_exteriorOrder.IndexOf(fsm.CustomerId);
                if (found >= 0)
                    index = found;
            }

            position = anchor.position - (anchor.forward * (index * exteriorQueueSpacing));
            rotation = anchor.rotation;
            return true;
        }

        public void NotifyCustomerExited(GameObject customerObj)
        {
            if (customerObj == null)
                return;

            var fsm = customerObj.GetComponent<CustomerStateMachine>();
            if (fsm == null || !fsm.TryMarkManagerExitNotified())
                return;

            Guid customerId = fsm.CustomerId;
            m_activeByCustomerId.Remove(customerId);
            if (m_exteriorOrder.Remove(customerId))
            {
                RefreshExteriorQueuePositions();
            }

            Guid? promotedId = CapacityTracker?.ReleaseCustomer(customerId);
            if (promotedId.HasValue)
            {
                PromoteExteriorCustomerToInterior(promotedId.Value);
            }
        }

        public void ReturnToPool(GameObject customerObj)
        {
            if (customerObj == null)
                return;

            NotifyCustomerExited(customerObj);
            customerObj.SetActive(false);
            m_pool.Enqueue(customerObj);
        }

        public void ConfigureForTest(
            GameObject prefab,
            Transform spawn,
            Transform departure,
            Transform exteriorQueue,
            LobbyChairStation[] starterSeats,
            LobbyChairStation[] loungeSeats,
            LobbyChairStation[] luxurySeats)
        {
            customerPrefab = prefab;
            spawnPoint = spawn;
            departurePoint = departure;
            exteriorQueuePoint = exteriorQueue;
            starterWaitingSeats = starterSeats;
            loungeWaitingSeats = loungeSeats;
            luxurySofaWaitingSeats = luxurySeats;
        }

        private void HandlePhaseChanged(PhaseChangedDomainEvent evt)
        {
            if (evt.NewPhase == DayPhase.Open)
            {
                BeginOpenShopRoster();
                return;
            }

            var snapshot = m_activeByCustomerId.Values.ToList();
            for (int i = 0; i < snapshot.Count; i++)
            {
                var fsm = snapshot[i];
                if (fsm == null) continue;

                var domainCustomer = fsm.DomainCustomer;
                if (domainCustomer != null && domainCustomer.CurrentState == CustomerStateId.ExitWalkout
                    && !(fsm.CurrentState is ExitWalkoutState))
                {
                    fsm.TransitionTo<ExitWalkoutState>();
                }
            }
        }

        private void HandleCustomerStateChanged(CustomerStateChangedDomainEvent evt)
        {
            var gcr = GameCompositionRoot.Instance;
            if (gcr?.ActiveDailyRoster == null)
                return;

            var domainCustomer = gcr.CustomerRepository?.GetCustomerById(evt.CustomerId);
            if (domainCustomer != null)
            {
                gcr.ActiveDailyRoster.NotifyCustomerStateChanged(domainCustomer);
            }
        }

        private void HandleCustomerExited(CustomerExitedDomainEvent evt)
        {
            if (evt.ExitState != CustomerStateId.ExitWalkout)
                return;

            if (m_activeByCustomerId.TryGetValue(evt.CustomerId, out var fsm)
                && fsm != null
                && !(fsm.CurrentState is ExitWalkoutState))
            {
                fsm.TransitionTo<ExitWalkoutState>();
            }
        }

        private void SpawnCustomerFromEntry(ScheduledCustomerEntry entry, int snapshottedRepLevel)
        {
            var gcr = GameCompositionRoot.Instance;
            if (gcr?.SpawnCustomerUseCase == null)
                return;

            var spawnResult = gcr.SpawnCustomerUseCase.ExecuteFromRosterEntry(
                entry,
                snapshottedRepLevel,
                getOnHandStock: null,
                deferOrderUntilFrontDesk: true);

            if (spawnResult.IsFailure)
            {
                Debug.LogWarning($"[CustomerManager] Roster spawn failed: {spawnResult.Error}");
                return;
            }

            DomainCustomer domainCustomer = spawnResult.Value;
            GameObject customerObj = InstantiateCustomer(out bool isFromPool);
            if (customerObj == null)
                return;

            InitializeCustomerSystems(customerObj, domainCustomer, isFromPool);

            var fsm = customerObj.GetComponent<CustomerStateMachine>();
            if (fsm == null)
                return;

            m_activeByCustomerId[domainCustomer.Id] = fsm;

            var location = CapacityTracker != null
                ? CapacityTracker.GetCustomerLocation(domainCustomer.Id)
                : CustomerOccupancyLocation.InteriorStandAside;

            if (location == CustomerOccupancyLocation.ExteriorQueue)
            {
                m_exteriorOrder.Add(domainCustomer.Id);
                fsm.TransitionTo<ExteriorQueueState>();
                return;
            }

            PlayCustomerCue(SoundCueId.DoorBellChime);
            RouteAdmittedCustomerIntoShop(fsm, GetAvailableDesk());
        }

        private void PromoteExteriorCustomerToInterior(Guid customerId)
        {
            if (m_exteriorOrder.Remove(customerId))
            {
                RefreshExteriorQueuePositions();
            }

            if (!m_activeByCustomerId.TryGetValue(customerId, out var fsm) || fsm == null)
                return;

            if (fsm.DomainCustomer != null && fsm.DomainCustomer.IsFinished)
                return;

            PlayCustomerCue(SoundCueId.DoorBellChime);
            RouteAdmittedCustomerIntoShop(fsm, GetAvailableDesk());
        }

        private void RouteAdmittedCustomerIntoShop(CustomerStateMachine fsm, CustomerDeskStation targetDesk)
        {
            if (fsm == null)
                return;

            if (targetDesk == null)
            {
                fsm.Workflow?.SetStandAsideTarget(CustomerStateId.AtFrontDesk, keepDeskReserved: false);
                fsm.TransitionTo<StandAsideWaitingState>();
                return;
            }

            fsm.SetAssignedStation(targetDesk);
            if (!targetDesk.IsDeskBusy && targetDesk.TryReserve(fsm.gameObject))
            {
                CapacityTracker?.TryAcquireResource(fsm.CustomerId, ShopResourceType.Counter, CustomerStateId.AtFrontDesk);
                fsm.TransitionTo<NavigateToStationState>();
            }
            else
            {
                fsm.TransitionTo<QueueState>();
            }
        }

        private void RefreshExteriorQueuePositions()
        {
            for (int i = 0; i < m_exteriorOrder.Count; i++)
            {
                Guid id = m_exteriorOrder[i];
                if (!m_activeByCustomerId.TryGetValue(id, out var fsm) || fsm == null)
                    continue;

                if (fsm.CurrentState is ExteriorQueueState extState
                    && TryGetExteriorQueueSlotTransform(fsm.gameObject, out Vector3 pos, out Quaternion rot))
                {
                    extState.RefreshQueuePosition(pos, rot);
                }
            }
        }

        private void RefreshStandAsideCustomers()
        {
            if (m_activeByCustomerId.Count == 0)
                return;

            var snapshot = m_activeByCustomerId.Values.ToList();
            for (int i = 0; i < snapshot.Count; i++)
            {
                var fsm = snapshot[i];
                if (fsm != null && fsm.CurrentState is StandAsideWaitingState standAside)
                {
                    standAside.TryAdvanceToTargetResource();
                }
            }
        }

        private CustomerDeskStation GetAvailableDesk()
        {
            var stationQuery = GameCompositionRoot.Instance?.StationQuery;
            if (stationQuery == null) return null;

            var desks = stationQuery.GetStationsOfType<CustomerDeskStation>().OfType<CustomerDeskStation>().ToList();
            if (desks.Count == 0) return null;

            return desks.FirstOrDefault(d => !d.IsDeskBusy) ?? desks[0];
        }

        private GameObject InstantiateCustomer(out bool isFromPool)
        {
            isFromPool = m_pool.Count > 0;
            Vector3 pos = spawnPoint != null ? spawnPoint.position : transform.position;
            Quaternion rot = spawnPoint != null ? spawnPoint.rotation : transform.rotation;

            GameObject customerObj;
            if (isFromPool)
            {
                customerObj = m_pool.Dequeue();
                customerObj.SetActive(true);

                var nav = customerObj.GetComponent<CustomerNavigator>();
                if (nav != null)
                    nav.WarpTo(pos, rot);
                else
                    customerObj.transform.SetPositionAndRotation(pos, rot);
            }
            else
            {
                customerObj = customerPrefab != null ? Instantiate(customerPrefab, pos, rot) : null;
            }

            customerObj?.GetComponent<CustomerVisuals>()?.RandomizePalette();
            return customerObj;
        }

        private void InitializeCustomerSystems(GameObject customerObj, DomainCustomer domainCustomer, bool isFromPool)
        {
            var gcr = GameCompositionRoot.Instance;

            var visuals = customerObj.GetComponent<CustomerVisuals>();
            var animator = customerObj.GetComponent<Animator>();
            if (visuals != null && animator?.runtimeAnimatorController != null)
                visuals.Initialize(animator.runtimeAnimatorController);

            var nav = customerObj.GetComponent<CustomerNavigator>();
            nav?.SetSpeed(walkSpeedMetersPerSecond);

            customerObj.GetComponentInChildren<CustomerBillboardRoot>(true)?.Initialize();

            var targetDesk = GetAvailableDesk();
            var fsm = customerObj.GetComponent<CustomerStateMachine>();
            if (fsm != null)
            {
                if (isFromPool)
                    fsm.Restart(targetDesk, departurePoint);
                else
                    fsm.InitializeForStation(targetDesk, departurePoint);

                fsm.BindDomainCustomer(domainCustomer);
                gcr?.BindCustomerAnimationAdapter(customerObj);

                var request = CustomerRequestGenerator.CreateFromDomainCustomer(
                    domainCustomer,
                    gcr?.PricingRepository?.GetPricingMatrix(),
                    gcr?.InventoryPort,
                    gcr?.CatalogProvider);
                fsm.SetRequest(request);
            }
            else
            {
                var patience = customerObj.GetComponent<CustomerPatience>();
                if (patience != null)
                {
                    patience.SetMaxPatience(defaultCustomerPatience);
                    patience.BindDomainCustomer(domainCustomer);
                }
            }
        }

        private IAudioPort ResolveAudioPort()
        {
            return m_audioPortOverride ?? GameCompositionRoot.Instance?.AudioPort;
        }

        private static void SetSeatGroupActive(LobbyChairStation[] seats, bool active)
        {
            if (seats == null)
                return;

            for (int i = 0; i < seats.Length; i++)
            {
                if (seats[i] != null && seats[i].gameObject.activeSelf != active)
                {
                    seats[i].gameObject.SetActive(active);
                }
            }
        }

        private static int CountActiveSeats(LobbyChairStation[] seats)
        {
            if (seats == null)
                return 0;

            int count = 0;
            for (int i = 0; i < seats.Length; i++)
            {
                if (seats[i] != null && seats[i].gameObject.activeInHierarchy && seats[i].enabled)
                    count++;
            }
            return count;
        }
    }
}
