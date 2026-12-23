using System;
using System.Collections.Generic;
using OpticalShop.Application.Ports;
using OpticalShop.Domain.Persistence;


namespace OpticalShop.Application.UI
{
    public class FpsHudViewModel
    {
        public int ReputationLevel { get; set; }
        public string LevelTitle { get; set; }
        public int CurrentXP { get; set; }
        public int NextLevelXP { get; set; }
        public float NormalizedXPProgress { get; set; }
        public string PhaseText { get; set; }
        public string ClockText { get; set; }
        public decimal CashBalance { get; set; }
        public decimal OutstandingCreditDebt { get; set; }
        public string ObjectiveText { get; set; }
        public string InteractionPromptText { get; set; }
        public bool IsInteractionPromptVisible { get; set; }
        public bool IsGraceWindowWarningActive { get; set; }
        public bool HasGraffitiWarningActive { get; set; }
        public bool HasBouncerWarningActive { get; set; }
        public bool IsEarlyClosePromptVisible { get; set; }
        public bool IsPaused { get; set; }
    }

    public class PriceMatrixItemViewModel
    {
        public string ProductId { get; set; }
        public string DisplayName { get; set; }
        public string Category { get; set; }
        public decimal BaseCost { get; set; }
        public decimal SuggestedRetail { get; set; }
        public decimal CurrentRetail { get; set; }
        public decimal ProfitMarginAmount { get; set; }
        public float ProfitMarginPercentage { get; set; }
        public string SensitivityFeedback { get; set; }
        public string SensitivityBadgeColor { get; set; }
        public bool IsUnlocked { get; set; }
        public bool IsEditable { get; set; }
        public bool IsImpulseAccessory { get; set; }
        public bool IsLimitedMode { get; set; }
        public decimal SuperDealPresetPrice { get; set; }
        public decimal MarginPlus15PresetPrice { get; set; }
        public bool BudgetConsciousAccepts { get; set; }
        public bool StandardAccepts { get; set; }
        public bool ProfessionalAccepts { get; set; }
    }

    public class StockCatalogItemViewModel
    {
        public string ProductId { get; set; }
        public string DisplayName { get; set; }
        public string Category { get; set; }
        public decimal UnitCost { get; set; }
        public bool IsUnlocked { get; set; }
        public int CurrentShelfStock { get; set; }
        public int InTransitStock { get; set; }
        public int RemainingNightlyAllowance { get; set; }
        public int OrderQuantity { get; set; }
        public bool IsEmergencyCreditEligible { get; set; }
        public bool IsLimitedMode { get; set; }
        public string LockReason { get; set; }
    }

    public class FinancialReportViewModel
    {
        public int InGameDay { get; set; }
        public decimal CoreServiceRevenue { get; set; }
        public decimal AncillaryRevenue { get; set; }
        public decimal GrossRevenue { get; set; }
        public decimal TargetGrossRevenue { get; set; }
        public decimal ProcurementExpenses { get; set; }
        public decimal UpgradeAndFixtureExpenses { get; set; }
        public decimal SabotageAndBribesExpenses { get; set; }
        public decimal CreditDebtRepayments { get; set; }
        public decimal OutstandingCreditDebt { get; set; }
        public decimal NetProfit { get; set; }
        public int CompletedSalesCount { get; set; }
        public int CompletedRepairsCount { get; set; }
        public int AngryWalkoutsCount { get; set; }
        public int CurrentReputationLevel { get; set; }
        public int CurrentXP { get; set; }
        public int PendingLevel { get; set; }
        public List<TransactionRowViewModel> RecentTransactions { get; set; } = new List<TransactionRowViewModel>();
        public List<HistoricalDayReportViewModel> HistoricalReports { get; set; } = new List<HistoricalDayReportViewModel>();
    }

    public class HistoricalDayReportViewModel
    {
        public int Day { get; set; }
        public decimal CoreServiceRevenue { get; set; }
        public decimal AncillaryRevenue { get; set; }
        public decimal TargetGrossRevenue { get; set; }
        public decimal NetProfit { get; set; }
        public int CompletedSalesCount { get; set; }
        public int CompletedRepairsCount { get; set; }
        public int XpEarned { get; set; }
    }

    public class TransactionRowViewModel
    {
        public string TimeText { get; set; }
        public string Description { get; set; }
        public decimal Amount { get; set; }
        public bool IsIncome { get; set; }
    }

