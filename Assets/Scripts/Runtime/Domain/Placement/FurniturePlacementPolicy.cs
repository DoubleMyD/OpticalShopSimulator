using System;
using System.Collections.Generic;
using System.Text;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Domain.Placement
{
    public enum FurniturePlacementKind
    {
        FixedAnchor,
        MovableShelf,
        DecorativeFixture,
        PredefinedSeatingAnchor
    }

    public sealed class SeatingAnchorSlot
    {
        public string UpgradeId { get; }
        public string SlotId { get; }
        public int AddedSeats { get; }
        public int GridX { get; }
        public int GridZ { get; }
        public int RotationDegrees { get; }

        public SeatingAnchorSlot(
            string upgradeId,
            string slotId,
            int addedSeats,
            int gridX,
            int gridZ,
            int rotationDegrees)
        {
            UpgradeId = upgradeId ?? throw new ArgumentNullException(nameof(upgradeId));
            SlotId = slotId ?? throw new ArgumentNullException(nameof(slotId));
            AddedSeats = addedSeats;
            GridX = gridX;
            GridZ = gridZ;
            RotationDegrees = GridPlacementMath.NormalizeYaw90(rotationDegrees);
        }
    }

    /// <summary>
    /// Enforces Master GDD §§6 and 20.8 placement rules:
    /// fixed shop anchors are immovable, seating expansions snap only to predefined floor-plan slots,
    /// and shelves/decorative fixtures are placeable on the 0.5m / 90° grid.
    /// </summary>
    public static class FurniturePlacementPolicy
    {
        private static readonly string[] FixedAnchorNormalizedTokens =
        {
            "frontdesk",
            "checkoutcounter",
            "deskstation",
            "cashregister",
            "customerdesk",
            "examchair",
            "snellenexam",
            "snellenstation",
            "snellenteststation",
            "snellenwallchart",
            "lenscutter",
            "cutterstation",
            "repairbench",
            "repairworkbench",
            "laptop",
            "shoppc",
            "pcdesk",
            "prbpc",
            "officebed",
            "bedstation"
        };

        private static readonly IReadOnlyDictionary<string, SeatingAnchorSlot> SeatingAnchorSlots =
            new Dictionary<string, SeatingAnchorSlot>(StringComparer.OrdinalIgnoreCase)
            {
                {
                    ShopUpgradeCatalog.SeatingLoungeId,
                    new SeatingAnchorSlot(
                        ShopUpgradeCatalog.SeatingLoungeId,
                        "seating_anchor_lounge",
                        addedSeats: 2,
                        gridX: 12,
                        gridZ: -10,
                        rotationDegrees: 270)
                },
                {
                    ShopUpgradeCatalog.SeatingLuxurySofaId,
                    new SeatingAnchorSlot(
                        ShopUpgradeCatalog.SeatingLuxurySofaId,
                        "seating_anchor_luxury_sofa",
                        addedSeats: 2,
                        gridX: 12,
                        gridZ: -13,
                        rotationDegrees: 270)
                }
            };

        public static bool IsFixedAnchor(string furnitureIdOrName)
        {
            if (string.IsNullOrWhiteSpace(furnitureIdOrName))
                return true;

            string normalized = NormalizeToken(furnitureIdOrName);
            if (string.IsNullOrEmpty(normalized))
                return true;

            for (int i = 0; i < FixedAnchorNormalizedTokens.Length; i++)
            {
                if (normalized.Contains(FixedAnchorNormalizedTokens[i]))
                    return true;
            }

            return false;
        }

        public static bool TryGetPredefinedSeatingAnchorSlot(string upgradeId, out SeatingAnchorSlot slot)
        {
            if (string.IsNullOrWhiteSpace(upgradeId))
            {
                slot = null;
                return false;
            }

            return SeatingAnchorSlots.TryGetValue(upgradeId.Trim(), out slot);
        }

        public static FurniturePlacementKind Classify(string furnitureId)
        {
            if (string.IsNullOrWhiteSpace(furnitureId))
                return FurniturePlacementKind.FixedAnchor;

            if (IsFixedAnchor(furnitureId))
                return FurniturePlacementKind.FixedAnchor;

            if (TryGetPredefinedSeatingAnchorSlot(furnitureId, out _))
                return FurniturePlacementKind.PredefinedSeatingAnchor;

            string trimmed = furnitureId.Trim();
            if (string.Equals(trimmed, ShopUpgradeCatalog.ExtraShelfId, StringComparison.OrdinalIgnoreCase)
                || trimmed.StartsWith(ShopUpgradeCatalog.ExtraShelfSlotPrefix, StringComparison.OrdinalIgnoreCase))
            {
                return FurniturePlacementKind.MovableShelf;
            }

            return FurniturePlacementKind.DecorativeFixture;
        }

        public static bool CanPlaceOrMoveOnGrid(string furnitureId, out FurniturePlacementKind kind)
        {
            kind = Classify(furnitureId);
            return kind == FurniturePlacementKind.MovableShelf || kind == FurniturePlacementKind.DecorativeFixture;
        }

        public static GridFootprint GetFootprint(string furnitureId)
        {
            var kind = Classify(furnitureId);
            if (kind == FurniturePlacementKind.MovableShelf)
                return GridFootprint.ShelfUnit;

            if (string.Equals(furnitureId?.Trim(), ShopUpgradeCatalog.FixtureRugId, StringComparison.OrdinalIgnoreCase))
                return GridFootprint.DecorativeTwoCell;

            return GridFootprint.DecorativeSingleCell;
        }

        private static string NormalizeToken(string raw)
        {
            var sb = new StringBuilder(raw.Length);
            for (int i = 0; i < raw.Length; i++)
            {
                char ch = raw[i];
                if (char.IsLetterOrDigit(ch))
                {
                    sb.Append(char.ToLowerInvariant(ch));
                }
            }

            return sb.ToString();
        }
    }
}
