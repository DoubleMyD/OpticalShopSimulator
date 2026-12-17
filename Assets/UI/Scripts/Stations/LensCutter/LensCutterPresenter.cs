using OpticalShop.Application.UI;
using OpticalShop.Domain.Stations.Cutter;
using UnityEngine;

namespace Blocks.Gameplay.Stations.LensCutter.UI
{
    /// <summary>
    /// Instance-scoped presenter connecting <see cref="LensCutterStation"/> and <see cref="LensCutterSession"/>
    /// to <see cref="LensCutterView"/> using centralized English <see cref="UiStringKeys"/>.
    /// </summary>
    public class LensCutterPresenter : MonoBehaviour
    {
        [SerializeField] private LensCutterView view;
        [SerializeField] private LensCutterStation station;

        private LensCutterSession m_boundSession;
        private float m_hideTimerRemaining;

        private void Awake()
        {
            if (view == null)
                view = GetComponent<LensCutterView>();
            if (station == null)
                station = FindAnyObjectByType<LensCutterStation>();
        }

        private void Start()
        {
            if (view != null)
                view.SetVisible(false);
        }

        private void OnEnable()
        {
            if (station == null)
                station = FindAnyObjectByType<LensCutterStation>();

            if (station != null)
            {
                station.OnSessionStarted += HandleSessionStarted;
                station.OnShatterResolved += HandleShatterResolved;
                station.OnHeadChanged += HandleHeadChanged;

                if (station.ActiveSession != null)
                {
                    BindSession(station.ActiveSession);
                }
            }

            if (view != null)
                view.OnStopClicked += HandleStopClicked;
        }

        private void OnDisable()
        {
            if (station != null)
            {
                station.OnSessionStarted -= HandleSessionStarted;
                station.OnShatterResolved -= HandleShatterResolved;
                station.OnHeadChanged -= HandleHeadChanged;
            }

            UnbindSession();

            if (view != null)
                view.OnStopClicked -= HandleStopClicked;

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

        private void HandleSessionStarted(LensCutterSession session)
        {
            BindSession(session);
            m_hideTimerRemaining = 0f;

            if (view != null && session != null)
            {
                view.SetVisible(true);
                view.HideStatusBanner();
                RefreshHeaderInfo(session);
                view.SetProgress(session.NormalizedProgress);
                view.SetStress(session.NormalizedStress, session.HasStressBar);
                view.SetBraking(session.IsBraking);
            }
        }

        private void BindSession(LensCutterSession session)
        {
            UnbindSession();
            if (session == null) return;

            m_boundSession = session;
            m_boundSession.OnCuttingProgressUpdated += HandleProgressUpdated;
            m_boundSession.OnBrakingStateChanged += HandleBrakingChanged;
            m_boundSession.OnStageChanged += HandleStageChanged;
            m_boundSession.OnCuttingCompleted += HandleCuttingCompleted;
            m_boundSession.OnSessionCancelled += HandleSessionCancelled;
        }

        private void UnbindSession()
        {
            if (m_boundSession == null) return;

            m_boundSession.OnCuttingProgressUpdated -= HandleProgressUpdated;
            m_boundSession.OnBrakingStateChanged -= HandleBrakingChanged;
            m_boundSession.OnStageChanged -= HandleStageChanged;
            m_boundSession.OnCuttingCompleted -= HandleCuttingCompleted;
            m_boundSession.OnSessionCancelled -= HandleSessionCancelled;
            m_boundSession = null;
        }

        private void RefreshHeaderInfo(LensCutterSession session)
        {
            if (view == null || session?.DomainSession == null) return;

            var domain = session.DomainSession;
            var head = domain.ActiveHead;
            string headText = head != null
                ? string.Format(UiStringKeys.StationCutterHeadStatusFormat, head.Type, head.CutsRemaining, head.MaxCuts)
                : string.Empty;
            string tierText = string.Format(UiStringKeys.StationCutterRequiredTierFormat, domain.RequiredHeadTier);

            if (domain.IsUnderTieredWarning)
                view.SetMaterialInfo($"{tierText} | {headText} | {UiStringKeys.StationCutterUnderTieredHead}");
            else if (head != null && head.IsWornCritical)
                view.SetMaterialInfo($"{tierText} | {headText} | {UiStringKeys.StationCutterWornHead}");
            else
                view.SetMaterialInfo($"{tierText} | {headText}");
        }

        private void HandleHeadChanged(TestinaHead head)
        {
            if (m_boundSession != null)
            {
                RefreshHeaderInfo(m_boundSession);
            }
        }

        private void HandleStageChanged(CutterExecutionStage stage)
        {
            if (view == null || m_boundSession?.DomainSession == null) return;

            float clampSec = m_boundSession.ClampDuration;
            if (stage == CutterExecutionStage.Clamping)
            {
                view.ShowStatusBanner(string.Format(UiStringKeys.StationCutterLoadingClampsFormat, clampSec), true);
            }
            else if (stage == CutterExecutionStage.Releasing)
            {
                view.ShowStatusBanner(string.Format(UiStringKeys.StationCutterUnloadingClampsFormat, clampSec), true);
            }
            else if (stage == CutterExecutionStage.Cutting)
            {
                view.HideStatusBanner();
            }
        }

        private void HandleProgressUpdated(float progress01, float stress01)
        {
            if (view == null) return;

            m_hideTimerRemaining = 0f;
            view.SetVisible(true);
            view.SetProgress(progress01);
            view.SetStress(stress01, m_boundSession == null || m_boundSession.HasStressBar);
        }

        private void HandleBrakingChanged(bool isBraking)
        {
            view?.SetBraking(isBraking);
        }

        private void HandleShatterResolved(bool retriedWithSpare, string statusMessage)
        {
            UnbindSession();
            if (view == null) return;

            view.ShowStatusBanner(statusMessage, false);
            m_hideTimerRemaining = 1.8f;
        }

        private void HandleCuttingCompleted(GlassesItemData glassesData)
        {
            UnbindSession();
            if (view == null) return;

            string msg = glassesData.IsPerfectFit
                ? UiStringKeys.StationCutterCompletePerfectFit
                : UiStringKeys.StationCutterComplete;

            view.ShowStatusBanner(msg, true);
            m_hideTimerRemaining = 1.5f;
        }

        private void HandleSessionCancelled()
        {
            UnbindSession();
            m_hideTimerRemaining = 0f;
            if (view != null)
                view.SetVisible(false);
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

