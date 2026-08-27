using System.Collections;
using System.Collections.Generic;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Inventory;
using UnityEngine;

namespace Blocks.Gameplay.Stations
{
    /// <summary>
    /// Master state machine driving the daily day-cycle macro loop (Morning -> Open -> Night)
    /// in accordance with GDD Section 2 and Decision D1.
    /// 
    /// PHASE RULES (GDD Section 2):
    /// 1. Morning Phase (Preparation & Maintenance):
    ///    - Soft Untimed: Grants full player agency to unpack deliveries, stock display shelves,
    ///      and clean exterior graffiti without clock pressure.
    ///    - Concludes ONLY when the player manually flips the entrance Door Sign to "OPEN".
    /// 
    /// 2. Open Shop Phase (Real-time Operations & Service):
    ///    - Hard Timed: Defaults to ~8-10 real minutes (configurable via openDuration).
    ///    - Ticks down in real time. Customers spawn, queue, and interact with stations.
    ///    - Concludes automatically when TimerRemaining reaches 0, transitioning to Night.
    /// 
    /// 3. Night Phase (Management, Planning & Sabotage):
    ///    - Fully Untimed: Player reviews daily finances, orders stock, adjusts pricing,
    ///      manages furniture layout, and explores the Exterior Zone.
    ///    - Concludes when the player sleeps in the Office Bed, triggering auto-save and
    ///      advancing to the next day's Morning.
    /// </summary>
    public class PhaseManager : MonoBehaviour
    {
        [Header("Initial State")]
        [Tooltip("The phase the game starts in when entering the scene (default: Morning).")]
        [SerializeField] private Phase startPhase = Phase.Morning;

        [Tooltip("Starting day number (default: 1).")]
        [SerializeField] private int initialDay = 1;

        public static PhaseManager Instance { get; private set; }

        /// <summary>The currently active phase of the day cycle.</summary>
        public Phase CurrentPhase { get; private set; }

        /// <summary>The current in-game day index (1-based).</summary>
        public int CurrentDay { get; private set; } = 1;

        /// <summary>
        /// Remaining seconds in the current phase.
        /// Evaluates to Mathf.Infinity during untimed phases (Morning, Night).
        /// </summary>
        public float TimerRemaining { get; private set; } = Mathf.Infinity;

        [Header("Phase Durations (seconds)")]
        [Tooltip("Duration of the Open Shop phase in real-time seconds (GDD spec: ~8-10 min / 480-600s).")]
        [SerializeField] private float openDuration = 600f;

        [Header("UI & Scriptable Object Events")]
        [SerializeField] private GameEvent onPhaseStart;
        [SerializeField] private FloatEvent onTimerUpdated;

        public GameEvent OnPhaseStart => onPhaseStart;
        public FloatEvent OnTimerUpdated => onTimerUpdated;

        /// <summary>
        /// C# Action event raised whenever the phase changes. Payload is the new Phase.
        /// </summary>
        public static event System.Action<Phase> OnPhaseChanged;

        /// <summary>
        /// C# Action event raised whenever the day advances. Payload is the new Day index.
        /// </summary>
        public static event System.Action<int> OnDayChanged;

        /// <summary>Configured duration of the Open phase in seconds.</summary>
        public float OpenDuration => openDuration;

        /// <summary>
        /// Normalized progress of the Open phase from 0.0 (just opened) to 1.0 (closing time).
        /// Returns 0.0 during Morning and 1.0 during Night.
        /// </summary>
        public float NormalizedOpenProgress
        {
            get
            {
                if (CurrentPhase == Phase.Morning) return 0f;
                if (CurrentPhase == Phase.Night) return 1f;
                if (openDuration <= 0f) return 1f;
                return Mathf.Clamp01(1f - (TimerRemaining / openDuration));
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            CurrentDay = initialDay;
        }

        private void Start()
        {
            SetPhase(startPhase);
        }

        private void Update()
        {
            // Morning and Night phases are untimed per GDD Decision D1.
            // Only the Open Shop phase runs an active operational countdown.
            if (CurrentPhase != Phase.Open) return;

            TimerRemaining -= Time.deltaTime;
            onTimerUpdated?.Raise(TimerRemaining);

            if (TimerRemaining <= 0f)
            {
                TimerRemaining = 0f;
                TransitionToNight();
            }
        }

        /// <summary>
        /// Starts or restarts the day cycle in the Morning phase.
        /// Triggers morning delivery processing so ordered catalog boxes spawn outside.
        /// </summary>
        public void StartDay()
        {
            SetPhase(Phase.Morning);
        }

        /// <summary>
        /// Transitions from Morning to Open Shop phase.
        /// Called when the player interacts with the DoorSignStation to flip the sign to "OPEN" (GDD Decision D1).
        /// Resets the operational timer to openDuration and begins customer spawning.
        /// </summary>
        public void TransitionToOpen()
        {
            if (CurrentPhase != Phase.Morning)
            {
                Debug.LogWarning($"[PhaseManager] Cannot transition to Open from {CurrentPhase}. Must be in Morning phase.", this);
                return;
            }

            SetPhase(Phase.Open);
        }

        /// <summary>
        /// Transitions from Open Shop to Night phase.
        /// Called automatically when the Open phase timer expires, or manually if closing early.
        /// </summary>
        public void TransitionToNight()
        {
            SetPhase(Phase.Night);
        }

        /// <summary>
        /// Advances the game to the next day's Morning phase.
        /// Called when the player interacts with the OfficeBedStation during the Night phase (GDD Section 2 & 12).
        /// Increments CurrentDay, resets state, and processes overnight delivery shipments.
        /// </summary>
        public void AdvanceToNextDay()
        {
            if (CurrentPhase != Phase.Night)
            {
                Debug.LogWarning($"[PhaseManager] Cannot advance to next day from {CurrentPhase}. Must be in Night phase.", this);
                return;
            }

            CurrentDay++;
            OnDayChanged?.Invoke(CurrentDay);
            Debug.Log($"[PhaseManager] Advancing to Day {CurrentDay}...");

            SetPhase(Phase.Morning);
        }

        /// <summary>
        /// Internal phase setter. Configures timer limits, raises events, and handles phase-specific bootstrapping.
        /// </summary>
        /// <param name="phase">The new phase to activate.</param>
        private void SetPhase(Phase phase)
        {
            CurrentPhase = phase;

            switch (phase)
            {
                case Phase.Morning:
                    TimerRemaining = Mathf.Infinity; // Untimed preparation
                    // Process catalog orders placed on the Laptop overnight so physical delivery boxes spawn outside
                    InventoryManager.Instance?.ProcessMorningDeliveries();
                    break;

                case Phase.Open:
                    TimerRemaining = openDuration; // Timed business hours
                    break;

                case Phase.Night:
                    TimerRemaining = Mathf.Infinity; // Untimed management & exploration
                    break;
            }

            onPhaseStart?.Raise();
            onTimerUpdated?.Raise(TimerRemaining);
            OnPhaseChanged?.Invoke(phase);

            Debug.Log($"[PhaseManager] Day {CurrentDay} Phase changed to '{phase}'. Timer: {TimerRemaining}");
        }

        /// <summary>
        /// Checks if the current phase matches the specified phase.
        /// Used by StationComponent and minigames for phase-gating.
        /// </summary>
        public bool IsPhase(Phase phase) => CurrentPhase == phase;
    }
}

