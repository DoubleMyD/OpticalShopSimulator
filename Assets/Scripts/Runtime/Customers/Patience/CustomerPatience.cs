using UnityEngine;
using UnityEngine.Events;

namespace Blocks.Gameplay.Customers
{
    /// <summary>
    /// Manages the patience value of a customer entirely independently of the FSM.
    /// Fires an event when patience runs out.
    /// </summary>
    public class CustomerPatience : MonoBehaviour
    {
        [Header("Patience Settings")]
        [SerializeField] private float maxPatience = 100f;
        [SerializeField] private float baseDecayRate = 5f; // Amount lost per second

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
        public float MaxPatience => maxPatience; // Public read-only access for UI

        private bool isPaused = false;
        private float currentMultiplier = 1f;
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

            CurrentPatience -= (baseDecayRate * currentMultiplier) * Time.deltaTime;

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

        public void SetDecayMultiplier(float multiplier)
        {
            currentMultiplier = multiplier;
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
            ResetPatience(); // Reset current patience using the updated max value
        }

        public void SetDecayRate(float newDecayRate)
        {
            baseDecayRate = newDecayRate;
        }
    }
}
