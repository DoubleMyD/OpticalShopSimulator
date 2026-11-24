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
        public static bool IsStockUnlocked(string productId, int currentRepLevel)
        {
            switch (productId)
            {
                case "frame_plastic":
                case "lens_clear":
                case "acc_cloth":
                    return currentRepLevel >= 1;

                case "frame_metal":
                case "acc_spray":
                    return currentRepLevel >= 2;

                case "lens_bluecut":
                case "acc_case":
                    return currentRepLevel >= 3;

                case "frame_acetate":
                    return currentRepLevel >= 4;

                case "lens_photochromic":
                    return currentRepLevel >= 5;

                case "buyout_deed":
                    return currentRepLevel >= 6;

                default:
                    return true;
            }
        }

        public static bool IsCutterTestinaUnlocked(string testinaId, int currentRepLevel)
        {
            switch (testinaId)
            {
                case "testina_steel":
                    return currentRepLevel >= 1;
                case "testina_carbide":
                    return currentRepLevel >= 2;
                case "testina_diamond":
                    return currentRepLevel >= 3;
                default:
                    return false;
            }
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

