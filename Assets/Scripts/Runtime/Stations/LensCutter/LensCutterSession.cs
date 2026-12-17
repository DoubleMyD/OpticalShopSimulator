using System;
using Blocks.Gameplay.Core;
using OpticalShop.Adapters.Composition;
using OpticalShop.Application.UseCases.Stations;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Stations.Cutter;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using DomainCutterSession = OpticalShop.Domain.Stations.Cutter.LensCutterSession;

namespace Blocks.Gameplay.Stations.LensCutter
{
    public enum CutterExecutionStage
    {
        Idle = 0,
        Clamping = 1,
        Cutting = 2,
        Releasing = 3,
        Completed = 4,
        Shattered = 5,
        Cancelled = 6
    }

    /// <summary>
    /// Instance-scoped Lens Cutter runtime session wrapping <see cref="DomainCutterSession"/> and
    /// <see cref="ProcessLensCutProgressUseCase"/> per WF-001, WF-004, WF-006, and Master GDD §§7.2, 10, 20.4.
    /// </summary>
    public class LensCutterSession : MonoBehaviour, ISimulationTickable
    {
        public event Action<float, float> OnCuttingProgressUpdated; // (progress 0-1, stress 0-1)
        public event Action<bool> OnBrakingStateChanged;
        public event Action<CutterExecutionStage> OnStageChanged;
        public event Action OnLensShattered;
        public event Action<GlassesItemData> OnCuttingCompleted;
        public event Action OnSessionCancelled;

        private LensCutterConfig m_config;
        private DomainCutterSession m_domainSession;
        private ProcessLensCutProgressUseCase m_useCase;

        private string m_frameItemId;
        private string m_lensItemId;
        private float m_prescriptionValue;
        private bool m_isPerfectFit;
        private bool m_isSloppyFit;
        private string m_orderId;
        private string m_customerId;

        private GameEvent m_onSwitchToMinigameInputMap;
        private GameEvent m_onSwitchToPlayerInputMap;
        private GameEvent m_onSecondaryPressed;
        private GameEvent m_onSecondaryReleased;
        private GameEvent m_onCancelPressed;

        private CutterExecutionStage m_stage = CutterExecutionStage.Idle;
        private float m_clampElapsed;
        private float m_releaseElapsed;
        private bool m_isActive;
        private bool m_isBraking;
        private bool? m_isBrakingOverride;

        public DomainCutterSession DomainSession => m_domainSession;
        public CutterExecutionStage Stage => m_stage;
        public bool IsActive => m_isActive;
        public bool IsBraking => m_isBrakingOverride ?? m_isBraking;
        public bool HasStressBar => m_domainSession != null && m_domainSession.HasStressBar;
        public int MaterialTier => m_domainSession != null ? m_domainSession.MaterialTier : 1;
        public float NormalizedProgress => m_domainSession != null ? Mathf.Clamp01(m_domainSession.CutProgress) : 0f;
        public float NormalizedStress => m_domainSession != null ? Mathf.Clamp01(m_domainSession.CuttingStress / DomainCutterSession.IMMEDIATE_SHATTER_STRESS) : 0f;
        public float CurrentProgress => NormalizedProgress * 100f;
        public float CurrentStress => m_domainSession != null ? m_domainSession.CuttingStress : 0f;
        public float ClampDuration => m_domainSession != null ? m_domainSession.LoadUnloadDurationSeconds * 0.5f : 2.5f;
        public float ReleaseDuration => m_domainSession != null ? m_domainSession.LoadUnloadDurationSeconds * 0.5f : 2.5f;
        public float ClampProgressNormalized => ClampDuration > 0f ? Mathf.Clamp01(m_clampElapsed / ClampDuration) : 1f;
        public float ReleaseProgressNormalized => ReleaseDuration > 0f ? Mathf.Clamp01(m_releaseElapsed / ReleaseDuration) : 1f;

