using System;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Economy.Data;
using Blocks.Gameplay.Stations.CustomerDesk;
using Blocks.Gameplay.Stations.LensCutter;
using Blocks.Gameplay.Stations.OfficeBed;
using Blocks.Gameplay.Stations.RepairWorkbench;
using Blocks.Gameplay.Stations.ShopApp;
using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.SnellenTest;
using OpticalShop.Adapters.Composition;
using OpticalShop.Application.UI;
using OpticalShop.Application.UseCases.Economy;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Placement;
using UnityEngine;

namespace Blocks.Gameplay.Placement.GridPlacement
{
    public class FurniturePlacementAddon : MonoBehaviour, IPlayerAddon
    {
        public LayerMask placementSurfaceMask;
        public float gridSize = GridPlacementMath.GridCellSize;
        public float maxPlacementDistance = InteractionAddon.CanonicalRaycastDistance;

        [SerializeField] private float rotationStepDegrees = GridPlacementMath.RotationStepDegrees;

        [Header("NavMesh Reachability Validation (GDD §§6, 20.8)")]
        [SerializeField] private PlacementNavMeshValidator navMeshValidator;
        [SerializeField] private Transform shopEntrance;
        [SerializeField] private Transform checkoutCounter;
        [SerializeField] private Transform examChair;
        [SerializeField] private Transform[] waitingSeats;
        [SerializeField] private Transform exteriorQueuePoint;
        [SerializeField] private Transform repairBenchApproach;

        public GameEvent onRotateFurniturePressed;
        public GameEvent onConfirmPlacementPressed;
        public GameEvent onCancelPlacementPressed;

        private GameObject m_PlayerObject;
        private Camera m_PlayerCamera;

        private SFurnitureItemDefinition m_CurrentItem;
        private FurnitureGhost m_CurrentGhost;
        private int m_CurrentYRotation;
        private bool m_ChargeOnConfirm = true;
        private string m_ExistingInstanceId;
        private bool m_UseManualPreviewPose;

        private PlaceFurnitureUseCase m_PlaceFurnitureUseCase;
        private bool m_HasCachedCandidatePose;
        private Vector3 m_CachedCandidatePos;
        private int m_CachedCandidateYaw;
        private bool m_CachedExternalValid = true;
        private string m_CachedRejectionReason = string.Empty;

        public bool IsPlacementActive => m_CurrentItem != null && m_CurrentGhost != null;
        public float GridSize => gridSize > 0f ? gridSize : GridPlacementMath.GridCellSize;
        public float MaxPlacementDistance => maxPlacementDistance > 0f ? maxPlacementDistance : InteractionAddon.CanonicalRaycastDistance;
        public int CurrentYRotationDegrees => m_CurrentYRotation;
        public bool IsCurrentPlacementValid => IsPlacementActive && m_CurrentGhost.IsValid;
        public string LastFeedbackMessage { get; private set; } = string.Empty;
        public PlacementNavMeshValidator NavMeshValidator => ResolveNavMeshValidator();

        public event Action<string, bool> OnPlacementFeedback;

        public void Initialize(GameObject playerObject)
        {
            m_PlayerObject = playerObject;
            m_PlayerCamera = Camera.main;
            ResolveNavMeshValidator();
        }

        public void OnPlayerSpawn()
        {
            if (m_PlayerCamera == null)
                m_PlayerCamera = Camera.main;

            onRotateFurniturePressed?.RegisterListener(RotateFurniture);
            onConfirmPlacementPressed?.RegisterListener(ConfirmPlacement);
            onCancelPlacementPressed?.RegisterListener(CancelPlacement);
        }

        public void OnPlayerDespawn()
        {
            CancelPlacement();
            onRotateFurniturePressed?.UnregisterListener(RotateFurniture);
            onConfirmPlacementPressed?.UnregisterListener(ConfirmPlacement);
            onCancelPlacementPressed?.UnregisterListener(CancelPlacement);
        }

        public void ConfigureDependencies(
            PlaceFurnitureUseCase placeFurnitureUseCase,
            PlacementNavMeshValidator validator = null)
        {
            m_PlaceFurnitureUseCase = placeFurnitureUseCase;
            if (validator != null)
            {
                navMeshValidator = validator;
            }

            InvalidateValidationCache();
        }

        public static bool CanMoveTargetObject(GameObject target, out string rejectionReason)
        {
            if (target == null)
            {
                rejectionReason = UiStringKeys.PlacementInvalidItem;
                return false;
            }

            if (target.GetComponentInParent<CustomerDeskStation>() != null
                || target.GetComponentInParent<SnellenTestStation>() != null
                || target.GetComponentInParent<LensCutterStation>() != null
                || target.GetComponentInParent<RepairWorkbenchStation>() != null
                || target.GetComponentInParent<ShopPCStation>() != null
                || target.GetComponentInParent<OfficeBedStation>() != null
                || FurniturePlacementPolicy.IsFixedAnchor(target.name))
            {
                rejectionReason = UiStringKeys.PlacementFixedAnchorError;
                return false;
            }

            rejectionReason = string.Empty;
            return true;
        }

