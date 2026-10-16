using Blocks.Gameplay.Core;
using UnityEngine;

namespace Blocks.Gameplay.Stations
{
    /// <summary>
    /// MVP Presenter: Subscribes to EyeTestSession events and View actions.
    /// Drives the EyeTestView component based on game state and user interaction.
    /// </summary>
    public class SnellenTestPresenter : MonoBehaviour
    {
        [Header("Presenter State")]
        [SerializeField] private SnellenTestView view;

        [Header("Debug")]
        [SerializeField] private bool debugForceShowUI = false;

        private bool m_IsPanelVisible = false;

        #region Unity Lifecycle

        private void Awake()
        {
            view = GetComponent<SnellenTestView>();

            if (view == null)
                Debug.LogError("[EyeTestPresenter] No EyeTestView found on this GameObject.", gameObject);
        }

        private void Start()
        {
            view.SetVisible(false);

            if (debugForceShowUI && view != null)
            {
                view.SetVisible(true);
                view.SetLensValueText("-2.5 D (Debug)");
                m_IsPanelVisible = true;
            }
        }

        private void OnEnable()
        {
            // Subscribe to Domain / Game Logic events
            SnellenTestSession.OnValueChanged += OnSessionValueChanged;
            SnellenTestSession.OnStepChanged += OnSessionStepChanged;
            SnellenTestSession.OnTicketGenerated += OnTicketReceived;
            SnellenTestSession.OnSessionCancelled += OnSessionEnded;
            SnellenTestSession.OnSessionAborted += OnSessionEnded;

            // Subscribe to View interaction events
            if (view != null)
            {
                view.OnConfirmClicked += OnConfirmClicked;
                view.OnStopClicked += OnStopClicked;
            }
        }

        private void OnDisable()
        {
            // Unsubscribe to avoid memory leaks
            SnellenTestSession.OnValueChanged -= OnSessionValueChanged;
            SnellenTestSession.OnStepChanged -= OnSessionStepChanged;
            SnellenTestSession.OnTicketGenerated -= OnTicketReceived;
            SnellenTestSession.OnSessionCancelled -= OnSessionEnded;
            SnellenTestSession.OnSessionAborted -= OnSessionEnded;

            if (view != null)
            {
                view.OnConfirmClicked -= OnConfirmClicked;
                view.OnStopClicked -= OnStopClicked;
            }
        }

        #endregion

        #region Domain / Event Handlers

        private void OnSessionStepChanged(ExamStepInfo step)
        {
            if (view == null) return;

            if (!m_IsPanelVisible)
            {
                view.SetVisible(true);
                m_IsPanelVisible = true;
            }

            string valStr = step.Phase switch
            {
                ExamPhase.OD_Axis or ExamPhase.OS_Axis => $"{step.CurrentValue:F0}°",
                ExamPhase.OD_Cylinder or ExamPhase.OS_Cylinder => $"{step.CurrentValue:+0.00;-0.00;0.00} D CYL",
                _ => $"{step.CurrentValue:+0.00;-0.00;0.00} D SPH"
            };

            view.SetLensValueText($"{step.StepLabel}\n{valStr}");

            float distance = Mathf.Abs(step.CurrentValue - step.TargetValue);
            string statusClass = DetermineRingStatusClass(distance, step.Tolerance);
            view.SetRingState(statusClass);
        }

        private void OnSessionValueChanged(float currentValue)
        {
            if (view == null) return;

            var session = SnellenTestSession.Active;
            if (session != null)
            {
                OnSessionStepChanged(session.CurrentStep);
            }
        }

        private void OnTicketReceived(PrescriptionTicket ticket) => HidePanel();

        private void OnSessionEnded() => HidePanel();

        private void OnConfirmClicked()
        {
            var active = SnellenTestSession.Active;
            if (active == null) return;

            active.Complete();
        }

        private void OnStopClicked()
        {
            if (SnellenTestSession.Active != null)
            {
                SnellenTestSession.Active.Cancel();
            }
            HidePanel();
        }

        #endregion

        #region Helper Logic

        private string DetermineRingStatusClass(float distance, float tolerance)
        {
            if (distance <= 0.1f)
                return UIConstants.RingSuccess;
            if (distance <= tolerance)
                return UIConstants.RingWarning;

            return UIConstants.RingDanger;
        }

        private float GetToleranceForCurrentLevel()
        {
            int level = 1; // TODO: Integrate with ReputationManager/EconomyManager
            if (level >= 5) return 0.5f;
            if (level >= 3) return 2f;
            return 5f;
        }

        public void HidePanel()
        {
            if (view != null)
            {
                view.SetVisible(false);
            }
            m_IsPanelVisible = false;
        }

        #endregion
    }
}