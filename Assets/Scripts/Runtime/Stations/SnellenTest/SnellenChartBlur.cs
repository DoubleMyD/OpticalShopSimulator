using UnityEngine;

namespace Blocks.Gameplay.Stations
{
    /// <summary>
    /// Attached to the Snellen chart mesh on the far wall. Drives the UnsharpMask / Blur
    /// shader properties based on proximity to target values from EyeTestSession.
    /// Handles both isotropic defocus blur (Sphere) and directional astigmatic smear (CYL & AXIS).
    /// </summary>
    public class SnellenChartBlur : MonoBehaviour
    {
        [SerializeField] private Renderer _renderer;

        [Header("Shader Settings")]
        [SerializeField] private string blurPropertyName = "_BlurAmount";
        [SerializeField] private string astigmatismPowerName = "_AstigmatismPower";
        [SerializeField] private string astigmatismAngleName = "_AstigmatismAngle";
        [SerializeField] private float startBlurAmount = 0.5f;

        private Material _material;
        private float _currentBlurAmount = 0f;

        private bool _hasAstigPowerProp;
        private bool _hasAstigAngleProp;

        private void Awake()
        {
            if (_renderer == null) _renderer = GetComponent<Renderer>();

            if (_renderer == null || _renderer.sharedMaterial == null)
            {
                Debug.LogError($"[SnellenChartBlur] No Renderer or Material found on {gameObject.name}.", this);
                enabled = false;
                return;
            }

            // Instance material to avoid modifying shared project asset at runtime
            _material = _renderer.material;

            _hasAstigPowerProp = _material.HasProperty(astigmatismPowerName);
            _hasAstigAngleProp = _material.HasProperty(astigmatismAngleName);

            _currentBlurAmount = startBlurAmount;
            if (_material.HasProperty(blurPropertyName))
            {
                _material.SetFloat(blurPropertyName, _currentBlurAmount);
            }
        }

        private void OnEnable()
        {
            SnellenTestSession.OnStepChanged += UpdateFromStep;
            SnellenTestSession.OnValueChanged += UpdateFromValue;
        }

        private void OnDisable()
        {
            SnellenTestSession.OnStepChanged -= UpdateFromStep;
            SnellenTestSession.OnValueChanged -= UpdateFromValue;
        }

        private void UpdateFromStep(ExamStepInfo step)
        {
            if (_material == null) return;

            float distance = Mathf.Abs(step.CurrentValue - step.TargetValue);
            float tolerance = Mathf.Max(0.01f, step.Tolerance);

            // Normalized proximity: 0.0 = perfect match, 1.0 = out of range
            float proximity = Mathf.Clamp01(distance / (tolerance * 3f));
            float smoothFactor = Mathf.SmoothStep(0f, 1f, proximity);

            switch (step.Phase)
            {
                case ExamPhase.OD_Sphere:
                case ExamPhase.OS_Sphere:
                    _currentBlurAmount = smoothFactor;
                    if (_material.HasProperty(blurPropertyName))
                        _material.SetFloat(blurPropertyName, _currentBlurAmount);
                    break;

                case ExamPhase.OD_Cylinder:
                case ExamPhase.OS_Cylinder:
                    if (_hasAstigPowerProp)
                    {
                        _material.SetFloat(astigmatismPowerName, smoothFactor);
                    }
                    else if (_material.HasProperty(blurPropertyName))
                    {
                        // Fallback: modulate blur amount if separate astigmatism property not present
                        _material.SetFloat(blurPropertyName, Mathf.Max(_currentBlurAmount * 0.4f, smoothFactor));
                    }
                    break;

                case ExamPhase.OD_Axis:
                case ExamPhase.OS_Axis:
                    if (_hasAstigAngleProp)
                    {
                        _material.SetFloat(astigmatismAngleName, step.CurrentValue);
                    }
                    else if (_material.HasProperty(blurPropertyName))
                    {
                        // Fallback: modulate blur amount by angle discrepancy
                        _material.SetFloat(blurPropertyName, Mathf.Max(_currentBlurAmount * 0.3f, smoothFactor * 0.8f));
                    }
                    break;
            }
        }

        private void UpdateFromValue(float currentValue)
        {
            var session = SnellenTestSession.Active;
            if (session == null || session.Data == null) return;
            UpdateFromStep(session.CurrentStep);
        }
    }
}
