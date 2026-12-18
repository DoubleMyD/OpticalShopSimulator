using OpticalShop.Adapters.Composition;
using OpticalShop.Application.UI;
using UnityEngine;

namespace Blocks.Gameplay.Stations.SnellenTest.UI
{
    /// <summary>
    /// Presenter connecting SnellenTestStation / SnellenTestSession to SnellenTestView.
    /// </summary>
    public class SnellenTestPresenter : MonoBehaviour
    {
        [SerializeField] private SnellenTestView view;
        [SerializeField] private SnellenTestStation station;

        private SnellenTestSession m_boundSession;
        private ExamPhase? m_lastRenderedPhase;

        private void Awake()
        {
            if (view == null) view = GetComponent<SnellenTestView>();
            if (station == null) station = FindAnyObjectByType<SnellenTestStation>();
        }

        private void OnEnable()
        {
            if (view == null) view = GetComponent<SnellenTestView>();
            if (station == null) station = FindAnyObjectByType<SnellenTestStation>();

            if (view != null)
            {
                view.OnSphereLensSelected += HandleLensValueSelected;
                view.OnCylinderLensSelected += HandleLensValueSelected;
                view.OnAxisStepClicked += HandleAxisStepClicked;
                view.OnConfirmClicked += HandleConfirmClicked;
                view.OnExitClicked += HandleExitClicked;
            }

            if (station != null)
            {
                station.OnEyeTestStarted += HandleEyeTestStarted;
                station.OnEyeTestCompleted += HandleEyeTestEnded;

                if (station.HasActiveSession)
                {
                    BindToSession(station.ActiveSession);
                }
            }
        }

        private void OnDisable()
        {
            UnbindSession();

            if (view != null)
            {
                view.OnSphereLensSelected -= HandleLensValueSelected;
                view.OnCylinderLensSelected -= HandleLensValueSelected;
                view.OnAxisStepClicked -= HandleAxisStepClicked;
                view.OnConfirmClicked -= HandleConfirmClicked;
                view.OnExitClicked -= HandleExitClicked;
                view.SetVisible(false);
            }

            if (station != null)
            {
                station.OnEyeTestStarted -= HandleEyeTestStarted;
                station.OnEyeTestCompleted -= HandleEyeTestEnded;
            }
        }

        public void Configure(SnellenTestView targetView, SnellenTestStation targetStation)
        {
            if (station != null)
            {
                station.OnEyeTestStarted -= HandleEyeTestStarted;
                station.OnEyeTestCompleted -= HandleEyeTestEnded;
            }

            view = targetView;
            station = targetStation;

            if (isActiveAndEnabled && station != null)
            {
                station.OnEyeTestStarted += HandleEyeTestStarted;
                station.OnEyeTestCompleted += HandleEyeTestEnded;
                if (station.HasActiveSession)
                {
                    BindToSession(station.ActiveSession);
                }
            }
        }

        private void HandleEyeTestStarted(SnellenTestData _)
        {
            BindToSession(station != null ? station.ActiveSession : null);
        }

        private void HandleEyeTestEnded()
        {
            UnbindSession();
            view?.SetVisible(false);
        }

        private void BindToSession(SnellenTestSession session)
        {
            UnbindSession();
            m_boundSession = session;
            m_lastRenderedPhase = null;

            if (m_boundSession == null || !m_boundSession.IsActive)
            {
                view?.SetVisible(false);
                return;
            }

            m_boundSession.OnStepChanged += HandleStepChanged;
            m_boundSession.OnAudioCue += HandleAudioCue;
            m_boundSession.OnTicketGenerated += HandleTicketGenerated;
            m_boundSession.OnSessionCancelled += HandleSessionClosed;
            m_boundSession.OnSessionAborted += HandleSessionClosed;

            view?.SetVisible(true);
            HandleStepChanged(m_boundSession.CurrentStep);
        }

        private void UnbindSession()
        {
            if (m_boundSession != null)
            {
                m_boundSession.OnStepChanged -= HandleStepChanged;
                m_boundSession.OnAudioCue -= HandleAudioCue;
                m_boundSession.OnTicketGenerated -= HandleTicketGenerated;
                m_boundSession.OnSessionCancelled -= HandleSessionClosed;
                m_boundSession.OnSessionAborted -= HandleSessionClosed;
                m_boundSession = null;
            }

            m_lastRenderedPhase = null;
        }

        private void HandleStepChanged(ExamStepInfo step)
        {
            if (view == null) return;

            int repLevel = m_boundSession?.DomainSession?.ShopRepLevel ?? 1;
            view.RenderStep(step, repLevel);

            bool phaseChanged = !m_lastRenderedPhase.HasValue || m_lastRenderedPhase.Value != step.Phase;
            m_lastRenderedPhase = step.Phase;

            if (phaseChanged)
            {
                view.SetCustomerFeedback(BuildInitialHint(step));
            }
        }

        private void HandleAudioCue(string cue)
        {
            if (view == null || string.IsNullOrEmpty(cue)) return;

            // Keep system warnings unquoted; wrap customer speech lines in quotes
            if (cue == UiStringKeys.StationSnellenSelectSphereFirst)
            {
                view.SetCustomerFeedback(cue);
                return;
            }

            view.SetCustomerFeedback(string.Format(UiStringKeys.StationSnellenFeedbackFormat, cue));
        }

        private void HandleTicketGenerated(PrescriptionTicket _) => HandleSessionClosed();

        private void HandleSessionClosed()
        {
            UnbindSession();
            view?.SetVisible(false);
        }

        private void HandleLensValueSelected(float value)
        {
            m_boundSession?.UpdateCurrentValue(value);
        }

        private void HandleAxisStepClicked(int notchDelta)
        {
            m_boundSession?.AdjustCurrentStepByNotches(notchDelta);
        }

        private void HandleConfirmClicked()
        {
            m_boundSession?.TryConfirmInteractiveStep();
        }

        private void HandleExitClicked()
        {
            m_boundSession?.Cancel();
        }

        private static string BuildInitialHint(ExamStepInfo step)
        {
            switch (step.Phase)
            {
                case ExamPhase.OD_Sphere:
                case ExamPhase.OS_Sphere:
                    return step.TargetValue < 0f
                        ? UiStringKeys.StationSnellenHintFarBlurry
                        : UiStringKeys.StationSnellenHintNearBlurry;
                case ExamPhase.OD_Cylinder:
                case ExamPhase.OS_Cylinder:
                    return UiStringKeys.StationSnellenHintCylinder;
                case ExamPhase.OD_Axis:
                case ExamPhase.OS_Axis:
                    return UiStringKeys.StationSnellenHintAxis;
                default:
                    return string.Empty;
            }
        }
    }
}