using UnityEngine;

namespace Blocks.Gameplay.Stations
{
    /// <summary>
    /// MVP Presenter: Subscribes to EyeTestSession events and View actions.
    /// Drives the EyeTestView component based on game state and user interaction.
    /// </summary>
    public class EyeTestPresenter : MonoBehaviour
    {
        [Header("Presenter State")]
        [SerializeField] private EyeTestView view;

        [Header("Debug")]
        [SerializeField] private bool debugForceShowUI = false;

        private bool m_IsPanelVisible = false;

        #region Unity Lifecycle

        private void Awake()
        {
            view = GetComponent<EyeTestView>();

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
            EyeTestSession.OnValueChanged += OnSessionValueChanged;
            EyeTestSession.OnTicketGenerated += OnTicketReceived;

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
            EyeTestSession.OnValueChanged -= OnSessionValueChanged;
            EyeTestSession.OnTicketGenerated -= OnTicketReceived;

            if (view != null)
            {
                view.OnConfirmClicked -= OnConfirmClicked;
                view.OnStopClicked -= OnStopClicked;
            }
        }

        #endregion

        #region Domain / Event Handlers

        private void OnSessionValueChanged(float currentValue)
        {
            if (view == null) return;

            if (!m_IsPanelVisible)
            {
                view.SetVisible(true);
                m_IsPanelVisible = true;
            }

            // Update View text
            view.SetLensValueText($"{currentValue:F1} D");

            // Evaluate business logic for tolerance ring state
            var session = EyeTestSession.Active;
            if (session != null && session.Data != null)
            {
                float distance = Mathf.Abs(currentValue - session.Data.TargetPrescriptionValue);
                float tolerance = GetToleranceForCurrentLevel();
                string statusClass = DetermineRingStatusClass(distance, tolerance);

                view.SetRingState(statusClass);
            }
        }

        private void OnTicketReceived(PrescriptionTicket ticket) => HidePanel();

        private void OnConfirmClicked()
        {
            var active = EyeTestSession.Active;
            if (active == null) return;

            var dial = FindAnyObjectByType<PhoropterDial>();
            if (dial == null || dial.gameObject.GetComponent<DiopterHandler>() == null)
            {
                Debug.LogWarning("[EyeTestPresenter] No DiopterHandler found to read value from.", this);
                return;
            }

            var currentDiopter = dial.gameObject.GetComponent<DiopterHandler>().CurrentDiopter;
            active.Complete(currentDiopter);
            active.End();

            HidePanel();
        }

        private void OnStopClicked()
        {
            if (EyeTestSession.Active != null)
            {
                EyeTestSession.Active.Cancel();
                HidePanel();
            }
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