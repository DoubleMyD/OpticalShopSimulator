using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OpticalShop.Adapters.DayCycleLoop
{
    /// <summary>
    /// Simple trigger-based interactable for TestScene_DayCycle (DoorSign and Bed).
    /// Listens for [E] when the player is inside the trigger collider.
    /// </summary>
    public class DayCycleInteractable : MonoBehaviour
    {
        public enum InteractionType
        {
            DoorSignOpenShop,
            BedSleepAndAdvanceDay
        }

        [SerializeField] private InteractionType _interactionType;
        [SerializeField] private string _promptMessage = "Premi [E] per interagire";
        [SerializeField] private FpsHudViewAdapter _hudAdapter;

        private bool _playerInRange;

        public void Configure(InteractionType type, string promptMessage, FpsHudViewAdapter hudAdapter)
        {
            _interactionType = type;
            _promptMessage = promptMessage;
            _hudAdapter = hudAdapter;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player") || other.GetComponent<CharacterController>() != null)
            {
                _playerInRange = true;
                _hudAdapter?.SetInteractionPrompt(true, _promptMessage);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Player") || other.GetComponent<CharacterController>() != null)
            {
                _playerInRange = false;
                _hudAdapter?.SetInteractionPrompt(false, string.Empty);
            }
        }

        private void Update()
        {
            if (!_playerInRange) return;

            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.eKey.wasPressedThisFrame)
            {
                ExecuteInteraction();
            }
        }

        public void ExecuteInteraction()
        {
            var compRoot = GameCompositionRoot.Instance;
            if (compRoot == null) return;

            if (_interactionType == InteractionType.DoorSignOpenShop)
            {
                var res = compRoot.OpenShopUseCase.Execute();
                if (res.IsSuccess)
                {
                    Debug.Log("[DayCycleInteractable] DoorSign flipped -> Shop OPEN!");
                    _hudAdapter?.SetInteractionPrompt(false, string.Empty);
                }
                else
                {
                    Debug.LogWarning($"[DayCycleInteractable] Cannot open shop: {res.Error}");
                }
            }
            else if (_interactionType == InteractionType.BedSleepAndAdvanceDay)
            {
                var saveRes = compRoot.SaveGameUseCase.Execute("save_slot_01");
                if (saveRes.IsSuccess)
                {
                    Debug.Log($"[DayCycleInteractable] Atomic Save succeeded (Slot: {saveRes.Value.SlotKey}, Day: {saveRes.Value.InGameDay}).");
                }
                else
                {
                    Debug.LogWarning($"[DayCycleInteractable] Save failed: {saveRes.Error}");
                }

                var advRes = compRoot.AdvanceDayUseCase.Execute();
                if (advRes.IsSuccess)
                {
                    Debug.Log("[DayCycleInteractable] Slept in bed -> Advanced to next Morning!");
                    _hudAdapter?.SetInteractionPrompt(false, string.Empty);
                }
                else
                {
                    Debug.LogWarning($"[DayCycleInteractable] Cannot advance day: {advRes.Error}");
                }
            }
        }
    }
}