        public void Initialize(
            LensCutterConfig config,
            DomainCutterSession domainSession,
            ProcessLensCutProgressUseCase useCase,
            string frameItemId,
            string lensItemId,
            float prescriptionValue,
            bool isPerfectFit,
            bool isSloppyFit,
            string orderId,
            string customerId,
            GameEvent onSwitchToMinigameInputMap,
            GameEvent onSwitchToPlayerInputMap,
            GameEvent onSecondaryPressed,
            GameEvent onSecondaryReleased,
            GameEvent onCancelPressed)
        {
            m_config = config;
            m_domainSession = domainSession ?? throw new ArgumentNullException(nameof(domainSession));
            m_useCase = useCase ?? new ProcessLensCutProgressUseCase(GameCompositionRoot.Instance?.AudioPort);

            m_frameItemId = frameItemId;
            m_lensItemId = lensItemId;
            m_prescriptionValue = prescriptionValue;
            m_isPerfectFit = isPerfectFit;
            m_isSloppyFit = isSloppyFit;
            m_orderId = orderId;
            m_customerId = customerId;

            m_onSwitchToMinigameInputMap = onSwitchToMinigameInputMap;
            m_onSwitchToPlayerInputMap = onSwitchToPlayerInputMap;
            m_onSecondaryPressed = onSecondaryPressed;
            m_onSecondaryReleased = onSecondaryReleased;
            m_onCancelPressed = onCancelPressed;
        }

        public void StartSession()
        {
            if (m_isActive || m_domainSession == null) return;

            m_isActive = true;
            m_clampElapsed = 0f;
            m_releaseElapsed = 0f;
            m_isBraking = false;
            m_isBrakingOverride = null;

            m_onSecondaryPressed?.RegisterListener(HandleSecondaryPressed);
            m_onSecondaryReleased?.RegisterListener(HandleSecondaryReleased);
            m_onCancelPressed?.RegisterListener(CancelSession);
            m_onSwitchToMinigameInputMap?.Raise();

            if (ClampDuration > 0f)
            {
                SetStage(CutterExecutionStage.Clamping);
            }
            else
            {
                BeginCuttingStage();
            }

            OnCuttingProgressUpdated?.Invoke(NormalizedProgress, NormalizedStress);
        }

        public void SetBraking(bool isBraking)
        {
            m_isBrakingOverride = isBraking;
            SetBrakingInternal(isBraking);
        }

        public void ClearBrakingOverride()
        {
            m_isBrakingOverride = null;
        }

        private void Update()
        {
            if (!m_isActive) return;

            if (GameCompositionRoot.Instance != null && GameCompositionRoot.Instance.IsPaused)
                return;

            PollKeyboardBrake();
            Tick(Time.deltaTime);
        }

        private void PollKeyboardBrake()
        {
            if (m_isBrakingOverride.HasValue)
                return;

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                bool spaceHeld = kb.spaceKey.isPressed;
                if (spaceHeld != m_isBraking)
                {
                    SetBrakingInternal(spaceHeld);
                }
            }
#endif
        }

        public void Tick(float deltaTime)
        {
            if (!m_isActive || m_domainSession == null || deltaTime <= 0f)
                return;

            float remainingDt = deltaTime;

            if (m_stage == CutterExecutionStage.Clamping)
            {
                float clampDur = ClampDuration;
                float needed = Math.Max(0f, clampDur - m_clampElapsed);
                float consumed = Math.Min(remainingDt, needed);
                m_clampElapsed += consumed;
                remainingDt -= consumed;

                if (m_clampElapsed >= clampDur - 1e-5f)
                {
                    BeginCuttingStage();
                    if (!m_isActive)
                        return;
                }
            }

            if (m_stage == CutterExecutionStage.Cutting && remainingDt > 0f)
            {
                bool effectiveBrake = IsBraking;
                float progressSpeedMult = m_domainSession.SpeedMultiplier
                    * (effectiveBrake && m_domainSession.HasStressBar ? DomainCutterSession.BRAKE_PROGRESS_MULTIPLIER : 1.0f);
                float estimatedDtToComplete = Math.Max(
                    0f,
                    (1.0f - m_domainSession.CutProgress) * m_domainSession.NominalCutDuration / Math.Max(1e-4f, progressSpeedMult));

                m_useCase.Tick(m_domainSession, remainingDt, effectiveBrake);
                OnCuttingProgressUpdated?.Invoke(NormalizedProgress, NormalizedStress);

                if (m_domainSession.IsShattered)
                {
                    TriggerShatter();
                    return;
                }

                if (m_domainSession.IsCutComplete)
                {
                    remainingDt = Math.Max(0f, remainingDt - estimatedDtToComplete);
                    m_releaseElapsed = 0f;
                    if (ReleaseDuration > 0f)
                    {
                        SetStage(CutterExecutionStage.Releasing);
                    }
                    else
                    {
                        CompleteCuttingSuccess();
                        return;
                    }
                }
                else
                {
                    remainingDt = 0f;
                }
            }

            if (m_stage == CutterExecutionStage.Releasing)
            {
                float releaseDur = ReleaseDuration;
                float needed = Math.Max(0f, releaseDur - m_releaseElapsed);
                float consumed = Math.Min(remainingDt, needed);
                m_releaseElapsed += consumed;

                if (m_releaseElapsed >= releaseDur - 1e-5f)
                {
                    CompleteCuttingSuccess();
                }
            }
        }

