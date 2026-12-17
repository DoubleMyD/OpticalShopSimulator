using System.Collections.Generic;
using UnityEngine;

namespace Blocks.Gameplay.Core
{
    /// <summary>
    /// A Player Addon that manages interactions with objects in the world (IInteractable).
    /// It detects targets via raycast (look) and proximity (nearby), manages the "focus" state,
    /// and triggers interactions via input or collision.
    /// </summary>
    public class InteractionAddon : MonoBehaviour, IPlayerAddon
    {
        private const int MaxRaycastHits = 10;
        public const float CanonicalRaycastDistance = 2.5f;

        private struct RaycastHitComparer : System.Collections.Generic.IComparer<RaycastHit>
        {
            public int Compare(RaycastHit x, RaycastHit y) => x.distance.CompareTo(y.distance);
        }

        private static readonly RaycastHitComparer s_RaycastHitComparer = new RaycastHitComparer();

        #region Fields & Properties

        [Header("Detection Settings")]
        [Tooltip("The layer mask that defines which objects are considered interactable.")]
        [SerializeField] private LayerMask interactionLayer;

        [Tooltip("The maximum distance from the camera for raycast-based interactions.")]
        [SerializeField] private float raycastDistance = CanonicalRaycastDistance;

        [Tooltip("The radius of the sphere around the player for proximity-based interactions.")]
        [SerializeField] private float proximityRadius = 2f;

        [Tooltip("A global cooldown in seconds between interactions to prevent spamming.")]
        [SerializeField] private float interactionCooldown = 0.2f;

        [Tooltip("Normalized screen coordinates. (0.5, 0.5) is dead center; (0.5, 0.4) is slightly lower.")]
        [SerializeField] private Vector2 viewportCrosshairPosition = new Vector2(0.5f, 0.4f);

        [Header("Listening To")]
        [Tooltip("GameEvent raised when the player presses the interaction button.")]
        [SerializeField] private GameEvent onInteractPressed;

        public bool IsEnabled { get; set; } = true;
        public float RaycastDistance => raycastDistance;
        public IInteractable CurrentFocusedInteractable => m_CurrentFocusedInteractable;

        private Camera m_MainCamera;
        private IInteractable m_CurrentFocusedInteractable;
        private float m_CooldownTimer;
        private readonly Collider[] m_ProximityColliders = new Collider[20];
        private readonly RaycastHit[] m_RaycastHits = new RaycastHit[10];

        [Header("UI Events")]
        [Tooltip("Raised when a new interactable gains focus. Passes the interaction prompt text.")]
        [SerializeField] private StringEvent onFocusEnter;

        [Tooltip("Raised when focus is lost or moves to a different object.")]
        [SerializeField] private GameEvent onFocusExit;

        public StringEvent OnFocusEnter => onFocusEnter;
        public GameEvent OnFocusExit => onFocusExit;
        public GameEvent OnInteractPressed => onInteractPressed;

        /// <summary>Returns the current viewport crosshair position for external coordinate conversion.</summary>
        public Vector2 ViewportCrosshairPosition => viewportCrosshairPosition;

        private string m_LastEvaluatedPrompt = string.Empty;

        #endregion

        #region IPlayerAddon Implementation

        /// <summary>
        /// Called when the addon is attached to a player GameObject.
        /// </summary>
        public void Initialize(GameObject playerObject) { }

        /// <summary>
        /// Called when the player is ready to play.
        /// </summary>
        public void OnPlayerSpawn()
        {
            m_MainCamera = Camera.main;
            onInteractPressed?.RegisterListener(TryInteract);
            IsEnabled = true;
        }

        /// <summary>
        /// Called when the player object is destroyed.
        /// </summary>
        public void OnPlayerDespawn()
        {
            onInteractPressed?.UnregisterListener(TryInteract);
            ClearFocus();
        }

        #endregion

        #region Unity Methods

        private void Update()
        {
            if (!IsEnabled) return;

            if (m_CooldownTimer > 0)
            {
                m_CooldownTimer -= Time.deltaTime;
            }

            FindBestInteractable();
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (!IsEnabled || m_CooldownTimer > 0) return;

            if (hit.gameObject.TryGetComponent<IInteractable>(out var interactable))
            {
                if (interactable.TriggerMode == InteractionTriggerMode.OnCharacterControllerHit && interactable.CanInteract(gameObject))
                {
                    interactable.Interact(gameObject);
                    m_CooldownTimer = interactionCooldown;
                }
            }
        }

        #endregion

        #region Private Methods

        public void ClearFocus()
        {
            m_CurrentFocusedInteractable = null;
            m_LastEvaluatedPrompt = string.Empty;
        }

