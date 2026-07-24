using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Blocks.Gameplay.Core
{
    /// <summary>
    /// A versatile, interactable object whose behavior is defined by attaching one or more
    /// <see cref="IInteractionEffect"/> components. This modular approach allows for creating complex interactions
    /// (e.g., granting an item, playing a sound, and then despawning) by combining simple, reusable effect scripts.
    /// </summary>
    public class ModularInteractable : MonoBehaviour, IInteractable
    {
        #region Fields & Properties

        /// <summary>
        /// Gets the method by which this interaction is triggered (e.g., button press, collision).
        /// </summary>
        public InteractionTriggerMode TriggerMode => triggerMode;

        /// <summary>
        /// Gets the priority of this interactable. When multiple interactables are detected,
        /// the one with the highest priority value is chosen as the focus.
        /// </summary>
        public int Priority => priority;

        /// <summary>
        /// Gets the text to display on the UI prompt when this object is focused.
        /// Returns an empty string for interactions that are not triggered by a button press.
        /// </summary>
        public string InteractionPromptText =>
            triggerMode == InteractionTriggerMode.OnButtonPress ? promptText : string.Empty;

        public bool UseProximityDetection => useProximityDetection;

        [Header("Interaction Settings")]
        [Tooltip("Defines how the interaction is triggered (e.g., on button press, collision, or gaining focus).")]
        [SerializeField] private InteractionTriggerMode triggerMode = InteractionTriggerMode.OnButtonPress;

        [Tooltip("The priority of this interactable. Higher numbers are prioritized when multiple interactables are in range.")]
        [SerializeField] private int priority;

        [Tooltip("The text that will be displayed on the UI when this interactable is in focus.")]
        [SerializeField] private string promptText = "Interact";

        [Tooltip("Cooldown in seconds between automatic interactions (e.g., for OnCollision) to prevent spamming.")]
        [SerializeField] private float autoInteractionCooldown = 0.5f;

        [Tooltip("If true, this object can only be interacted with once. After the first interaction completes, it becomes non-interactable.")]
        [SerializeField] private bool interactOnce;

        [SerializeField] private bool useProximityDetection = true;

        [Header("Despawn Settings")]
        [Tooltip("If true, the object will hide itself after being interacted with.")]
        [SerializeField] private bool despawnAfterInteraction;

        [Tooltip("The delay in seconds before the object despawns after a successful interaction. A value of 0 will cause an immediate despawn.")]
        [SerializeField] private float despawnDelay = 3.0f;

        // Flag tracking whether this interactable has been used (for interactOnce behavior)
        private bool m_HasInteracted;

        // Cached list of all IInteractionEffect components attached to this object
        private List<IInteractionEffect> m_InteractionEffects;

        // Dictionary tracking currently running effects and their coroutines
        private readonly Dictionary<IInteractionEffect, Coroutine> m_RunningEffects = new Dictionary<IInteractionEffect, Coroutine>();

        // Coroutine tracking the current interaction effect processing
        private Coroutine m_ProcessEffectsCoroutine;

        // GameObject that initiated the current interaction
        private GameObject m_CurrentInteractor;

        // Flag tracking whether effects have been initialized
        private bool m_HasInitializedEffects;

        // Flag tracking whether despawn sequence is active
        private bool m_IsDespawnSequenceActive;

        // Flag tracking whether an interaction is currently active
        private bool m_IsInteractionActive;

        // Cooldown timer for automatic physics-based interactions
        private float m_CooldownTimer;

        #endregion

        #region Unity Methods

        /// <summary>
        /// Initializes the object when first enabled. Validates effects and resets state.
        /// </summary>
        private void Awake()
        {
            gameObject.SetActive(true);
            m_CooldownTimer = 0f;
            m_HasInteracted = false;
            m_IsDespawnSequenceActive = false;
            m_IsInteractionActive = false;

            // Validate that there are interaction effects attached
            var effects = GetComponents<IInteractionEffect>();
            if (effects == null || effects.Length == 0)
            {
                Debug.LogWarning($"[ModularInteractable] {gameObject.name}: No IInteractionEffect components attached. This interactable will have no effect.", this);
            }
        }

        /// <summary>
        /// Manages the cooldown timer for automatic interactions.
        /// </summary>
        private void Update()
        {
            if (m_CooldownTimer > 0)
            {
                m_CooldownTimer -= Time.deltaTime;
            }
        }

        /// <summary>
        /// Called by Unity's physics engine when another collider enters this object's trigger.
        /// If the trigger mode is set to OnTriggerEnter, this will initiate the interaction.
        /// </summary>
        private void OnTriggerEnter(Collider other)
        {
            if (triggerMode == InteractionTriggerMode.OnTriggerEnter && IsPlayer(other.gameObject))
            {
                Interact(other.gameObject);
            }
        }

        /// <summary>
        /// Called by Unity's physics engine when a collision occurs.
        /// If the trigger mode is set to OnRigidbodyCollision, this will initiate the interaction.
        /// </summary>
        private void OnCollisionEnter(Collision collision)
        {
            if (triggerMode == InteractionTriggerMode.OnRigidbodyCollision && IsPlayer(collision.gameObject))
            {
                Interact(collision.gameObject);
            }
        }

        #endregion

        #region Public Methods

        /// <summary>
        /// Determines if the object should even be detected by the raycast/proximity checks.
        /// </summary>
        public bool CanBeFocused(GameObject interactor)
        {
            // If the object is disabled or inactive, it cannot be focused.
            // You could also add logic here to check if the interactor has specific items required to even see the prompt.
            return this.enabled && gameObject.activeInHierarchy;
        }


        /// <summary>
        /// Determines if the specified interactor can currently interact with this object.
        /// </summary>
        public bool CanInteract(GameObject interactor)
        {
            bool hasCooldown = IsAutomaticPhysicsInteraction() && m_CooldownTimer > 0;
            bool hasBeenInteractedOnce = interactOnce && m_HasInteracted;
            return this.enabled && gameObject.activeInHierarchy && !m_IsInteractionActive && !hasCooldown && !hasBeenInteractedOnce;
        }

        /// <summary>
        /// Executes the primary interaction logic by processing all attached <see cref="IInteractionEffect"/> components.
        /// </summary>
        public void Interact(GameObject interactor)
        {
            if (interactor == null)
            {
                Debug.LogWarning($"[ModularInteractable] {gameObject.name}: Interact called with null interactor.", this);
                return;
            }

            if (!IsPlayer(interactor))
            {
                Debug.LogWarning($"[ModularInteractable] {gameObject.name}: Interactor '{interactor.name}' is not a player.", this);
                return;
            }

            if (!CanInteract(interactor))
            {
                return;
            }

            InitializeEffects();

            if (IsAutomaticPhysicsInteraction())
            {
                m_CooldownTimer = autoInteractionCooldown;
            }

            m_ProcessEffectsCoroutine = StartCoroutine(ProcessInteractionEffects(interactor, true));
        }

        /// <summary>
        /// Executes when the player attempts to interact, but CanInteract returns false.
        /// </summary>
        public void InteractionFailed(GameObject interactor)
        {
            // Prevent overlapping interaction processing if one is already running
            if (m_IsInteractionActive) return;

            InitializeEffects();

            // Pass false to indicate a failed interaction
            m_ProcessEffectsCoroutine = StartCoroutine(ProcessInteractionEffects(interactor, false));
        }

        /// <summary>
        /// Requests to hide this object after the configured delay.
        /// </summary>
        public void RequestDespawn()
        {
            if (m_IsDespawnSequenceActive)
            {
                Debug.LogWarning($"[ModularInteractable] {gameObject.name}: Despawn request ignored. Despawn sequence is already active.", this);
                return;
            }

            if (!gameObject.activeInHierarchy)
            {
                Debug.LogWarning($"[ModularInteractable] {gameObject.name}: Despawn request ignored. Object is not active.", this);
                return;
            }

            StartCoroutine(DestroySequence());
        }

        /// <summary>
        /// Gets a collection of all interaction effects that are currently being executed.
        /// </summary>
        public IEnumerable<IInteractionEffect> GetRunningEffects()
        {
            return m_RunningEffects.Keys;
        }

        /// <summary>
        /// Stops a specific, currently running interaction effect of a given type.
        /// </summary>
        public void StopEffect<T>() where T : class, IInteractionEffect
        {
            IInteractionEffect effectToStop = null;
            foreach (var effect in m_RunningEffects.Keys)
            {
                if (effect is T)
                {
                    effectToStop = effect;
                    break;
                }
            }

            if (effectToStop != null && m_RunningEffects.TryGetValue(effectToStop, out Coroutine coroutine))
            {
                StopCoroutine(coroutine);
                effectToStop.CancelEffect(m_CurrentInteractor);
                m_RunningEffects.Remove(effectToStop);
            }
            else
            {
                Debug.LogWarning($"[ModularInteractable] {gameObject.name}: Cannot stop effect of type {typeof(T).Name}. Effect is not currently running.", this);
            }
        }

        /// <summary>
        /// Stops all currently running interaction effects and cancels the entire interaction sequence.
        /// </summary>
        public void StopAllEffects()
        {
            if (!m_IsInteractionActive) return;
            if (m_ProcessEffectsCoroutine != null)
            {
                StopCoroutine(m_ProcessEffectsCoroutine);
            }

            var activeEffects = new List<KeyValuePair<IInteractionEffect, Coroutine>>(m_RunningEffects.Count);
            foreach (var kvp in m_RunningEffects)
            {
                activeEffects.Add(kvp);
            }

            foreach (var runningEffect in activeEffects)
            {
                StopCoroutine(runningEffect.Value);
                runningEffect.Key.CancelEffect(m_CurrentInteractor);
            }

            m_RunningEffects.Clear();
            m_IsInteractionActive = false;
            m_CurrentInteractor = null;
            m_ProcessEffectsCoroutine = null;
        }

        #endregion

        #region Private Methods

        private bool IsAutomaticPhysicsInteraction()
        {
            return triggerMode == InteractionTriggerMode.OnCharacterControllerHit ||
                   triggerMode == InteractionTriggerMode.OnTriggerEnter ||
                   triggerMode == InteractionTriggerMode.OnRigidbodyCollision;
        }

        /// <summary>
        /// Checks if the given GameObject is a player by tag or layer.
        /// Customize this for your project (e.g., check a specific component instead).
        /// </summary>
        private bool IsPlayer(GameObject obj) => obj.CompareTag("Player");

        /// <summary>
        /// Lazily initializes the list of interaction effects by finding all components that implement
        /// <see cref="IInteractionEffect"/> on this GameObject and sorting them by priority (highest first).
        /// </summary>
        private void InitializeEffects()
        {
            if (m_HasInitializedEffects) return;

            var effectsArray = GetComponents<IInteractionEffect>();
            m_InteractionEffects = new List<IInteractionEffect>(effectsArray);
            m_InteractionEffects.Sort((a, b) => b.Priority.CompareTo(a.Priority));

            if (m_InteractionEffects.Count == 0)
            {
                Debug.LogWarning($"[ModularInteractable] {gameObject.name}: No IInteractionEffect components found during initialization.", this);
            }

            m_HasInitializedEffects = true;
        }

        /// <summary>
        /// Coroutine that executes each attached <see cref="IInteractionEffect"/> sequentially in order of priority, filtering by success or failure.
        /// </summary>
        private IEnumerator ProcessInteractionEffects(GameObject interactor, bool isSuccess)
        {
            m_IsInteractionActive = true;
            m_CurrentInteractor = interactor;

            if (m_InteractionEffects == null || m_InteractionEffects.Count == 0)
            {
                Debug.LogWarning($"[ModularInteractable] {gameObject.name}: No interaction effects to process.", this);
                m_IsInteractionActive = false;
                m_CurrentInteractor = null;
                m_ProcessEffectsCoroutine = null;
                yield break;
            }

            foreach (var effect in m_InteractionEffects)
            {
                if (effect == null)
                {
                    Debug.LogWarning($"[ModularInteractable] {gameObject.name}: Encountered null effect in interaction effects list. Skipping.", this);
                    continue;
                }

                // Filter out effects that don't match the current interaction result
                bool runOnSuccess = isSuccess && (effect.Timing == EffectTiming.OnSuccess || effect.Timing == EffectTiming.Always);
                bool runOnFailure = !isSuccess && (effect.Timing == EffectTiming.OnFailure || effect.Timing == EffectTiming.Always);

                if (!runOnSuccess && !runOnFailure) continue;

                if (m_CurrentInteractor == null)
                {
                    Debug.LogWarning($"[ModularInteractable] {gameObject.name}: Interactor was destroyed during effect processing. Stopping remaining effects.", this);
                    break;
                }

                var effectRoutine = effect.ApplyEffect(interactor, this.gameObject);
                if (effectRoutine != null)
                {
                    Coroutine effectCoroutine = StartCoroutine(effectRoutine);
                    m_RunningEffects.Add(effect, effectCoroutine);
                    yield return effectCoroutine;
                    m_RunningEffects.Remove(effect);
                }
            }

            // Only trigger one-time state changes and despawns if the interaction was successful
            if (isSuccess)
            {
                if (interactOnce) m_HasInteracted = true;
                if (despawnAfterInteraction) RequestDespawn();
            }

            m_IsInteractionActive = false;
            m_CurrentInteractor = null;
            m_ProcessEffectsCoroutine = null;
        }

        /// <summary>
        /// Coroutine that handles the delayed hiding of this object.
        /// </summary>
        private IEnumerator DestroySequence()
        {
            m_IsDespawnSequenceActive = true;

            if (despawnDelay > 0f)
            {
                yield return new WaitForSeconds(despawnDelay);
            }

            if (this == null)
            {
                yield break;
            }

            gameObject.SetActive(false);
        }

        #endregion
    }
}