        /// <summary>
        /// Called by the Laptop Hub or when picking up existing movable furniture.
        /// </summary>
        public bool StartPlacement(
            SFurnitureItemDefinition item,
            bool chargeOnConfirm = true,
            string existingInstanceId = null)
        {
            if (IsPlacementActive) CancelPlacement();

            if (item == null || item.ghostPrefab == null)
            {
                PublishFeedback(UiStringKeys.PlacementInvalidItem, isError: true);
                return false;
            }

            string furnitureKey = !string.IsNullOrWhiteSpace(item.itemId) ? item.itemId : item.name;
            if (!FurniturePlacementPolicy.CanPlaceOrMoveOnGrid(furnitureKey, out var kind))
            {
                string msg = kind == FurniturePlacementKind.PredefinedSeatingAnchor
                    ? UiStringKeys.PlacementSeatingAnchorOnly
                    : UiStringKeys.PlacementFixedAnchorError;
                PublishFeedback(msg, isError: true);
                return false;
            }

            var dayCycle = GameCompositionRoot.Instance?.DayCycleRepository?.GetDayCycle();
            if (dayCycle != null && dayCycle.CurrentPhase != DayPhase.Night)
            {
                PublishFeedback(UiStringKeys.PlacementNightOnly, isError: true);
                return false;
            }

            GameObject ghostObj = Instantiate(item.ghostPrefab);
            var ghost = ghostObj.GetComponent<FurnitureGhost>();
            if (ghost == null)
            {
                Destroy(ghostObj);
                PublishFeedback(UiStringKeys.PlacementInvalidItem, isError: true);
                return false;
            }

            m_CurrentItem = item;
            m_CurrentGhost = ghost;
            m_CurrentYRotation = 0;
            m_ChargeOnConfirm = chargeOnConfirm;
            m_ExistingInstanceId = existingInstanceId;
            m_UseManualPreviewPose = false;
            InvalidateValidationCache();
            LastFeedbackMessage = string.Empty;
            return true;
        }

        public void CancelPlacement()
        {
            if (m_CurrentGhost != null)
            {
                Destroy(m_CurrentGhost.gameObject);
                m_CurrentGhost = null;
            }

            m_CurrentItem = null;
            m_CurrentYRotation = 0;
            m_ChargeOnConfirm = true;
            m_ExistingInstanceId = null;
            m_UseManualPreviewPose = false;
            InvalidateValidationCache();
        }

        private void Update()
        {
            if (!IsPlacementActive) return;

            if (!m_UseManualPreviewPose)
            {
                UpdateGhostPosition();
            }
        }

        public void RotateFurniture()
        {
            if (!IsPlacementActive) return;

            int step = Mathf.RoundToInt(rotationStepDegrees);
            if (step == GridPlacementMath.RotationStepDegrees || step <= 0)
            {
                m_CurrentYRotation = GridPlacementMath.RotateYaw90(m_CurrentYRotation);
            }
            else
            {
                m_CurrentYRotation = GridPlacementMath.NormalizeYaw90(m_CurrentYRotation + step);
            }

            InvalidateValidationCache();

            if (m_UseManualPreviewPose && m_CurrentGhost != null)
            {
                SetGhostPreviewPose(m_CurrentGhost.transform.position, m_CurrentYRotation);
            }
        }

        public bool SetGhostPreviewPose(Vector3 worldPosition, float yawDegrees)
        {
            if (!IsPlacementActive)
                return false;

            m_UseManualPreviewPose = true;
            float effectiveGrid = GridSize;
            var (snapX, snapZ, _, _) = GridPlacementMath.SnapFloorPosition(worldPosition.x, worldPosition.z, effectiveGrid);
            m_CurrentYRotation = GridPlacementMath.NormalizeYaw90(yawDegrees);

            m_CurrentGhost.transform.position = new Vector3(snapX, worldPosition.y, snapZ);
            m_CurrentGhost.transform.rotation = Quaternion.Euler(0f, m_CurrentYRotation, 0f);
            InvalidateValidationCache();
            return EvaluateCandidateAtGhost(forceRefresh: true);
        }

