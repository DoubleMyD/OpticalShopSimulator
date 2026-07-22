using UnityEngine;

namespace Blocks.Gameplay.Stations
{
    /// <summary>
    /// Attached to the Snellen chart mesh on the far wall. Drives the UnsharpMask shader's BlurAmount
    /// property based on proximity to target prescription value from EyeTestSession.
    /// </summary>
    public class SnellenChartBlur : MonoBehaviour
    {
        [SerializeField] private Renderer _renderer;

        [Header("Shader Settings")]
        [SerializeField] private string shaderPropertyName = "_BlurAmount";
        [SerializeField] private float startBlurAmount = 0f;

        private Material _material;
        private float _currentBlurAmount = 0f;

        private void Awake()
        {
            if (_renderer == null || _renderer.sharedMaterial == null)
            {
                Debug.LogError($"[SnellenChartBlur] No Renderer or Material found on {gameObject.name}. Ensure the chart has a MeshRenderer with an assigned material.", this);
                enabled = false;
                return;
            }

            _material = _renderer.sharedMaterial;

            _currentBlurAmount = startBlurAmount;
            _material.SetFloat(shaderPropertyName, _currentBlurAmount);

        }

        private void OnEnable()
        {
            EyeTestSession.OnValueChanged += UpdateBlurFromSession;
        }

        private void OnDisable()
        {
            EyeTestSession.OnValueChanged -= UpdateBlurFromSession;
        }


        /// <summary>
        /// Called by EyeTestSession.OnValueChanged event. Computes blur amount from current dial vs target.
        /// </summary>
        private void UpdateBlurFromSession(float currentValue)
        {
            var session = EyeTestSession.Active;
            if (session == null || session.Data == null) return;

            float distance = Mathf.Abs(currentValue - session.Data.TargetPrescriptionValue);
            float tolerance = GetToleranceForCurrentLevel();

            // Proximity: 0.0 = perfect match, >=tolerance = fully blurred
            float proximity = Mathf.Clamp01(distance / (tolerance * 4f)); // normalize by 4x tolerance

            // Map proximity to blur amount using a smooth curve
            _currentBlurAmount = Mathf.SmoothStep(0f, 1f, proximity);

            // Apply to shader if material exists
            if (_material != null)
                _material.SetFloat(shaderPropertyName, _currentBlurAmount);

            //Debug.Log($"[SnellenChartBlur] Value={currentValue:F1}, Target={session.Data.TargetPrescriptionValue:F1}, Blur={_currentBlurAmount:F2}");
        }

        // Helper for tolerance — mirrors EyeTestSession logic
        private float GetToleranceForCurrentLevel()
        {
            var phaseManager = PhaseManager.Instance;
            if (phaseManager == null) return 5f; // default Rep 1

            int level = 1; // TODO: get from ReputationManager
            if (level >= 5) return 0.5f;
            if (level >= 3) return 2f;
            return 5f;
        }
    }
}
