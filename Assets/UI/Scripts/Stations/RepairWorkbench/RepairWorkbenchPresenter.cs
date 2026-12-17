using OpticalShop.Application.UI;
using OpticalShop.Domain.Stations;
using OpticalShop.Domain.Stations.Repair;
using UnityEngine;
using DomainRepairSession = OpticalShop.Domain.Stations.Repair.RepairBenchSession;
using DomainRepairTaskType = OpticalShop.Domain.Stations.Repair.RepairTaskType;

namespace Blocks.Gameplay.Stations.RepairWorkbench.UI
{
    /// <summary>
    /// Instance-scoped presenter connecting <see cref="RepairWorkbenchStation"/> and <see cref="RepairWorkbenchSession"/>
    /// to <see cref="RepairWorkbenchView"/> using centralized English <see cref="UiStringKeys"/>.
    /// Zero static events and zero WaitForSeconds coroutines.
    /// </summary>
    public class RepairWorkbenchPresenter : MonoBehaviour
    {
        [SerializeField] private RepairWorkbenchView view;
        [SerializeField] private RepairWorkbenchStation station;

        private RepairWorkbenchSession m_boundSession;
        private float m_hideTimerRemaining;

        private void Awake()
        {
            if (view == null)
                view = GetComponent<RepairWorkbenchView>();
            if (station == null)
                station = FindAnyObjectByType<RepairWorkbenchStation>();
        }

        private void Start()
        {
            if (view != null)
                view.SetVisible(false);
        }

        private void OnEnable()
        {
            if (station == null)
                station = FindAnyObjectByType<RepairWorkbenchStation>();

            if (station != null)
            {
                station.OnSessionStarted += HandleSessionStarted;
                if (station.ActiveSession != null)
                    BindSession(station.ActiveSession);
            }

            if (view != null)
            {
                view.OnArmOptionSelected += HandleArmOptionSelected;
                view.OnPinArmClicked += HandlePinArmClicked;
                view.OnStopClicked += HandleStopClicked;
            }
        }

        private void OnDisable()
        {
            if (station != null)
                station.OnSessionStarted -= HandleSessionStarted;

            UnbindSession();

            if (view != null)
            {
                view.OnArmOptionSelected -= HandleArmOptionSelected;
                view.OnPinArmClicked -= HandlePinArmClicked;
                view.OnStopClicked -= HandleStopClicked;
            }

            m_hideTimerRemaining = 0f;
        }

        private void Update()
        {
            if (m_hideTimerRemaining > 0f)
            {
                m_hideTimerRemaining -= Time.deltaTime;
                if (m_hideTimerRemaining <= 0f)
                {
                    m_hideTimerRemaining = 0f;
                    view?.SetVisible(false);
                }
            }
        }

        private void HandleSessionStarted(RepairWorkbenchSession session)
        {
            BindSession(session);
            m_hideTimerRemaining = 0f;

            if (view != null && session != null)
            {
                view.SetVisible(true);
                view.HideResultBanner();
                view.UpdateAttemptHeader(session.AttemptsRemaining, session.HasRepairBenchT2);
                view.ShowTask(session.TaskType, session.RequiredArmSide, session.RequiredArmColor);

                if (session.TaskType == DomainRepairTaskType.BrokenArm)
                    view.SetBrokenArmOptions(session.ArmCaddyOptions, session.SelectedArmIndex);
            }
        }

        private void BindSession(RepairWorkbenchSession session)
        {
            UnbindSession();
            if (session == null) return;

            m_boundSession = session;
            m_boundSession.OnRepairStarted += HandleRepairStarted;
            m_boundSession.OnScrewProgressUpdated += HandleScrewProgressUpdated;
            m_boundSession.OnNeedlePositionUpdated += HandleNeedlePositionUpdated;
            m_boundSession.OnBrokenArmInitialized += HandleBrokenArmInitialized;
            m_boundSession.OnBrokenArmSelectionChanged += HandleBrokenArmSelectionChanged;
            m_boundSession.OnFirstStrikeSlip += HandleFirstStrikeSlip;
            m_boundSession.OnBentFramePassCompleted += HandleBentFramePassCompleted;
            m_boundSession.OnRepairFinished += HandleRepairFinished;
            m_boundSession.OnSessionCancelled += HandleSessionCancelled;
        }

        private void UnbindSession()
        {
            if (m_boundSession == null) return;

            m_boundSession.OnRepairStarted -= HandleRepairStarted;
            m_boundSession.OnScrewProgressUpdated -= HandleScrewProgressUpdated;
            m_boundSession.OnNeedlePositionUpdated -= HandleNeedlePositionUpdated;
            m_boundSession.OnBrokenArmInitialized -= HandleBrokenArmInitialized;
            m_boundSession.OnBrokenArmSelectionChanged -= HandleBrokenArmSelectionChanged;
            m_boundSession.OnFirstStrikeSlip -= HandleFirstStrikeSlip;
            m_boundSession.OnBentFramePassCompleted -= HandleBentFramePassCompleted;
            m_boundSession.OnRepairFinished -= HandleRepairFinished;
            m_boundSession.OnSessionCancelled -= HandleSessionCancelled;
            m_boundSession = null;
        }