        private void UpdateGhostPosition()
        {
            if (m_PlayerCamera == null)
                m_PlayerCamera = Camera.main;

            if (m_PlayerCamera == null)
                return;

            Ray ray = new Ray(m_PlayerCamera.transform.position, m_PlayerCamera.transform.forward);
            float distance = MaxPlacementDistance;
            float effectiveGrid = GridSize;

            if (Physics.Raycast(ray, out RaycastHit hit, distance, placementSurfaceMask))
            {
                bool isFloor = Vector3.Dot(hit.normal, Vector3.up) > 0.9f;

                if (m_CurrentItem.placementConstraint == PlacementConstraint.FloorOnly && !isFloor)
                {
                    HideGhostAndMarkInvalid();
                    return;
                }

                if (m_CurrentItem.placementConstraint == PlacementConstraint.WallOnly && isFloor)
                {
                    HideGhostAndMarkInvalid();
                    return;
                }

                Vector3 snappedPos;
                Quaternion targetRot;

                if (isFloor)
                {
                    var (snapX, snapZ, _, _) = GridPlacementMath.SnapFloorPosition(hit.point.x, hit.point.z, effectiveGrid);
                    snappedPos = new Vector3(snapX, hit.point.y, snapZ);
                    targetRot = Quaternion.Euler(0f, m_CurrentYRotation, 0f);
                }
                else
                {
                    Vector3 upVector = Vector3.up;
                    Vector3 rightVector = Vector3.Cross(upVector, hit.normal).normalized;
                    float snapUp = GridPlacementMath.SnapWallHeight(hit.point.y, effectiveGrid);
                    float distAlongRight = Vector3.Dot(hit.point, rightVector);
                    float snappedRight = GridPlacementMath.SnapCoordinate(distAlongRight, effectiveGrid);
                    Vector3 shiftedPoint = hit.point + rightVector * (snappedRight - distAlongRight);
                    snappedPos = new Vector3(shiftedPoint.x, snapUp, shiftedPoint.z);

                    Quaternion baseRot = Quaternion.LookRotation(hit.normal);
                    targetRot = baseRot * Quaternion.Euler(0f, 0f, m_CurrentYRotation);
                }

                m_CurrentGhost.transform.position = snappedPos;
                m_CurrentGhost.transform.rotation = targetRot;
                EvaluateCandidateAtGhost(forceRefresh: false);
            }
            else
            {
                HideGhostAndMarkInvalid();
            }
        }

        private void HideGhostAndMarkInvalid()
        {
            if (m_CurrentGhost != null)
            {
                m_CurrentGhost.transform.position = new Vector3(0f, -1000f, 0f);
                m_CurrentGhost.SetExternalValidity(false);
            }
        }

        private void ConfirmPlacement()
        {
            TryConfirmPlacement(out _);
        }

        public bool TryConfirmPlacement(out GameObject placedInstance)
        {
            placedInstance = null;
            if (!IsPlacementActive)
                return false;

            if (m_CurrentGhost.transform.position.y < -500f)
            {
                PublishFeedback(UiStringKeys.PlacementInvalidSurface, isError: true);
                return false;
            }

            bool overlapClear = m_CurrentGhost.RefreshOverlapCheck();
            bool navValid = ValidateNavigationAtGhost(out _);

            var request = BuildUseCaseRequest(overlapClear, navValid);
            var useCase = ResolveUseCase();
            if (useCase == null)
            {
                PublishFeedback(UiStringKeys.PlacementInvalidItem, isError: true);
                return false;
            }

            var result = useCase.Execute(request);
            if (result.IsFailure)
            {
                m_CachedExternalValid = false;
                m_CachedRejectionReason = result.Error;
                m_HasCachedCandidatePose = true;
                m_CurrentGhost.SetExternalValidity(false);
                PublishFeedback(result.Error, isError: true);
                return false;
            }

            Vector3 spawnPos = new Vector3(
                result.Value.Record.PosX,
                result.Value.Record.PosY,
                result.Value.Record.PosZ);
            Quaternion spawnRot = Quaternion.Euler(0f, result.Value.Record.RotationDegrees, 0f);

            if (m_CurrentItem.placedPrefab != null)
            {
                placedInstance = Instantiate(m_CurrentItem.placedPrefab, spawnPos, spawnRot);
                placedInstance.name = $"{m_CurrentItem.placedPrefab.name}_{result.Value.Record.GridX}_{result.Value.Record.GridZ}";
                m_CurrentGhost.GetWorldObstacleBox(out _, out Vector3 ghostSize);
                PlacementNavMeshValidator.EnsureCarvingNavMeshObstacle(placedInstance, ghostSize);
            }

            PublishFeedback(result.Value.FeedbackMessage, isError: false);
            CancelPlacement();
            return true;
        }

