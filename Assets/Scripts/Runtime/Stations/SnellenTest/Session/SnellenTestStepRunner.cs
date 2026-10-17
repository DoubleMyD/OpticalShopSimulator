using System;
using System.Collections.Generic;
using Blocks.Gameplay.Stations.SnellenTest.Data;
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
        private ExamStepInfo _currentStep;

        private bool _isActive;
        private bool _allStepsPassed;
        private bool _allStepsPerfect;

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
            _allStepsPassed = true;
            _allStepsPerfect = true;
            _isActive = true;

            ActivateCurrentStep();
        }

        // ── Input API (called by EyeTestSession which owns WheelDetentInput) ──

        public void HandleScrollDelta(int notchDelta)
        {
            if (!_isActive) return;

            Debug.Log($"[SnellenTestStepRunner] current step increment is {_currentStep.StepIncrement}");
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

            float dist = Mathf.Abs(_currentStep.CurrentValue - _currentStep.TargetValue);
            if (dist > _currentStep.Tolerance) _allStepsPassed = false;
            if (dist > _currentStep.PerfectTolerance) _allStepsPerfect = false;

            _currentStepIndex++;

            if (_currentStepIndex < _stepQueue.Count)
                ActivateCurrentStep();
            else
                FinalizeSession();
        }

        // ── Internal step management ──────────────────────────────────────────

        private void BuildStepQueue()
        {
            _stepQueue.Clear();
            int rep = EconomyManager.Instance != null ? EconomyManager.Instance.ReputationLevel : 1;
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
            PrescriptionTicket ticket = _data.GenerateTicket(_allStepsPerfect, _allStepsPassed);
            OnAllStepsComplete?.Invoke(ticket);
        }
    }
}
