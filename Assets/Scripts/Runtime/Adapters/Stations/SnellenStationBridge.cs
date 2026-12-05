using OpticalShop.Domain.Customers;
using OpticalShop.Domain.Stations;
using OpticalShop.Domain.Stations.Snellen;
using UnityEngine;

namespace OpticalShop.Adapters.Stations
{
    /// <summary>
    /// Unity bridge for the Snellen Eye Exam station (GDD Section 5 & Decision D4).
    /// Orchestrates 3-phase sequence: Sphere OD/OS, Astigmatic dial Cylinder, and Axis alignment.
    /// Enforces the Sloppy Fit Rule (D4): sloppy fit is accepted; the Perfect Fit bonus is waived downstream via IsPerfectFit.
    /// </summary>
    public class SnellenStationBridge : StationBridgeBase<SnellenExamSession>
    {
        [Header("Phoropter & Trial Frame Visuals")]
        [SerializeField] private Transform _axisDialTransform;

        [Header("Audio")]
        [SerializeField] private AudioSource _stationAudio;

        [Header("Prescription Ticket")]
        [SerializeField] private GameObject _prescriptionTicketPrefab;

        public AudioSource StationAudio => _stationAudio;
        public Prescription LatestPrescription { get; private set; }

        private void Awake() => OnSessionCompleted += HandleSessionCompleted;
        private void OnDestroy() => OnSessionCompleted -= HandleSessionCompleted;

        private void HandleSessionCompleted(MinigameOutcome outcome)
        {
            if (_prescriptionTicketPrefab != null && LatestPrescription != null)
            {
                var ticket = Instantiate(_prescriptionTicketPrefab, transform);
                ticket.name = "PrescriptionTicket";
            }
        }

        public void InitializeExam(Prescription targetPrescription, int shopRepLevel)
        {
            var session = new SnellenExamSession(targetPrescription, shopRepLevel);
            StartSession(session);
        }

        public void InsertTrialSphere(float diopter)
        {
            if (!IsSessionActive) return;
            ActiveSession.SelectSphere(diopter);
        }

        public void InsertTrialCylinder(float cylinder)
        {
            if (!IsSessionActive) return;
            ActiveSession.SelectCylinder(cylinder);
        }

        public void RotateAxisDial(int deltaDegrees)
        {
            if (!IsSessionActive) return;

            ActiveSession.RotateAxis(deltaDegrees);
            if (_axisDialTransform != null)
            {
                int currentAngle = ActiveSession.IsTestingOD ? ActiveSession.SelectedAxisOD : ActiveSession.SelectedAxisOS;
                _axisDialTransform.localRotation = Quaternion.Euler(0f, 0f, currentAngle);
            }
        }

        public void AdvancePhase()
        {
            if (!IsSessionActive) return;

            var res = ActiveSession.AdvancePhase();
            if (res.IsSuccess && ActiveSession.CurrentPhase == ExamPhase.Completed)
            {
                LatestPrescription = ActiveSession.FinalizePrescription();
                // D4 Forgiving Fit Rule: the +50% Perfect Fit bonus is waived downstream
                // (DeskTransactionManager PERFECT_FIT_MULTIPLIER / ReputationEngine, keyed on IsPerfectFit).
                string msg = LatestPrescription.IsPerfectFit
                    ? "Esame perfetto."
                    : LatestPrescription.IsSloppyFit
                        ? "Esame completato (fit tollerabile)."
                        : "Esame della vista completato.";
                var outcome = MinigameOutcome.Success(0m, 10, LatestPrescription.IsPerfectFit, msg);
                CompleteSession(outcome);
            }
        }
    }
}
