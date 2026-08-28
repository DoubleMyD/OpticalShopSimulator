using UnityEngine;
using UnityEngine.Events;

namespace Blocks.Gameplay.Customers
{
    /// <summary>
    /// Manages the patience value of a customer according to the GDD Section 6 Dynamic Patience Engine.
    /// 
    /// DYNAMIC PATIENCE DECAY FORMULA (GDD Section 6):
    /// D_current = D_base * M_posture * M_graffiti * M_bouncer
    /// Where:
    /// - D_base = 2.0 units/sec (Default 50-second patience pool of 100 units).
    /// - M_posture = 1.0 if Seated in chair, 2.0 if Standing in aisle/queue.
    /// - M_graffiti = 1.5 if exterior wall has uncleaned rival graffiti, 1.0 if clean.
    /// - M_bouncer = 1.0 (Bouncers suppress customer spawn volume rather than speed).
    /// </summary>
    public class CustomerPatience : MonoBehaviour
    {
        [Header("Patience Settings (GDD Section 6)")]
        [Tooltip("Base customer patience pool (100 units per GDD Section 6).")]
        [SerializeField] private float maxPatience = 100f;

        [Tooltip("Base decay rate D_base (2.0 units/sec per GDD Section 6, giving 50s baseline).")]
        [SerializeField] private float baseDecayRate = 2.0f;

        [System.Serializable]
        public struct PatienceData
        {
            public float current;
            public float max;
            public float progress => Mathf.Clamp01(current / max);

            public PatienceData(float current, float max) : this()
            {
                this.current = current;
                this.max = max;
            }
        }

        [Header("Events")]
        public UnityEvent OnPatienceDepleted;
        public System.Action<PatienceData> OnPatienceChanged;

        public float CurrentPatience { get; private set; }
        public bool IsDepleted => CurrentPatience <= 0f;
        public bool IsPaused => isPaused;
        public float MaxPatience => maxPatience;

        // Dynamic Multipliers (GDD Section 6)
        private float m_postureMultiplier = 2.0f;   // Defaults to 2.0 (Standing in aisle/queue)
        private float m_graffitiMultiplier = 1.0f;  // 1.5x if store facade has uncleaned graffiti
        private float m_bouncerMultiplier = 1.0f;   // 1.0x baseline
        private float m_customMultiplier = 1.0f;    // General override modifier

        /// <summary>
        /// Real-time composite decay rate (units/sec) calculated via GDD Section 6 formula.
        /// </summary>
        public float EffectiveDecayRate => baseDecayRate * m_postureMultiplier * m_graffitiMultiplier * m_bouncerMultiplier * m_customMultiplier;

        private bool isPaused = false;
        private float m_LastEventProgress = -1f;
        private const float DebounceThreshold = 0.5f;
        private bool hasFiredDepletion;

        private void Awake()
        {
            ResetPatience();
        }

        private void Update()
        {
            if (isPaused || IsDepleted) return;

            // Apply GDD Section 6 dynamic decay
            CurrentPatience -= EffectiveDecayRate * Time.deltaTime;

            float progress = Mathf.Clamp01(CurrentPatience / maxPatience);
            if (Mathf.Abs(m_LastEventProgress - progress) >= DebounceThreshold / 100f)
            {
                m_LastEventProgress = progress;
                OnPatienceChanged?.Invoke(new PatienceData(CurrentPatience, maxPatience));
            }

            if (CurrentPatience <= 0f)
            {
                CurrentPatience = 0f;
                if (!hasFiredDepletion)
                {
                    hasFiredDepletion = true;
                    OnPatienceDepleted?.Invoke();
                }
            }
        }

        public void PauseDecay()
        {
            isPaused = true;
        }

        public void StartDecay()
        {
            isPaused = false;
        }

        public void ResumeDecay()
        {
            isPaused = false;
        }

        /// <summary>
        /// Sets posture multiplier M_posture: 1.0 if Seated, 2.0 if Standing in aisle/queue (GDD Section 6).
        /// </summary>
        public void SetPosture(bool isSeated)
        {
            m_postureMultiplier = isSeated ? 1.0f : 2.0f;
        }

        /// <summary>
        /// Sets graffiti multiplier M_graffiti: 1.5 if exterior wall has uncleaned graffiti, 1.0 if clean (GDD Section 6 & 8).
        /// </summary>
        public void SetGraffitiPenalty(bool hasGraffiti)
        {
            m_graffitiMultiplier = hasGraffiti ? 1.5f : 1.0f;
        }

        /// <summary>
        /// Sets bouncer multiplier M_bouncer (GDD Section 6).
        /// </summary>
        public void SetBouncerMultiplier(float multiplier)
        {
            m_bouncerMultiplier = Mathf.Max(0.1f, multiplier);
        }

        /// <summary>
        /// Sets generic additional multiplier.
        /// </summary>
        public void SetDecayMultiplier(float multiplier)
        {
            m_customMultiplier = Mathf.Max(0f, multiplier);
        }

        /// <summary>
        /// Resets the patience value to the maximum (default) or a specified value and restarts the decay.
        /// </summary>
        public void ResetPatience(float? targetValue = null)
        {
            CurrentPatience = targetValue ?? maxPatience;
            hasFiredDepletion = false;
            m_LastEventProgress = -1f; // Force update next frame
            isPaused = false;
            OnPatienceChanged?.Invoke(new PatienceData(CurrentPatience, maxPatience));
        }

        /// <summary>
        /// Adds or subtracts patience (clamped between 0 and max).
        /// Useful for adding a bonus after a perfect minigame.
        /// </summary>
        public void ModifyPatience(float amount)
        {
            CurrentPatience = Mathf.Clamp(CurrentPatience + amount, 0f, maxPatience);
            if (CurrentPatience > 0f) hasFiredDepletion = false;
            float progress = CurrentPatience / maxPatience;
            if (Mathf.Abs(m_LastEventProgress - progress) >= DebounceThreshold / 100f)
            {
                m_LastEventProgress = progress;
                OnPatienceChanged?.Invoke(new PatienceData(CurrentPatience, maxPatience));
            }
        }

        public void SetMaxPatience(float newMaxPatience)
        {
            maxPatience = newMaxPatience;
            ResetPatience();
        }

        public void SetDecayRate(float newDecayRate)
        {
            baseDecayRate = newDecayRate;
        }
    }
}
