using System.Collections.Generic; // Added to fix the List<> error
using UnityEngine;
using UnityEngine.UIElements;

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
        [SerializeField]  private UIDocument m_uidocument;

        [Header("Debug")]
        [SerializeField] private bool debugForceShowUI = false; // Check this in the Inspector

        private VisualElement _root;
        private VisualElement _mainPanel;
        private Label _valueLabel;
        private VisualElement _toleranceRing;
        private Button _confirmButton;
        private Button _stopButton;
        private bool _panelVisible; // tracks whether UI is currently shown on screen

        private void Awake()
        {
            m_uidocument = GetComponent<UIDocument>();
            if (m_uidocument == null || m_uidocument.rootVisualElement == null)
            {
                Debug.LogError("[EyeTestUIOverlay] UIDocument or rootVisualElement is null. Check that 'UI Source File' is linked in the UIDocument inspector.", this);
                enabled = false;
                return;
            }

            m_uidocument.sortingOrder = 20;

            _root = m_uidocument.rootVisualElement;

            _mainPanel = _root.Q<VisualElement>("eyeTestPanel");
            Debug.Log($"[DEBUG] Panel found: {_mainPanel != null}");
            _mainPanel.style.position = Position.Absolute;
            _mainPanel.style.left = 0;
            _mainPanel.style.top = 0;
            _mainPanel.style.right = 0;
            _mainPanel.style.bottom = 0;

            // Debug: show all child names in UXML for troubleshooting

            List<VisualElement> children = _root.Query().ToList();
            string childNames = string.Join(", ", children.ConvertAll(e => $"[{e.name}]"));
            //Debug.Log($"[EyeTestUIOverlay] UXML root has children: {childNames}", this);

            // Find elements from UXML — Q() searches by name attribute
            _valueLabel = _root.Q<Label>("lensValue");
            if (_valueLabel == null) Debug.LogError("[EyeTestUIOverlay] Could not find 'lensValue' label in UXML. Make sure the element has a name attribute set (not just an id or class).", this);

            _toleranceRing = _root.Q<VisualElement>("toleranceRing");
            if (_toleranceRing == null) Debug.LogError("[EyeTestUIOverlay] Could not find 'toleranceRing' element in UXML. Same fix as above.", this);

            _confirmButton = _root.Q<Button>("confirmButton");
            if (_confirmButton != null)
            {
                _confirmButton.clicked += OnConfirmButtonClicked;
            }

            _stopButton = _root.Q<Button>("stopButton");
            if (_stopButton != null)
            {
                _stopButton.clicked += OnCancelButtonClicked;
            }

            _mainPanel.style.display = DisplayStyle.None;
        }

        private void Start()
        {
            // If debug is checked, force the panel to show immediately
            if (debugForceShowUI && _mainPanel != null)
            {
                _mainPanel.style.display = DisplayStyle.Flex;
                _panelVisible = true;

                // Optional: Hardcode some dummy text so it doesn't just say whatever is in the UXML
                if (_valueLabel != null) _valueLabel.text = "-2.5 D (Debug)";
            }
        }

        private void OnEnable()
        {
            Debug.Log("[EyeTestUIOverlay] OnEnable: Subscribing to EyeTestSession events.");
            EyeTestSession.OnValueChanged += UpdateFromSession;
            EyeTestSession.OnTicketGenerated += OnTicketReceived;
        }

        private void OnDisable()
        {
            EyeTestSession.OnValueChanged -= UpdateFromSession;
            EyeTestSession.OnTicketGenerated -= OnTicketReceived;
        }

        /// <summary>
        /// Called by EyeTestSession.OnValueChanged event. First call shows the panel (session start).
        /// Subsequent calls update values during active session.
        /// </summary>
        private void UpdateFromSession(float currentValue)
        {
            //Debug.Log($"[EyeTestUIOverlay] UpdateFromSession received value: {currentValue}. Current visibility: {_panelVisible}");
            if (!_panelVisible)
            {
                //Debug.Log("[EyeTestUIOverlay] Showing panel now.");
                // Session just started — show panel
                _mainPanel.style.display = DisplayStyle.Flex;
                _panelVisible = true;
            }

            _valueLabel.text = $"{currentValue:F1} D";

            if (_toleranceRing != null)
            {
                var session = EyeTestSession.Active;
                if (session != null && session.Data != null)
                {
                    float distance = Mathf.Abs(currentValue - session.Data.TargetPrescriptionValue);
                    float tolerance = GetToleranceForCurrentLevel();

                    UpdateRingColor(distance, tolerance);
                }
            }
        }

        private void UpdateRingColor(float distance, float tolerance)
        {
            _toleranceRing?.RemoveFromClassList("ring-status--success");
            _toleranceRing?.RemoveFromClassList("ring-status--warning");
            _toleranceRing?.RemoveFromClassList("ring-status--danger");

            if (distance <= 0.1f)
                _toleranceRing?.AddToClassList("ring-status--success");
            else if (distance <= tolerance)
                _toleranceRing?.AddToClassList("ring-status--warning");
            else
                _toleranceRing?.AddToClassList("ring-status--danger");
        }

        private float GetToleranceForCurrentLevel()
        {
            int level = 1; // TODO: get from ReputationManager
            if (level >= 5) return 0.5f;
            if (level >= 3) return 2f;
            return 5f;
        }

        private void OnTicketReceived(PrescriptionTicket ticket) => HidePanel();

        // Confirm button: accept current dial value and complete the test
        private void OnConfirmButtonClicked()
        {
            var active = EyeTestSession.Active;
            if (active == null) return;

            var dial = FindAnyObjectByType<PhoropterDial>();
            if (dial == null || dial.gameObject.GetComponent<DiopterHandler>() == null)
            {
                Debug.LogWarning("[EyeTestUIOverlay] No DiopterHandler found to read value from.", this);
                return;
            }

            var currentDiopter = dial.gameObject.GetComponent<DiopterHandler>().CurrentDiopter;
            var ticket = active.Complete(currentDiopter);
            active.End();

            HidePanel();
        }

        // Cancel button: abandon test without saving any value
        private void OnCancelButtonClicked()
        {
            if (EyeTestSession.Active != null)
            {
                EyeTestSession.Active.Cancel();
                HidePanel();
            }
        }

        /// <summary>
        /// Called by EyeTestSession.OnTicketGenerated to hide the panel after completion.
        /// </summary>
        public void HidePanel()
        {
            _mainPanel.style.display = DisplayStyle.None;
            _panelVisible = false;
        }
    }
}
