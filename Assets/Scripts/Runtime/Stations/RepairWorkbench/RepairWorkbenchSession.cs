using System;
using OpticalShop.Adapters.Composition;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UI;
using OpticalShop.Application.UseCases.Stations;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Stations;
using OpticalShop.Domain.Stations.Repair;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using DomainCustomer = OpticalShop.Domain.Customers.Customer;
using DomainRepairSession = OpticalShop.Domain.Stations.Repair.RepairBenchSession;
using DomainRepairTaskType = OpticalShop.Domain.Stations.Repair.RepairTaskType;

namespace Blocks.Gameplay.Stations.RepairWorkbench
{
    public readonly struct BrokenArmCaddyOption
    {
        public readonly int Index;
        public readonly TempleArmSide Side;
        public readonly TempleArmColor Color;
        public readonly string DisplayLabel;

        public BrokenArmCaddyOption(int index, TempleArmSide side, TempleArmColor color, string displayLabel)
        {
            Index = index;
            Side = side;
            Color = color;
            DisplayLabel = displayLabel;
        }
    }

    /// <summary>
    /// Instance-scoped presentation/input session wrapper delegating Repair Bench rules
    /// to <see cref="DomainRepairSession"/> and <see cref="ExecuteRepairMinigameUseCase"/>
    /// (Master GDD §§3, 7.3, 15, 17 D4, 20.5).
    /// </summary>
    public class RepairWorkbenchSession : MonoBehaviour
    {
        public event Action<DomainRepairTaskType, int, bool> OnRepairStarted;
        public event Action<float, float, float, float, float> OnScrewProgressUpdated;
        public event Action<float, float, float, int> OnNeedlePositionUpdated;
        public event Action<BrokenArmCaddyOption[], TempleArmSide, TempleArmColor, int> OnBrokenArmInitialized;
        public event Action<int> OnBrokenArmSelectionChanged;
        public event Action<int> OnFirstStrikeSlip;
        public event Action<int> OnBentFramePassCompleted;
        public event Action<DomainRepairSession, MinigameOutcome> OnRepairFinished;
        public event Action OnSessionCancelled;

        private RepairWorkbenchConfig m_config;
        private ExecuteRepairMinigameUseCase m_repairUseCase;
        private IAudioPort m_audioPort;
        private DomainCustomer m_domainCustomer;
        private IDayCycleRepository m_dayCycleRepository;

        private bool m_isActive;
        private bool m_isHoldingScrew;
        private bool m_isScrewdriverAudioPlaying;
        private BrokenArmCaddyOption[] m_armCaddyOptions = Array.Empty<BrokenArmCaddyOption>();
        private int m_selectedArmIndex = -1;
        private int m_startedFrame = -1;
        private bool m_awaitingInteractKeyRelease;

        public DomainRepairSession DomainSession { get; private set; }
        public DomainRepairTaskType TaskType => DomainSession != null ? DomainSession.TaskType : DomainRepairTaskType.LooseScrew;
        public bool IsActive => m_isActive && DomainSession != null && DomainSession.IsActive;
        public bool HasRepairBenchT2 => DomainSession != null && DomainSession.HasRepairBenchT2;
        public float TorqueProgress => DomainSession != null ? DomainSession.TorqueProgress : 0f;
        public float NeedleAngleDegrees => DomainSession != null ? DomainSession.CurrentNeedleAngleDegrees : 0f;
        public int CurrentBentFramePass => DomainSession != null ? DomainSession.CurrentBentFramePass : 1;
        public int AttemptsRemaining => DomainSession != null ? DomainSession.AttemptsRemaining : DomainRepairSession.MAX_ATTEMPTS;
        public BrokenArmCaddyOption[] ArmCaddyOptions => m_armCaddyOptions;
        public int SelectedArmIndex => m_selectedArmIndex;
        public TempleArmSide RequiredArmSide => DomainSession != null ? DomainSession.RequiredArmSide : TempleArmSide.Left;
        public TempleArmColor RequiredArmColor => DomainSession != null ? DomainSession.RequiredArmColor : TempleArmColor.Black;

