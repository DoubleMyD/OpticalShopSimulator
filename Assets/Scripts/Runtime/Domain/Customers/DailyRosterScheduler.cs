using System;
using System.Collections.Generic;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Domain.Customers
{
    public enum RosterEntryStatus
    {
        Pending,
        HeldForRepairCap,
        SuppressedByPromoter,
        Spawned,
        DroppedAtWindowClose
    }

    /// <summary>
    /// Single scheduled entry in a day's Baseline Roster (GDD §§2.1, 6, 7.3, 11, 20.2).
    /// </summary>
    public class ScheduledCustomerEntry
    {
        public int Index { get; }
        public CustomerRequestType RequestType { get; }
        public float ScheduledTimeSeconds { get; }
        public bool IsScripted { get; }
        public int ScriptedSlotNumber { get; }
        public CustomerArchetype ForcedArchetype { get; }
        public int? ForcedRepairTaskIndex { get; }
        public bool ForceFairPrice { get; }
        public bool ForceSphereOnlyExam { get; }
        public ForcedPaymentMethod ForcedPayment { get; }
        public ImpulseOverrideMode ImpulseOverride { get; }
        public RosterEntryStatus Status { get; internal set; }

        public ScheduledCustomerEntry(
            int index,
            CustomerRequestType requestType,
            float scheduledTimeSeconds,
            bool isScripted = false,
            int scriptedSlotNumber = 0,
            CustomerArchetype forcedArchetype = null,
            int? forcedRepairTaskIndex = null,
            bool forceFairPrice = false,
            bool forceSphereOnlyExam = false,
            ForcedPaymentMethod forcedPayment = ForcedPaymentMethod.None,
            ImpulseOverrideMode impulseOverride = ImpulseOverrideMode.Normal)
        {
            Index = index;
            RequestType = requestType;
            ScheduledTimeSeconds = scheduledTimeSeconds;
            IsScripted = isScripted;
            ScriptedSlotNumber = scriptedSlotNumber;
            ForcedArchetype = forcedArchetype;
            ForcedRepairTaskIndex = forcedRepairTaskIndex;
            ForceFairPrice = forceFairPrice;
            ForceSphereOnlyExam = forceSphereOnlyExam;
            ForcedPayment = forcedPayment;
            ImpulseOverride = impulseOverride;
            Status = RosterEntryStatus.Pending;
        }
    }

    /// <summary>
    /// Deterministic, Tick(float)-driven daily spawn scheduler implementing Master GDD §§2.1, 7.3, 8, 11, 20.2:
    /// - Baseline Roster generated once at Open Shop start using snapshotted Reputation level L
    /// - Consecutive gap >= 6s within [0, 450s]
    /// - Day 1 scripted first 3 customers (10s / WaitingForRepair|90s / WaitingForGlasses|180s) + C4-C5 in [240s, 450s]
    /// - Sidewalk Promoter optical suppression (round(0.70 * remaining optical), never repairs)
    /// - 1-active-repair cap holding due repair entries and dropping unspawned repairs at 480s
    /// </summary>
    public class DailyRosterScheduler : ISimulationTickable
    {
        public const float MAX_SPAWN_WINDOW_SECONDS = 450f;
        public const float SERVICE_WINDOW_CLOSE_SECONDS = 480f;
        public const float MIN_SPAWN_GAP_SECONDS = 6f;

        public const float DAY1_C1_SPAWN_SECONDS = 10f;
        public const float DAY1_C2_FALLBACK_SECONDS = 90f;
        public const float DAY1_C3_FALLBACK_SECONDS = 180f;
        public const float DAY1_TAIL_WINDOW_START_SECONDS = 240f;

        private readonly List<ScheduledCustomerEntry> _entries;
        private readonly List<ScheduledCustomerEntry> _lastTickDueEntries = new List<ScheduledCustomerEntry>();

        private bool _day1C2EarlyTriggered;
        private bool _day1C3EarlyTriggered;

        public int DayNumber { get; }
        public int SnapshottedRepLevel { get; }
        public int BaselineTotalCount { get; }
        public int BaselineOpticalCount { get; }
        public int BaselineRepairCount { get; }

        public float ElapsedTime { get; private set; }
        public bool IsServiceWindowClosed { get; private set; }
        public bool IsPromoterActive { get; private set; }

        public int ActualSpawnedOpticalCount { get; private set; }
        public int ActualSpawnedRepairCount { get; private set; }
        public int DroppedRepairCount { get; private set; }

        public int SuppressedOpticalCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _entries.Count; i++)
                {
                    if (_entries[i].Status == RosterEntryStatus.SuppressedByPromoter)
                        count++;
                }
                return count;
            }
        }

        public bool IsRosterFullySpawned
        {
            get
            {
                for (int i = 0; i < _entries.Count; i++)
                {
                    var status = _entries[i].Status;
                    if (status == RosterEntryStatus.Pending || status == RosterEntryStatus.HeldForRepairCap)
                        return false;
                }
                return true;
            }
        }

        public IReadOnlyList<ScheduledCustomerEntry> Entries => _entries;
        public IReadOnlyList<ScheduledCustomerEntry> LastTickDueEntries => _lastTickDueEntries;

        public DailyRosterScheduler(
            int dayNumber,
            int snapshottedRepLevel,
            IRandomProvider randomProvider,
            bool promoterInitiallyActive = false)
        {
            if (randomProvider == null) throw new ArgumentNullException(nameof(randomProvider));

            DayNumber = Math.Max(1, dayNumber);
            SnapshottedRepLevel = Math.Max(1, Math.Min(ReputationEngine.MAX_LEVEL, snapshottedRepLevel));

            var (opticalCount, repairCount) = EconomicBalanceModel.GetBaselineRosterCounts(SnapshottedRepLevel);
            BaselineOpticalCount = opticalCount;
            BaselineRepairCount = repairCount;
            BaselineTotalCount = opticalCount + repairCount;

            _entries = DayNumber == 1
                ? BuildDay1Roster(BaselineTotalCount, BaselineRepairCount, randomProvider)
                : BuildStandardRoster(BaselineTotalCount, BaselineRepairCount, randomProvider);

            if (promoterInitiallyActive)
            {
                SetPromoterActive(true);
            }
        }

        /// <summary>
        /// Signals that a customer transitioned state so Day 1 scripted early-spawn triggers
        /// (C1 -&gt; WaitingForRepair triggers C2; C2 -&gt; WaitingForGlasses triggers C3) can fire.
        /// </summary>
        public void NotifyCustomerStateChanged(Customer customer)
        {
            if (customer == null || !customer.OrderRequest.IsScriptedTutorial)
                return;

            NotifyScriptedCustomerStateChanged(customer.OrderRequest.ScriptedSlotNumber, customer.CurrentState);
        }

        public void NotifyScriptedCustomerStateChanged(int scriptedSlotNumber, CustomerStateId newState)
        {
            if (DayNumber != 1)
                return;

            if (scriptedSlotNumber == 1 && newState == CustomerStateId.WaitingForRepair)
            {
                _day1C2EarlyTriggered = true;
            }
            else if (scriptedSlotNumber == 2 && newState == CustomerStateId.WaitingForGlasses)
            {
                _day1C3EarlyTriggered = true;
            }
        }

        /// <summary>
        /// Applies or dismisses Rival Sidewalk Promoter optical suppression per Decision D11 &amp; GDD §§8, 11.
        /// Never suppresses repair entries and never removes already-spawned customers.
        /// </summary>
        public void SetPromoterActive(bool isActive)
        {
            IsPromoterActive = isActive;

            if (isActive)
            {
                var remainingOptical = new List<ScheduledCustomerEntry>();
                for (int i = 0; i < _entries.Count; i++)
                {
                    var entry = _entries[i];
                    if (entry.RequestType == CustomerRequestType.PrescriptionGlasses
                        && (entry.Status == RosterEntryStatus.Pending || entry.Status == RosterEntryStatus.SuppressedByPromoter))
                    {
                        entry.Status = RosterEntryStatus.Pending;
                        remainingOptical.Add(entry);
                    }
                }

                int totalRemaining = remainingOptical.Count;
                if (totalRemaining == 0)
                    return;

                int keepCount = (int)Math.Round(totalRemaining * 0.70, MidpointRounding.AwayFromZero);
                int suppressCount = totalRemaining - keepCount;
                if (suppressCount <= 0)
                    return;

                for (int k = 0; k < suppressCount; k++)
                {
                    int suppressIndex = (int)Math.Floor((k + 0.5) * totalRemaining / suppressCount);
                    suppressIndex = Math.Max(0, Math.Min(totalRemaining - 1, suppressIndex));
                    remainingOptical[suppressIndex].Status = RosterEntryStatus.SuppressedByPromoter;
                }
            }
            else
            {
                for (int i = 0; i < _entries.Count; i++)
                {
                    var entry = _entries[i];
                    if (entry.Status == RosterEntryStatus.SuppressedByPromoter && entry.ScheduledTimeSeconds > ElapsedTime)
                    {
                        entry.Status = RosterEntryStatus.Pending;
                    }
                }
            }
        }

        public void Tick(float deltaTime)
        {
            Tick(deltaTime, hasActiveRepairCustomer: false);
        }

        /// <summary>
        /// Advances the Open Shop roster clock by deltaTime seconds and returns entries ready to spawn now.
        /// Enforces the 1-active-repair cap (Decision D18) and drops unspawned due repairs at 480s.
        /// </summary>
        public IReadOnlyList<ScheduledCustomerEntry> Tick(float deltaTime, bool hasActiveRepairCustomer)
        {
            _lastTickDueEntries.Clear();
            if (deltaTime < 0f || IsServiceWindowClosed)
                return _lastTickDueEntries;

            ElapsedTime += deltaTime;

            if (ElapsedTime >= SERVICE_WINDOW_CLOSE_SECONDS)
            {
                IsServiceWindowClosed = true;
                for (int i = 0; i < _entries.Count; i++)
                {
                    var entry = _entries[i];
                    if (entry.RequestType == CustomerRequestType.GlassesRepair
                        && (entry.Status == RosterEntryStatus.Pending || entry.Status == RosterEntryStatus.HeldForRepairCap))
                    {
                        entry.Status = RosterEntryStatus.DroppedAtWindowClose;
                        DroppedRepairCount++;
                    }
                }
                return _lastTickDueEntries;
            }

            bool repairActiveNow = hasActiveRepairCustomer;

            for (int i = 0; i < _entries.Count; i++)
            {
                var entry = _entries[i];
                if (entry.Status != RosterEntryStatus.Pending && entry.Status != RosterEntryStatus.HeldForRepairCap)
                    continue;

                if (!IsEntryDue(entry))
                    continue;

                if (entry.RequestType == CustomerRequestType.GlassesRepair)
                {
                    if (repairActiveNow)
                    {
                        entry.Status = RosterEntryStatus.HeldForRepairCap;
                        continue;
                    }

                    entry.Status = RosterEntryStatus.Spawned;
                    ActualSpawnedRepairCount++;
                    repairActiveNow = true;
                    _lastTickDueEntries.Add(entry);
                }
                else
                {
                    entry.Status = RosterEntryStatus.Spawned;
                    ActualSpawnedOpticalCount++;
                    _lastTickDueEntries.Add(entry);
                }
            }

            return _lastTickDueEntries;
        }

        private bool IsEntryDue(ScheduledCustomerEntry entry)
        {
            if (DayNumber == 1 && entry.IsScripted)
            {
                if (entry.ScriptedSlotNumber == 2)
                {
                    bool c1Spawned = _entries.Count > 0 && _entries[0].Status == RosterEntryStatus.Spawned;
                    return c1Spawned && (_day1C2EarlyTriggered || ElapsedTime >= entry.ScheduledTimeSeconds);
                }

                if (entry.ScriptedSlotNumber == 3)
                {
                    bool c2Spawned = _entries.Count > 1 && _entries[1].Status == RosterEntryStatus.Spawned;
                    return c2Spawned && (_day1C3EarlyTriggered || ElapsedTime >= entry.ScheduledTimeSeconds);
                }
            }

            return ElapsedTime >= entry.ScheduledTimeSeconds;
        }

        private static List<ScheduledCustomerEntry> BuildStandardRoster(
            int totalCount,
            int repairCount,
            IRandomProvider randomProvider)
        {
            float[] times = GenerateScheduledTimestamps(totalCount, 0f, MAX_SPAWN_WINDOW_SECONDS, randomProvider);
            bool[] isRepair = PickRandomRepairMask(totalCount, repairCount, randomProvider);

            var list = new List<ScheduledCustomerEntry>(totalCount);
            for (int i = 0; i < totalCount; i++)
            {
                var reqType = isRepair[i] ? CustomerRequestType.GlassesRepair : CustomerRequestType.PrescriptionGlasses;
                list.Add(new ScheduledCustomerEntry(i, reqType, times[i]));
            }
            return list;
        }

        private static List<ScheduledCustomerEntry> BuildDay1Roster(
            int totalCount,
            int repairCount,
            IRandomProvider randomProvider)
        {
            var list = new List<ScheduledCustomerEntry>(totalCount);

            // C1: Standard Repair (Loose Screw) at 10s, no impulse
            list.Add(new ScheduledCustomerEntry(
                index: 0,
                requestType: CustomerRequestType.GlassesRepair,
                scheduledTimeSeconds: DAY1_C1_SPAWN_SECONDS,
                isScripted: true,
                scriptedSlotNumber: 1,
                forcedArchetype: CustomerArchetype.Standard,
                forcedRepairTaskIndex: 0,
                forceFairPrice: false,
                forceSphereOnlyExam: false,
                forcedPayment: ForcedPaymentMethod.None,
                impulseOverride: ImpulseOverrideMode.Disabled));

            if (totalCount == 1) return list;

            // C2: Standard Optical (Sphere-only, forced Fair Price & Cash, no impulse) when C1 -> WaitingForRepair or 90s
            list.Add(new ScheduledCustomerEntry(
                index: 1,
                requestType: CustomerRequestType.PrescriptionGlasses,
                scheduledTimeSeconds: DAY1_C2_FALLBACK_SECONDS,
                isScripted: true,
                scriptedSlotNumber: 2,
                forcedArchetype: CustomerArchetype.Standard,
                forcedRepairTaskIndex: null,
                forceFairPrice: true,
                forceSphereOnlyExam: true,
                forcedPayment: ForcedPaymentMethod.Cash,
                impulseOverride: ImpulseOverrideMode.Disabled));

            if (totalCount == 2) return list;

            // C3: Standard Optical (forced Fair Price, guaranteed 1 impulse if in stock, forced Card/POS) when C2 -> WaitingForGlasses or 180s
            list.Add(new ScheduledCustomerEntry(
                index: 2,
                requestType: CustomerRequestType.PrescriptionGlasses,
                scheduledTimeSeconds: DAY1_C3_FALLBACK_SECONDS,
                isScripted: true,
                scriptedSlotNumber: 3,
                forcedArchetype: CustomerArchetype.Standard,
                forcedRepairTaskIndex: null,
                forceFairPrice: true,
                forceSphereOnlyExam: false,
                forcedPayment: ForcedPaymentMethod.CardPos,
                impulseOverride: ImpulseOverrideMode.GuaranteedIfInStock));

            int tailCount = totalCount - 3;
            if (tailCount <= 0)
                return list;

            float[] tailTimes = GenerateScheduledTimestamps(
                tailCount,
                DAY1_TAIL_WINDOW_START_SECONDS,
                MAX_SPAWN_WINDOW_SECONDS,
                randomProvider);

            int remainingRepairs = Math.Max(0, repairCount - 1);
            bool[] tailRepairMask = PickRandomRepairMask(tailCount, remainingRepairs, randomProvider);

            for (int k = 0; k < tailCount; k++)
            {
                var reqType = tailRepairMask[k]
                    ? CustomerRequestType.GlassesRepair
                    : CustomerRequestType.PrescriptionGlasses;
                list.Add(new ScheduledCustomerEntry(3 + k, reqType, tailTimes[k]));
            }

            return list;
        }

        private static float[] GenerateScheduledTimestamps(
            int count,
            float windowStart,
            float windowEnd,
            IRandomProvider randomProvider)
        {
            var times = new float[count];
            if (count <= 0) return times;

            float span = Math.Max(0f, windowEnd - windowStart);
            for (int i = 0; i < count; i++)
            {
                float jitter = randomProvider.Range(0.1f, 0.9f);
                float t = windowStart + ((i + jitter) * span / count);
                if (t < windowStart) t = windowStart;
                if (t > windowEnd) t = windowEnd;
                times[i] = t;
            }

            // Forward pass: enforce >= 6s gap between consecutive spawns
            for (int i = 1; i < count; i++)
            {
                if (times[i] < times[i - 1] + MIN_SPAWN_GAP_SECONDS)
                {
                    times[i] = times[i - 1] + MIN_SPAWN_GAP_SECONDS;
                }
            }

            // Backward pass if pushed past windowEnd
            if (times[count - 1] > windowEnd)
            {
                times[count - 1] = windowEnd;
                for (int i = count - 2; i >= 0; i--)
                {
                    if (times[i] > times[i + 1] - MIN_SPAWN_GAP_SECONDS)
                    {
                        times[i] = times[i + 1] - MIN_SPAWN_GAP_SECONDS;
                    }
                }
            }

            if (times[0] < windowStart)
            {
                times[0] = windowStart;
                for (int i = 1; i < count; i++)
                {
                    times[i] = Math.Min(windowEnd, Math.Max(times[i], times[i - 1] + MIN_SPAWN_GAP_SECONDS));
                }
            }

            return times;
        }

        private static bool[] PickRandomRepairMask(int totalCount, int repairCount, IRandomProvider randomProvider)
        {
            var mask = new bool[totalCount];
            int targetRepairs = Math.Max(0, Math.Min(totalCount, repairCount));
            if (targetRepairs == 0 || totalCount == 0)
                return mask;

            var indices = new int[totalCount];
            for (int i = 0; i < totalCount; i++) indices[i] = i;

            for (int i = 0; i < targetRepairs; i++)
            {
                int swapIdx = randomProvider.Next(i, totalCount);
                int temp = indices[i];
                indices[i] = indices[swapIdx];
                indices[swapIdx] = temp;
                mask[indices[i]] = true;
            }

            return mask;
        }
    }
}
