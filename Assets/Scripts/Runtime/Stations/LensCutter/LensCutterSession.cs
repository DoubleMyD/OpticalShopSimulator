using System;
using Blocks.Gameplay.Core;
using OpticalShop.Adapters.Composition;
using UnityEngine;

namespace Blocks.Gameplay.Stations.LensCutter
{
    /// <summary>
    /// Active minigame controller executing the real-time thermal stress and cutting mechanics
    /// for the Optical Lab Lens Cutter Machine (GDD Section 7 & Decision D4).
    /// 
    /// MATHEMATICAL MODEL (GDD Section 7):
    /// - Mechanical Stress differential: dS/dt = R_cut * C_material - K_cooling
    /// - Normal cut rate: R_cut = 15.0%/sec
    /// - Damped cut rate (holding [Space]): R_cut = 5.0%/sec
    /// - Material multiplier C_material: Plastic = 1.0, Metal = 1.4, Acetate = 2.2
    /// - Machine cooling K_cooling: Tier 1 = 8.0%/sec, Tier 2 = 14.0%/sec
    /// - Shatter probability: P_shatter = (S(t) - 75) / 100 per sec when S(t) > 75%
    /// </summary>
    public class LensCutterSession : MonoBehaviour
    {
        public static LensCutterSession Active { get; private set; }

        // Static events for UI gauges, machine audio, sparks/particle effects, and station lifecycle
        public static event Action<float, float> OnCuttingProgressUpdated; // (progress 0-1, stress 0-1)
        public static event Action<bool> OnDampingStateChanged;           // true when holding Space
        public static event Action OnLensShattered;
        public static event Action<GlassesItemData> OnCuttingCompleted;
        public static event Action OnSessionCancelled;

        private LensCutterConfig m_config;
        private string m_frameItemId;
        private string m_lensItemId;
        private float m_prescriptionValue;
        private bool m_isPerfectFit;
        private int m_machineTier;

        private GameEvent m_onSwitchToMinigameInputMap;
        private GameEvent m_onSwitchToPlayerInputMap;
        private GameEvent m_onSecondaryPressed;
        private GameEvent m_onSecondaryReleased;
        private GameEvent m_onCancelPressed;

        private float m_currentProgress; // 0.0 to 100.0%
        private float m_currentStress;   // 0.0 to 100.0%
        private bool m_isActive;
        private bool m_isDamping;
        private float m_materialMultiplier;
        private float m_coolingRate;

        public float CurrentProgress => m_currentProgress;
        public float CurrentStress => m_currentStress;
        public bool IsDamping => m_isDamping;
        public bool IsActive => m_isActive;

        /// <summary>
        /// Initializes the session parameters with raw material IDs, prescription data, and machine tier.
        /// </summary>
        public void Initialize(
            LensCutterConfig config,
            string frameItemId,
            string lensItemId,
            float prescriptionValue,
            bool isPerfectFit,
            int machineTier,
            GameEvent onSwitchToMinigameInputMap,
            GameEvent onSwitchToPlayerInputMap,
            GameEvent onSecondaryPressed,
            GameEvent onSecondaryReleased,
            GameEvent onCancelPressed)
        {
            m_config = config;
            m_frameItemId = frameItemId;
            m_lensItemId = lensItemId;
            m_prescriptionValue = prescriptionValue;
            m_isPerfectFit = isPerfectFit;
            m_machineTier = machineTier;

            m_onSwitchToMinigameInputMap = onSwitchToMinigameInputMap;
            m_onSwitchToPlayerInputMap = onSwitchToPlayerInputMap;
            m_onSecondaryPressed = onSecondaryPressed;
            m_onSecondaryReleased = onSecondaryReleased;
            m_onCancelPressed = onCancelPressed;

            m_materialMultiplier = m_config != null
                ? m_config.GetMaterialMultiplier(frameItemId, lensItemId)
                : 1.0f;

            m_coolingRate = m_config != null
                ? m_config.GetCoolingRate(machineTier)
                : 8.0f;
        }

        /// <summary>
        /// Starts the cutting minigame.
        /// </summary>
        public void StartSession()
        {
            if (m_isActive) return;

            Active = this;
            m_currentProgress = 0f;
            m_currentStress = 0f;
            m_isActive = true;

            m_onSecondaryPressed?.RegisterListener(HandleSecondaryPressed);
            m_onSecondaryReleased?.RegisterListener(HandleSecondaryReleased);
            m_onCancelPressed?.RegisterListener(CancelSession);
            m_onSwitchToMinigameInputMap?.Raise();

            Debug.Log($"[LensCutterSession] Started cutting for '{m_frameItemId}' + '{m_lensItemId}'. C_material={m_materialMultiplier}, K_cooling={m_coolingRate}");
            OnCuttingProgressUpdated?.Invoke(0f, 0f);
        }

