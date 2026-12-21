namespace OpticalShop.Application.UI
{
    /// <summary>
    /// Canonical persistent keys stored in ShopProgressionState.Day1TutorialFlags (GDD §2.1, UI-004).
    /// </summary>
    public static class Day1TutorialFlagKeys
    {
        // Morning Phase (Day 1)
        public const string StockShelves = "day1_stock_shelves";
        public const string StockImpulse = "day1_stock_impulse";
        public const string InspectLaptop = "day1_inspect_laptop";
        public const string OpenShop = "day1_open_shop";

        // Open Shop Phase (Day 1)
        public const string ServeRepair = "day1_serve_repair";
        public const string ServeCashOptical = "day1_serve_cash_optical";
        public const string ServePosImpulse = "day1_serve_pos_impulse";
        public const string FinishShift = "day1_finish_shift";

        // Night Phase (Day 1)
        public const string ReviewReport = "day1_review_report";
        public const string SleepSave = "day1_sleep_save";

        public static readonly string[] AllKeys =
        {
            StockShelves,
            StockImpulse,
            InspectLaptop,
            OpenShop,
            ServeRepair,
            ServeCashOptical,
            ServePosImpulse,
            FinishShift,
            ReviewReport,
            SleepSave
        };
    }

    /// <summary>
    /// Passive View contract for the non-modal Day 1 Guided Checklist HUD (GDD §2.1, UI-004).
    /// </summary>
    public interface IDay1ChecklistView
    {
        void Render(Day1ChecklistViewModel viewModel);
    }
}