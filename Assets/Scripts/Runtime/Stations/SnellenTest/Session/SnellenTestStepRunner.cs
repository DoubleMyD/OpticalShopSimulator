using System;
using Blocks.Gameplay.Stations.SnellenTest.Data;
using OpticalShop.Adapters.Composition;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Stations.Snellen;
using UnityEngine;
using DomainExamPhase = OpticalShop.Domain.Stations.Snellen.ExamPhase;
using DomainPrescription = OpticalShop.Domain.Customers.Prescription;

namespace Blocks.Gameplay.Stations.SnellenTest
{
    /// <summary>
    /// Thin Unity presentation wrapper that drives the Snellen Eye Test step sequence
    /// by delegating all phase transitions, step quantization, mod-180° axis math,
    /// efficiency presets, and Perfect/Sloppy Fit evaluation to instance-scoped SnellenExamSession.
    /// </summary>
    public class SnellenTestStepRunner : MonoBehaviour
    {
        private static readonly float[] CylinderRackValues =
        {
            -2.00f, -1.75f, -1.50f, -1.25f, -1.00f, -0.75f, -0.50f, 0.00f
        };

        // ── Events ────────────────────────────────────────────────────────────
        /// <summary>Fired whenever the current dial value changes.</summary>
        public event Action<float> OnValueChanged;

        /// <summary>Fired whenever the active ExamStepInfo changes (new step or value update).</summary>
        public event Action<ExamStepInfo> OnStepChanged;

        /// <summary>Fired when all steps are complete with the generated ticket.</summary>
        public event Action<PrescriptionTicket> OnAllStepsComplete;

        // ── Public read-only state ────────────────────────────────────────────
        public ExamStepInfo CurrentStep => _currentStep;
        public bool IsActive => _isActive;
        public SnellenExamSession DomainSession => _domainSession;
        public DomainPrescription FinalizedPrescription { get; private set; }

        // ── Private state ─────────────────────────────────────────────────────
        private SnellenTestData _data;
        private SnellenTestConfig _config;
        private SnellenExamSession _domainSession;
        private IAudioPort _audioPort;
        private ExamStepInfo _currentStep;
        private bool _isActive;
        private CustomerFeedbackDirector _feedbackDirector;

        // ── Initialization ────────────────────────────────────────────────────

        public void Initialize(
            SnellenTestData data,
            SnellenTestConfig config,
            CustomerFeedbackDirector feedbackDirector,
            SnellenExamSession domainSession,
            IAudioPort audioPort = null)
        {
            _data = data;
            _config = config;
            _feedbackDirector = feedbackDirector;
            _domainSession = domainSession ?? throw new ArgumentNullException(nameof(domainSession));
            _audioPort = audioPort;
            FinalizedPrescription = null;
        }

        public void BeginSession()
        {
            if (_domainSession == null || !_domainSession.IsActive)
            {
                Debug.LogError("[SnellenTestStepRunner] Cannot begin session without an active SnellenExamSession.", this);
                return;
            }

            _isActive = true;
            ResolveAudioPort()?.PlayCue(SoundCueId.OccluderSlide);
            SyncAndNotifyCurrentStep();
        }

        // ── Input API ─────────────────────────────────────────────────────────

        public void HandleScrollDelta(int notchDelta)
        {
            if (!_isActive || _domainSession == null || !_domainSession.IsActive || notchDelta == 0)
                return;

            switch (_domainSession.CurrentPhase)
            {
                case DomainExamPhase.SphereOD:
                case DomainExamPhase.SphereOS:
                {
                    float maxMag = GetSphereMaxMagnitude();
                    float current = _domainSession.IsTestingOD
                        ? _domainSession.SelectedSphereOD
                        : _domainSession.SelectedSphereOS;
                    float candidate = current + notchDelta * SnellenExamSession.SPHERE_STEP_DIOPTERS;
                    float quantized = QuantizeSphere(candidate, maxMag);
                    _domainSession.SelectSphere(quantized);
                    ResolveAudioPort()?.PlayCue(SoundCueId.TrialLensInsert);
                    break;
                }

                case DomainExamPhase.CylinderOD:
                case DomainExamPhase.CylinderOS:
                {
                    float current = _domainSession.IsTestingOD
                        ? _domainSession.SelectedCylinderOD
                        : _domainSession.SelectedCylinderOS;
                    int currentIndex = FindNearestCylinderIndex(current);
                    int nextIndex = Mathf.Clamp(currentIndex + notchDelta, 0, CylinderRackValues.Length - 1);
                    _domainSession.SelectCylinder(CylinderRackValues[nextIndex]);
                    ResolveAudioPort()?.PlayCue(SoundCueId.TrialLensInsert);
                    break;
                }

                case DomainExamPhase.AxisOD:
                case DomainExamPhase.AxisOS:
                {
                    bool wasAligned = _domainSession.IsCurrentAxisAligned();
                    _domainSession.RotateAxis(notchDelta * 10);
                    IAudioPort audio = ResolveAudioPort();
                    audio?.PlayCue(SoundCueId.AxisDialDetent);

                    float targetCyl = _domainSession.IsTestingOD
                        ? _domainSession.TargetPrescription.CylinderOD
                        : _domainSession.TargetPrescription.CylinderOS;
                    if (!wasAligned && Mathf.Abs(targetCyl) > 0.001f && _domainSession.IsCurrentAxisAligned())
                    {
                        audio?.PlayCue(SoundCueId.FocusPerfectTone);
                    }
                    break;
                }
            }

            SyncAndNotifyCurrentStep();
        }