        private void Update()
        {
            if (!m_isActive) return;

            float rCut = m_isDamping ? m_config.dampedCuttingRate : m_config.normalCuttingRate;

            // 1. Advance cutting progress (0 to 100%)
            m_currentProgress += rCut * Time.deltaTime;

            // 2. Compute mechanical stress differential: dS/dt = R_cut * C_material - K_cooling
            float stressDelta = (rCut * m_materialMultiplier) - m_coolingRate;
            m_currentStress = Mathf.Clamp(m_currentStress + (stressDelta * Time.deltaTime), 0f, m_config.maxStress);

            // Notify UI overlay of current normalized values
            OnCuttingProgressUpdated?.Invoke(m_currentProgress / 100f, m_currentStress / m_config.maxStress);

            // 3. Evaluate shatter probability if stress exceeds 75% threshold
            if (m_currentStress > m_config.shatterStressThreshold)
            {
                float pShatterPerSec = m_config.CalculateShatterProbabilityPerSecond(m_currentStress);
                // Continuous time probability approximation: P(dt) = 1 - (1 - P_sec)^dt
                float frameShatterChance = 1f - Mathf.Pow(1f - pShatterPerSec, Time.deltaTime);
                //Debug.LogError($"[LensCutterSession] Stress is {m_currentStress:F1}%, Shatter Chance: {pShatterPerSec:F2}");
                if (UnityEngine.Random.value < frameShatterChance)
                {
                    //Debug.LogError($"[LensCutterSession] LENS SHATTERED! Stress was {m_currentStress:F1}%. Raw lens material lost.");
                    TriggerShatter();
                    return;
                }
            }

            // 4. Check for successful completion
            if (m_currentProgress >= 100f)
            {
                CompleteCuttingSuccess();
            }
        }

        private void HandleSecondaryPressed()
        {
            if (!m_isDamping)
            {
                m_isDamping = true;
                OnDampingStateChanged?.Invoke(true);
            }
        }

        private void HandleSecondaryReleased()
        {
            if (m_isDamping)
            {
                m_isDamping = false;
                OnDampingStateChanged?.Invoke(false);
            }
        }

        /// <summary>
        /// Handles lens shatter event when mechanical stress runs too hot (>75%).
        /// Destroys raw lens material and terminates the session.
        /// </summary>
        private void TriggerShatter()
        {
            m_isActive = false;
            Debug.LogWarning($"[LensCutterSession] LENS SHATTERED! Stress was {m_currentStress:F1}%. Raw lens material lost.");

            OnLensShattered?.Invoke();
            EndSession();
        }

        /// <summary>
        /// Successfully finishes the cut and constructs the finished GlassesItemData.
        /// </summary>
        private void CompleteCuttingSuccess()
        {
            m_isActive = false;

            // 09: price via clean PricingMatrix through GCR (legacy GetSalePrice dead)
            var pricing = GameCompositionRoot.Instance?.PricingRepository?.GetPricingMatrix();
            float framePrice = pricing != null ? (float)pricing.GetPrice(m_frameItemId) : 45f;
            float lensPrice = pricing != null ? (float)pricing.GetPrice(m_lensItemId) : 30f;
            float multiplier = m_isPerfectFit ? 1.5f : 1.0f;
            float finalRetailPrice = (framePrice + lensPrice) * multiplier;

            var glassesData = new GlassesItemData(
                m_frameItemId,
                m_lensItemId,
                m_prescriptionValue,
                m_isPerfectFit,
                finalRetailPrice
            );

            Debug.Log($"[LensCutterSession] Cutting completed successfully! Created: {glassesData.GetDisplayName()}");
            OnCuttingCompleted?.Invoke(glassesData);
            EndSession();
        }

        /// <summary>
        /// Cancels the session without destroying materials.
        /// </summary>
        public void CancelSession()
        {
            if (!m_isActive) return;
            m_isActive = false;

            Debug.Log("[LensCutterSession] Cutting cancelled by player.");
            OnSessionCancelled?.Invoke();
            EndSession();
        }

        private void EndSession()
        {
            m_onSecondaryPressed?.UnregisterListener(HandleSecondaryPressed);
            m_onSecondaryReleased?.UnregisterListener(HandleSecondaryReleased);
            m_onCancelPressed?.UnregisterListener(CancelSession);
            m_onSwitchToPlayerInputMap?.Raise();

            if (Active == this) Active = null;
            Destroy(gameObject);
        }
    }
}
