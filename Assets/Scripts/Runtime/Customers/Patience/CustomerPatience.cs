using OpticalShop.Adapters.Composition;
using OpticalShop.Domain.Customers;
using UnityEngine;
using UnityEngine.Events;
using DomainCustomer = OpticalShop.Domain.Customers.Customer;
using DomainCustomerPatience = OpticalShop.Domain.Customers.CustomerPatience;

namespace Blocks.Gameplay.Customers
{
    /// <summary>
    /// Scene patience component synchronized with OpticalShop.Domain.Customers.CustomerPatience
    /// per Master GDD §§6 &amp; 8:
    /// - 100 units max patience
    /// - Standing: archetype base rate (1.4 / 2.0 / 2.8 u/s); Seated: 1.0 u/s
    /// - Multiplicative stack: Graffiti 1.25x, Blocked lanes 1.20x, Closing grace 2.00x
    /// - Cutter interaction freeze (0 u/s) overrides ONLY WaitingForGlassesState
    /// - Checkout register stops patience decay (0 u/s)
    /// </summary>
    public class CustomerPatience : MonoBehaviour, ICustomerPatience
    {
        [Header("Patience Settings (GDD Section 6)")]
        [Tooltip("Base customer patience pool (100 units per GDD Section 6).")]
        [SerializeField] private float maxPatience = DomainCustomerPatience.MAX_PATIENCE;

        [Tooltip("Archetype base decay rate (1.4 / 2.0 / 2.8 units/sec per GDD Section 6).")]
        [SerializeField] private float baseDecayRate = PatienceDecayCalculator.DefaultBaseDecayRate;

        [System.Serializable]
        public struct PatienceData
        {
            public float current;
            public float max;
            public float progress => max > 0f ? Mathf.Clamp01(current / max) : 0f;

            public PatienceData(float current, float max) : this()
            {
                this.current = current;
                this.max = max;
            }
        }

        [Header("Events")]
        [SerializeField] private UnityEvent onPatienceDepleted = new UnityEvent();
        public UnityEvent OnPatienceDepleted => onPatienceDepleted;
        public event System.Action<PatienceData> OnPatienceChanged;

        private DomainCustomer m_domainCustomer;
        private float m_standalonePatience;
        private bool m_isSeated;
        private bool m_hasGraffiti;
        private bool m_hasBlockedLanes;
        private bool m_closingAccelerated;
        private bool m_isFrozen;
        private bool m_isStandalonePaused;
        private float m_lastEventProgress = -1f;
        private const float DebounceThreshold = 0.5f;
        private bool m_hasFiredDepletion;

        public DomainCustomer BoundDomainCustomer => m_domainCustomer;

        public float CurrentPatience => m_domainCustomer != null
            ? m_domainCustomer.Patience.CurrentPatience
            : m_standalonePatience;

        public float MaxPatience => m_domainCustomer != null
            ? DomainCustomerPatience.MAX_PATIENCE
            : maxPatience;

        public bool IsDepleted => m_domainCustomer != null
            ? m_domainCustomer.Patience.IsDepleted
            : m_standalonePatience <= 0f;

        public bool IsPaused
        {
            get
            {
                if (m_domainCustomer != null)
                {
                    return m_domainCustomer.Patience.IsFrozen
                        || m_domainCustomer.CurrentState == CustomerStateId.AtCheckoutRegister
                        || m_domainCustomer.IsFinished;
                }

                return m_isStandalonePaused || m_isFrozen;
            }
        }

        public float EffectiveDecayRate
        {
            get
            {
                bool hasGraffiti = ResolveGraffitiState();
                bool isClosingGrace = ResolveClosingGraceState();

                if (m_domainCustomer != null)
                {
                    if (m_domainCustomer.IsFinished || m_domainCustomer.CurrentState == CustomerStateId.AtCheckoutRegister)
                        return 0f;

                    return m_domainCustomer.Patience.CalculateEffectiveDecayRate(
                        hasGraffiti,
                        m_hasBlockedLanes,
                        isClosingGrace);
                }

                if (m_isStandalonePaused)
                    return 0f;

                return PatienceDecayCalculator.CalculateDecayRate(
                    baseDecayRate,
                    m_isSeated,
                    hasGraffiti,
                    m_hasBlockedLanes,
                    isClosingGrace,
                    m_isFrozen);
            }
        }