        private void HandleRepairStarted(DomainRepairTaskType taskType, int attemptsRemaining, bool hasT2)
        {
            if (view == null) return;
            view.SetVisible(true);
            view.HideResultBanner();
            view.UpdateAttemptHeader(attemptsRemaining, hasT2);
            view.ShowTask(taskType, m_boundSession?.RequiredArmSide ?? TempleArmSide.Left, m_boundSession?.RequiredArmColor ?? TempleArmColor.Black);
        }

        private void HandleScrewProgressUpdated(float torque01, float greenMin, float greenMax, float bullseyeMin, float bullseyeMax)
        {
            view?.UpdateScrewProgress(torque01, greenMin, greenMax, bullseyeMin, bullseyeMax);
        }

        private void HandleNeedlePositionUpdated(float needleAngleDegrees, float greenHalfAngle, float bullseyeHalfAngle, int currentPass)
        {
            view?.UpdateNeedlePosition(needleAngleDegrees, greenHalfAngle, bullseyeHalfAngle, currentPass);
        }

        private void HandleBrokenArmInitialized(BrokenArmCaddyOption[] options, TempleArmSide requiredSide, TempleArmColor requiredColor, int selectedIndex)
        {
            if (view == null) return;
            view.ShowTask(DomainRepairTaskType.BrokenArm, requiredSide, requiredColor);
            view.SetBrokenArmOptions(options, selectedIndex);
        }

        private void HandleBrokenArmSelectionChanged(int selectedIndex)
        {
            view?.SetSelectedArmIndex(selectedIndex);
        }

        private void HandleFirstStrikeSlip(int attemptsRemaining)
        {
            if (view == null || m_boundSession == null) return;
            view.UpdateAttemptHeader(attemptsRemaining, m_boundSession.HasRepairBenchT2);
            view.ShowResultBanner(UiStringKeys.StationRepairFirstStrikeSlip, isSuccess: false);
        }

        private void HandleBentFramePassCompleted(int nextPass)
        {
            if (view == null) return;
            view.ShowResultBanner(UiStringKeys.StationRepairBentPass1Hit, isSuccess: true);
        }

        private void HandleRepairFinished(DomainRepairSession domainSession, MinigameOutcome outcome)
        {
            UnbindSession();
            if (view == null) return;

            if (domainSession != null && domainSession.IsSuccess)
            {
                string msg = FormatCompletionMessage(domainSession);
                view.ShowResultBanner(msg, isSuccess: true);
            }
            else
            {
                view.ShowResultBanner(UiStringKeys.StationRepairFailed, isSuccess: false);
            }

            m_hideTimerRemaining = 1.8f;
        }

        private static string FormatCompletionMessage(DomainRepairSession domainSession)
        {
            bool perfect = domainSession.IsPerfectRepair && domainSession.PerfectTipEarned > 0m;
            bool ultrasonic = domainSession.HasUltrasonicDeepClean && domainSession.UltrasonicSurchargeEarned > 0m;

            if (perfect && ultrasonic)
            {
                return string.Format(
                    UiStringKeys.StationRepairCompletePerfectUltrasonicCheckoutFormat,
                    domainSession.BaseFeeEarned,
                    domainSession.PerfectTipEarned,
                    domainSession.UltrasonicSurchargeEarned);
            }

            if (perfect)
            {
                return string.Format(
                    UiStringKeys.StationRepairCompletePerfectCheckoutFormat,
                    domainSession.BaseFeeEarned,
                    domainSession.PerfectTipEarned);
            }

            if (ultrasonic)
            {
                return string.Format(
                    UiStringKeys.StationRepairCompleteUltrasonicCheckoutFormat,
                    domainSession.BaseFeeEarned,
                    domainSession.UltrasonicSurchargeEarned);
            }

            return string.Format(
                UiStringKeys.StationRepairCompleteCheckoutFormat,
                domainSession.BaseFeeEarned);
        }

        private void HandleSessionCancelled()
        {
            UnbindSession();
            m_hideTimerRemaining = 0f;
            if (view != null)
                view.SetVisible(false);
        }

        private void HandleArmOptionSelected(int index)
        {
            m_boundSession?.SelectCaddyArm(index);
        }

        private void HandlePinArmClicked()
        {
            m_boundSession?.PinSelectedArm();
        }

        private void HandleStopClicked()
        {
            if (station != null && station.HasActiveSession)
            {
                station.CancelActiveSession();
            }
            else if (view != null)
            {
                view.SetVisible(false);
            }
        }
    }
}
