using System;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Customers;

namespace OpticalShop.Domain.Stations.Snellen
{
    public enum ExamPhase
    {
        SphereOD,
        CylinderOD,
        AxisOD,
        SphereOS,
        CylinderOS,
        AxisOS,
        Completed
    }

    /// <summary>
    /// Snellen Eye Test 3-Phase Trial Frame session matching GDD Section 7.1 & Decisions D3, D4.
    /// Pure C# domain model.
    /// </summary>
    public class SnellenExamSession : IStationSession
    {
        public bool IsActive { get; private set; }
        public ExamPhase CurrentPhase { get; private set; }
        public bool IsAstigmatismRequired { get; }

        // Target Prescription to match
        public Prescription TargetPrescription { get; }

        // Current trial lens adjustments
        public float SelectedSphereOD { get; private set; }
        public float SelectedSphereOS { get; private set; }
        public float SelectedCylinderOD { get; private set; }
        public float SelectedCylinderOS { get; private set; }
        public int SelectedAxisOD { get; private set; }
        public int SelectedAxisOS { get; private set; }

        public bool IsTestingOD => CurrentPhase == ExamPhase.SphereOD || CurrentPhase == ExamPhase.CylinderOD || CurrentPhase == ExamPhase.AxisOD;
        public bool IsTestingOS => CurrentPhase == ExamPhase.SphereOS || CurrentPhase == ExamPhase.CylinderOS || CurrentPhase == ExamPhase.AxisOS;

        public SnellenExamSession(Prescription targetPrescription, int shopRepLevel)
        {
            TargetPrescription = targetPrescription ?? throw new ArgumentNullException(nameof(targetPrescription));
            IsAstigmatismRequired = shopRepLevel >= 3 && (Math.Abs(targetPrescription.CylinderOD) > 0f || Math.Abs(targetPrescription.CylinderOS) > 0f);

            IsActive = true;
            CurrentPhase = ExamPhase.SphereOD;
        }

        public void SelectSphere(float sphere)
        {
            if (IsTestingOD) SelectedSphereOD = sphere;
            else if (IsTestingOS) SelectedSphereOS = sphere;
        }

        public void SelectCylinder(float cylinder)
        {
            if (IsTestingOD) SelectedCylinderOD = cylinder;
            else if (IsTestingOS) SelectedCylinderOS = cylinder;
        }

        public void RotateAxis(int deltaDegrees)
        {
            // Discrete 10° steps per GDD Section 7.1
            if (IsTestingOD)
            {
                int newAxis = (SelectedAxisOD + deltaDegrees) % 180;
                if (newAxis < 0) newAxis += 180;
                SelectedAxisOD = (newAxis / 10) * 10;
            }
            else if (IsTestingOS)
            {
                int newAxis = (SelectedAxisOS + deltaDegrees) % 180;
                if (newAxis < 0) newAxis += 180;
                SelectedAxisOS = (newAxis / 10) * 10;
            }
        }

        public float GetCurrentBlurAmount()
        {
            float targetSphere = IsTestingOD ? TargetPrescription.SphereOD : TargetPrescription.SphereOS;
            float selectedSphere = IsTestingOD ? SelectedSphereOD : SelectedSphereOS;
            return Math.Abs(targetSphere - selectedSphere);
        }

        public bool IsCurrentAxisAligned()
        {
            int targetAxis = IsTestingOD ? TargetPrescription.AxisOD : TargetPrescription.AxisOS;
            int selectedAxis = IsTestingOD ? SelectedAxisOD : SelectedAxisOS;
            return Math.Abs(targetAxis - selectedAxis) <= 5;
        }

        public Result AdvancePhase()
        {
            if (!IsActive) return Result.Failure("Session is not active.");

            switch (CurrentPhase)
            {
                case ExamPhase.SphereOD:
                    CurrentPhase = IsAstigmatismRequired ? ExamPhase.CylinderOD : ExamPhase.SphereOS;
                    break;
                case ExamPhase.CylinderOD:
                    CurrentPhase = ExamPhase.AxisOD;
                    break;
                case ExamPhase.AxisOD:
                    CurrentPhase = ExamPhase.SphereOS;
                    break;
                case ExamPhase.SphereOS:
                    CurrentPhase = IsAstigmatismRequired ? ExamPhase.CylinderOS : ExamPhase.Completed;
                    if (CurrentPhase == ExamPhase.Completed) IsActive = false;
                    break;
                case ExamPhase.CylinderOS:
                    CurrentPhase = ExamPhase.AxisOS;
                    break;
                case ExamPhase.AxisOS:
                    CurrentPhase = ExamPhase.Completed;
                    IsActive = false;
                    break;
            }

            return Result.Success();
        }

        /// <summary>
        /// Evaluates completed exam and applies the Sloppy Fit Rule (Decision D4).
        /// Customer never fails or soft-locks.
        /// </summary>
        public Prescription FinalizePrescription()
        {
            float deltaSphereOD = Math.Abs(TargetPrescription.SphereOD - SelectedSphereOD);
            float deltaSphereOS = Math.Abs(TargetPrescription.SphereOS - SelectedSphereOS);
            bool spherePerfect = deltaSphereOD <= 0.25f && deltaSphereOS <= 0.25f;

            bool cylPerfect = true, axisPerfect = true;
            if (IsAstigmatismRequired)
            {
                bool cylOk = Math.Abs(TargetPrescription.CylinderOD - SelectedCylinderOD) <= 0.25f &&
                             Math.Abs(TargetPrescription.CylinderOS - SelectedCylinderOS) <= 0.25f;
                axisPerfect = Math.Abs(TargetPrescription.AxisOD - SelectedAxisOD) <= 5 &&
                              Math.Abs(TargetPrescription.AxisOS - SelectedAxisOS) <= 5;
                cylPerfect = cylOk;
            }

            bool isPerfectFit = spherePerfect && cylPerfect && axisPerfect;

            // Sloppy tolerance: within one detent step but not perfect
            const float SPH_SLOP = 0.5f;
            const float CYL_SLOP = 0.5f;
            const int AXIS_SLOP = 10;
            bool sphereSloppy = deltaSphereOD <= SPH_SLOP && deltaSphereOS <= SPH_SLOP;
            bool cylSloppy = true;
            if (IsAstigmatismRequired)
            {
                bool cylOk = Math.Abs(TargetPrescription.CylinderOD - SelectedCylinderOD) <= CYL_SLOP &&
                             Math.Abs(TargetPrescription.CylinderOS - SelectedCylinderOS) <= CYL_SLOP;
                bool axisOk = Math.Abs(TargetPrescription.AxisOD - SelectedAxisOD) <= AXIS_SLOP &&
                              Math.Abs(TargetPrescription.AxisOS - SelectedAxisOS) <= AXIS_SLOP;
                cylSloppy = cylOk && axisOk;
            }

            bool isSloppyFit = !isPerfectFit && (sphereSloppy && cylSloppy);

            return new Prescription(
                SelectedSphereOD,
                SelectedSphereOS,
                SelectedCylinderOD,
                SelectedCylinderOS,
                SelectedAxisOD,
                SelectedAxisOS,
                isMeasured: true,
                isPerfectFit: isPerfectFit,
                isSloppyFit: isSloppyFit);
        }

        public Result TerminateSession()
        {
            IsActive = false;
            return Result.Success();
        }
    }
}
