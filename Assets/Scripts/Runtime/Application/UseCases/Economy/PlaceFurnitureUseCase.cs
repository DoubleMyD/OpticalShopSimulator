using System;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UI;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Placement;

namespace OpticalShop.Application.UseCases.Economy
{
    public sealed class PlaceFurnitureRequest
    {
        public string FurnitureId { get; set; }
        public string InstanceId { get; set; }
        public string DisplayName { get; set; }
        public float WorldX { get; set; }
        public float WorldY { get; set; }
        public float WorldZ { get; set; }
        public float YawDegrees { get; set; }
        public decimal FallbackCost { get; set; }
        public bool ChargeCost { get; set; } = true;
        public bool IsPhysicalOverlapClear { get; set; } = true;
        public bool IsNavigationValid { get; set; } = true;
        public GridFootprint? FootprintOverride { get; set; }
    }

    public sealed class PlaceFurnitureResult
    {
        public PlacedFurnitureRecord Record { get; }
        public decimal ChargedAmount { get; }
        public string FeedbackMessage { get; }
        public int TotalShelfUnits { get; }

        public PlaceFurnitureResult(
            PlacedFurnitureRecord record,
            decimal chargedAmount,
            string feedbackMessage,
            int totalShelfUnits)
        {
            Record = record;
            ChargedAmount = chargedAmount;
            FeedbackMessage = feedbackMessage;
            TotalShelfUnits = totalShelfUnits;
        }
    }

    /// <summary>
    /// Validates and commits furniture placement on the 0.5m / 90° grid:
    /// enforces fixed-anchor protection, Night-phase guard, AABB overlap checks,
    /// NavMesh reachability gate, shelf cap (2 -> 6), wallet debit, and progression persistence.
    /// </summary>
    public class PlaceFurnitureUseCase
    {
        private readonly IDayCycleRepository _dayCycleRepository;
        private readonly IWalletRepository _walletRepository;
        private readonly IShopProgressionRepository _progressionRepository;
        private readonly IDomainEventBus _eventBus;

        public PlaceFurnitureUseCase(
            IDayCycleRepository dayCycleRepository,
            IWalletRepository walletRepository,
            IShopProgressionRepository progressionRepository,
            IDomainEventBus eventBus = null)
        {
            _dayCycleRepository = dayCycleRepository ?? throw new ArgumentNullException(nameof(dayCycleRepository));
            _walletRepository = walletRepository ?? throw new ArgumentNullException(nameof(walletRepository));
            _progressionRepository = progressionRepository ?? throw new ArgumentNullException(nameof(progressionRepository));
            _eventBus = eventBus;
        }

