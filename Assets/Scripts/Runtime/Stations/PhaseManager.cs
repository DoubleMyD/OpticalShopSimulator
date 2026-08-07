using System.Collections;
using System.Collections.Generic;
using Blocks.Gameplay.Core;
using UnityEngine;

namespace Blocks.Gameplay.Stations
{
    /// <summary>
    /// Singleton that drives the daily day-cycle state machine (Morning -> Open -> Night).
    /// Each phase has a configurable duration. Phase transitions fire events via PhaseEvent.
    /// Stations query CurrentPhase to gate their CanInteract logic.
    /// </summary>
    public class PhaseManager : MonoBehaviour
    {
        [Header("Test Phase Controls")]
        [SerializeField] private Phase startPhase = Phase.Morning;

        public static PhaseManager Instance { get; private set; }

        public Phase CurrentPhase { get; private set; }

        public float TimerRemaining { get; private set; }

        [Header("Phase Durations (seconds)")]
        [SerializeField] private float morningDuration = 150f;   // ~2.5 min
        [SerializeField] private float openDuration = 600f;       // ~10 min
        [SerializeField] private float nightDuration = Mathf.Infinity; // untimed

        [Header("UI Events")]
        [SerializeField] private GameEvent onPhaseStart;
        [SerializeField] private FloatEvent onTimerUpdated;
        public GameEvent OnPhaseStart => onPhaseStart;
        public FloatEvent OnTimerUpdated => onTimerUpdated;

        /// <summary>
        /// Event raised when the phase transitions. Payload is the new phase.
        /// </summary>
        public static event System.Action<Phase> OnPhaseChanged;

        public float MorningDuration => morningDuration;
        public float OpenDuration => openDuration;
        public float NightDuration => nightDuration;

        private readonly Dictionary<Phase, float> durationMap = new()
        {
            { Phase.Morning, 0f }, // set dynamically at start
            { Phase.Open, 0f },
            { Phase.Night, Mathf.Infinity }
        };

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            durationMap[Phase.Morning] = morningDuration;
            durationMap[Phase.Open] = openDuration;
            durationMap[Phase.Night] = nightDuration;
        }

        private void Start()
        {
            SetPhase(startPhase);
        }

        private void Update()
        {
            if (CurrentPhase == Phase.Night) return; // untimed

            TimerRemaining -= Time.deltaTime;

            onTimerUpdated?.Raise(TimerRemaining);

            if (TimerRemaining <= 0f)
            {
                TransitionToNextPhase();
            }
        }

        public void StartDay()
        {
            SetPhase(Phase.Morning);
        }

        /// <summary>
        /// Called by OpenSignStation to end Morning early.
        /// </summary>
        public void TransitionToOpen()
        {
            SetPhase(Phase.Open);
        }

        /// <summary>
        /// Called by SleepExitStation to end the day.
        /// </summary>
        public void EndDay()
        {
            SetPhase(Phase.Night);
        }

        private void SetPhase(Phase phase)
        {
            CurrentPhase = phase;
            TimerRemaining = durationMap.ContainsKey(phase) ? durationMap[phase] : 0f;

            onPhaseStart?.Raise();
            OnPhaseChanged?.Invoke(phase);

            Debug.Log($"[PhaseManager] Phase changed to {phase}");
        }

        private void TransitionToNextPhase()
        {
            if (CurrentPhase == Phase.Morning)
            {
                SetPhase(Phase.Open);
            }
            else if (CurrentPhase == Phase.Open)
            {
                SetPhase(Phase.Night);
            }
        }

        /// <summary>
        /// Check if a station of the given type is allowed to be interacted with in current phase.
        /// Used by StationComponent base class for common gating.
        /// </summary>
        public bool IsPhase(Phase phase) => CurrentPhase == phase;
    }
}
