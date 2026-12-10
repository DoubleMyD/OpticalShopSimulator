using Blocks.Gameplay.Economy;
using Blocks.Gameplay.Stations;
using OpticalShop.Adapters.Composition;
using UnityEngine;

namespace Blocks.Gameplay.Customers.Dialogue
{
    /// <summary>
    /// Pure domain service responsible for formatting dialogue text with enlightened (highlighted) keywords.
    /// Emphasizes key terms with distinct rich text colors according to service category.
    /// </summary>
    public static class CustomerDialogueFormatter
    {
        // Category highlight colors matching modern accessible UI palettes
        public const string ColorEyeExam = "#FBBF24";     // Warm Gold / Amber
        public const string ColorFrame = "#38BDF8";       // Sky Blue
        public const string ColorLens = "#818CF8";        // Indigo
        public const string ColorFashion = "#34D399";     // Emerald Green
        public const string ColorRepair = "#F87171";      // Coral / Red
        public const string ColorAccessory = "#A78BFA";   // Soft Violet

        /// <summary>
        /// Formats text by highlighting target phrase with bold and color tags.
        /// </summary>
        public static string Highlight(string phrase, string hexColor)
        {
            if (string.IsNullOrEmpty(phrase)) return string.Empty;
            return $"<color={hexColor}><b>{phrase}</b></color>";
        }

        /// <summary>
        /// Resolves item display name from catalog or fallback ID.
        /// </summary>
        public static string ResolveItemName(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return "Item";

            // 09: catalog lookup via GCR StationCatalog (EconomyManager.GetCatalogEntry died)
            var catalog = GameCompositionRoot.Instance?.StationCatalog as StationCatalog;
            var entry = catalog?.GetEntry(itemId);
            if (entry != null && !string.IsNullOrEmpty(entry.displayName))
            {
                return entry.displayName;
            }

            // Fallback parsing (e.g. frame_acetate_square -> Acetate Square Frame)
            string clean = itemId.Replace('_', ' ');
            return System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(clean);
        }

        /// <summary>
        /// Formats a complete dialogue template string with customer request parameters and enlightened keywords.
        /// </summary>
        public static (string formattedText, string primaryKeyword) FormatRequestDialogue(
            string template,
            CustomerRequest request)
        {
            if (string.IsNullOrEmpty(template)) return (string.Empty, string.Empty);

            string primaryKeyword = "";
            string formatted = template;

            switch (request.Type)
            {
                case RequestType.SnellenTest:
                    primaryKeyword = "Eye Exam";
                    formatted = formatted.Replace("{service}", Highlight(primaryKeyword, ColorEyeExam));
                    break;

                case RequestType.FrameSale:
                    if (request.IsFashionFrame)
                    {
                        string frameName = ResolveItemName(request.FrameItemId);
                        primaryKeyword = $"{frameName} (Fashion)";
                        formatted = formatted.Replace("{frame}", Highlight(frameName, ColorFashion));
                    }
                    else
                    {
                        string frameName = ResolveItemName(request.FrameItemId);
                        string lensName = ResolveItemName(request.LensItemId);
                        primaryKeyword = $"{frameName} + {lensName}";
                        formatted = formatted.Replace("{frame}", Highlight(frameName, ColorFrame));
                        formatted = formatted.Replace("{lens}", Highlight(lensName, ColorLens));
                    }
                    break;

                case RequestType.RepairJob:
                    primaryKeyword = "Repair Frame";
                    formatted = formatted.Replace("{service}", Highlight("repair", ColorRepair));
                    break;

                case RequestType.AccessoryPurchase:
                    string accName = ResolveItemName(request.AccessoryItemId);
                    primaryKeyword = accName;
                    formatted = formatted.Replace("{accessory}", Highlight(accName, ColorAccessory));
                    break;
            }

            return (formatted, primaryKeyword);
        }
    }
}

