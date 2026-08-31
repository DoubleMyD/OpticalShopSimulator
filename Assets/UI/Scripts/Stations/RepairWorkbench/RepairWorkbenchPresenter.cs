using System.Collections;
using UnityEngine;

namespace Blocks.Gameplay.Stations.RepairWorkbench.UI
{
    /// <summary>
    /// Presenter component connecting RepairWorkbenchSession domain events to RepairWorkbenchView.
    /// Handles panel visibility, active micro-task switching, and outcome notifications.
    /// </summary>
    public class RepairWorkbenchPresenter : MonoBehaviour
    {
        [SerializeField] private RepairWorkbenchView view;

        private Coroutine m_hideCoroutine;

        private void Awake()
        {
            if (view == null)
                view = GetComponent<RepairWorkbenchView>();
        }

        private void Start()
        {
            if (view != null)
                view.SetVisible(false);
        }

        private void OnEnable()
        {
            RepairWorkbenchSession.OnRepairStarted += HandleRepairStarted;
            RepairWorkbenchSession.OnScrewProgressUpdated += HandleScrewProgressUpdated;
            RepairWorkbenchSession.OnNeedlePositionUpdated += HandleNeedlePositionUpdated;
            RepairWorkbenchSession.OnArmOptionsInitialized += HandleArmOptionsInitialized;
            RepairWorkbenchSession.OnRepairFinished += HandleRepairFinished;
            RepairWorkbenchSession.OnSessionCancelled += HandleSessionCancelled;

            if (view != null)
            {
                view.OnArmOptionSelected += HandleArmOptionSelected;
                view.OnStopClicked += HandleStopClicked;
            }
        }

        private void OnDisable()
        {
            RepairWorkbenchSession.OnRepairStarted -= HandleRepairStarted;
            RepairWorkbenchSession.OnScrewProgressUpdated -= HandleScrewProgressUpdated;
            RepairWorkbenchSession.OnNeedlePositionUpdated -= HandleNeedlePositionUpdated;
            RepairWorkbenchSession.OnArmOptionsInitialized -= HandleArmOptionsInitialized;
            RepairWorkbenchSession.OnRepairFinished -= HandleRepairFinished;
            RepairWorkbenchSession.OnSessionCancelled -= HandleSessionCancelled;

            if (view != null)
            {
                view.OnArmOptionSelected -= HandleArmOptionSelected;
                view.OnStopClicked -= HandleStopClicked;
            }

            if (m_hideCoroutine != null)
            {
                StopCoroutine(m_hideCoroutine);
                m_hideCoroutine = null;
            }
        }

        private void HandleRepairStarted(RepairTaskType taskType)
        {
            if (view == null) return;

            view.SetVisible(true);
            view.HideResultBanner();
            view.ShowTask(taskType);
        }

        private void HandleScrewProgressUpdated(float fill01, float minTarget, float maxTarget)
        {
            view?.UpdateScrewProgress(fill01, minTarget, maxTarget);
        }

        private void HandleNeedlePositionUpdated(float needlePos, float tolerance)
        {
            view?.UpdateNeedlePosition(needlePos, tolerance);
        }

        private void HandleArmOptionsInitialized(string[] options, int correctIndex)
        {
            view?.SetArmOptions(options);
        }

        private void HandleRepairFinished(bool success, RepairTaskType taskType)
        {
            if (view == null) return;

            string msg = success
                ? $"REPAIR COMPLETE! (+${25:F0} Fee & +5 XP)"
                : "REPAIR FAILED! Frame returned unrepaired (-5 XP)";

            view.ShowResultBanner(msg, success);

            if (m_hideCoroutine != null) StopCoroutine(m_hideCoroutine);
            m_hideCoroutine = StartCoroutine(HideAfterDelay(1.8f));
        }

        private void HandleSessionCancelled()
        {
            if (view != null)
                view.SetVisible(false);
        }

        private void HandleArmOptionSelected(int index)
        {
            RepairWorkbenchSession.Active?.SelectArmOption(index);
        }

        private void HandleStopClicked()
        {
            if (RepairWorkbenchSession.Active != null)
            {
                RepairWorkbenchSession.Active.CancelSession();
            }
            else if (view != null)
            {
                view.SetVisible(false);
            }
        }

        private IEnumerator HideAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (view != null)
                view.SetVisible(false);
            m_hideCoroutine = null;
        }
    }
}