        private void Awake()
        {
            m_standalonePatience = maxPatience;
            m_hasFiredDepletion = false;
            m_lastEventProgress = -1f;
        }

        private void Update()
        {
            var gcr = GameCompositionRoot.Instance;
            if (gcr != null && gcr.IsPaused)
                return;

            if (m_domainCustomer != null)
            {
                // Domain TickCustomerPatienceUseCase in GameCompositionRoot is the single time authority.
                SyncFromDomain();
                return;
            }

            Tick(Time.deltaTime);
        }

        /// <summary>
        /// Binds this component to the authoritative Domain Customer aggregate.
        /// </summary>
        public void BindDomainCustomer(DomainCustomer domainCustomer)
        {
            m_domainCustomer = domainCustomer;
            m_hasFiredDepletion = false;
            m_lastEventProgress = -1f;
            m_isFrozen = false;
            m_isStandalonePaused = false;

            if (m_domainCustomer != null)
            {
                maxPatience = DomainCustomerPatience.MAX_PATIENCE;
                baseDecayRate = m_domainCustomer.Archetype.BasePatienceDecayRate;
                m_isSeated = m_domainCustomer.Patience.IsSeated;
                m_isFrozen = m_domainCustomer.Patience.IsFrozen;
            }

            SyncFromDomain();
        }

        public void UnbindDomainCustomer()
        {
            m_domainCustomer = null;
            m_hasFiredDepletion = false;
            m_lastEventProgress = -1f;
            m_isFrozen = false;
            m_isStandalonePaused = false;
        }

        /// <summary>
        /// Explicit simulation tick used when running standalone without a bound DomainCustomer.
        /// </summary>
        public void Tick(float deltaTime)
        {
            if (m_domainCustomer != null)
            {
                SyncFromDomain();
                return;
            }

            if (m_isStandalonePaused || m_isFrozen || IsDepleted || deltaTime <= 0f)
                return;

            m_standalonePatience = Mathf.Max(0f, m_standalonePatience - (EffectiveDecayRate * deltaTime));
            EmitPatienceChangedIfNeeded(m_standalonePatience, maxPatience);

            if (m_standalonePatience <= 0f && !m_hasFiredDepletion)
            {
                m_hasFiredDepletion = true;
                OnPatienceDepleted?.Invoke();
            }
        }

        public void SyncFromDomain()
        {
            if (m_domainCustomer == null)
                return;

            float current = m_domainCustomer.Patience.CurrentPatience;
            float max = DomainCustomerPatience.MAX_PATIENCE;
            EmitPatienceChangedIfNeeded(current, max);

            if (m_domainCustomer.Patience.IsDepleted && !m_hasFiredDepletion)
            {
                m_hasFiredDepletion = true;
                OnPatienceDepleted?.Invoke();
            }
            else if (!m_domainCustomer.Patience.IsDepleted)
            {
                m_hasFiredDepletion = false;
            }
        }

        public void PauseDecay()
        {
            if (m_domainCustomer != null)
            {
                if (m_domainCustomer.CurrentState == CustomerStateId.WaitingForGlasses)
                {
                    m_domainCustomer.Patience.SetFrozen(true);
                    m_isFrozen = true;
                }
                return;
            }

            m_isStandalonePaused = true;
        }

        public void StartDecay()
        {
            ResumeDecay();
        }

        public void ResumeDecay()
        {
            if (m_domainCustomer != null)
            {
                if (m_domainCustomer.CurrentState != CustomerStateId.WaitingForGlasses
                    || !(GameCompositionRoot.Instance != null && GameCompositionRoot.Instance.IsLensCutterOperating))
                {
                    m_domainCustomer.Patience.SetFrozen(false);
                    m_isFrozen = false;
                }
                return;
            }

            m_isStandalonePaused = false;
        }

        public void SetPosture(bool isSeated)
        {
            m_isSeated = isSeated;
            m_domainCustomer?.Patience.SetSeated(isSeated);
        }

