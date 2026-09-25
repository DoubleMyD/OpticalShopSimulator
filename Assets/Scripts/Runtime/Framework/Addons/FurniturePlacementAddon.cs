using Blocks.Gameplay.Core;
using Blocks.Gameplay.Economy.Data;
using UnityEngine;

namespace Blocks.Gameplay.Placement.GridPlacement
{
    public class FurniturePlacementAddon : MonoBehaviour, IPlayerAddon
    {
        public LayerMask placementSurfaceMask;
        public float gridSize = 0.25f;
        public float maxPlacementDistance = 5.0f;

        public GameEvent onRotateFurniturePressed;
        public GameEvent onConfirmPlacementPressed;
        public GameEvent onCancelPlacementPressed;

        private GameObject m_PlayerObject;
        private Camera m_PlayerCamera;


        private SFurnitureItemDefinition m_CurrentItem;
        private FurnitureGhost m_CurrentGhost;
        private float m_CurrentYRotation = 0f;


        public bool IsPlacementActive => m_CurrentItem != null && m_CurrentGhost != null;

        public void Initialize(GameObject playerObject)
        {
            m_PlayerObject = playerObject;
            m_PlayerCamera = Camera.main;
        }

        public void OnPlayerSpawn()
        {
            onRotateFurniturePressed.RegisterListener(RotateFurniture);
            onConfirmPlacementPressed.RegisterListener(ConfirmPlacement);
            onCancelPlacementPressed.RegisterListener(CancelPlacement);
        }

        public void OnPlayerDespawn()
        {
            CancelPlacement();
            onRotateFurniturePressed.UnregisterListener(RotateFurniture);
            onConfirmPlacementPressed.UnregisterListener(ConfirmPlacement);
            onCancelPlacementPressed.UnregisterListener(CancelPlacement);
        }

        /// <summary>
        /// Called by the Laptop Hub or when picking up existing furniture.
        /// </summary>
        public void StartPlacement(SFurnitureItemDefinition item)
        {
            if (IsPlacementActive) CancelPlacement();

            if (item == null || item.ghostPrefab == null)
            {
                Debug.LogError("Cannot start placement: Invalid item or missing ghost prefab.");
                return;
            }

            m_CurrentItem = item;


            GameObject ghostObj = Instantiate(item.ghostPrefab);
            m_CurrentGhost = ghostObj.GetComponent<FurnitureGhost>();


            if (m_CurrentGhost == null)
            {
                Debug.LogError("Ghost prefab missing FurnitureGhost component.");
                Destroy(ghostObj);
                m_CurrentItem = null;
                return;
            }

            m_CurrentYRotation = 0f;
        }

        private void CancelPlacement()
        {
            if (m_CurrentGhost != null)
            {
                Destroy(m_CurrentGhost.gameObject);
                m_CurrentGhost = null;
            }
            m_CurrentItem = null;
        }

        private void Update()
        {
            if (!IsPlacementActive) return;

            UpdateGhostPosition();
        }

        private void RotateFurniture()
        {
            if (IsPlacementActive)
            {
                m_CurrentYRotation += 45f;
                if (m_CurrentYRotation >= 360f) m_CurrentYRotation -= 360f;
            }
        }


        private void UpdateGhostPosition()
        {
            Ray ray = new Ray(m_PlayerCamera.transform.position, m_PlayerCamera.transform.forward);


            if (Physics.Raycast(ray, out RaycastHit hit, maxPlacementDistance, placementSurfaceMask))
            {
                // Is this a floor (upward normal) or a wall (horizontal normal)?
                bool isFloor = Vector3.Dot(hit.normal, Vector3.up) > 0.9f;

                // Enforce constraints
                if (m_CurrentItem.placementConstraint == PlacementConstraint.FloorOnly && !isFloor)
                {
                    m_CurrentGhost.transform.position = new Vector3(0, -1000, 0); // hide it
                    return;
                }


                if (m_CurrentItem.placementConstraint == PlacementConstraint.WallOnly && isFloor)
                {
                    m_CurrentGhost.transform.position = new Vector3(0, -1000, 0); // hide it
                    return;
                }

                // Snap math
                Vector3 snappedPos;
                Quaternion targetRot;

                if (isFloor)
                {
                    // Snap X and Z, keep hit Y
                    float snapX = Mathf.Round(hit.point.x / gridSize) * gridSize;
                    float snapZ = Mathf.Round(hit.point.z / gridSize) * gridSize;
                    snappedPos = new Vector3(snapX, hit.point.y, snapZ);


                    targetRot = Quaternion.Euler(0, m_CurrentYRotation, 0);
                }
                else
                {
                    // Snap relative to the wall normal plane
                    Vector3 upVector = Vector3.up;
                    Vector3 rightVector = Vector3.Cross(upVector, hit.normal).normalized;

                    // This creates a coordinate system on the wall

                    float snapUp = Mathf.Round(hit.point.y / gridSize) * gridSize;

                    // Snap position along the right vector

                    float distAlongRight = Vector3.Dot(hit.point, rightVector);
                    float snappedRight = Mathf.Round(distAlongRight / gridSize) * gridSize;

                    // We reconstruct the point: we start from the raw hit point,
                    // project its height to the snapped height, and shift it along the right vector

                    Vector3 shiftedPoint = hit.point + rightVector * (snappedRight - distAlongRight);
                    snappedPos = new Vector3(shiftedPoint.x, snapUp, shiftedPoint.z);

                    // Rotation aligns to normal
                    Quaternion baseRot = Quaternion.LookRotation(hit.normal);
                    targetRot = baseRot * Quaternion.Euler(0, 0, m_CurrentYRotation); // spin around the normal
                }

                m_CurrentGhost.transform.position = snappedPos;
                m_CurrentGhost.transform.rotation = targetRot;
            }
            else
            {
                // Hide ghost if we aren't looking at a valid surface
                m_CurrentGhost.transform.position = new Vector3(0, -1000, 0);
            }
        }

        private void ConfirmPlacement()
        {
            if (!IsPlacementActive) return;
            if (m_CurrentGhost.transform.position.y < -500f) return; // Currently hidden/invalid surface


            if (!m_CurrentGhost.IsValid)
            {
                Debug.LogWarning("Placement is blocked by an obstacle!");
                return;
            }

            // TODO: In full implementation, deduct economy cost here


            if (m_CurrentItem.placedPrefab != null)
            {
                Instantiate(m_CurrentItem.placedPrefab, m_CurrentGhost.transform.position, m_CurrentGhost.transform.rotation);
            }


            CancelPlacement();
        }
    }
}
