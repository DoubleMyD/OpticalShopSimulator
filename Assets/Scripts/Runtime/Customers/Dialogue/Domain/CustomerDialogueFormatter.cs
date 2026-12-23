using OpticalShop.Adapters.Composition;
using OpticalShop.Application.UI;

namespace Blocks.Gameplay.Customers.Dialogue
{
    /// <summary>
    /// Formats dialogue text with highlighted keywords according to service category.
    /// </summary>
    public static class CustomerDialogueFormatter
    {
        public const string ColorFrame = "#E5B85C";   // Warm Brass (Frame)
        public const string ColorLens = "#74B9EB";    // Optical Sky (Lens)
        public const string ColorRepair = "#F0A84B";  // Warm Amber (Repair)

        public static string Highlight(string phrase, string hexColor)
        {
            if (string.IsNullOrEmpty(phrase)) return string.Empty;
            return $"<color={hexColor}><b>{phrase}</b></color>";
        }

        public static string ResolveItemName(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return UiStringKeys.CustomerServiceOptical;

            var catalogProvider = GameCompositionRoot.Instance?.CatalogProvider;
            if (catalogProvider != null && catalogProvider.TryGetItem(itemId, out var domainItem) && !string.IsNullOrEmpty(domainItem.DisplayName))
            {
                return domainItem.DisplayName;
            }

            var catalog = GameCompositionRoot.Instance?.StationCatalog;
            var entry = catalog?.GetEntry(itemId);
            if (entry != null && !string.IsNullOrEmpty(entry.displayName))
            {
                return entry.displayName;
            }

            string clean = itemId.Replace('_', ' ');
            return System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(clean);
        }

        public static (string formattedText, string primaryKeyword) FormatRequestDialogue(
            string template,
            CustomerRequest request)
        {
            if (string.IsNullOrEmpty(template)) return (string.Empty, string.Empty);

            string primaryKeyword = string.Empty;
            string formatted = template;

            switch (request.Type)
            {
                case RequestType.FrameSale:
                    if (request.IsPendingFrontDeskOrder)
                    {
                        primaryKeyword = UiStringKeys.CustomerServiceOptical;
                        formatted = formatted.Replace("{frame}", Highlight(UiStringKeys.CustomerServiceOptical, ColorFrame));
                        formatted = formatted.Replace("{lens}", Highlight(UiStringKeys.ArchetypeStandard, ColorLens));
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
                    primaryKeyword = UiStringKeys.CustomerServiceRepair;
                    formatted = formatted.Replace("{service}", Highlight(UiStringKeys.CustomerServiceRepair, ColorRepair));
                    break;
            }

            return (formatted, primaryKeyword);
        }
    }
}
