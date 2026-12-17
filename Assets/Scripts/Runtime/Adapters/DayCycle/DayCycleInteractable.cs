using OpticalShop.Adapters.Composition;
using OpticalShop.Adapters.UI;
using OpticalShop.Application.UI;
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
        [SerializeField] private string _promptMessage = UiStringKeys.PromptGenericInteract;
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
                var sleepRes = compRoot.SleepInOfficeBed("save_slot_01");
                if (sleepRes.IsSuccess)
                {
                    Debug.Log($"[DayCycleInteractable] Slept in bed -> Advanced Day {sleepRes.Value.CompletedDay} -> Day {sleepRes.Value.NewDay} ({sleepRes.Value.NewPhase}); saved atomically.");
                    _hudAdapter?.SetInteractionPrompt(false, string.Empty);
                }
                else
                {
                    Debug.LogWarning($"[DayCycleInteractable] Cannot sleep and advance day: {sleepRes.Error}");
                }
            }
        }
    }
}