        public void SetCurrentValue(float newValue)
        {
            if (!_isActive || _domainSession == null || !_domainSession.IsActive)
                return;

            switch (_domainSession.CurrentPhase)
            {
                case DomainExamPhase.SphereOD:
                case DomainExamPhase.SphereOS:
                {
                    float quantized = QuantizeSphere(newValue, GetSphereMaxMagnitude());
                    _domainSession.SelectSphere(quantized);
                    ResolveAudioPort()?.PlayCue(SoundCueId.TrialLensInsert);
                    break;
                }

                case DomainExamPhase.CylinderOD:
                case DomainExamPhase.CylinderOS:
                {
                    int idx = FindNearestCylinderIndex(newValue);
                    _domainSession.SelectCylinder(CylinderRackValues[idx]);
                    ResolveAudioPort()?.PlayCue(SoundCueId.TrialLensInsert);
                    break;
                }

                case DomainExamPhase.AxisOD:
                case DomainExamPhase.AxisOS:
                {
                    bool wasAligned = _domainSession.IsCurrentAxisAligned();
                    int snappedDegrees = SnellenExamSession.NormalizeAxisMod180(Mathf.RoundToInt(newValue / 10f) * 10);
                    _domainSession.SelectAxis(snappedDegrees);
                    IAudioPort audio = ResolveAudioPort();
                    audio?.PlayCue(SoundCueId.AxisDialDetent);

                    float targetCyl = _domainSession.IsTestingOD
                        ? _domainSession.TargetPrescription.CylinderOD
                        : _domainSession.TargetPrescription.CylinderOS;
                    if (!wasAligned && Mathf.Abs(targetCyl) > 0.001f && _domainSession.IsCurrentAxisAligned())
                    {
                        audio?.PlayCue(SoundCueId.FocusPerfectTone);
                    }
                    break;
                }
            }

            SyncAndNotifyCurrentStep();
        }

        public void ConfirmCurrentStep()
        {
            if (!_isActive || _domainSession == null || !_domainSession.IsActive)
                return;

            IAudioPort audio = ResolveAudioPort();
            audio?.PlayCue(IsCurrentPhaseInPerfectBand() ? SoundCueId.FocusPerfectTone : SoundCueId.TrialLensInsert);

            bool wasTestingOD = _domainSession.IsTestingOD;
            _domainSession.AdvancePhase();

            if (_domainSession.CurrentPhase == DomainExamPhase.Completed)
            {
                FinalizeSession();
                return;
            }

            if (wasTestingOD && _domainSession.IsTestingOS)
            {
                audio?.PlayCue(SoundCueId.OccluderSlide);
            }

            SyncAndNotifyCurrentStep();
        }

        /// <summary>Completes all remaining phases and finalizes the session.</summary>
        public void CompleteAllSteps()
        {
            if (!_isActive || _domainSession == null)
                return;

            while (_domainSession.IsActive && _domainSession.CurrentPhase != DomainExamPhase.Completed)
            {
                _domainSession.AdvancePhase();
            }

            FinalizeSession();
        }

        public void Terminate()
        {
            _isActive = false;
            _domainSession?.TerminateSession();
        }

        // ── Internal helpers ──────────────────────────────────────────────────

        private void SyncAndNotifyCurrentStep()
        {
            _currentStep = BuildStepInfoFromDomain();
            OnValueChanged?.Invoke(_currentStep.CurrentValue);
            OnStepChanged?.Invoke(_currentStep);
            _feedbackDirector?.ScheduleCue(_currentStep);
        }

