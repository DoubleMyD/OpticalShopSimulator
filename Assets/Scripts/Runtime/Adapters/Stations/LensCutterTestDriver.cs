using OpticalShop.Adapters.Composition;
using OpticalShop.Domain.Stations;
using OpticalShop.Domain.Stations.Cutter;
using UnityEngine;

namespace OpticalShop.Adapters.Stations
{
    /// <summary>
    /// Interactive test harness for the Lens Cutter Station (Arch-021).
    /// Hotkeys: [1] fresh head (15 cuts), [2] worn head (5/15 cuts), [3] exhausted head (0 cuts -> 75% shatter
    /// risk per GDD 7.2: shatter only triggers on exhausted or under-tiered heads),
    /// [Space] start cut, [R] magnetic tool swap (fresh head). Uses UnityEngine.InputSystem.
    /// </summary>
    [RequireComponent(typeof(LensCutterStationBridge))]
    public class LensCutterTestDriver : MonoBehaviour
    {
        [Header("Debug Settings")]
        [Tooltip("Material tier used when loading a cut job (head must be >= tier to avoid shatter risk).")]
        [SerializeField] private int materialTier = 1;

        private LensCutterStationBridge _bridge;
#if ENABLE_INPUT_SYSTEM
        private UnityEngine.InputSystem.Keyboard _kb;
#endif

        private void Awake() => _bridge = GetComponent<LensCutterStationBridge>();

        private void OnEnable()
        {
#if ENABLE_INPUT_SYSTEM
            _kb = UnityEngine.InputSystem.Keyboard.current;
#endif
        }

        #region Inspector Buttons

        [ContextMenu("Load Job: Fresh Head (15 cuts)")]
        public void LoadFreshHeadJob() => LoadJob(new TestinaHead(TestinaType.Steel));

        [ContextMenu("Load Job: Worn Head (5/15 cuts)")]
        public void LoadWornHeadJob() => LoadJob(new TestinaHead(TestinaType.Steel, 5));

        [ContextMenu("Load Job: Exhausted Head (0/15 cuts -> 75% shatter risk)")]
        public void LoadCriticalHeadJob() => LoadJob(new TestinaHead(TestinaType.Steel, 0));

        [ContextMenu("Start Cutting")]
        public void Btn_StartCutting() => _bridge.StartCutting();

        [ContextMenu("Tool Swap (fresh head)")]
        public void Btn_ToolSwap() => _bridge.SwapTestinaHead(new TestinaHead(TestinaType.Steel));

        private void LoadJob(TestinaHead head)
        {
            _bridge.SetupCutterJob("frame_test_01", "lens_test_01", materialTier, head);
        }

        #endregion

        private void Update()
        {
#if !ENABLE_INPUT_SYSTEM
            return;
#endif
            if (_kb == null) return;

            // [1] Fresh head, [2] Worn head, [3] Critical head
            if (_kb.digit1Key.wasPressedThisFrame) LoadFreshHeadJob();
            if (_kb.digit2Key.wasPressedThisFrame) LoadWornHeadJob();
            if (_kb.digit3Key.wasPressedThisFrame) LoadCriticalHeadJob();

            // [Space]: start cut (only when a loaded job is idle)
            if (_kb.spaceKey.wasPressedThisFrame && _bridge.IsSessionActive && !ActiveSessionIsCutting)
                Btn_StartCutting();

            // [R]: magnetic tool swap
            if (_kb.rKey.wasPressedThisFrame) Btn_ToolSwap();
        }

        private bool ActiveSessionIsCutting =>
            _bridge != null && _bridge.ActiveSession != null && _bridge.ActiveSession.IsCutting;
    }
}