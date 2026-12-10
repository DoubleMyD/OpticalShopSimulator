using System;
using System.Collections.Generic;
using Blocks.Gameplay.Stations.SnellenTest.Data;
using OpticalShop.Adapters.Composition;
using UnityEngine;

namespace Blocks.Gameplay.Stations.SnellenTest
{
    /// <summary>
    /// Manages the sequential state queue for the Snellen Eye Test minigame.
    /// Evaluates tolerances on step locks, commits measured values to ExamChairData,
    /// and raises events that EyeTestSession relays to external subscribers.
    /// </summary>
    /// <remarks>Design ref: Snellen_Eye_Test_Redesign.md §3.2 "ExamStepRunner"</remarks>
    public class SnellenTestStepRunner : MonoBehaviour
    {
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

        // ── Private state ─────────────────────────────────────────────────────
        private SnellenTestData _data;
        private SnellenTestConfig _config;

        private readonly List<ExamStepInfo> _stepQueue = new();
        private int _currentStepIndex;
        private int _confirmedStepCount;
        private ExamStepInfo _currentStep;

        private bool _isActive;

        private CustomerFeedbackDirector _feedbackDirector;

        // ── Initialization ────────────────────────────────────────────────────

        public void Initialize(SnellenTestData data, SnellenTestConfig config, CustomerFeedbackDirector feedbackDirector)
        {
            _data = data;
            _config = config;
            _feedbackDirector = feedbackDirector;
        }

        public void BeginSession()
        {
            BuildStepQueue();

            _currentStepIndex = 0;
            _confirmedStepCount = 0;
            _isActive = true;

            ActivateCurrentStep();
        }

        // ── Input API (called by EyeTestSession which owns WheelDetentInput) ──

        public void HandleScrollDelta(int notchDelta)
        {
            if (!_isActive) return;

            float newVal = Mathf.Clamp(
                _currentStep.CurrentValue + notchDelta * _currentStep.StepIncrement,
                _currentStep.MinValue,
                _currentStep.MaxValue);

            _currentStep.CurrentValue = newVal;
            _stepQueue[_currentStepIndex] = _currentStep;

            OnValueChanged?.Invoke(_currentStep.CurrentValue);
            OnStepChanged?.Invoke(_currentStep);

            _feedbackDirector?.ScheduleCue(_currentStep);
        }

        public void ConfirmCurrentStep()
        {
            if (!_isActive) return;

            CommitMeasurement();
            _confirmedStepCount++;
            _currentStepIndex++;

            if (_confirmedStepCount < _stepQueue.Count)
                ActivateCurrentStep();
            else
                FinalizeSession(); // Only fires after ALL steps confirmed — prevents premature completion when OD passes tolerance trivially at rep 1 (tolerance = 1.50f, target = -1.5f → distance = 1.5 = tolerance)
        }

        /// <summary>Explicitly completes all remaining steps (called by UI or manual completion).</summary>
        public void CompleteAllSteps()
        {
            if (!_isActive) return;
            FinalizeSession();
        }

        // ── Internal step management ──────────────────────────────────────────