        private ExamStepInfo BuildStepInfoFromDomain()
        {
            float maxMag = GetSphereMaxMagnitude();
            var target = _domainSession.TargetPrescription;

            switch (_domainSession.CurrentPhase)
            {
                case DomainExamPhase.SphereOD:
                    return new ExamStepInfo
                    {
                        Phase = ExamPhase.OD_Sphere,
                        StepLabel = "Right Eye (OD) - Sphere Focus",
                        CurrentValue = _domainSession.SelectedSphereOD,
                        TargetValue = target.SphereOD,
                        StepIncrement = SnellenExamSession.SPHERE_STEP_DIOPTERS,
                        MinValue = -maxMag,
                        MaxValue = maxMag,
                        Tolerance = 0f,
                        PerfectTolerance = 0f,
                        NoCylinderTarget = false
                    };

                case DomainExamPhase.CylinderOD:
                    return new ExamStepInfo
                    {
                        Phase = ExamPhase.OD_Cylinder,
                        StepLabel = "Right Eye (OD) - Astigmatism Power (CYL)",
                        CurrentValue = _domainSession.SelectedCylinderOD,
                        TargetValue = target.CylinderOD,
                        StepIncrement = 0.25f,
                        MinValue = -2.00f,
                        MaxValue = 0.00f,
                        Tolerance = SnellenExamSession.CYLINDER_PERFECT_TOLERANCE,
                        PerfectTolerance = SnellenExamSession.CYLINDER_PERFECT_TOLERANCE,
                        NoCylinderTarget = Mathf.Abs(target.CylinderOD) < 0.001f
                    };

                case DomainExamPhase.AxisOD:
                    return new ExamStepInfo
                    {
                        Phase = ExamPhase.OD_Axis,
                        StepLabel = "Right Eye (OD) - Astigmatism Axis (AXIS)",
                        CurrentValue = _domainSession.SelectedAxisOD,
                        TargetValue = target.AxisOD,
                        StepIncrement = 10f,
                        MinValue = 0f,
                        MaxValue = 170f,
                        Tolerance = SnellenExamSession.AXIS_PERFECT_TOLERANCE_DEGREES,
                        PerfectTolerance = SnellenExamSession.AXIS_PERFECT_TOLERANCE_DEGREES,
                        NoCylinderTarget = Mathf.Abs(target.CylinderOD) < 0.001f
                    };

                case DomainExamPhase.SphereOS:
                    return new ExamStepInfo
                    {
                        Phase = ExamPhase.OS_Sphere,
                        StepLabel = "Left Eye (OS) - Sphere Focus",
                        CurrentValue = _domainSession.SelectedSphereOS,
                        TargetValue = target.SphereOS,
                        StepIncrement = SnellenExamSession.SPHERE_STEP_DIOPTERS,
                        MinValue = -maxMag,
                        MaxValue = maxMag,
                        Tolerance = 0f,
                        PerfectTolerance = 0f,
                        NoCylinderTarget = false
                    };

                case DomainExamPhase.CylinderOS:
                    return new ExamStepInfo
                    {
                        Phase = ExamPhase.OS_Cylinder,
                        StepLabel = "Left Eye (OS) - Astigmatism Power (CYL)",
                        CurrentValue = _domainSession.SelectedCylinderOS,
                        TargetValue = target.CylinderOS,
                        StepIncrement = 0.25f,
                        MinValue = -2.00f,
                        MaxValue = 0.00f,
                        Tolerance = SnellenExamSession.CYLINDER_PERFECT_TOLERANCE,
                        PerfectTolerance = SnellenExamSession.CYLINDER_PERFECT_TOLERANCE,
                        NoCylinderTarget = Mathf.Abs(target.CylinderOS) < 0.001f
                    };

                case DomainExamPhase.AxisOS:
                    return new ExamStepInfo
                    {
                        Phase = ExamPhase.OS_Axis,
                        StepLabel = "Left Eye (OS) - Astigmatism Axis (AXIS)",
                        CurrentValue = _domainSession.SelectedAxisOS,
                        TargetValue = target.AxisOS,
                        StepIncrement = 10f,
                        MinValue = 0f,
                        MaxValue = 170f,
                        Tolerance = SnellenExamSession.AXIS_PERFECT_TOLERANCE_DEGREES,
                        PerfectTolerance = SnellenExamSession.AXIS_PERFECT_TOLERANCE_DEGREES,
                        NoCylinderTarget = Mathf.Abs(target.CylinderOS) < 0.001f
                    };

                default:
                    return _currentStep;
            }
        }