    public class RivalIntelViewModel
    {
        public string RivalName { get; set; }
        public float VitalityPercentage { get; set; }
        public string VitalityStateName { get; set; }
        public string StateDescription { get; set; }
        public bool IsAcquired { get; set; }
        public bool HasActiveBouncer { get; set; }
        public decimal ShadyContactBouncerFee { get; set; }
        public bool CanDismissBouncer { get; set; }
        public bool IsLimitedMode { get; set; }
        public List<SabotageCardViewModel> AvailableOperations { get; set; } = new List<SabotageCardViewModel>();
    }

    public class SabotageCardViewModel
    {
        public string OperationType { get; set; }
        public string Title { get; set; }
        public decimal Cost { get; set; }
        public float VitalityDamage { get; set; }
        public float CatchRate { get; set; }
        public int RequiredLevel { get; set; }
        public bool IsUnlocked { get; set; }
        public bool CanAfford { get; set; }
        public bool IsAuthorizedTonight { get; set; }
        public bool IsCompleted { get; set; }
        public bool IsLimitedMode { get; set; }
        public bool CanExecute { get; set; }
        public bool IsBuyoutDeed { get; set; }
        public string RiskTier { get; set; }
        public string StatusNote { get; set; }
    }

    public class ShopUpgradeCardViewModel
    {
        public string UpgradeId { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string Category { get; set; }
        public decimal Cost { get; set; }
        public int RequiredLevel { get; set; }
        public bool IsUnlocked { get; set; }
        public bool IsPurchased { get; set; }
        public bool CanAfford { get; set; }
        public bool IsLimitedMode { get; set; }
        public bool CanExecute { get; set; }
        public string PrerequisiteTitle { get; set; }
        public string StatusNote { get; set; }
        public int PurchasedCount { get; set; }
        public int MaxPurchaseCount { get; set; } = 1;
    }

    public class TitleScreenViewModel
    {
        public string GameTitle { get; set; }
        public string Subtitle { get; set; }
        public bool HasValidSave { get; set; }
        public SaveSlotMetadata SaveMetadata { get; set; }
        public string SaveSummaryText { get; set; }
        public string StatusNoticeText { get; set; }
        public bool IsContinueEnabled { get; set; }
        public bool IsSettingsEnabled { get; set; }
        public string SettingsButtonText { get; set; }
        public bool IsOverwriteConfirmationVisible { get; set; }
    }

    public class SettingsViewModel
    {
        public bool IsVisible { get; set; }

        public float MasterVolume { get; set; }
        public string MasterVolumeText { get; set; }
        public float MusicVolume { get; set; }
        public string MusicVolumeText { get; set; }
        public float SfxVolume { get; set; }
        public string SfxVolumeText { get; set; }
        public float UiVolume { get; set; }
        public string UiVolumeText { get; set; }

        public float MouseSensitivity { get; set; }
        public string MouseSensitivityText { get; set; }
        public bool InvertYAxis { get; set; }
        public float FieldOfView { get; set; }
        public string FieldOfViewText { get; set; }

        public List<string> ResolutionLabels { get; set; } = new List<string>();
        public int SelectedResolutionIndex { get; set; }
        public List<string> WindowModeLabels { get; set; } = new List<string>();
        public int SelectedWindowModeIndex { get; set; }
        public bool VSyncEnabled { get; set; }
        public List<string> QualityPresetLabels { get; set; } = new List<string>();
        public int SelectedQualityPresetIndex { get; set; }
    }

    public class PauseMenuViewModel
    {
        public bool IsOverlayVisible { get; set; }
        public bool IsMainPanelVisible { get; set; }
        public bool IsQuitConfirmationVisible { get; set; }
        public bool IsHelpPanelVisible { get; set; }
        public bool IsSettingsOpen { get; set; }
        public bool SkipGuidedPrompts { get; set; }
        public bool IsSettingsButtonEnabled { get; set; }
        public bool IsHelpButtonEnabled { get; set; }
        public List<HelpTipEntryViewModel> HelpTips { get; set; } = new List<HelpTipEntryViewModel>();
    }

    public enum EndOfDaySummaryMode
    {
        ShiftSummary,
        OvernightReport
    }

    public class EndOfDaySummaryViewModel
    {
        public bool IsVisible { get; set; }
        public EndOfDaySummaryMode Mode { get; set; }
        public int CompletedDay { get; set; }
        public int NextDay { get; set; }