        public Result<decimal> ValidateCandidate(PlaceFurnitureRequest request)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.FurnitureId))
                return Result.Failure<decimal>(UiStringKeys.PlacementInvalidItem);

            if (!FurniturePlacementPolicy.CanPlaceOrMoveOnGrid(request.FurnitureId, out var kind))
            {
                return Result.Failure<decimal>(
                    kind == FurniturePlacementKind.PredefinedSeatingAnchor
                        ? UiStringKeys.PlacementSeatingAnchorOnly
                        : UiStringKeys.PlacementFixedAnchorError);
            }

            var dayCycle = _dayCycleRepository.GetDayCycle();
            if (dayCycle == null || dayCycle.CurrentPhase != DayPhase.Night)
                return Result.Failure<decimal>(UiStringKeys.PlacementNightOnly);

            if (!request.IsPhysicalOverlapClear)
                return Result.Failure<decimal>(UiStringKeys.PlacementBlockedByObstacle);

            var progression = _progressionRepository.GetProgression();
            if (progression == null)
                return Result.Failure<decimal>(UiStringKeys.PlacementInvalidItem);

            var (snappedX, snappedZ, _, _) = GridPlacementMath.SnapFloorPosition(request.WorldX, request.WorldZ);
            int normalizedYaw = GridPlacementMath.NormalizeYaw90(request.YawDegrees);
            GridFootprint candidateFootprint = request.FootprintOverride ?? FurniturePlacementPolicy.GetFootprint(request.FurnitureId);
            GridAabb2D candidateBounds = GridAabb2D.FromGridPlacement(snappedX, snappedZ, candidateFootprint, normalizedYaw);

            var layout = progression.PlacedFurnitureLayout;
            for (int i = 0; i < layout.Count; i++)
            {
                var existing = layout[i];
                if (existing == null)
                    continue;

                if (!string.IsNullOrWhiteSpace(request.InstanceId)
                    && string.Equals(existing.InstanceId, request.InstanceId, StringComparison.Ordinal))
                {
                    continue;
                }

                float existingX = existing.GridX * GridPlacementMath.GridCellSize;
                float existingZ = existing.GridZ * GridPlacementMath.GridCellSize;
                GridFootprint existingFootprint = FurniturePlacementPolicy.GetFootprint(existing.FurnitureId);
                GridAabb2D existingBounds = GridAabb2D.FromGridPlacement(existingX, existingZ, existingFootprint, existing.RotationDegrees);

                if (candidateBounds.Overlaps(existingBounds))
                    return Result.Failure<decimal>(UiStringKeys.PlacementBlockedByObstacle);
            }

            if (!request.IsNavigationValid)
                return Result.Failure<decimal>(UiStringKeys.PlacementBlockedNavigation);

            decimal cost = ResolveCost(request);
            if (request.ChargeCost)
            {
                if (kind == FurniturePlacementKind.MovableShelf && !progression.CanPurchaseExtraShelf)
                    return Result.Failure<decimal>(UiStringKeys.PlacementShelfCapReached);

                var wallet = _walletRepository.GetWallet();
                if (wallet == null || (cost > 0m && !wallet.CanAfford(cost)))
                {
                    decimal balance = wallet?.Balance ?? 0m;
                    return Result.Failure<decimal>(string.Format(UiStringKeys.PlacementInsufficientFundsFormat, cost, balance));
                }
            }

            return Result.Success(cost);
        }

        public Result<PlaceFurnitureResult> Execute(PlaceFurnitureRequest request)
        {
            var validation = ValidateCandidate(request);
            if (validation.IsFailure)
                return Result.Failure<PlaceFurnitureResult>(validation.Error);

            decimal cost = validation.Value;
            FurniturePlacementPolicy.CanPlaceOrMoveOnGrid(request.FurnitureId, out var kind);

            var wallet = _walletRepository.GetWallet();
            var progression = _progressionRepository.GetProgression();
            var (snappedX, snappedZ, gridX, gridZ) = GridPlacementMath.SnapFloorPosition(request.WorldX, request.WorldZ);
            int normalizedYaw = GridPlacementMath.NormalizeYaw90(request.YawDegrees);

            string displayName = string.IsNullOrWhiteSpace(request.DisplayName)
                ? (ShopUpgradeCatalog.TryGetDefinition(request.FurnitureId, out var titleDef) ? titleDef.Title : request.FurnitureId)
                : request.DisplayName;

            if (request.ChargeCost && cost > 0m)
            {
                var debitResult = wallet.Debit(cost, TransactionType.FurniturePurchase, $"Furniture placement: {displayName}");
                if (debitResult.IsFailure)
                    return Result.Failure<PlaceFurnitureResult>(debitResult.Error);

                _walletRepository.SaveWallet(wallet);
                _eventBus?.PublishAll(wallet.DomainEvents);
                wallet.ClearDomainEvents();
            }

            if (request.ChargeCost)
            {
                if (kind == FurniturePlacementKind.MovableShelf)
                {
                    if (!progression.TryUnlockNextExtraShelf())
                        return Result.Failure<PlaceFurnitureResult>(UiStringKeys.PlacementShelfCapReached);
                }
                else if (ShopUpgradeCatalog.TryGetDefinition(request.FurnitureId, out var upgradeDef))
                {
                    progression.UnlockUpgrade(upgradeDef.Id);
                }
            }

            string instanceId = !string.IsNullOrWhiteSpace(request.InstanceId)
                ? request.InstanceId
                : $"{request.FurnitureId}_{Guid.NewGuid():N}";

            var record = new PlacedFurnitureRecord(
                instanceId,
                request.FurnitureId,
                gridX,
                gridZ,
                normalizedYaw,
                snappedX,
                request.WorldY,
                snappedZ);

            progression.UpsertPlacedFurniture(record);
            _progressionRepository.SaveProgression(progression);

            string feedback = request.ChargeCost
                ? string.Format(UiStringKeys.PlacementConfirmedFormat, displayName, cost)
                : string.Format(UiStringKeys.PlacementRelocatedFormat, displayName);

            return Result.Success(new PlaceFurnitureResult(
                record,
                request.ChargeCost ? cost : 0m,
                feedback,
                progression.TotalShelfUnits));
        }

        private static decimal ResolveCost(PlaceFurnitureRequest request)
        {
            if (!request.ChargeCost)
                return 0m;

            if (ShopUpgradeCatalog.TryGetDefinition(request.FurnitureId, out var def))
                return def.Cost;

            return Math.Max(0m, request.FallbackCost);
        }
    }
}