        private bool IsCurrentPhaseInPerfectBand()
        {
            var target = _domainSession.TargetPrescription;
            switch (_domainSession.CurrentPhase)
            {
                case DomainExamPhase.SphereOD:
                    return Mathf.Abs(_domainSession.SelectedSphereOD - target.SphereOD) < 0.001f;
                case DomainExamPhase.SphereOS:
                    return Mathf.Abs(_domainSession.SelectedSphereOS - target.SphereOS) < 0.001f;
                case DomainExamPhase.CylinderOD:
                    return Mathf.Abs(target.CylinderOD) < 0.001f
                        ? Mathf.Abs(_domainSession.SelectedCylinderOD) < 0.001f
                        : Mathf.Abs(_domainSession.SelectedCylinderOD) > 0.001f
                          && Mathf.Abs(_domainSession.SelectedCylinderOD - target.CylinderOD) <= SnellenExamSession.CYLINDER_PERFECT_TOLERANCE + 0.0001f;
                case DomainExamPhase.CylinderOS:
                    return Mathf.Abs(target.CylinderOS) < 0.001f
                        ? Mathf.Abs(_domainSession.SelectedCylinderOS) < 0.001f
                        : Mathf.Abs(_domainSession.SelectedCylinderOS) > 0.001f
                          && Mathf.Abs(_domainSession.SelectedCylinderOS - target.CylinderOS) <= SnellenExamSession.CYLINDER_PERFECT_TOLERANCE + 0.0001f;
                case DomainExamPhase.AxisOD:
                case DomainExamPhase.AxisOS:
                    return _domainSession.IsCurrentAxisAligned();
                default:
                    return false;
            }
        }

        private float GetSphereMaxMagnitude()
        {
            return _domainSession != null && _domainSession.ShopRepLevel <= 2 ? 2.00f : 3.00f;
        }

        private static float QuantizeSphere(float value, float maxMag)
        {
            float clamped = Mathf.Clamp(value, -maxMag, maxMag);
            return Mathf.Round(clamped * 2f) / 2f;
        }

        private static int FindNearestCylinderIndex(float cylinder)
        {
            int bestIndex = CylinderRackValues.Length - 1;
            float bestDiff = float.MaxValue;
            for (int i = 0; i < CylinderRackValues.Length; i++)
            {
                float diff = Mathf.Abs(CylinderRackValues[i] - cylinder);
                if (diff < bestDiff)
                {
                    bestDiff = diff;
                    bestIndex = i;
                }
            }
            return bestIndex;
        }

        private void FinalizeSession()
        {
            _isActive = false;

            DomainPrescription measuredRx = _domainSession.FinalizePrescription();
            FinalizedPrescription = measuredRx;

            PrescriptionTicket ticket = _data != null
                ? _data.GenerateTicket(measuredRx)
                : new PrescriptionTicket
                {
                    MyopiaValue = measuredRx.SphereOD,
                    MeasuredOD = new EyeMeasurement(measuredRx.SphereOD, measuredRx.CylinderOD, measuredRx.AxisOD),
                    MeasuredOS = new EyeMeasurement(measuredRx.SphereOS, measuredRx.CylinderOS, measuredRx.AxisOS),
                    TargetOD = new EyeMeasurement(_domainSession.TargetPrescription.SphereOD, _domainSession.TargetPrescription.CylinderOD, _domainSession.TargetPrescription.AxisOD),
                    TargetOS = new EyeMeasurement(_domainSession.TargetPrescription.SphereOS, _domainSession.TargetPrescription.CylinderOS, _domainSession.TargetPrescription.AxisOS),
                    PerfectFit = measuredRx.IsPerfectFit,
                    SloppyFit = measuredRx.IsSloppyFit,
                    Quality = measuredRx.IsPerfectFit ? SnellenExamQuality.PerfectFit : SnellenExamQuality.SloppyFit,
                    Success = true
                };

            if (measuredRx.IsPerfectFit)
            {
                ResolveAudioPort()?.PlayCue(SoundCueId.FocusPerfectTone);
            }

            OnAllStepsComplete?.Invoke(ticket);
        }

        private IAudioPort ResolveAudioPort()
        {
            return _audioPort ?? GameCompositionRoot.Instance?.AudioPort;
        }
    }
}
