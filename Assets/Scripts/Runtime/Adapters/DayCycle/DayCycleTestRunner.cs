using OpticalShop.Adapters.Composition;
using OpticalShop.Domain.DayCycle;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OpticalShop.Adapters.DayCycleLoop
{
    /// <summary>
    /// Interactive test runner for Arch-019 (TestScene_DayCycle.unity).
    /// Visualizes day/night lighting, DoorSign color, and provides debug hotkeys
    /// to fast-forward the 480s operational clock and 60s Closing Grace period.
    /// </summary>
    public class DayCycleTestRunner : MonoBehaviour
    {
        [Header("Scene Visual References")]
        [SerializeField] private Light _sunLight;
        [SerializeField] private Renderer _doorSignRenderer;

        [Header("OnGui Settings")]
        [SerializeField] private float _yStart = 20f;
        [SerializeField] private float _xStart = 20f;
        [SerializeField] private float _yStep = 30f;
        [SerializeField] private float _boxWidth = 430f;
        [SerializeField] private float _boxHeight = 180f;

        private bool _subscribed;
        private bool _simulateCustomerInGrace;

        public void Configure(Light sunLight, Renderer doorSignRenderer)
        {
            _sunLight = sunLight;
            _doorSignRenderer = doorSignRenderer;
        }

        private void Start()
        {
            TrySubscribe();
            RefreshVisuals();
        }

        private void OnDestroy()
        {
            var eventBus = GameCompositionRoot.Instance?.EventBus;
            if (eventBus != null && _subscribed)
            {
                eventBus.Unsubscribe<PhaseChangedDomainEvent>(OnPhaseChanged);
                eventBus.Unsubscribe<DayAdvancedDomainEvent>(OnDayAdvanced);
            }
        }

        private void TrySubscribe()
        {
            if (_subscribed) return;
            var eventBus = GameCompositionRoot.Instance?.EventBus;
            if (eventBus != null)
            {
                eventBus.Subscribe<PhaseChangedDomainEvent>(OnPhaseChanged);
                eventBus.Subscribe<DayAdvancedDomainEvent>(OnDayAdvanced);
                _subscribed = true;
            }
        }

        private void OnPhaseChanged(PhaseChangedDomainEvent evt)
        {
            Debug.Log($"[DayCycleTestRunner] Phase changed: {evt.PreviousPhase} -> {evt.NewPhase} (Day {evt.DayNumber})");
            RefreshVisuals();
        }

        private void OnDayAdvanced(DayAdvancedDomainEvent evt)
        {
            Debug.Log($"[DayCycleTestRunner] Day advanced: Day {evt.CompletedDay} -> Day {evt.NewDay}");
            _simulateCustomerInGrace = false;
            RefreshVisuals();
        }

        private void RefreshVisuals()
        {
            var dayCycle = GameCompositionRoot.Instance?.DayCycleRepository?.GetDayCycle();
            if (dayCycle == null) return;

            if (_sunLight != null)
            {
                switch (dayCycle.CurrentPhase)
                {
                    case DayPhase.Morning:
                        _sunLight.intensity = 1.0f;
                        _sunLight.color = new Color(1.0f, 0.95f, 0.85f);
                        break;
                    case DayPhase.Open:
                        _sunLight.intensity = 1.3f;
                        _sunLight.color = Color.white;
                        break;
                    case DayPhase.Night:
                        _sunLight.intensity = 0.25f;
                        _sunLight.color = new Color(0.35f, 0.45f, 0.85f);
                        break;
                }
            }

            if (_doorSignRenderer != null)
            {
                _doorSignRenderer.material.color = dayCycle.IsOpen ? Color.green : Color.red;
            }
        }

        private void Update()
        {
            TrySubscribe();

            var compRoot = GameCompositionRoot.Instance;
            if (compRoot == null) return;

            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.oKey.wasPressedThisFrame)
            {
                var res = compRoot.OpenShopUseCase.Execute();
                Debug.Log(res.IsSuccess ? "[DayCycleTestRunner] Debug [O]: Shop OPENED" : $"[DayCycleTestRunner] {res.Error}");
            }
            else if (keyboard.tKey.wasPressedThisFrame)
            {
                Debug.Log("[DayCycleTestRunner] Debug [T]: Fast-forwarding 470s...");
                compRoot.TickClockUseCase.Execute(470f, _simulateCustomerInGrace ? 1 : 0);
            }
            else if (keyboard.gKey.wasPressedThisFrame)
            {
                _simulateCustomerInGrace = !_simulateCustomerInGrace;
                Debug.Log($"[DayCycleTestRunner] Debug [G]: Simulate active customer in grace = {_simulateCustomerInGrace}");
            }
            else if (keyboard.nKey.wasPressedThisFrame)
            {
                Debug.Log("[DayCycleTestRunner] Debug [N]: Fast-forwarding 65s to Night...");
                compRoot.TickClockUseCase.Execute(65f, 0);
            }
            else if (keyboard.bKey.wasPressedThisFrame)
            {
                var saveRes = compRoot.SaveGameUseCase.Execute("save_slot_01");
                var advRes = compRoot.AdvanceDayUseCase.Execute();
                Debug.Log($"[DayCycleTestRunner] Debug [B]: Save={saveRes.IsSuccess}, AdvanceDay={advRes.IsSuccess}");
            }
        }

        private void OnGUI()
        {
            var dayCycle = GameCompositionRoot.Instance?.DayCycleRepository?.GetDayCycle();
            string status = dayCycle != null
                ? $"Day {dayCycle.CurrentDay} | Phase: {dayCycle.CurrentPhase} | Timer: {dayCycle.OperationalTimerRemaining:F1}s | Grace: {dayCycle.IsGraceWindowActive} ({dayCycle.ClosingGraceTimerRemaining:F1}s)"
                : "Initializing...";

            int i = 1;
            GUI.Box(new Rect(_xStart, _yStart + _yStep * i++, _boxWidth, _boxHeight), "Arch-019: Day Cycle & Macro Loop Test Runner", GUI.skin.box);
            GUI.Label(new Rect(_xStart, _yStart + _yStep * i++, _boxWidth, _boxHeight), status, GUI.skin.label);
            GUI.Label(new Rect(_xStart, _yStart + _yStep * i++, _boxWidth, _boxHeight), "Walk to DoorSign (Green/Red) or Bed & press [E]", GUI.skin.label);
            GUI.Label(new Rect(_xStart, _yStart + _yStep * i++, _boxWidth, _boxHeight), "Debug [O]: Open Shop (Morning -> Open)", GUI.skin.label);
            GUI.Label(new Rect(_xStart, _yStart + _yStep * i++, _boxWidth, _boxHeight), "Debug [T]: Advance +470s (Trigger Closing Grace / Night)", GUI.skin.label);
            GUI.Label(new Rect(_xStart, _yStart + _yStep * i++, _boxWidth, _boxHeight), $"Debug [G]: Toggle Simulated Customer in Grace ({_simulateCustomerInGrace})", GUI.skin.label);
            GUI.Label(new Rect(_xStart, _yStart + _yStep * i++, _boxWidth, _boxHeight), "Debug [N]: Advance +65s (Force Night Phase)", GUI.skin.label);
            GUI.Label(new Rect(_xStart, _yStart + _yStep * i++, _boxWidth, _boxHeight), "Debug [B]: Sleep in Bed (Atomic Save + Next Day)", GUI.skin.label);
        }
    }
}
