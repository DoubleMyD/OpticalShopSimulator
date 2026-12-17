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

        public bool IsOverlapClear { get; private set; } = true;
        public bool IsExternallyValid { get; private set; } = true;
        public bool IsValid => IsOverlapClear && IsExternallyValid;

        private BoxCollider[] m_Colliders;
        private readonly Collider[] m_OverlapResults = new Collider[8];

        private void Awake()
        {
            EnsureCollidersInitialized();
        }

        private void EnsureCollidersInitialized()
        {
            if (m_Colliders != null)
                return;

            m_Colliders = GetComponentsInChildren<BoxCollider>(true);
            // Must be a trigger: a solid collider would push the CharacterController
            // when the ghost overlaps the player, causing them to be launched.
            foreach (var collider in m_Colliders)
            {
                if (collider != null)
                    collider.isTrigger = true;
            }
        }

        public void SetExternalValidity(bool isValid)
        {
            IsExternallyValid = isValid;
            UpdateVisuals();
        }

        public bool RefreshOverlapCheck()
        {
            CheckValidity();
            UpdateVisuals();
            return IsOverlapClear;
        }

        public void GetWorldObstacleBox(out Vector3 center, out Vector3 worldSize)
        {
            EnsureCollidersInitialized();
            if (m_Colliders == null || m_Colliders.Length == 0 || m_Colliders[0] == null)
            {
                center = transform.position;
                worldSize = new Vector3(1.0f, 1.0f, 0.5f);
                return;
            }

            var col = m_Colliders[0];
            center = col.transform.TransformPoint(col.center);
            Vector3 scale = col.transform.lossyScale;
            worldSize = Vector3.Scale(
                col.size,
                new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
        }

        private void Update()
        {
            CheckValidity();
            UpdateVisuals();
        }

        private void CheckValidity()
        {
            EnsureCollidersInitialized();
            if (m_Colliders == null || m_Colliders.Length == 0 || m_Colliders[0] == null)
            {
                IsOverlapClear = true;
                return;
            }

            // Compute world-space center and half extents
            var col = m_Colliders[0];
            Vector3 center = col.transform.TransformPoint(col.center);
            Vector3 scale = col.transform.lossyScale;
            Vector3 halfExtents = Vector3.Scale(
                col.size,
                new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z))) * 0.5f;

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
                    if (m_OverlapResults[i] == null)
                        continue;

                    // Ignore our own colliders (e.g. child objects of the ghost)
                    if (m_OverlapResults[i].transform.IsChildOf(transform))
                        continue;

                    hasObstacle = true;
                    break;
                }
            }

            IsOverlapClear = !hasObstacle;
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