        public void Initialize(
            DomainRepairTaskType taskType,
            RepairWorkbenchConfig config,
            bool hasRepairBenchT2,
            ExecuteRepairMinigameUseCase repairUseCase,
            IAudioPort audioPort,
            IRandomProvider randomProvider,
            DomainCustomer domainCustomer = null,
            bool includeUltrasonicDeepClean = true,
            TempleArmSide? forcedArmSide = null,
            TempleArmColor? forcedArmColor = null,
            IDayCycleRepository dayCycleRepository = null)
        {
            m_config = config;
            m_repairUseCase = repairUseCase;
            m_audioPort = audioPort;
            m_domainCustomer = domainCustomer;
            m_dayCycleRepository = dayCycleRepository;

            DomainSession = new DomainRepairSession(
                taskType,
                hasRepairBenchT2,
                randomProvider ?? new DefaultRandomProvider(),
                forcedArmSide,
                forcedArmColor,
                includeUltrasonicDeepClean);

            m_isHoldingScrew = false;
            m_isScrewdriverAudioPlaying = false;
            m_selectedArmIndex = -1;
            BuildBrokenArmCaddy();
        }

        public void StartSession()
        {
            if (m_isActive || DomainSession == null)
                return;

            m_isActive = true;
            m_startedFrame = Time.frameCount;
#if ENABLE_INPUT_SYSTEM
            m_awaitingInteractKeyRelease = Keyboard.current != null && Keyboard.current.eKey.isPressed;
#else
            m_awaitingInteractKeyRelease = false;
#endif
            OnRepairStarted?.Invoke(DomainSession.TaskType, DomainSession.AttemptsRemaining, DomainSession.HasRepairBenchT2);
            BroadcastInitialTaskState();
        }

        public void Tick(float deltaTime, bool? isHoldingScrewOverride = null)
        {
            if (!IsActive || deltaTime <= 0f)
                return;

            if (DomainSession.TaskType == DomainRepairTaskType.LooseScrew)
            {
                bool holding = isHoldingScrewOverride ?? m_isHoldingScrew;
                DomainSession.Tick(deltaTime, holding);
                BroadcastScrewProgress();

                // Auto-trigger strike if player holds past 100% torque (over-torque > 85%)
                if (holding && DomainSession.TorqueProgress >= 1.0f - 0.0001f)
                {
                    m_isHoldingScrew = false;
                    StopScrewdriverAudio();
                    SubmitLooseScrewTorque(DomainSession.TorqueProgress);
                }
            }
            else if (DomainSession.TaskType == DomainRepairTaskType.BentFrame)
            {
                DomainSession.Tick(deltaTime);
                BroadcastNeedlePosition();
            }
        }

        private void Update()
        {
            if (!IsActive)
                return;

            if (GameCompositionRoot.Instance != null && GameCompositionRoot.Instance.IsPaused)
                return;

            HandleLiveInput();
            Tick(Time.deltaTime);
        }

