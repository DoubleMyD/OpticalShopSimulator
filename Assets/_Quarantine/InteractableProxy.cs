using UnityEngine;

namespace Blocks.Gameplay.Core
{
    /// <summary>
    /// Acts as a bridge between a Collider on a child/separate GameObject and the actual IInteractable script.
    /// This allows you to define custom colliders for interactions without heavy physics lookups.
    /// </summary>
    public class InteractableProxy : MonoBehaviour, IInteractable
    {
        [Tooltip("The actual MonoBehaviour that implements IInteractable. Drag it here from the hierarchy.")]
        [SerializeField] private MonoBehaviour targetInteractable;

        private IInteractable m_Target;

        private void Awake()
        {
            m_Target = targetInteractable as IInteractable;

            if(targetInteractable == null)
            {
                Debug.LogError($"[InteractableProxy] The target assigned on {gameObject.name} is null!", this);
            }
            else if (m_Target == null && targetInteractable != null)
            {
                Debug.LogError($"[InteractableProxy] The target assigned on {gameObject.name} does not implement IInteractable!", this);
            }
        }

        // --- IInteractable Implementation pass-throughs ---

        public InteractionTriggerMode TriggerMode => m_Target != null ? m_Target.TriggerMode : InteractionTriggerMode.OnButtonPress;

        public int Priority => m_Target != null ? m_Target.Priority : 0;

        public string InteractionPromptText => m_Target != null ? m_Target.InteractionPromptText : string.Empty;

        public bool UseProximityDetection => m_Target != null && m_Target.UseProximityDetection;

        public bool CanBeFocused(GameObject interactor)
        {
            return m_Target != null && m_Target.CanBeFocused(interactor);
        }

        public bool CanInteract(GameObject interactor)
        {
            return m_Target != null && m_Target.CanInteract(interactor);
        }

        public void Interact(GameObject interactor)
        {
            m_Target?.Interact(interactor);
        }

        public void InteractionFailed(GameObject interactor)
        {
            m_Target?.InteractionFailed(interactor);
        }
    }
}