using System;
using System.Collections.Generic;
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
    /// Snellen Eye Test 3-Phase Trial Frame session matching Master GDD §§7.1, 10, 17 (D3/D4/D16), 20.3.
    /// Pure C# domain model.
    /// </summary>
    public class SnellenExamSession : IStationSession
    {
        private static readonly float[] LowLevelSpheres =
        {
            -2.00f, -1.50f, -1.00f, -0.50f, 0.50f, 1.00f, 1.50f, 2.00f
        };

        private static readonly float[] HighLevelSpheres =
        {
            -3.00f, -2.50f, -2.00f, -1.50f, -1.00f, -0.50f,
            0.50f, 1.00f, 1.50f, 2.00f, 2.50f, 3.00f
        };

        private static readonly float[] CylinderSteps =
        {
            -0.50f, -0.75f, -1.00f, -1.25f, -1.50f, -1.75f, -2.00f
        };

        public const float SPHERE_STEP_DIOPTERS = 0.50f;
        public const float CYLINDER_PERFECT_TOLERANCE = 0.25f;
        public const int AXIS_PERFECT_TOLERANCE_DEGREES = 5;
        public const decimal SLOPPY_DISCOUNT_RATE = 0.10m;

        public bool IsActive { get; private set; }
        public ExamPhase CurrentPhase { get; private set; }
        public int ShopRepLevel { get; }
        public bool ForceSphereOnly { get; }
        public bool IsAstigmatismRequired { get; }
        public bool HasAutoPhoropter { get; }
        public bool HasDigitalRefractor { get; }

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

        public SnellenExamSession(
            Prescription targetPrescription,
            int shopRepLevel,
            bool hasAutoPhoropter = false,
            bool hasDigitalRefractor = false,
            IRandomProvider randomProvider = null,
            bool forceSphereOnly = false)
        {
            TargetPrescription = targetPrescription ?? throw new ArgumentNullException(nameof(targetPrescription));
            ShopRepLevel = Math.Max(1, shopRepLevel);
            ForceSphereOnly = forceSphereOnly;
            IsAstigmatismRequired = ShopRepLevel >= 3 && !forceSphereOnly;
            HasAutoPhoropter = hasAutoPhoropter;
            HasDigitalRefractor = hasDigitalRefractor;

            IsActive = true;
            CurrentPhase = ExamPhase.SphereOD;

            if (HasAutoPhoropter || HasDigitalRefractor)
            {
                IRandomProvider rng = randomProvider ?? new DefaultRandomProvider();
                ApplyEfficiencyPresets(rng);
            }
        }

        public static SnellenExamSession CreateWithGeneratedTarget(
            int shopRepLevel,
            IRandomProvider randomProvider,
            bool hasAutoPhoropter = false,
            bool hasDigitalRefractor = false,
            bool forceSphereOnly = false)
        {
            Prescription target = GenerateTargetPrescription(shopRepLevel, randomProvider, forceSphereOnly);
            return new SnellenExamSession(
                target,
                shopRepLevel,
                hasAutoPhoropter,
                hasDigitalRefractor,
                randomProvider,
                forceSphereOnly);
        }

        /// <summary>
        /// Generates a target prescription matching GDD §20.3 via injected IRandomProvider.
        /// Sphere: ±0.50..±2.00 D (Lv1-2) or ±0.50..±3.00 D (Lv3+) in 0.50 D steps, 50/50 sign, never 0, |OD-OS| <= 1.50 D.
        /// Cylinder (Lv3+): 50% None (0) per eye, else -0.50..-2.00 D in 0.25 D steps; Axis 10..180° in 10° steps.
        /// </summary>
        public static Prescription GenerateTargetPrescription(
            int shopRepLevel,
            IRandomProvider randomProvider,
            bool forceSphereOnly = false)
        {
            if (randomProvider == null)
                throw new ArgumentNullException(nameof(randomProvider));

            int clampedLevel = Math.Max(1, shopRepLevel);
            float[] spherePool = clampedLevel <= 2 ? LowLevelSpheres : HighLevelSpheres;

            float sphereOD = spherePool[randomProvider.Next(0, spherePool.Length)];

            var validOS = new List<float>(spherePool.Length);
            for (int i = 0; i < spherePool.Length; i++)
            {
                if (Math.Abs(spherePool[i] - sphereOD) <= 1.5001f)
                {
                    validOS.Add(spherePool[i]);
                }
            }
            float sphereOS = validOS[randomProvider.Next(0, validOS.Count)];

            float cylOD = 0f;
            float cylOS = 0f;
            int axisOD = 0;
            int axisOS = 0;

            if (!forceSphereOnly && clampedLevel >= 3)
            {
                if (randomProvider.Next(0, 2) == 1)
                {
                    cylOD = CylinderSteps[randomProvider.Next(0, CylinderSteps.Length)];
                    axisOD = randomProvider.Next(1, 19) * 10;
                }

                if (randomProvider.Next(0, 2) == 1)
                {
                    cylOS = CylinderSteps[randomProvider.Next(0, CylinderSteps.Length)];
                    axisOS = randomProvider.Next(1, 19) * 10;
                }
            }

            return new Prescription(sphereOD, sphereOS, cylOD, cylOS, axisOD, axisOS, isMeasured: false, isPerfectFit: false);
        }

        private void ApplyEfficiencyPresets(IRandomProvider rng)
        {
            if (HasDigitalRefractor)
            {
                float maxMag = ShopRepLevel <= 2 ? 2.00f : 3.00f;
                SelectedSphereOD = ComputePresetSphere(TargetPrescription.SphereOD, maxMag, rng);
                SelectedSphereOS = ComputePresetSphere(TargetPrescription.SphereOS, maxMag, rng);
            }

            if (HasAutoPhoropter && IsAstigmatismRequired)
            {
                (SelectedCylinderOD, SelectedAxisOD) = ComputePresetAstigmatism(TargetPrescription.CylinderOD, TargetPrescription.AxisOD, rng);
                (SelectedCylinderOS, SelectedAxisOS) = ComputePresetAstigmatism(TargetPrescription.CylinderOS, TargetPrescription.AxisOS, rng);
            }
        }

        private static float ComputePresetSphere(float targetSphere, float maxMag, IRandomProvider rng)
        {
            int sign = rng.Next(0, 2) == 0 ? -1 : 1;
            float candidate = targetSphere + sign * SPHERE_STEP_DIOPTERS;
            if (Math.Abs(candidate) < 0.001f || Math.Abs(candidate) > maxMag + 0.001f)
            {
                candidate = targetSphere - sign * SPHERE_STEP_DIOPTERS;
            }
            return candidate;
        }

        private static (float Cylinder, int Axis) ComputePresetAstigmatism(float targetCyl, int targetAxis, IRandomProvider rng)
        {
            if (Math.Abs(targetCyl) < 0.001f)
            {
                int axisSign = rng.Next(0, 2) == 0 ? -1 : 1;
                int presetAxis = NormalizeAxisMod180(targetAxis + axisSign * 10);
                return (-0.50f, presetAxis);
            }

            int cylSign = rng.Next(0, 2) == 0 ? -1 : 1;
            float cylCandidate = targetCyl + cylSign * 0.50f;
            if (cylCandidate > 0.001f || cylCandidate < -2.001f || (cylCandidate > -0.499f && cylCandidate < -0.001f))
            {
                cylCandidate = targetCyl - cylSign * 0.50f;
            }

            int stepSign = rng.Next(0, 2) == 0 ? -1 : 1;
            int axisCandidate = NormalizeAxisMod180(targetAxis + stepSign * 20);
            return (cylCandidate, axisCandidate);
        }

        public static int NormalizeAxisMod180(int degrees)
        {
            int normalized = degrees % 180;
            if (normalized < 0) normalized += 180;
            return normalized;
        }

        public static int ShortestAngularDistanceMod180(int angleA, int angleB)
        {
            int normA = NormalizeAxisMod180(angleA);
            int normB = NormalizeAxisMod180(angleB);
            int diff = Math.Abs(normA - normB);
            return Math.Min(diff, 180 - diff);
        }

        /// <summary>
        /// Computes Sloppy Fit checkout price per Master GDD §7.1 &amp; Decision D16:
        /// - P_configured &lt;= P_sug: max(P_wholesale, P_configured - 0.10 * P_sug)
        /// - P_configured &gt;  P_sug: max(P_wholesale, 0.90 * P_configured)
        /// </summary>
        public static decimal CalculateSloppyFitPrice(decimal configuredPrice, decimal suggestedPrice, decimal wholesaleCost)
        {
            decimal clampedWholesale = Math.Max(0m, wholesaleCost);
            decimal clampedConfigured = Math.Max(0m, configuredPrice);
            decimal clampedSuggested = Math.Max(0m, suggestedPrice);

            decimal discounted = clampedConfigured <= clampedSuggested
                ? clampedConfigured - (0.10m * clampedSuggested)
                : 0.90m * clampedConfigured;

            return Math.Round(Math.Max(clampedWholesale, discounted), 2, MidpointRounding.AwayFromZero);
        }

        public static decimal CalculateCheckoutOpticalPrice(decimal configuredPrice, decimal suggestedPrice, decimal wholesaleCost, bool isSloppyFit)
        {
            if (!isSloppyFit)
                return Math.Max(0m, configuredPrice);

            return CalculateSloppyFitPrice(configuredPrice, suggestedPrice, wholesaleCost);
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

        public void SelectAxis(int axisDegrees)
        {
            int normalized = NormalizeAxisMod180(axisDegrees);
            if (IsTestingOD) SelectedAxisOD = normalized;
            else if (IsTestingOS) SelectedAxisOS = normalized;
        }

        public void RotateAxis(int deltaDegrees)
        {
            // Discrete 10° steps modulo 180° per GDD Section 7.1
            if (IsTestingOD)
            {
                int newAxis = NormalizeAxisMod180(SelectedAxisOD + deltaDegrees);
                SelectedAxisOD = (newAxis / 10) * 10;
            }
            else if (IsTestingOS)
            {
                int newAxis = NormalizeAxisMod180(SelectedAxisOS + deltaDegrees);
                SelectedAxisOS = (newAxis / 10) * 10;
            }
        }

        public float GetCurrentBlurAmount()
        {
            float targetSphere = IsTestingOD ? TargetPrescription.SphereOD : TargetPrescription.SphereOS;
            float selectedSphere = IsTestingOD ? SelectedSphereOD : SelectedSphereOS;
            return Math.Abs(targetSphere - selectedSphere);
        }

        /// <summary>
        /// Blur radius fraction per GDD §20.3: 1.5% of screen height per 0.50 D of error, capped at 6%.
        /// </summary>
        public float GetSphereBlurRadiusFraction()
        {
            float error = GetCurrentBlurAmount();
            return Math.Min(0.06f, (error / SPHERE_STEP_DIOPTERS) * 0.015f);
        }

        public bool IsCurrentAxisAligned()
        {
            float targetCyl = IsTestingOD ? TargetPrescription.CylinderOD : TargetPrescription.CylinderOS;
            if (Math.Abs(targetCyl) < 0.001f)
                return true;

            int targetAxis = IsTestingOD ? TargetPrescription.AxisOD : TargetPrescription.AxisOS;
            int selectedAxis = IsTestingOD ? SelectedAxisOD : SelectedAxisOS;
            return ShortestAngularDistanceMod180(targetAxis, selectedAxis) <= AXIS_PERFECT_TOLERANCE_DEGREES;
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
        /// Evaluates completed exam per Master GDD §§7.1 &amp; 20.3.
        /// Perfect Fit: Sphere exact step, Cyl ±0.25 D (0 requires None), Axis ±5° mod 180°, across both eyes and all unlocked phases.
        /// Sloppy Fit never fails the exam.
        /// </summary>
        public Prescription FinalizePrescription()
        {
            bool spherePerfect = Math.Abs(TargetPrescription.SphereOD - SelectedSphereOD) < 0.001f
                              && Math.Abs(TargetPrescription.SphereOS - SelectedSphereOS) < 0.001f;

            bool astigmatismPerfect = true;
            if (IsAstigmatismRequired)
            {
                astigmatismPerfect =
                    IsEyeAstigmatismPerfect(TargetPrescription.CylinderOD, TargetPrescription.AxisOD, SelectedCylinderOD, SelectedAxisOD) &&
                    IsEyeAstigmatismPerfect(TargetPrescription.CylinderOS, TargetPrescription.AxisOS, SelectedCylinderOS, SelectedAxisOS);
            }

            bool isPerfectFit = spherePerfect && astigmatismPerfect;
            bool isSloppyFit = !isPerfectFit;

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

        private static bool IsEyeAstigmatismPerfect(float targetCyl, int targetAxis, float selectedCyl, int selectedAxis)
        {
            if (Math.Abs(targetCyl) < 0.001f)
            {
                return Math.Abs(selectedCyl) < 0.001f;
            }

            bool cylOk = Math.Abs(selectedCyl) > 0.001f
                      && Math.Abs(targetCyl - selectedCyl) <= CYLINDER_PERFECT_TOLERANCE + 0.0001f;
            bool axisOk = ShortestAngularDistanceMod180(targetAxis, selectedAxis) <= AXIS_PERFECT_TOLERANCE_DEGREES;
            return cylOk && axisOk;
        }

        public Result TerminateSession()
        {
            IsActive = false;
            return Result.Success();
        }
    }
}