        private void HandleLiveInput()
        {
#if ENABLE_INPUT_SYSTEM
            if (Time.frameCount == m_startedFrame)
                return;

            var kb = Keyboard.current;
            var mouse = Mouse.current;

            if ((mouse != null && mouse.rightButton.wasPressedThisFrame)
                || (kb != null && kb.qKey.wasPressedThisFrame))
            {
                CancelSession();
                return;
            }

            if (kb == null)
                return;

            bool interactKeyBlocked = false;
            if (m_awaitingInteractKeyRelease)
            {
                if (!kb.eKey.isPressed)
                    m_awaitingInteractKeyRelease = false;
                else
                    interactKeyBlocked = true;
            }

            switch (DomainSession.TaskType)
            {
                case DomainRepairTaskType.LooseScrew:
                    if (!interactKeyBlocked)
                    {
                        if (kb.eKey.wasPressedThisFrame)
                            SetHoldingScrew(true);
                        else if (kb.eKey.wasReleasedThisFrame && m_isHoldingScrew)
                            ReleaseLooseScrew();
                    }
                    break;

                case DomainRepairTaskType.BentFrame:
                    if (kb.spaceKey.wasPressedThisFrame)
                        TriggerBentFrameAlignment();
                    break;

                case DomainRepairTaskType.BrokenArm:
                    for (int i = 0; i < m_armCaddyOptions.Length && i < 6; i++)
                    {
                        if (WasNumberKeyPressed(kb, i + 1))
                        {
                            SelectCaddyArm(i);
                            break;
                        }
                    }

                    if (!interactKeyBlocked && kb.eKey.wasPressedThisFrame && m_selectedArmIndex >= 0)
                        PinSelectedArm();
                    break;
            }
#endif
        }

#if ENABLE_INPUT_SYSTEM
        private static bool WasNumberKeyPressed(Keyboard kb, int digit1To6) => digit1To6 switch
        {
            1 => kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame,
            2 => kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame,
            3 => kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame,
            4 => kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame,
            5 => kb.digit5Key.wasPressedThisFrame || kb.numpad5Key.wasPressedThisFrame,
            6 => kb.digit6Key.wasPressedThisFrame || kb.numpad6Key.wasPressedThisFrame,
            _ => false
        };
#endif

        public void SetHoldingScrew(bool isHolding)
        {
            if (!IsActive || DomainSession.TaskType != DomainRepairTaskType.LooseScrew)
                return;

            m_isHoldingScrew = isHolding;
            if (isHolding)
            {
                if (!m_isScrewdriverAudioPlaying)
                {
                    m_audioPort?.PlayCue(SoundCueId.RepairScrewDriver);
                    m_isScrewdriverAudioPlaying = true;
                }
            }
            else
            {
                StopScrewdriverAudio();
            }
        }

        public MinigameOutcome ReleaseLooseScrew()
        {
            if (!IsActive || DomainSession.TaskType != DomainRepairTaskType.LooseScrew)
                return MinigameOutcome.Failure("No active Loose Screw session.", 0);

            m_isHoldingScrew = false;
            StopScrewdriverAudio();
            return SubmitLooseScrewTorque(DomainSession.TorqueProgress);
        }

        public MinigameOutcome SubmitLooseScrewTorque(float normalizedTorque)
        {
            if (!IsActive || DomainSession.TaskType != DomainRepairTaskType.LooseScrew)
                return MinigameOutcome.Failure("No active Loose Screw session.", 0);

            m_isHoldingScrew = false;
            StopScrewdriverAudio();

            MinigameOutcome outcome = ExecuteLooseScrewUseCase(normalizedTorque);
            ProcessExecutionOutcome(outcome);
            return outcome;
        }

        public MinigameOutcome TriggerBentFrameAlignment()
        {
            if (!IsActive || DomainSession.TaskType != DomainRepairTaskType.BentFrame)
                return MinigameOutcome.Failure("No active Bent Frame session.", 0);

            return SubmitBentFrameAngle(DomainSession.CurrentNeedleAngleDegrees);
        }

        public MinigameOutcome SubmitBentFrameAngle(float needleAngleDegrees)
        {
            if (!IsActive || DomainSession.TaskType != DomainRepairTaskType.BentFrame)
                return MinigameOutcome.Failure("No active Bent Frame session.", 0);

            m_audioPort?.PlayCue(SoundCueId.RepairBendCreak);
            MinigameOutcome outcome = ExecuteBentFrameUseCase(needleAngleDegrees);
            ProcessExecutionOutcome(outcome);
            return outcome;
        }

        public void SelectCaddyArm(int optionIndex)
        {
            if (!IsActive || DomainSession.TaskType != DomainRepairTaskType.BrokenArm)
                return;
            if (optionIndex < 0 || optionIndex >= m_armCaddyOptions.Length)
                return;

            m_selectedArmIndex = optionIndex;
            OnBrokenArmSelectionChanged?.Invoke(m_selectedArmIndex);
        }