        private void BeginCuttingStage()
        {
            SetStage(CutterExecutionStage.Cutting);
            var startResult = m_useCase.StartCut(m_domainSession);
            if (startResult.IsFailure)
            {
                if (m_domainSession.IsShattered)
                {
                    TriggerShatter();
                }
                else
                {
                    CancelSession();
                }
            }
        }

        private void SetStage(CutterExecutionStage newStage)
        {
            if (m_stage == newStage) return;
            m_stage = newStage;
            OnStageChanged?.Invoke(newStage);
        }

        private void HandleSecondaryPressed() => SetBrakingInternal(true);
        private void HandleSecondaryReleased() => SetBrakingInternal(false);

        private void SetBrakingInternal(bool braking)
        {
            if (m_isBraking == braking) return;
            m_isBraking = braking;
            OnBrakingStateChanged?.Invoke(braking);
        }

        private void TriggerShatter()
        {
            m_isActive = false;
            m_useCase?.StopCutterAudio();
            SetStage(CutterExecutionStage.Shattered);
            Debug.LogWarning($"[LensCutterSession] Lens shattered at {CurrentStress:F1}% stress (shatter count={m_domainSession?.ShatterCount ?? 1}).");

            OnLensShattered?.Invoke();
            EndSession();
        }

        private void CompleteCuttingSuccess()
        {
            m_isActive = false;
            m_useCase?.StopCutterAudio();
            SetStage(CutterExecutionStage.Completed);

            var gcr = GameCompositionRoot.Instance;
            var pricing = gcr?.PricingRepository?.GetPricingMatrix();
            float framePrice = pricing != null ? (float)pricing.GetPrice(m_frameItemId) : 45f;
            float lensPrice = pricing != null ? (float)pricing.GetPrice(m_lensItemId) : 30f;
            float baseRetailPrice = framePrice + lensPrice;

            var glassesData = new GlassesItemData(
                m_frameItemId,
                m_lensItemId,
                m_prescriptionValue,
                m_isPerfectFit,
                baseRetailPrice,
                m_isSloppyFit,
                m_orderId,
                m_customerId);

            OnCuttingCompleted?.Invoke(glassesData);
            EndSession();
        }

        public void CancelSession()
        {
            if (!m_isActive) return;
            m_isActive = false;
            m_useCase?.StopCutterAudio();
            SetStage(CutterExecutionStage.Cancelled);

            OnSessionCancelled?.Invoke();
            EndSession();
        }

        private void EndSession()
        {
            m_onSecondaryPressed?.UnregisterListener(HandleSecondaryPressed);
            m_onSecondaryReleased?.UnregisterListener(HandleSecondaryReleased);
            m_onCancelPressed?.UnregisterListener(CancelSession);
            m_onSwitchToPlayerInputMap?.Raise();

            if (Application.isPlaying)
                Destroy(gameObject);
            else
                DestroyImmediate(gameObject);
        }

        private void OnDestroy()
        {
            m_onSecondaryPressed?.UnregisterListener(HandleSecondaryPressed);
            m_onSecondaryReleased?.UnregisterListener(HandleSecondaryReleased);
            m_onCancelPressed?.UnregisterListener(CancelSession);
        }
    }
}

