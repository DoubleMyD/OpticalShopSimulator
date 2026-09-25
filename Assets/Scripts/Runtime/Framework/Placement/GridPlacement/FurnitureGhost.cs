using UnityEngine;

namespace Blocks.Gameplay.Placement.GridPlacement
{
    public class FurnitureGhost : MonoBehaviour
    {
        [Tooltip("Material used when placement is valid")]
        public Material validMaterial;
        [Tooltip("Material used when placement is invalid (overlapping)")]
        public Material invalidMaterial;
        [Tooltip("Renderers to apply the ghost materials to")]
        public MeshRenderer[] targetRenderers;


        [Tooltip("Layers that block placement (e.g., walls, other furniture)")]
        public LayerMask obstacleMask;

        public bool IsValid { get; private set; }

        private BoxCollider[] m_Colliders;
        private readonly Collider[] m_OverlapResults = new Collider[4];

        private void Awake()
        {
            m_Colliders = GetComponentsInChildren<BoxCollider>();
            // Must be a trigger: a solid collider would push the CharacterController
            // when the ghost overlaps the player, causing them to be launched.
            foreach (var collider in m_Colliders)
            {
                collider.isTrigger = true;
            }
        }

        private void Update()
        {
            CheckValidity();
            UpdateVisuals();
        }

        private void CheckValidity()
        {
            if (m_Colliders == null || m_Colliders.Length == 0) return;

            // Compute world-space center and half extents
            Vector3 center = transform.TransformPoint(m_Colliders[0].center);
            Vector3 halfExtents = Vector3.Scale(m_Colliders[0].size, transform.lossyScale) * 0.5f;

            // Shrink XZ slightly to avoid edge grazing on walls.
            // Shrink Y more aggressively and raise the center so the check starts
            // above the placement surface — this prevents the floor from being
            // detected as an obstacle when the ghost is resting on it.
            const float xzShrink = 0.9f;
            const float yShrink = 0.7f;
            float yLift = halfExtents.y * (1f - yShrink); // shift up by the removed bottom margin

            Vector3 shrunkHalf = new Vector3(
                halfExtents.x * xzShrink,
                halfExtents.y * yShrink,
                halfExtents.z * xzShrink
            );
            Vector3 liftedCenter = center + transform.up * yLift;

            int hitCount = Physics.OverlapBoxNonAlloc(
                liftedCenter,
                shrunkHalf,
                m_OverlapResults,
                transform.rotation,
                obstacleMask,
                QueryTriggerInteraction.Ignore
            );

            bool hasObstacle = false;
            if (hitCount > 0)
            {
                for (int i = 0; i < hitCount; i++)
                {
                    // Ignore our own colliders (e.g. child objects of the ghost)
                    if (m_OverlapResults[i].transform.IsChildOf(transform))
                        continue;

                    hasObstacle = true;
                    Debug.Log($"[FurnitureGhost] Blocked by: {m_OverlapResults[i].gameObject.name} (Layer: {LayerMask.LayerToName(m_OverlapResults[i].gameObject.layer)})");
                }
            }

            IsValid = !hasObstacle;
        }

        private void UpdateVisuals()
        {
            Material targetMat = IsValid ? validMaterial : invalidMaterial;
            if (targetMat == null || targetRenderers == null) return;

            foreach (var r in targetRenderers)
            {
                if (r != null)
                {
                    r.sharedMaterial = targetMat;
                }
            }
        }
    }
}
