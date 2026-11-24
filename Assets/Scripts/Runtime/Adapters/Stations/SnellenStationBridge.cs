using OpticalShop.Domain.Customers;
using OpticalShop.Domain.Stations;
using OpticalShop.Domain.Stations.Snellen;
using UnityEngine;

namespace OpticalShop.Adapters.Stations
{
    /// <summary>
    /// Unity bridge for the Snellen Eye Exam station (GDD Section 5 & Decision D4).
    /// Orchestrates 3-phase sequence: Sphere OD/OS, Astigmatic dial Cylinder, and Axis alignment.
    /// Enforces the Sloppy Fit rule (customer accepts with waived tip if within sloppy tolerance).
    /// </summary>
    public class SnellenStationBridge : StationBridgeBase<SnellenExamSession>
    {
        [Header("Phoropter & Trial Frame Visuals")]
        [SerializeField] private Transform _axisDialTransform;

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
                var prescription = ActiveSession.FinalizePrescription();
                var outcome = MinigameOutcome.Success(0m, 10, prescription.IsPerfectFit, "Esame della vista completato.");
                CompleteSession(outcome);
            }
        }
    }
}