        public void SelectCaddyArm(TempleArmSide side, TempleArmColor color)
        {
            for (int i = 0; i < m_armCaddyOptions.Length; i++)
            {
                if (m_armCaddyOptions[i].Side == side && m_armCaddyOptions[i].Color == color)
                {
                    SelectCaddyArm(i);
                    return;
                }
            }
        }

        public MinigameOutcome PinSelectedArm()
        {
            if (!IsActive || DomainSession.TaskType != DomainRepairTaskType.BrokenArm)
                return MinigameOutcome.Failure("No active Broken Arm session.", 0);

            if (m_selectedArmIndex < 0 || m_selectedArmIndex >= m_armCaddyOptions.Length)
                return MinigameOutcome.Failure("Select a temple arm from the caddy first.", 0);

            var chosen = m_armCaddyOptions[m_selectedArmIndex];
            return SubmitBrokenArm(chosen.Side, chosen.Color);
        }

        public MinigameOutcome SubmitBrokenArm(TempleArmSide selectedSide, TempleArmColor selectedColor)
        {
            if (!IsActive || DomainSession.TaskType != DomainRepairTaskType.BrokenArm)
                return MinigameOutcome.Failure("No active Broken Arm session.", 0);

            m_audioPort?.PlayCue(SoundCueId.RepairPartSnap);
            MinigameOutcome outcome = ExecuteBrokenArmUseCase(selectedSide, selectedColor);
            ProcessExecutionOutcome(outcome);
            return outcome;
        }

        private MinigameOutcome ExecuteLooseScrewUseCase(float normalizedTorque)
        {
            if (m_repairUseCase != null)
            {
                DayPhase? phase = m_dayCycleRepository?.GetDayCycle()?.CurrentPhase;
                var res = m_repairUseCase.Execute(DomainSession, normalizedTorque, m_domainCustomer, routeToCheckout: true, currentPhase: phase);
                return res.IsSuccess ? res.Value : MinigameOutcome.Failure(res.Error, 0);
            }

            return DomainSession.AttemptLooseScrew(normalizedTorque);
        }

        private MinigameOutcome ExecuteBentFrameUseCase(float needleAngleDegrees)
        {
            if (m_repairUseCase != null)
            {
                DayPhase? phase = m_dayCycleRepository?.GetDayCycle()?.CurrentPhase;
                var res = m_repairUseCase.ExecuteBentFrame(DomainSession, needleAngleDegrees, m_domainCustomer, routeToCheckout: true, currentPhase: phase);
                return res.IsSuccess ? res.Value : MinigameOutcome.Failure(res.Error, 0);
            }

            return DomainSession.AttemptBentFrame(needleAngleDegrees);
        }

        private MinigameOutcome ExecuteBrokenArmUseCase(TempleArmSide side, TempleArmColor color)
        {
            if (m_repairUseCase != null)
            {
                DayPhase? phase = m_dayCycleRepository?.GetDayCycle()?.CurrentPhase;
                var res = m_repairUseCase.ExecuteBrokenArm(DomainSession, side, color, m_domainCustomer, routeToCheckout: true, currentPhase: phase);
                return res.IsSuccess ? res.Value : MinigameOutcome.Failure(res.Error, 0);
            }

            return DomainSession.AttemptBrokenArm(side, color);
        }

        private void ProcessExecutionOutcome(MinigameOutcome outcome)
        {
            if (DomainSession.IsActive)
            {
                if (DomainSession.LastAttemptWasFirstStrikeSlip)
                {
                    OnFirstStrikeSlip?.Invoke(DomainSession.AttemptsRemaining);
                }
                else if (DomainSession.TaskType == DomainRepairTaskType.BentFrame && DomainSession.CurrentBentFramePass == 2)
                {
                    OnBentFramePassCompleted?.Invoke(2);
                }

                BroadcastInitialTaskState();
                return;
            }

            StopScrewdriverAudio();
            m_isActive = false;
            OnRepairFinished?.Invoke(DomainSession, outcome);
            DestroySelf(immediate: false);
        }