        public void SetGraffitiPenalty(bool hasGraffiti)
        {
            m_hasGraffiti = hasGraffiti;
        }

        public void SetBlockedLanesPenalty(bool hasBlockedLanes)
        {
            m_hasBlockedLanes = hasBlockedLanes;
        }

        public void SetFrozen(bool isFrozen)
        {
            if (m_domainCustomer != null)
            {
                bool allowFreeze = isFrozen && m_domainCustomer.CurrentState == CustomerStateId.WaitingForGlasses;
                m_domainCustomer.Patience.SetFrozen(allowFreeze);
                m_isFrozen = allowFreeze;
                return;
            }

            m_isFrozen = isFrozen;
        }

        public void SetClosingAccelerated(bool isAccelerated)
        {
            m_closingAccelerated = isAccelerated;
        }

        public void SetBouncerMultiplier(float multiplier)
        {
            // Retained for ICustomerPatience source compatibility; Promoter affects spawn count, not patience.
        }

        public void SetDecayMultiplier(float multiplier)
        {
            // Retained for ICustomerPatience source compatibility; GDD §6 uses fixed 1.25x/1.20x/2.00x modifiers.
        }

        public void ResetPatience(float? targetValue = null)
        {
            if (m_domainCustomer != null)
            {
                if (targetValue.HasValue)
                {
                    float delta = targetValue.Value - m_domainCustomer.Patience.CurrentPatience;
                    if (delta > 0f)
                        m_domainCustomer.Patience.AddPatience(delta);
                    else if (delta < 0f)
                        m_domainCustomer.Patience.SubtractPatience(-delta);
                }

                m_hasFiredDepletion = m_domainCustomer.Patience.IsDepleted;
                m_lastEventProgress = -1f;
                SyncFromDomain();
                return;
            }

            m_standalonePatience = targetValue.HasValue
                ? Mathf.Clamp(targetValue.Value, 0f, maxPatience)
                : maxPatience;
            m_hasFiredDepletion = m_standalonePatience <= 0f;
            m_lastEventProgress = -1f;
            m_isStandalonePaused = false;
            m_isFrozen = false;
            EmitPatienceChangedIfNeeded(m_standalonePatience, maxPatience, force: true);
        }

        public void ModifyPatience(float amount)
        {
            if (m_domainCustomer != null)
            {
                // Domain use cases (EvaluateCustomerPriceUseCase) already mutate DomainCustomer.Patience;
                // only synchronize visuals without double-applying +/-15 patience units.
                SyncFromDomain();
                return;
            }

            m_standalonePatience = Mathf.Clamp(m_standalonePatience + amount, 0f, maxPatience);
            if (m_standalonePatience > 0f) m_hasFiredDepletion = false;
            EmitPatienceChangedIfNeeded(m_standalonePatience, maxPatience);
        }

        public void SetMaxPatience(float newMaxPatience)
        {
            maxPatience = Mathf.Max(1f, newMaxPatience);
            if (m_domainCustomer != null)
            {
                SyncFromDomain();
                return;
            }

            ResetPatience();
        }

        public void SetDecayRate(float newDecayRate)
        {
            baseDecayRate = Mathf.Max(0.1f, newDecayRate);
        }

        private bool ResolveGraffitiState()
        {
            if (m_hasGraffiti)
                return true;

            var gcr = GameCompositionRoot.Instance;
            return gcr?.RivalRepository?.GetRivalShop()?.Attacks?.HasGraffiti ?? false;
        }

        private bool ResolveClosingGraceState()
        {
            if (m_closingAccelerated)
                return true;

            var gcr = GameCompositionRoot.Instance;
            return gcr?.DayCycleRepository?.GetDayCycle()?.IsGraceWindowActive ?? false;
        }

        private void EmitPatienceChangedIfNeeded(float current, float max, bool force = false)
        {
            float progress = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            if (force || Mathf.Abs(m_lastEventProgress - progress) >= DebounceThreshold / 100f)
            {
                m_lastEventProgress = progress;
                OnPatienceChanged?.Invoke(new PatienceData(current, max));
            }
        }
    }
}