        public string TitleText { get; set; }
        public string SubtitleText { get; set; }
        public string StatusBadgeText { get; set; }
        public bool IsWarningBadge { get; set; }
        public bool IsSuccessBadge { get; set; }
        public bool ShowSavedBadge { get; set; }
        public string SavedBadgeText { get; set; }

        // Financials
        public decimal CoreServiceRevenue { get; set; }
        public decimal TargetGrossRevenue { get; set; }
        public decimal AncillaryRevenue { get; set; }
        public decimal TotalExpenses { get; set; }
        public decimal NetProfit { get; set; }
        public decimal EndingBalance { get; set; }
        public decimal EndingCreditDebt { get; set; }
        public bool IsTargetMet { get; set; }
        public bool IsNetProfitPositive { get; set; }

        public string CoreRevenueText { get; set; }
        public string TargetRevenueText { get; set; }
        public string AncillaryRevenueText { get; set; }
        public string TotalExpensesText { get; set; }
        public string NetProfitText { get; set; }
        public string EndingBalanceText { get; set; }
        public string CreditDebtText { get; set; }
        public bool ShowCreditDebtRow { get; set; }

        // Operations & Reputation
        public int CompletedSalesCount { get; set; }
        public int CompletedRepairsCount { get; set; }
        public int WalkoutCount { get; set; }
        public int XpEarned { get; set; }
        public int ReputationLevel { get; set; }
        public string ReputationTitle { get; set; }
        public bool DidLevelUp { get; set; }
        public string LevelUpBannerText { get; set; }

        public string SalesRepairsText { get; set; }
        public string WalkoutsText { get; set; }
        public string ReputationText { get; set; }
        public string XpEarnedText { get; set; }

        // Rival
        public float RivalVitality { get; set; }
        public string RivalSummaryText { get; set; }
        public string RivalSecondaryText { get; set; }
        public bool ShowRivalSecondaryText { get; set; }

        // Overnight Logistics
        public bool ShowLogisticsSection { get; set; }
        public string LogisticsSummaryText { get; set; }
        public bool HasRivalAlert { get; set; }
        public string RivalAlertText { get; set; }

        public string ContinueButtonText { get; set; }
    }

    public class Day1ChecklistItemViewModel
    {
        public string FlagKey { get; set; }
        public string Text { get; set; }
        public bool IsCompleted { get; set; }
        public bool IsCurrent { get; set; }
    }

    public class Day1ChecklistViewModel
    {
        public bool IsVisible { get; set; }
        public string HeaderTitle { get; set; }
        public string PhaseBadgeText { get; set; }
        public string ProgressText { get; set; }
        public string FooterHintText { get; set; }
        public int CompletedCount { get; set; }
        public int TotalCount { get; set; }
        public List<Day1ChecklistItemViewModel> Items { get; set; } = new List<Day1ChecklistItemViewModel>();
    }

    public class BuyoutEndingViewModel
    {
        public bool IsVisible { get; set; }
        public string BadgeText { get; set; }
        public string TitleText { get; set; }
        public string SequenceText { get; set; }
        public string StatsSectionTitle { get; set; }
        public string FreePlayNoticeText { get; set; }
        public string DismissHintText { get; set; }

        public int DaysPlayed { get; set; }
        public decimal TotalRevenue { get; set; }
        public int PerfectFitCount { get; set; }
        public int ReputationLevel { get; set; }
        public string ReputationTitle { get; set; }
        public decimal FinalCashBalance { get; set; }

        public string DaysPlayedText { get; set; }
        public string TotalRevenueText { get; set; }
        public string PerfectFitCountText { get; set; }
        public string ReputationText { get; set; }
        public string FinalCashText { get; set; }

        public string ContinueFreePlayButtonText { get; set; }
        public string ReturnToMenuButtonText { get; set; }
    }

    public class OnboardingTipToastViewModel
    {
        public bool IsVisible { get; set; }
        public string TipId { get; set; }
        public string BadgeText { get; set; }
        public string QueueBadgeText { get; set; }
        public string TitleText { get; set; }
        public string BodyText { get; set; }
        public string FooterHintText { get; set; }
        public float RemainingSeconds { get; set; }
        public int QueuedCount { get; set; }
    }

    public class HelpTipEntryViewModel
    {
        public string TipId { get; set; }
        public string TriggerText { get; set; }
        public string TitleText { get; set; }
        public string BodyText { get; set; }
        public string StatusBadgeText { get; set; }
        public bool IsSeen { get; set; }
    }
}