        private void BuildStepQueue()
        {
            _stepQueue.Clear();
            int rep = GameCompositionRoot.Instance?.ReputationRepository.GetReputationEngine().CurrentLevel ?? 1;  // 09
            _config.GetTolerances(rep, out float sphereTol, out float cylTol, out float axisTol, out float perfectTol);

            // Right Eye (OD) – Sphere
            _stepQueue.Add(new ExamStepInfo
            {
                Phase = ExamPhase.OD_Sphere,
                StepLabel = "Right Eye (OD) – Sphere Focus",
                CurrentValue = 0f,
                TargetValue = _data.TargetOD.Sphere,
                StepIncrement = _config.sphereStep,
                MinValue = _config.minSphere,
                MaxValue = _config.maxSphere,
                Tolerance = sphereTol,
                PerfectTolerance = perfectTol
            });

            if (_data.RequiresAstigmatism || rep >= 3)
            {
                _stepQueue.Add(new ExamStepInfo
                {
                    Phase = ExamPhase.OD_Cylinder,
                    StepLabel = "Right Eye (OD) – Astigmatism Power (CYL)",
                    CurrentValue = 0f,
                    TargetValue = _data.TargetOD.Cylinder,
                    StepIncrement = _config.cylinderStep,
                    MinValue = _config.minCylinder,
                    MaxValue = _config.maxCylinder,
                    Tolerance = cylTol,
                    PerfectTolerance = perfectTol
                });

                _stepQueue.Add(new ExamStepInfo
                {
                    Phase = ExamPhase.OD_Axis,
                    StepLabel = "Right Eye (OD) – Astigmatism Axis (AXIS)",
                    CurrentValue = 90f,
                    TargetValue = _data.TargetOD.Axis,
                    StepIncrement = _config.axisStep,
                    MinValue = _config.minAxis,
                    MaxValue = _config.maxAxis,
                    Tolerance = axisTol,
                    PerfectTolerance = Mathf.Max(5f, perfectTol * 20f)
                });
            }

            // Left Eye (OS) – Sphere
            _stepQueue.Add(new ExamStepInfo
            {
                Phase = ExamPhase.OS_Sphere,
                StepLabel = "Left Eye (OS) – Sphere Focus",
                CurrentValue = 0f,
                TargetValue = _data.TargetOS.Sphere,
                StepIncrement = _config.sphereStep,
                MinValue = _config.minSphere,
                MaxValue = _config.maxSphere,
                Tolerance = sphereTol,
                PerfectTolerance = perfectTol
            });

            if (_data.RequiresAstigmatism || rep >= 3)
            {
                _stepQueue.Add(new ExamStepInfo
                {
                    Phase = ExamPhase.OS_Cylinder,
                    StepLabel = "Left Eye (OS) – Astigmatism Power (CYL)",
                    CurrentValue = 0f,
                    TargetValue = _data.TargetOS.Cylinder,
                    StepIncrement = _config.cylinderStep,
                    MinValue = _config.minCylinder,
                    MaxValue = _config.maxCylinder,
                    Tolerance = cylTol,
                    PerfectTolerance = perfectTol
                });

                _stepQueue.Add(new ExamStepInfo
                {
                    Phase = ExamPhase.OS_Axis,
                    StepLabel = "Left Eye (OS) – Astigmatism Axis (AXIS)",
                    CurrentValue = 90f,
                    TargetValue = _data.TargetOS.Axis,
                    StepIncrement = _config.axisStep,
                    MinValue = _config.minAxis,
                    MaxValue = _config.maxAxis,
                    Tolerance = axisTol,
                    PerfectTolerance = Mathf.Max(5f, perfectTol * 20f)
                });
            }
        }

        private void ActivateCurrentStep()
        {
            if (_currentStepIndex < 0 || _currentStepIndex >= _stepQueue.Count) return;

            _currentStep = _stepQueue[_currentStepIndex];

            OnValueChanged?.Invoke(_currentStep.CurrentValue);
            OnStepChanged?.Invoke(_currentStep);

            _feedbackDirector?.ScheduleCue(_currentStep);
        }

        private void CommitMeasurement()
        {
            switch (_currentStep.Phase)
            {
                case ExamPhase.OD_Sphere: _data.MeasuredOD.Sphere = _currentStep.CurrentValue; break;
                case ExamPhase.OD_Cylinder: _data.MeasuredOD.Cylinder = _currentStep.CurrentValue; break;
                case ExamPhase.OD_Axis: _data.MeasuredOD.Axis = _currentStep.CurrentValue; break;
                case ExamPhase.OS_Sphere: _data.MeasuredOS.Sphere = _currentStep.CurrentValue; break;
                case ExamPhase.OS_Cylinder: _data.MeasuredOS.Cylinder = _currentStep.CurrentValue; break;
                case ExamPhase.OS_Axis: _data.MeasuredOS.Axis = _currentStep.CurrentValue; break;
            }
        }

        private void FinalizeSession()
        {
            _isActive = false;

            bool allPassed = true;
            bool allPerfect = true;

            for (int i = 0; i < _stepQueue.Count; i++)
            {
                var step = _stepQueue[i];
                float dist = Mathf.Abs(step.CurrentValue - step.TargetValue);
                if (dist > step.Tolerance) allPassed = false;
                if (dist > step.PerfectTolerance) allPerfect = false;
            }

            PrescriptionTicket ticket = _data.GenerateTicket(allPerfect, allPassed);
            OnAllStepsComplete?.Invoke(ticket);
        }
    }
}
