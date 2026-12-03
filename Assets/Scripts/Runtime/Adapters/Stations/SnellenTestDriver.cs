using OpticalShop.Domain.Customers;
using OpticalShop.Domain.Stations.Snellen;
using UnityEngine;

namespace OpticalShop.Adapters.Stations
{
    /// <summary>
    /// Inspector-driven test harness for the Snellen Eye Exam minigame.
    /// Drives all 3 phases (Sphere OD/OS, Cylinder, Axis) via keys or inspector buttons.
    /// Uses UnityEngine.InputSystem so it works with projects targeting the new Input System.
    /// </summary>
    [RequireComponent(typeof(SnellenStationBridge))]
    public class SnellenTestDriver : MonoBehaviour
    {
        [Header("Target Prescription")]
        [Tooltip("Phase 1: Sphere OD value (e.g. -2.50)")]
        [SerializeField] private float targetSphere = -2.50f;

        [Tooltip("Phase 2: Cylinder value (e.g. -1.00)")]
        [SerializeField] private float targetCylinder = -1.00f;

        [Tooltip("Phase 3: Axis dial angle in degrees (e.g. 75)")]
        [SerializeField] private float targetAxis = 75f;

        [Header("Debug Settings")]
        [Tooltip("Shop reputation level used when initializing the exam")]
        [SerializeField] public int shopRepLevel = 3;

        private SnellenStationBridge _bridge;
#if ENABLE_INPUT_SYSTEM
        private UnityEngine.InputSystem.Keyboard _kb;
#endif

        private void Awake() => _bridge = GetComponent<SnellenStationBridge>();

        private void OnEnable()
        {
#if ENABLE_INPUT_SYSTEM
            _kb = UnityEngine.InputSystem.Keyboard.current;
#endif
        }

        #region Inspector Buttons

        [ContextMenu("Start Exam (Phase 1+)")]
        public void StartExam() => StartExam(shopRepLevel);

        /// <summary>Direct-start with explicit shopRepLevel — bypasses serialized field.</summary>
        [ContextMenu("Start Exam (repLevel override)")]
        public void StartExamExplicit(int repLevel) => StartExam(repLevel);

        private void StartExam(int shopRepLevel)
        {
            var rx = new Prescription(
                targetSphere,
                targetSphere,
                targetCylinder,
                targetCylinder,
                (int)targetAxis,
                (int)targetAxis,
                isMeasured: true,
                isPerfectFit: false);
            _bridge.InitializeExam(rx, shopRepLevel);
        }

        [ContextMenu("Advance Phase ->")]
        public void Btn_Advance()
        {
            if (_bridge == null) return;
            _bridge.AdvancePhase();
        }

        [ContextMenu("Insert Sphere +0.50")]
        public void Btn_IncSphere()
        {
            if (_bridge == null) return;
            _bridge.InsertTrialSphere(0.5f);
        }

        [ContextMenu("Insert Sphere -0.50")]
        public void Btn_DecSphere()
        {
            if (_bridge == null) return;
            _bridge.InsertTrialSphere(-0.5f);
        }

        [ContextMenu("Insert Cylinder +0.50")]
        public void Btn_IncCylinder()
        {
            if (_bridge == null) return;
            _bridge.InsertTrialCylinder(0.5f);
        }

        [ContextMenu("Insert Cylinder -0.50")]
        public void Btn_DecCylinder()
        {
            if (_bridge == null) return;
            _bridge.InsertTrialCylinder(-0.5f);
        }

        [ContextMenu("Rotate Axis Dial +10deg")]
        public void Btn_RotAxisCW()
        {
            if (_bridge == null) return;
            _bridge.RotateAxisDial(10);
        }

        [ContextMenu("Rotate Axis Dial -10deg")]
        public void Btn_RotAxisCCW()
        {
            if (_bridge == null) return;
            _bridge.RotateAxisDial(-10);
        }

        #endregion

        private void Update()
        {
            if (_bridge == null) return;
#if !ENABLE_INPUT_SYSTEM
            return;
#endif
            if (_kb == null) return;

            // Space: start exam (only when no session is active)
            if (_kb.spaceKey.isPressed && !_bridge.IsSessionActive)
                StartExam();

            // Enter: advance phase
            if (_kb.enterKey.wasPressedThisFrame)
                Btn_Advance();

            // Arrow keys: sphere adjustment
            if (_kb.upArrowKey.wasPressedThisFrame)
                Btn_IncSphere();
            if (_kb.downArrowKey.wasPressedThisFrame)
                Btn_DecSphere();

            // Q/E: axis dial rotation (10-degree detents)
            if (_kb.qKey.wasPressedThisFrame)
                Btn_RotAxisCCW();
            if (_kb.eKey.wasPressedThisFrame)
                Btn_RotAxisCW();
        }
    }
}