        private void FindBestInteractable()
        {
            if (m_MainCamera == null) return;

            var interactables = new List<IInteractable>();

            static bool IsPhysicsBased(InteractionTriggerMode mode)
            {
                return mode == InteractionTriggerMode.OnCharacterControllerHit ||
                       mode == InteractionTriggerMode.OnTriggerEnter ||
                       mode == InteractionTriggerMode.OnRigidbodyCollision;
            }

            Ray ray = m_MainCamera.ViewportPointToRay(new Vector3(viewportCrosshairPosition.x, viewportCrosshairPosition.y, 0f));

            int rayHitCount = Physics.RaycastNonAlloc(ray, m_RaycastHits, raycastDistance, interactionLayer);

            // 2. Sort hits by distance (closest first)
            System.Array.Sort(m_RaycastHits, 0, rayHitCount, s_RaycastHitComparer);

            for (int i = 0; i < rayHitCount; i++)
            {
                var hit = m_RaycastHits[i];
                var raycastTarget = hit.collider.GetComponentInParent<IInteractable>();
                if (raycastTarget != null && !IsPhysicsBased(raycastTarget.TriggerMode))
                {
                    if (!interactables.Contains(raycastTarget))
                    {
                        interactables.Add(raycastTarget);
                    }
                }

                // Line-of-sight occlusion: solid child colliders block view to anything behind them
                if (!hit.collider.isTrigger)
                {
                    break;
                }
            }

            int hitCount = Physics.OverlapSphereNonAlloc(transform.position, proximityRadius, m_ProximityColliders, interactionLayer);
            for (int i = 0; i < hitCount; i++)
            {
                var col = m_ProximityColliders[i];
                var proximityTarget = col.GetComponentInParent<IInteractable>();
                if (proximityTarget != null &&
                    !interactables.Contains(proximityTarget) &&
                    !IsPhysicsBased(proximityTarget.TriggerMode) &&
                    proximityTarget.UseProximityDetection)
                {
                    interactables.Add(proximityTarget);
                }
            }

            IInteractable bestTarget = null;
            int highestPriority = int.MinValue;

            foreach (var candidate in interactables)
            {
                if (!candidate.CanBeFocused(gameObject)) continue;

                if (bestTarget == null || candidate.Priority > highestPriority)
                {
                    bestTarget = candidate;
                    highestPriority = candidate.Priority;
                }
            }

            string currentPrompt = bestTarget != null ? bestTarget.InteractionPromptText : string.Empty;

            if (bestTarget != m_CurrentFocusedInteractable || currentPrompt != m_LastEvaluatedPrompt)
            {
                if (bestTarget != m_CurrentFocusedInteractable && m_CurrentFocusedInteractable != null)
                {
                    onFocusExit?.Raise();
                }

                m_CurrentFocusedInteractable = bestTarget;
                m_LastEvaluatedPrompt = currentPrompt;

                if (m_CurrentFocusedInteractable != null)
                {
                    onFocusEnter?.Raise(currentPrompt);
                }
            }
        }

        private void TryInteract()
        {
            if (!IsEnabled || m_CooldownTimer > 0 || m_CurrentFocusedInteractable == null)
            {
                if (!IsEnabled) Debug.Log("[InteractionAddon.TryInteract] IsEnabled=false");
                else if (m_CooldownTimer > 0) Debug.Log($"[InteractionAddon.TryInteract] cooldown={m_CooldownTimer:F2}s remaining");
                //else Debug.Log("[InteractionAddon.TryInteract] no focused target");
                return;
            }

            if (m_CurrentFocusedInteractable.TriggerMode != InteractionTriggerMode.OnButtonPress)
            {
                Debug.Log($"[InteractionAddon.TryInteract] TriggerMode={m_CurrentFocusedInteractable.TriggerMode} (need OnButtonPress) on '{(m_CurrentFocusedInteractable as MonoBehaviour)?.name ?? "unknown"}'");
                return;
            }

            bool canInteract = m_CurrentFocusedInteractable.CanInteract(gameObject);
            //Debug.Log($"[InteractionAddon.TryInteract] target={(m_CurrentFocusedInteractable as MonoBehaviour)?.name ?? "unknown"}, CanInteract={canInteract}");

            if (!canInteract)
            {
                m_CurrentFocusedInteractable.InteractionFailed(gameObject);
                m_CooldownTimer = interactionCooldown;
                return;
            }

            m_CurrentFocusedInteractable.Interact(gameObject);
            //Debug.Log($"[InteractionAddon.TryInteract] -> Interact() called on '{(m_CurrentFocusedInteractable as MonoBehaviour)?.name ?? "unknown"}'");
            m_CooldownTimer = interactionCooldown;
        }

        #endregion
    }
}
