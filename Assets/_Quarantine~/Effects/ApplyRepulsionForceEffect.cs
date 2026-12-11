using System.Collections;
using Blocks.Gameplay.Core;
using UnityEngine;

namespace Blocks.Gameplay.Platformer
{
    /// <summary>
    /// An interaction effect that applies a repulsive force to the interactor, pushing them directly away
    /// from the direction they are facing. This is useful for creating bounce pads or traps that knock the player back.
    /// The force is applied via the <see cref="IMovementController"/> interface for player characters
    /// or through physics for other objects.
    /// </summary>
    public class ApplyRepulsionForceEffect : MonoBehaviour, IInteractionEffect
    {
        #region Fields & Properties


        [Header("Effect Settings")]
        [Tooltip("The priority of this effect in the interaction chain. Higher values are executed first.")]
        [SerializeField] private int priority = 0;
        [Tooltip("When this effect should be applied.")]
        [SerializeField] private EffectTiming timing = EffectTiming.OnSuccess;


        [Tooltip("The magnitude of the initial force impulse to apply to the interactor.")]
        [SerializeField] private float forceMagnitude = 10f;

        [Tooltip("The type of force to apply. Impulse provides a sudden, instantaneous push.")]
        [SerializeField] private ForceMode forceMode = ForceMode.Impulse;

        public int Priority => priority;

        public EffectTiming Timing => timing;

        #endregion

        #region Public Methods

        /// <summary>
        /// Applies a repulsive force that pushes the interactor backward (opposite to their facing direction).
        /// The force direction is calculated as the negative of the character's forward vector, creating a knockback effect.
        /// </summary>
        /// <param name="interactor">The GameObject that initiated the interaction (receives the repulsion force).</param>
        /// <param name="interactable">The GameObject being interacted with (this effect's owner).</param>
        /// <returns>Coroutine enumerator for effect execution.</returns>
        public IEnumerator ApplyEffect(GameObject interactor, GameObject interactable)
        {
            var bodyDirection = interactor.GetComponent<IBodyDirection>();
            var forceApplier = interactor.GetComponent<IExternalForce>();

            if (bodyDirection != null && forceApplier != null)
            {
                // Player character: repulsion direction is opposite to their facing direction
                Vector3 forceVector = -bodyDirection.Forward * forceMagnitude;
                forceApplier.ApplyExternalForce(forceVector);
            }
            else if (interactor.TryGetComponent<Rigidbody>(out var rb))
            {
                // For rigidbody objects, repulsion direction is away from this effect's transform
                Vector3 direction = (interactor.transform.position - transform.position).normalized;
                direction.y = 0f;
                rb.AddForce(direction * forceMagnitude, forceMode);
            }
            else
            {
                Debug.LogWarning($"Interactor '{interactor.name}' has neither IBodyDirection/IExternalForce nor a Rigidbody component. Cannot apply repulsion force.", interactor);
            }

            yield return null;
        }

        /// <summary>
        /// Cancels the effect. This effect has no ongoing state to cancel.
        /// </summary>
        /// <param name="interactor">The GameObject that initiated the interaction.</param>
        public void CancelEffect(GameObject interactor) { }

        #endregion
    }
}