        private bool EvaluateCandidateAtGhost(bool forceRefresh)
        {
            if (m_CurrentGhost == null || m_CurrentItem == null)
                return false;

            Vector3 pos = m_CurrentGhost.transform.position;
            bool overlapClear = forceRefresh ? m_CurrentGhost.RefreshOverlapCheck() : m_CurrentGhost.IsOverlapClear;

            bool poseChanged = !m_HasCachedCandidatePose
                || Mathf.Abs(pos.x - m_CachedCandidatePos.x) > 0.01f
                || Mathf.Abs(pos.z - m_CachedCandidatePos.z) > 0.01f
                || m_CurrentYRotation != m_CachedCandidateYaw;

            if (forceRefresh || poseChanged)
            {
                bool navValid = ValidateNavigationAtGhost(out string navBlocked);
                bool externalValid = navValid;
                string rejection = navValid ? string.Empty : UiStringKeys.PlacementBlockedNavigation;

                var useCase = ResolveUseCase();
                if (useCase != null)
                {
                    var validation = useCase.ValidateCandidate(BuildUseCaseRequest(overlapClear, navValid));
                    externalValid = validation.IsSuccess || (!overlapClear && validation.Error == UiStringKeys.PlacementBlockedByObstacle);
                    if (validation.IsFailure)
                        rejection = validation.Error;
                }

                m_CachedCandidatePos = pos;
                m_CachedCandidateYaw = m_CurrentYRotation;
                m_CachedExternalValid = navValid && externalValid;
                m_CachedRejectionReason = !string.IsNullOrEmpty(rejection) ? rejection : navBlocked;
                m_HasCachedCandidatePose = true;
            }

            m_CurrentGhost.SetExternalValidity(m_CachedExternalValid);
            return overlapClear && m_CachedExternalValid;
        }

        private bool ValidateNavigationAtGhost(out string blockedDestination)
        {
            var validator = ResolveNavMeshValidator();
            if (validator == null)
            {
                blockedDestination = string.Empty;
                return true;
            }

            m_CurrentGhost.GetWorldObstacleBox(out Vector3 boxCenter, out Vector3 boxSize);
            return validator.ValidateCandidateReachability(
                boxCenter,
                m_CurrentGhost.transform.rotation,
                boxSize,
                out blockedDestination);
        }

        private PlaceFurnitureRequest BuildUseCaseRequest(bool overlapClear, bool navValid)
        {
            Vector3 pos = m_CurrentGhost.transform.position;
            string furnitureId = !string.IsNullOrWhiteSpace(m_CurrentItem.itemId) ? m_CurrentItem.itemId : m_CurrentItem.name;
            string displayName = !string.IsNullOrWhiteSpace(m_CurrentItem.displayName) ? m_CurrentItem.displayName : furnitureId;
            decimal fallbackCost = Math.Round((decimal)m_CurrentItem.baseCost, 2, MidpointRounding.AwayFromZero);

            return new PlaceFurnitureRequest
            {
                FurnitureId = furnitureId,
                InstanceId = m_ExistingInstanceId,
                DisplayName = displayName,
                WorldX = pos.x,
                WorldY = pos.y,
                WorldZ = pos.z,
                YawDegrees = m_CurrentYRotation,
                FallbackCost = fallbackCost,
                ChargeCost = m_ChargeOnConfirm,
                IsPhysicalOverlapClear = overlapClear,
                IsNavigationValid = navValid
            };
        }

        private PlaceFurnitureUseCase ResolveUseCase()
        {
            if (m_PlaceFurnitureUseCase == null)
                m_PlaceFurnitureUseCase = GameCompositionRoot.Instance?.PlaceFurnitureUseCase;

            return m_PlaceFurnitureUseCase;
        }

        private PlacementNavMeshValidator ResolveNavMeshValidator()
        {
            if (navMeshValidator == null)
            {
                navMeshValidator = GetComponent<PlacementNavMeshValidator>();
                if (navMeshValidator == null)
                {
                    navMeshValidator = gameObject.AddComponent<PlacementNavMeshValidator>();
                }
            }

            if (shopEntrance != null || checkoutCounter != null || examChair != null || exteriorQueuePoint != null || (waitingSeats != null && waitingSeats.Length > 0))
            {
                navMeshValidator.ConfigureDestinations(
                    shopEntrance,
                    checkoutCounter,
                    examChair,
                    waitingSeats,
                    exteriorQueuePoint,
                    repairBenchApproach);
            }

            navMeshValidator.ResolveSceneDefaults();
            return navMeshValidator;
        }

        private void InvalidateValidationCache()
        {
            m_HasCachedCandidatePose = false;
            m_CachedExternalValid = true;
            m_CachedRejectionReason = string.Empty;
        }

        private void PublishFeedback(string message, bool isError)
        {
            LastFeedbackMessage = message ?? string.Empty;
            OnPlacementFeedback?.Invoke(LastFeedbackMessage, isError);
            if (isError && !string.IsNullOrEmpty(LastFeedbackMessage))
            {
                Debug.LogWarning($"[FurniturePlacementAddon] {LastFeedbackMessage}");
            }
        }
    }
}
