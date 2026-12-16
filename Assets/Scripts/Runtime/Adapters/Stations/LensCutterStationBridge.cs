using OpticalShop.Adapters.Composition;
using OpticalShop.Domain.Stations;
using OpticalShop.Domain.Stations.Cutter;
using UnityEngine;

namespace OpticalShop.Adapters.Stations
{
    /// <summary>
    /// Unity bridge for the Lens Cutter Workbench (GDD Section 7).
    /// Connects 3D cutting chamber, spindle motor, magnetic tool rack, and cutter testine wear/shatter.
    /// </summary>
    public class LensCutterStationBridge : StationBridgeBase<LensCutterSession>
    {
        [Header("Workbench Spindle Visuals")]
        [SerializeField] private Transform _spindleTransform;

        [Header("Tool Wear Status LEDs")]
        [SerializeField] private Light _ledGreen;
        [SerializeField] private Light _ledYellow;
        [SerializeField] private Light _ledRed;

        [Header("Output Tray & Feedback")]
        [Tooltip("Optional tray anchor where the finished cut lens appears.")]
        [SerializeField] private Transform _outputTrayTransform;

        [Tooltip("Optional finished-lens mesh spawned on successful cut.")]
        [SerializeField] private GameObject _cutLensPrefab;

        [Tooltip("Optional raw lens mesh destroyed on shatter.")]
        [SerializeField] private GameObject _shatterLensPrefab;

        [Tooltip("Optional lens GameObject destroyed on shatter catastrophe.")]
        [SerializeField] private GameObject _activeShatterLensInstance;

        /// <summary>Current wear of the mounted testina head (0-1), or -1 when no session is active.</summary>
        public float CurrentWearPercentage => ActiveSession?.ActiveHead?.WearPercentage ?? -1f;

        public void SetupCutterJob(string frameId, string lensId, int materialTier, TestinaHead activeHead = null)
        {
            var session = new LensCutterSession(activeHead, GameCompositionRoot.Instance?.RandomProvider);
            session.LoadMaterials(frameId, lensId, materialTier);
            StartSession(session);
            UpdateLedIndicators();
        }

        private void Update()
        {
            if (!IsSessionActive) return;

            if (ActiveSession.IsCutting)
            {
                // Drive cutting progress (use case plays completion chime when available)
                var useCase = GameCompositionRoot.Instance?.LensCutUseCase;
                if (useCase != null) useCase.Tick(ActiveSession, Time.deltaTime);
                else ActiveSession.TickCut(Time.deltaTime);

                // Spin cutter spindle visual
                if (_spindleTransform != null)
                {
                    _spindleTransform.Rotate(Vector3.forward, 720f * Time.deltaTime);
                }

                if (ActiveSession.IsCutComplete)
                {
                    SpawnFinishedLens();
                    var outcome = MinigameOutcome.Success(0m, 10, true, "Taglio lenti completato con successo.");
                    CompleteSession(outcome);
                    return;
                }
            }
            else if (ActiveSession.IsShattered)
            {
                // Shatter is set synchronously inside StartCut() — IsCutting is already false here.
                DestroyActiveLens();
                var outcome = MinigameOutcome.Failure("Lente frantumata durante il taglio a causa di usura critica o materiale errato.", 0);
                CompleteSession(outcome);
                return;
            }

            UpdateLedIndicators();
        }

        public void StartCutting()
        {
            if (!IsSessionActive) return;

            var useCase = GameCompositionRoot.Instance?.LensCutUseCase;
            if (useCase != null)
            {
                useCase.StartCut(ActiveSession);
            }
            else
            {
                ActiveSession.StartCut();
            }

            UpdateLedIndicators();
        }

        public void SwapTestinaHead(TestinaHead newHead)
        {
            if (newHead == null || (ActiveSession != null && ActiveSession.IsCutting)) return;

            if (ActiveSession != null)
            {
                ActiveSession.EquipHead(newHead);
            }
            UpdateLedIndicators();
        }

        public void EjectWorkbenchItemsForSaveSafety()
        {
            ActiveSession?.ClearSlotsOnSave();
        }

        private void UpdateLedIndicators()
        {
            if (ActiveSession?.ActiveHead == null)
            {
                SetLeds(false, false, true); // Red: no head
                return;
            }

            var led = ActiveSession.ActiveHead.LedIndicator;
            SetLeds(led == SpindleLedColor.Green, led == SpindleLedColor.Yellow, led == SpindleLedColor.Red);
        }

        private void SetLeds(bool green, bool yellow, bool red)
        {
            if (_ledGreen != null) _ledGreen.enabled = green;
            if (_ledYellow != null) _ledYellow.enabled = yellow;
            if (_ledRed != null) _ledRed.enabled = red;
        }

        private void SpawnFinishedLens()
        {
            if (_cutLensPrefab == null || _outputTrayTransform == null) return;
            var lens = Instantiate(_cutLensPrefab, _outputTrayTransform);
            lens.transform.localPosition = Vector3.zero;
            _activeShatterLensInstance = lens;
        }

        private void DestroyActiveLens()
        {
            if (_activeShatterLensInstance != null)
            {
                Destroy(_activeShatterLensInstance);
                _activeShatterLensInstance = null;
            }
        }
    }
}