        public void CancelSession(bool immediate = false)
        {
            if (!m_isActive && DomainSession == null)
                return;

            m_isHoldingScrew = false;
            StopScrewdriverAudio();
            m_isActive = false;
            DomainSession?.TerminateSession();
            OnSessionCancelled?.Invoke();
            DestroySelf(immediate);
        }

        private void OnDestroy()
        {
            StopScrewdriverAudio();
            m_isActive = false;
        }

        private void StopScrewdriverAudio()
        {
            if (m_isScrewdriverAudioPlaying)
            {
                m_audioPort?.StopCue(SoundCueId.RepairScrewDriver);
                m_isScrewdriverAudioPlaying = false;
            }
        }

        private void BroadcastInitialTaskState()
        {
            if (DomainSession == null)
                return;

            switch (DomainSession.TaskType)
            {
                case DomainRepairTaskType.LooseScrew:
                    BroadcastScrewProgress();
                    break;
                case DomainRepairTaskType.BentFrame:
                    BroadcastNeedlePosition();
                    break;
                case DomainRepairTaskType.BrokenArm:
                    OnBrokenArmInitialized?.Invoke(
                        m_armCaddyOptions,
                        DomainSession.RequiredArmSide,
                        DomainSession.RequiredArmColor,
                        m_selectedArmIndex);
                    break;
            }
        }

        private void BroadcastScrewProgress()
        {
            OnScrewProgressUpdated?.Invoke(
                DomainSession.TorqueProgress,
                DomainSession.LooseScrewGreenMin,
                DomainSession.LooseScrewGreenMax,
                DomainSession.LooseScrewBullseyeMin,
                DomainSession.LooseScrewBullseyeMax);
        }

        private void BroadcastNeedlePosition()
        {
            OnNeedlePositionUpdated?.Invoke(
                DomainSession.CurrentNeedleAngleDegrees,
                DomainSession.BentFrameGreenHalfAngle,
                DomainSession.BentFrameBullseyeHalfAngle,
                DomainSession.CurrentBentFramePass);
        }

        private void BuildBrokenArmCaddy()
        {
            var sides = new[] { TempleArmSide.Left, TempleArmSide.Right };
            var colors = new[] { TempleArmColor.Black, TempleArmColor.Tortoise, TempleArmColor.Silver };
            m_armCaddyOptions = new BrokenArmCaddyOption[sides.Length * colors.Length];

            int index = 0;
            for (int s = 0; s < sides.Length; s++)
            {
                for (int c = 0; c < colors.Length; c++)
                {
                    string label = $"{FormatArmSide(sides[s])} {FormatArmColor(colors[c])}";
                    m_armCaddyOptions[index] = new BrokenArmCaddyOption(index, sides[s], colors[c], label);
                    index++;
                }
            }
        }

        public static string FormatArmSide(TempleArmSide side) => side == TempleArmSide.Left
            ? UiStringKeys.StationRepairSideLeft
            : UiStringKeys.StationRepairSideRight;

        public static string FormatArmColor(TempleArmColor color) => color switch
        {
            TempleArmColor.Black => UiStringKeys.StationRepairColorBlack,
            TempleArmColor.Tortoise => UiStringKeys.StationRepairColorTortoise,
            TempleArmColor.Silver => UiStringKeys.StationRepairColorSilver,
            _ => UiStringKeys.StationRepairColorBlack
        };

        private void DestroySelf(bool immediate)
        {
            if (this == null || gameObject == null)
                return;

            if (immediate || !Application.isPlaying)
                DestroyImmediate(gameObject);
            else
                Destroy(gameObject, 0.1f);
        }
    }
}
