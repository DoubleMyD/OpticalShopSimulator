using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic; // Added to fix the List<> error

namespace Blocks.Gameplay.Stations
{
    /// <summary>
    /// UI Toolkit overlay panel for the Snellen Eye Test minigame. Uses a UIDocument component
    /// attached to a scene GameObject (not instantiated at runtime). Shows current lens value,
    /// tolerance ring visual, and Stop button. Visible only during active session.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class EyeTestUIOverlay : MonoBehaviour
    {
        private UIDocument _document;
        private VisualElement _root;
        private Label _valueLabel;
        private VisualElement _toleranceRing;

        private void Awake()
        {
            _document = GetComponent<UIDocument>();
            if (_document == null || _document.rootVisualElement == null)
            {
                Debug.LogError("[EyeTestUIOverlay] UIDocument or rootVisualElement is null. Check that 'UI Source File' is linked in the UIDocument inspector.", this);
                enabled = false;
                return;
            }

            _root = _document.rootVisualElement;

            // Debug: show all child names in UXML for troubleshooting
            List<VisualElement> children = _root.Query().ToList();
            string childNames = string.Join(", ", children.ConvertAll(e => $"[{e.name}]"));
            Debug.Log($"[EyeTestUIOverlay] UXML root has children: {childNames}", this);

            // Find elements from UXML — Q() searches by name attribute
            _valueLabel = _root.Q<Label>("lensValue");
            if (_valueLabel == null) Debug.LogError("[EyeTestUIOverlay] Could not find 'lensValue' label in UXML. Make sure the element has a name attribute set (not just an id or class).", this);

            _toleranceRing = _root.Q<VisualElement>("toleranceRing");
            if (_toleranceRing == null) Debug.LogError("[EyeTestUIOverlay] Could not find 'toleranceRing' element in UXML. Same fix as above.", this);

            _root.style.display = DisplayStyle.None; // hidden by default
        }

        private void OnEnable()
        {
            EyeTestSession.OnValueChanged += UpdateFromSession;
        }

        private void OnDisable()
        {
            EyeTestSession.OnValueChanged -= UpdateFromSession;
        }

        /// <summary>
        /// Called by EyeTestSession.OnValueChanged event to update all UI elements.
        /// </summary>
        private void UpdateFromSession(float currentValue)
        {
            if (_root.style.display == DisplayStyle.None) return; // not active session

            _valueLabel.text = $"{currentValue:F1} D";

            if (_toleranceRing != null)
            {
                var session = EyeTestSession.Active;
                if (session != null && session.Data != null)
                {
                    float distance = Mathf.Abs(currentValue - session.Data.TargetPrescriptionValue);
                    float tolerance = GetToleranceForCurrentLevel();

                    // Set ring color based on proximity to target
                    UpdateRingColor(distance, tolerance);
                }
            }
        }

        private void UpdateRingColor(float distance, float tolerance)
        {
            _toleranceRing?.RemoveFromClassList("green-ring");
            _toleranceRing?.RemoveFromClassList("yellow-ring");
            _toleranceRing?.RemoveFromClassList("red-ring");

            if (distance <= 0.1f)
                _toleranceRing?.AddToClassList("green-ring");
            else if (distance <= tolerance)
                _toleranceRing?.AddToClassList("yellow-ring");
            else
                _toleranceRing?.AddToClassList("red-ring");
        }

        private float GetToleranceForCurrentLevel()
        {
            int level = 1; // TODO: get from ReputationManager
            if (level >= 5) return 0.5f;
            if (level >= 3) return 2f;
            return 5f;
        }

        /// <summary>
        /// Called by EyeTestSession.OnTicketGenerated to hide the panel after completion.
        /// </summary>
        public void HidePanel()
        {
            _root.style.display = DisplayStyle.None;
        }
    }
}
