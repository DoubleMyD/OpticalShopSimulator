using OpticalShop.Adapters.Composition;
using OpticalShop.Domain.Stations.Repair;
using UnityEngine;

namespace OpticalShop.Adapters.Stations
{
    /// <summary>
    /// Interactive test harness for the Repair Bench (Arch-023).
    /// Drives all 3 micro-task types and the strict Single Attempt Rule (GDD Decision D8).
    /// Hotkeys: [1] Start Loose Screw, [2] Attempt Loose Screw (green zone 0.40-0.60),
    /// [3] Start Bent Frame, [4] Attempt Bent Frame miss (single attempt rule),
    /// [5] Start Broken Arm, [6] Attempt Broken Arm (>= 0.85 success).
    /// Uses UnityEngine.InputSystem.
    /// </summary>
    [RequireComponent(typeof(RepairBenchStationBridge))]
    public class RepairBenchTestDriver : MonoBehaviour
    {
        [Header("Test Precision Values")]
        [Tooltip("Precision submitted for Loose Screw (green zone 0.40-0.60)")]
        [SerializeField] private float looseScrewPrecision = 0.50f;
        [Tooltip("Precision submitted for Bent Frame miss test (outside 0.45-0.55)")]
        [SerializeField] private float bentFrameMissPrecision = 0.20f;
        [Tooltip("Precision submitted for Broken Arm (>= 0.85)")]
        [SerializeField] private float brokenArmPrecision = 0.95f;

        private RepairBenchStationBridge _bridge;
#if ENABLE_INPUT_SYSTEM
        private UnityEngine.InputSystem.Keyboard _kb;
#endif

        private void Awake()
        {
            _bridge = GetComponent<RepairBenchStationBridge>();
        }

        private void OnEnable()
        {
#if ENABLE_INPUT_SYSTEM
            _kb = UnityEngine.InputSystem.Keyboard.current;
#endif
        }

        #region Inspector Buttons

        [ContextMenu("Start Loose Screw Job")]
        public void StartLooseScrew()
        {
            _bridge.StartRepairJob(RepairTaskType.LooseScrew);
            Debug.Log("[RepairBenchTestDriver] Loose Screw job started (green zone 0.40-0.60).");
        }

        [ContextMenu("Start Bent Frame Job")]
        public void StartBentFrame()
        {
            _bridge.StartRepairJob(RepairTaskType.BentFrame);
            Debug.Log("[RepairBenchTestDriver] Bent Frame job started (center target 0.45-0.55).");
        }

        [ContextMenu("Start Broken Arm Job")]
        public void StartBrokenArm()
        {
            _bridge.StartRepairJob(RepairTaskType.BrokenArm);
            Debug.Log("[RepairBenchTestDriver] Broken Arm job started (success >= 0.85).");
        }

        [ContextMenu("Attempt Loose Screw (precision 0.50)")]
        public void AttemptLooseScrew() => Attempt("Loose Screw", looseScrewPrecision);

        [ContextMenu("Attempt Bent Frame MISS (precision 0.20, single attempt rule)")]
        public void AttemptBentFrameMiss() => Attempt("Bent Frame MISS", bentFrameMissPrecision);

        [ContextMenu("Attempt Broken Arm (precision 0.95)")]
        public void AttemptBrokenArm() => Attempt("Broken Arm", brokenArmPrecision);

        private void Attempt(string label, float precision)
        {
            if (!(_bridge is { IsSessionActive: true }))
            {
                Debug.Log($"[RepairBenchTestDriver] {label}: no active session — start a job first.");
                return;
            }

            _bridge.AttemptRepairAction(precision);
            Debug.Log($"[RepairBenchTestDriver] {label}: submitted precision {precision:F2}. " +
                      $"Wallet: ${GameCompositionRoot.Instance?.WalletRepository?.GetWallet()?.Balance}, " +
                      $"XP: {GameCompositionRoot.Instance?.ReputationRepository?.GetReputationEngine()?.CurrentXP}");
        }

        #endregion

        private void Update()
        {
#if !ENABLE_INPUT_SYSTEM
            return;
#endif
            if (_kb == null) return;

            if (_kb.digit1Key.wasPressedThisFrame) StartLooseScrew();
            if (_kb.digit2Key.wasPressedThisFrame) AttemptLooseScrew();
            if (_kb.digit3Key.wasPressedThisFrame) StartBentFrame();
            if (_kb.digit4Key.wasPressedThisFrame) AttemptBentFrameMiss();
            if (_kb.digit5Key.wasPressedThisFrame) StartBrokenArm();
            if (_kb.digit6Key.wasPressedThisFrame) AttemptBrokenArm();
        }
    }
}