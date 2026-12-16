using System;
using System.Collections.Generic;

namespace OpticalShop.Domain.Economy
{
    public enum SabotageType
    {
        SprayPaintFacade,
        BlockEntrance,
        LabMachineTampering,
        CommercialBuyout
    }

    /// <summary>
    /// Domain Service evaluating feature, stock, testine, and sabotage unlocks
    /// strictly according to GDD Section 13 Unlock Matrix.
    /// </summary>
    public static class UnlockMatrix
    {
        public static bool IsStockUnlocked(string productId, int currentRepLevel, ICatalogProvider catalogProvider = null)
        {
            if (string.IsNullOrEmpty(productId) || currentRepLevel <= 0)
                return false;

            bool found = catalogProvider != null
                ? catalogProvider.TryGetItem(productId, out var item)
                : CatalogRegistry.TryGetItem(productId, out item);

            if (!found || item == null)
                return false;

            return item.RequiredRepLevel <= currentRepLevel;
        }

        public static bool IsCutterTestinaUnlocked(string testinaId, int currentRepLevel, ICatalogProvider catalogProvider = null)
        {
            if (string.IsNullOrEmpty(testinaId) || currentRepLevel <= 0)
                return false;

            bool found = catalogProvider != null
                ? catalogProvider.TryGetItem(testinaId, out var item)
                : CatalogRegistry.TryGetItem(testinaId, out item);

            if (!found || item == null || item.Category != ItemCategory.CutterTestina)
                return false;

            return item.RequiredRepLevel <= currentRepLevel;
        }

        public static bool IsSabotageUnlocked(SabotageType sabotage, int currentRepLevel)
        {
            switch (sabotage)
            {
                case SabotageType.SprayPaintFacade:
                    return currentRepLevel >= 2;
                case SabotageType.BlockEntrance:
                    return currentRepLevel >= 3;
                case SabotageType.LabMachineTampering:
                    return currentRepLevel >= 5;
                case SabotageType.CommercialBuyout:
                    return currentRepLevel >= 6;
                default:
                    return false;
            }
        }
    }
}

