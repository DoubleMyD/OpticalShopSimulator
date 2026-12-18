using OpticalShop.Domain.Stations.Snellen;
using UnityEngine;

namespace Blocks.Gameplay.Stations
{
    /// <summary>
    /// Attached to the Snellen chart mesh on the far wall. Drives the UnsharpMask / Blur
    /// shader properties based on proximity to target values from an instance-bound SnellenTestSession.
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
        private SnellenTestSession _boundSession;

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

            if (!_material.HasProperty(blurPropertyName))
            {
                Debug.LogWarning($"[SnellenChartBlur] Material '{_material.name}' (shader '{_material.shader.name}') on '{gameObject.name}' does not expose '{blurPropertyName}'. Wall chart blur will not update until a compatible blur shader is assigned.", this);
            }

            ResetShaderProperties();

            _currentBlurAmount = startBlurAmount;
            if (_material.HasProperty(blurPropertyName))
            {
                _material.SetFloat(blurPropertyName, _currentBlurAmount);
            }
        }

        public void BindSession(SnellenTestSession session)
        {
            if (_boundSession == session)
                return;

            UnbindSession();

            _boundSession = session;
            if (_boundSession != null)
            {
                _boundSession.OnStepChanged += UpdateFromStep;
                _boundSession.OnValueChanged += UpdateFromValue;

                if (_boundSession.IsActive && _boundSession.DomainSession != null)
                {
                    UpdateFromStep(_boundSession.CurrentStep);
                }
            }
        }

        public void UnbindSession()
        {
            if (_boundSession != null)
            {
                _boundSession.OnStepChanged -= UpdateFromStep;
                _boundSession.OnValueChanged -= UpdateFromValue;
                _boundSession = null;
            }

            ResetShaderProperties();
        }

        private void ResetShaderProperties()
        {
            _currentBlurAmount = 0f;
            if (_material == null) return;

            if (_material.HasProperty(blurPropertyName))
                _material.SetFloat(blurPropertyName, 0f);
            if (_hasAstigPowerProp)
                _material.SetFloat(astigmatismPowerName, 0f);
            if (_hasAstigAngleProp)
                _material.SetFloat(astigmatismAngleName, 0f);
        }

        private void OnDestroy()
        {
            UnbindSession();
        }

        private void UpdateFromStep(ExamStepInfo step)
        {
            if (_material == null) return;

            switch (step.Phase)
            {
                case ExamPhase.OD_Sphere:
                case ExamPhase.OS_Sphere:
                    {
                        float normalizedBlur = _boundSession?.DomainSession != null
                            ? Mathf.Clamp01(_boundSession.DomainSession.GetSphereBlurRadiusFraction() / 0.06f)
                            : Mathf.Clamp01(Mathf.Abs(step.CurrentValue - step.TargetValue) / 2.0f);
                        _currentBlurAmount = normalizedBlur;
                        if (_material.HasProperty(blurPropertyName))
                            _material.SetFloat(blurPropertyName, _currentBlurAmount);
                        break;
                    }

                case ExamPhase.OD_Cylinder:
                case ExamPhase.OS_Cylinder:
                    {
                        float cylDiff = Mathf.Abs(step.CurrentValue - step.TargetValue);
                        float cylFactor = Mathf.Clamp01(cylDiff / 2.0f);
                        if (_hasAstigPowerProp)
                        {
                            _material.SetFloat(astigmatismPowerName, cylFactor);
                        }
                        else if (_material.HasProperty(blurPropertyName))
                        {
                            _material.SetFloat(blurPropertyName, Mathf.Max(_currentBlurAmount * 0.4f, cylFactor));
                        }
                        break;
                    }

                case ExamPhase.OD_Axis:
                case ExamPhase.OS_Axis:
                    {
                        int angularDist = step.NoCylinderTarget
                            ? 0
                            : SnellenExamSession.ShortestAngularDistanceMod180(
                                Mathf.RoundToInt(step.CurrentValue),
                                Mathf.RoundToInt(step.TargetValue));
                        float axisFactor = Mathf.Clamp01(angularDist / 90f);

                        if (_hasAstigAngleProp)
                        {
                            _material.SetFloat(astigmatismAngleName, step.CurrentValue);
                        }
                        else if (_material.HasProperty(blurPropertyName))
                        {
                            _material.SetFloat(blurPropertyName, Mathf.Max(_currentBlurAmount * 0.3f, axisFactor * 0.8f));
                        }
                        break;
                    }
            }
        }

        private void UpdateFromValue(float currentValue)
        {
            if (_boundSession == null || _boundSession.Data == null) return;
            UpdateFromStep(_boundSession.CurrentStep);
        }
    }
}
