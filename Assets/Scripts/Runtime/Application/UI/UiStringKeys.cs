using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace OpticalShop.Application.UI
{
    /// <summary>
    /// Centralized English source strings for HUD, Pause Menu, Laptop Hub (including Limited Mode,
    /// debt repayment, upgrades, and rival intel), and Station/Inventory prompts per WF-009 and Master GDD §20.14.
    /// Structured for later EN/IT localization table extraction without changing UI logic.
    /// </summary>
    public static class UiStringKeys
    {
        #region HUD & Day Cycle 

        public const string HudRepLevelFormat = "REP LV. {0} - {1}";
        public const string HudXpProgressFormat = "{0}/{1} XP";
        public const string HudCashFormat = "CASH: ${0:F2}";
        public const string HudDebtFormat = "DEBT: ${0:F2}";
        public const string HudObjectiveFormat = "OBJECTIVE: {0}";
        public const string HudDefaultMorningObjective = "Prepare the shop and flip the door sign to OPEN";
        public const string HudPhaseMorning = "MORNING (PREPARATION)";
        public const string HudPhaseOpenFormat = "OPEN SHOP - {0:D2}:{1:D2}";
        public const string HudPhaseNight = "NIGHT (MANAGEMENT / EXPLORATION)";
        public const string HudClosingGraceWarningFormat = "CLOSING GRACE WINDOW: {0}s (Finish serving remaining customers!)";
        public const string HudEarlyClosePrompt = "All daily customers cleared — Press [T] to Close Shop Early";
        public const string HudGraffitiAlert = "Exterior graffiti active (-5 XP checkout, 1.25x patience decay)";
        public const string HudPromoterAlert = "LuxOptic Promoter outside (-30% optical traffic)";
        public const string HudPausedIndicator = "PAUSED";

        #endregion


        #region Pause Menu & Quit Confirmation

        public const string PauseTitle = "Paused";
        public const string PauseResume = "Resume";
        public const string PauseSkipGuidedPrompts = "Skip Guided Prompts";
        public const string PauseQuitToMenu = "Quit to Menu";
        public const string PauseQuitConfirmTitle = "Unsaved Day Progress";
        public const string PauseQuitConfirmMessage = "Progress from the current day has not been saved. Quit anyway?";
        public const string PauseQuitConfirmAccept = "Quit Without Saving";
        public const string PauseQuitConfirmCancel = "Cancel";
        public const string PauseSettings = "Settings";
        public const string PauseHelp = "Help";

        #endregion


        #region Settings Panel

        public const string SettingsTitle = "Settings";
        public const string SettingsSectionAudio = "Audio";
        public const string SettingsSectionControls = "Controls & Camera";
        public const string SettingsSectionVideo = "Video & Display";
        public const string SettingsMasterVolume = "Master Volume";
        public const string SettingsMusicVolume = "Music Volume";
        public const string SettingsSfxVolume = "SFX Volume";
        public const string SettingsUiVolume = "UI Volume";
        public const string SettingsMouseSensitivity = "Mouse Sensitivity";
        public const string SettingsInvertY = "Invert Y Axis";
        public const string SettingsFov = "Field of View (FOV)";
        public const string SettingsResolution = "Resolution";
        public const string SettingsWindowMode = "Window Mode";
        public const string SettingsWindowModeFullscreen = "Fullscreen";
        public const string SettingsWindowModeBorderless = "Borderless Window";
        public const string SettingsWindowModeWindowed = "Windowed";
        public const string SettingsVSync = "VSync";
        public const string SettingsQualityPreset = "Quality Preset";
        public const string SettingsQualityLow = "Low";
        public const string SettingsQualityMedium = "Medium";
        public const string SettingsQualityHigh = "High";
        public const string SettingsResetDefaults = "Reset Defaults";
        public const string SettingsClose = "Back";
        public const string SettingsPercentFormat = "{0}%";
        public const string SettingsSensitivityFormat = "{0:F2}x";
        public const string SettingsFovFormat = "{0} deg";
        public const string SettingsSectionUpcoming = "Language, Accessibility & Controls";
        public const string SettingsLanguageLabel = "Language";
        public const string SettingsLanguageDesc = "English (IT localization planned)";
        public const string SettingsAccessibilityLabel = "Accessibility";
        public const string SettingsAccessibilityDesc = "Text Scale (100%-150%), Colorblind Profiles & Reduced Motion";
        public const string SettingsKeybindingsLabel = "Keybindings";
        public const string SettingsKeybindingsDesc = "Custom keyboard & gamepad remapping";
        public const string SettingsUpcomingBadge = "Planned";

        #endregion


        #region End-of-Day Summary

        public const string EndOfDayShiftTitleFormat = "Day {0} Shift Closed";
        public const string EndOfDayOvernightTitleFormat = "Day {0} Complete";
        public const string EndOfDayBadgeNormalClose = "Closing Complete";
        public const string EndOfDayBadgeEarlyClose = "Early Close";
        public const string EndOfDayBadgeForcedCutoff = "Forced Closing Cutoff";
        public const string EndOfDayBadgeSaved = "Game Saved";
        public const string EndOfDaySubtitleShift = "Review today's counter results before Night operations.";
        public const string EndOfDaySubtitleOvernightFormat = "Welcome to Day {0} Morning. Overnight summary:";

        public const string EndOfDaySectionFinances = "Financial Summary";
        public const string EndOfDaySectionOperations = "Operations & Reputation";
        public const string EndOfDaySectionRival = "LuxOptic Corp Status";
        public const string EndOfDaySectionLogistics = "Overnight Logistics";

        public const string EndOfDayLabelCoreRevenue = "Core Service Revenue";
        public const string EndOfDayLabelTargetRevenue = "Daily Rival Target (R_target)";
        public const string EndOfDayLabelAncillaryRevenue = "Ancillary Revenue";
        public const string EndOfDayLabelTotalExpenses = "Daily Expenses";
        public const string EndOfDayLabelNetProfit = "Net Profit";
        public const string EndOfDayLabelEndingBalance = "Cash Balance";
        public const string EndOfDayLabelCreditDebt = "Credit Debt";
        public const string EndOfDayLabelSalesRepairs = "Sales / Repairs";
        public const string EndOfDayLabelWalkouts = "Walkouts";
        public const string EndOfDayLabelReputation = "Reputation";
        public const string EndOfDayLabelXpEarned = "XP Earned";

        public const string EndOfDaySalesRepairsValueFormat = "{0} Sales  |  {1} Repairs";
        public const string EndOfDayReputationValueFormat = "Lv. {0} {1} ({2} XP)";
        public const string EndOfDayXpDeltaPositiveFormat = "+{0} XP";
        public const string EndOfDayXpDeltaFormat = "{0} XP";
        public const string EndOfDayLevelUpBannerFormat = "REPUTATION LEVEL UP! Lv. {0} -> Lv. {1} ({2})";

        public const string EndOfDayTargetProjectedMet = "Projected: Target Met (-5% Rival Vitality at Bed)";
        public const string EndOfDayTargetProjectedMissed = "Projected: Below Target (+5% Rival Recovery unless Sabotaged)";
        public const string EndOfDayRivalTargetMetFormat = "Target Met! LuxOptic Vitality {0:+0.#;-0.#;0}% -> {1:0.#}% ({2})";
        public const string EndOfDayRivalBlockedFormat = "Target Missed, but Sabotage blocked recovery -> {0:0.#}% ({1})";
        public const string EndOfDayRivalRecoveredFormat = "Target Missed. LuxOptic recovered {0:+0.#;-0.#;0}% -> {1:0.#}% ({2})";
        public const string EndOfDayRivalBankrupt = "LuxOptic Corp is Bankrupt (0% Vitality) - Ready for Buyout.";
        public const string EndOfDayRivalAcquired = "LuxOptic Corp Acquired - Market Monopolized.";
        public const string EndOfDayRivalProjectedFormat = "Current Vitality: {0:0.#}% ({1})";

        public const string EndOfDayLogisticsClearedFormat = "Workbench safety returned {0} frame(s) & {1} lens(es) to Backroom.";
        public const string EndOfDayLogisticsSweptFormat = "Bedtime sweep moved {0} floor box(es) ({1} units) to Backroom.";
        public const string EndOfDayLogisticsDeliveriesFormat = "Morning deliveries: {0} box(es) ({1} units) arrived.";
        public const string EndOfDayLogisticsImpulseFormat = "Impulse rack auto-refilled {0} unit(s) from Backroom.";
        public const string EndOfDayLogisticsQuiet = "No pending bench items, floor boxes, or morning deliveries.";

        public const string EndOfDayAlertGraffiti = "Rival Alert: LuxOptic vandals tagged the storefront with graffiti!";
        public const string EndOfDayAlertPromoter = "Rival Alert: A LuxOptic Sidewalk Promoter is outside the shop!";

        public const string EndOfDayContinueToNight = "Begin Night Phase";
        public const string EndOfDayContinueToMorningFormat = "Start Day {0}";
        public const string EndOfDayCurrencyFormat = "${0:F2}";
        public const string EndOfDaySignedCurrencyPositiveFormat = "+${0:F2}";
        public const string EndOfDaySignedCurrencyNegativeFormat = "-${0:F2}";

        #endregion


        #region Day 1 Guided Checklist

        public const string Day1ChecklistTitle = "Day 1 Guide";
        public const string Day1ChecklistPhaseMorning = "MORNING";
        public const string Day1ChecklistPhaseOpen = "OPEN SHOP";
        public const string Day1ChecklistPhaseNight = "NIGHT";
        public const string Day1ChecklistProgressFormat = "{0}/{1}";
        public const string Day1ChecklistFooterHint = "Toggle in Pause Menu ([Esc])";
        public const string Day1ChecklistMarkerDone = "[x]";
        public const string Day1ChecklistMarkerCurrent = "[>]";
        public const string Day1ChecklistMarkerPending = "[ ]";

        public const string Day1StepStockShelves = "Stock starter frames & lenses on shelves ([F] carry, [E] place)";
        public const string Day1StepStockImpulse = "Place Microfiber Cloth on the Countertop Impulse Rack ([E])";
        public const string Day1StepInspectLaptop = "Inspect the Laptop Hub ([Tab] or Office PC)";
        public const string Day1StepOpenShop = "Flip the Door Sign to OPEN";

        public const string Day1StepServeRepair = "Serve Customer 1 at the Repair Bench & Checkout";
        public const string Day1StepServeCashOptical = "Complete Customer 2's Eye Exam, Cut & Cash Checkout";
        public const string Day1StepServePosImpulse = "Complete Customer 3's Order + Impulse Cloth via Card/POS";
        public const string Day1StepFinishShift = "Serve remaining Day 1 customers to finish shift ([T] once all cleared)";

        public const string Day1StepReviewReport = "Review Day 1 Financial Report on the Laptop Hub";
        public const string Day1StepSleepSave = "Sleep in the Office Bed to save & start Day 2";

        #endregion

        #region Delivery Box HUD & Debt Badge

        public const string HudDebtBadgeFormat = "Debt: ${0:F2}";
        public const string DeliveryBoxTitle = "DELIVERY BOX";
        public const string DeliveryBoxEmpty = "Empty Box";
        public const string DeliveryBoxItemFormat = "{0}  (x{1} left)";
        public const string DeliveryBoxHintPlaceAndDrop = "[E] Place on Shelf  |  [F] Drop Box";
        public const string DeliveryBoxHintDropOnly = "[F] Drop Box";

        #endregion

        #region Buyout Victory & Free Play

        public const string BuyoutEndingBadge = "COMMERCIAL BUYOUT COMPLETE";
        public const string BuyoutEndingTitle = "LuxOptic Corp Annexed!";
        public const string BuyoutEndingSequenceText = "The corporate neon comes down across the street. Contractors raise your boutique's sign over the newly acquired annex—your independent optical lab now leads the entire district.";
        public const string BuyoutEndingStatsTitle = "Career Summary";
        public const string BuyoutEndingStatDaysLabel = "Days Operated";
        public const string BuyoutEndingStatRevenueLabel = "Total Revenue";
        public const string BuyoutEndingStatPerfectFitLabel = "Perfect Fit Exams";
        public const string BuyoutEndingStatReputationLabel = "Shop Reputation";
        public const string BuyoutEndingStatCashLabel = "Cash Reserves";
        public const string BuyoutEndingDaysFormat = "{0} Days";
        public const string BuyoutEndingDaySingular = "1 Day";
        public const string BuyoutEndingCurrencyFormat = "${0:N2}";
        public const string BuyoutEndingReputationFormat = "Lv. {0} — {1}";
        public const string BuyoutEndingReputationLevelOnlyFormat = "Lv. {0}";
        public const string BuyoutEndingFreePlayNotice = "Free Play unlocked: stay at Level 6 with LuxOptic Corp permanently retired—no rival attacks, no organic pressure, and no sabotage.";
        public const string BuyoutEndingContinueFreePlayButton = "Continue in Free Play";
        public const string BuyoutEndingReturnToMenuButton = "Return to Menu";
        public const string BuyoutEndingDismissHint = "Press [Esc] to continue in Free Play";

        #endregion

        #region Progressive Onboarding Tips & Pause Help

        public const string OnboardingTipBadge = "SHOP GUIDE";
        public const string OnboardingTipQueueFormat = "{0}/{1}";
        public const string OnboardingTipFooterHint = "Review anytime in Pause > Help";

        public const string PauseHelpTitle = "Optician's Guide & Tips";
        public const string PauseHelpSubtitle = "Review all 11 shop mechanics and progressive onboarding tips at any time.";
        public const string PauseHelpBackButton = "Back to Pause";
        public const string PauseHelpDismissHint = "Press [Esc] to return to Pause Menu";
        public const string PauseHelpStatusSeen = "UNLOCKED";
        public const string PauseHelpStatusGuide = "GUIDE";

        public const string OnboardingTipRep2Trigger = "Reputation Level 2";
        public const string OnboardingTipRep2Title = "Broken Arm Repairs & Cutter T2";
        public const string OnboardingTipRep2Body = "Customers can now arrive with Broken Arm repairs ($35 base fee). Upgrade your Lens Cutter to Tier 2 (Carbide) in the Laptop Hub to process Tier 2 frames and lenses.";

        public const string OnboardingTipTier2CutTrigger = "First Tier 2+ Lens Cut";
        public const string OnboardingTipTier2CutTitle = "Stress Bar & Spindle Brake";
        public const string OnboardingTipTier2CutBody = "Tier 2 and Tier 3 cuts build thermal stress. Hold [Space] to brake and cool the spindle—crossing 75% risks shattering the lens, and 100% shatters it immediately.";

        public const string OnboardingTipRep3Trigger = "Reputation Level 3";
        public const string OnboardingTipRep3Title = "Cylinder/Axis & Smart Upgrades";
        public const string OnboardingTipRep3Body = "Eye exams now include Cylinder and Axis phases (10° dial). Auto-Phoropter and Smart Register upgrades are now available in the Laptop Hub.";

        public const string OnboardingTipGraffitiTrigger = "First Exterior Graffiti";
        public const string OnboardingTipGraffitiTitle = "Sponge & Bucket Cleanup";
        public const string OnboardingTipGraffitiBody = "LuxOptic tagged your storefront! Active graffiti increases patience decay (1.25x) and deducts -5 XP per checkout. Pick up the sponge ([F]) and hold [LMB] to scrub it off.";

        public const string OnboardingTipPromoterTrigger = "First Sidewalk Promoter";
        public const string OnboardingTipPromoterTitle = "Dismissing the Rival Promoter";
        public const string OnboardingTipPromoterBody = "A LuxOptic promoter outside reduces optical traffic by 30%. Dismiss them via the Shady Contact ($100 in Rival Intel) or by completing 3 Super Deal checkouts.";

        public const string OnboardingTipWalkoutTrigger = "First Customer Walkout";
        public const string OnboardingTipWalkoutTitle = "Reading the Patience Ring";
        public const string OnboardingTipWalkoutBody = "Watch each customer's overhead patience ring (Green → Yellow → Red). Walkouts cost -15 XP; seating customers slows decay, and cutting lenses freezes their patience.";

        public const string OnboardingTipOutOfStockTrigger = "First Out of Stock";
        public const string OnboardingTipOutOfStockTitle = "Restocking from the Laptop Hub";
        public const string OnboardingTipOutOfStockBody = "A customer left because no eligible frame or lens was on hand (Lost Sale, 0 XP). Open the Laptop Hub ([Tab]) during Morning or Night to order stock for next-morning delivery.";

        public const string OnboardingTipCreditPurchaseTrigger = "First Emergency Credit Order";
        public const string OnboardingTipCreditPurchaseTitle = "Outstanding Credit Debt";
        public const string OnboardingTipCreditPurchaseBody = "Emergency Tier 1 stock orders add 1.2x of any cash shortfall to your Outstanding Credit Debt. Repay debt anytime in Stock & Supplies with zero ongoing interest.";

        public const string OnboardingTipAcceptedMarkupTrigger = "First Accepted Markup";
        public const string OnboardingTipAcceptedMarkupTitle = "Markup Trade-Offs";
        public const string OnboardingTipAcceptedMarkupBody = "Pricing above Suggested Retail is accepted up to a customer's budget, but costs -15 patience and disables both Cash Tips and impulse accessory purchases.";

        public const string OnboardingTipFirstSabotageTrigger = "First Sabotage Unlocked";
        public const string OnboardingTipFirstSabotageTitle = "Rival Intel & Night Patrol";
        public const string OnboardingTipFirstSabotageBody = "Optional nighttime pranks are now unlocked in the Laptop Hub's Rival Intel tab. Authorize an operation at Night and stay outside the patrol guard's flashlight cone across the street.";

        public const string OnboardingTipRep4Trigger = "Reputation Level 4";
        public const string OnboardingTipRep4Title = "Repair Bench T2 & Auto-Feed Clamp";
        public const string OnboardingTipRep4Body = "Repair Bench T2 (wider sweet spots + $10 Ultrasonic Deep Clean) and the Lens Cutter Auto-Feed Clamp (5s → 1s load/unload) are now unlocked in Shop Upgrades.";

        #endregion


        #region Title Screen

        public const string TitleGameName = "OPTICAL SHOP SIMULATOR";
        public const string TitleSubtitle = "Cozy Boutique & Optical Lab";
        public const string TitleContinueButton = "Continue";
        public const string TitleNewGameButton = "New Game";
        public const string TitleSettingsButton = "Settings";
        public const string TitleSettingsComingSoonButton = "Settings (Coming Soon)";
        public const string TitleQuitButton = "Quit to Desktop";
        public const string TitleSaveSummaryFormat = "Day {0}  |  ${1:F2}  |  Rep Lv. {2} ({3} XP)";
        public const string TitleNoSaveSummary = "No saved shop found";
        public const string TitleBackupRecoveredNotice = "Backup save detected and ready to restore.";
        public const string TitleOverwriteConfirmTitle = "Start New Game?";
        public const string TitleOverwriteConfirmMessage = "Starting a new game begins a fresh Day 1 session. Saving at bedtime will overwrite your existing save slot. Continue?";
        public const string TitleOverwriteConfirmAccept = "Start Fresh Day 1";
        public const string TitleOverwriteConfirmCancel = "Cancel";

        #endregion


        #region Laptop Hub Shell & Limited Mode

        public const string LaptopTitle = "Optical Shop Laptop Hub";
        public const string LaptopCashFormat = "CASH: ${0:F2}";
        public const string LaptopDebtFormat = "DEBT: ${0:F2}";
        public const string LaptopRepFormat = "LV. {0} ({1}) - {2} XP";
        public const string LaptopLimitedModeBanner = "LIMITED MODE (SHOP OPEN) — Read-only management. Shady Contact dismissal remains available.";
        public const string LaptopLimitedModeActionBlocked = "Edits and purchases are disabled while the shop is open.";
        public const string LaptopCloseButton = "Close";
        public const string LaptopTabPriceMatrix = "Price Matrix";
        public const string LaptopTabStockSupplies = "Stock & Supplies";
        public const string LaptopTabFinancialReports = "Financial Reports";
        public const string LaptopTabRivalIntel = "Rival Intel";
        public const string LaptopTabShopUpgrades = "Shop Upgrades";
        public const string LaptopBrandTag = "OpticOS";
        public const string LaptopLimitedModeSubtext = "Pricing, stock orders, upgrades, and night operations unlock during Morning & Night phases.";
        public const string LaptopLockLimitedBadge = "Morning / Night Only";
        public const string LaptopLockFundsBadge = "Insufficient Funds";
        public const string LaptopLockProgressionBadgeFormat = "Requires Rep Lv. {0}";

        #endregion


        #region Price Matrix Tab

        public const string PricePresetSuperDeal = "-10% Super Deal";
        public const string PricePresetSuggestedRetail = "Suggested Retail";
        public const string PricePresetPlus15Margin = "+15% Margin";
        public const string PricePresetAppliedFormat = "Applied {0} preset to {1}.";
        public const string PricePresetAppliedAllFormat = "Applied {0} preset to all optical frames and lenses.";
        public const string PriceSensitivitySuperDeal = "Super Deal (+5 XP)";
        public const string PriceSensitivityFairPrice = "Fair Price";
        public const string PriceSensitivityAcceptedMarkup = "Accepted Markup";
        public const string PriceSensitivityOverBudget = "Over Budget (-5 XP)";
        public const string PriceSensitivityFixedImpulse = "Fixed Impulse Price";
        public const string PriceRowCostSuggestedFormat = "Cost: ${0:F2} | Suggested: ${1:F2}";
        public const string PriceRowMarginFormat = "Margin: {0:F1}%";
        public const string PriceArchetypeAcceptanceFormat = "Budget-Conscious: {0} | Standard: {1} | Professional: {2}";
        public const string PriceUpdatedFeedbackFormat = "Updated {0} price to ${1:F2}.";
        public const string PricePresetToolbarLabel = "Apply to All Optical SKUs:";
        public const string PriceStepDecrement = "-$1";
        public const string PriceStepIncrement = "+$1";
        public const string PriceArchetypeAccepts = "OK";
        public const string PriceArchetypeRejects = "Over";
        public const string PriceLockedImpulseTag = "Fixed";

        #endregion


        #region Stock & Supplies Tab

        public const string StockCartEmptyError = "Cart is empty. Select at least one item.";
        public const string StockInsufficientFundsFormat = "Insufficient funds. Total: ${0:F2}, Cash: ${1:F2}.";
        public const string StockEmergencyCreditSuccessFormat = "Order completed on emergency credit (Cash: ${0:F2}, Debt added: ${1:F2}). Arriving tomorrow morning.";
        public const string StockOrderSuccessFormat = "Order placed! Paid ${0:F2}. Delivery boxes arriving tomorrow morning.";
        public const string StockNightlyCapReached = "Nightly order limit reached (max 50 units per SKU).";
        public const string StockCutterHeadPrereqRequired = "Requires matching Cutter machine upgrade before buying replacement heads.";
        public const string StockOnHandTransitFormat = "On Hand: {0} | In Transit: {1}";
        public const string StockUnlockedTag = "[Unlocked]";
        public const string StockLockedTag = "[Locked]";
        public const string StockQuantityLabel = "Quantity";
        public const string StockOrderLineFormat = "{0} - ${1:F2}/unit";
        public const string StockOrderTotalFormat = "Order Total: ${0:F2}";
        public const string StockEmergencyCreditTag = "(Emergency Credit +20% on shortfall)";
        public const string StockSubmitOrderButton = "Submit Order";
        public const string StockRepayDebtButton = "Repay Debt";
        public const string StockDebtStatusFormat = "Outstanding Credit Debt: ${0:F2} | Cash: ${1:F2}";
        public const string StockDebtZero = "Outstanding Credit Debt: $0.00";
        public const string StockNoDebtToRepay = "No outstanding credit debt to repay.";
        public const string StockInsufficientFundsForDebtFormat = "Insufficient cash to repay debt. Required: ${0:F2}, Cash: ${1:F2}.";
        public const string StockDebtRepaidFormat = "Repaid ${0:F2} toward credit debt. Remaining debt: ${1:F2}.";
        public const string StockEmergencyCreditCardTitle = "Emergency Credit Line (1.2x Shortfall)";
        public const string StockEmergencyCreditCardHint = "Tier 1 frames & lenses can be ordered when low on cash. Shortfall adds 1.2x debt with 0% ongoing interest.";
        public const string StockTier1CreditEligibleBadge = "T1 Credit Eligible";
        public const string StockUnitCostFormat = "${0:F2} / unit";

        #endregion


        #region Financial Reports Tab

        public const string FinanceReportHeaderFormat = "Financial Report — Day {0}";
        public const string FinanceCoreRevenueFormat = "Core Service Revenue: ${0:F2}";
        public const string FinanceAncillaryRevenueFormat = "Ancillary Revenue: ${0:F2}";
        public const string FinanceTargetRevenueFormat = "Daily Target (R_target): ${0:F2}";
        public const string FinanceStockProcurementFormat = "Stock Procurement: -${0:F2}";
        public const string FinanceUpgradesFixturesFormat = "Upgrades & Fixtures: -${0:F2}";
        public const string FinanceSabotageFinesFormat = "Sabotage & Fines: -${0:F2}";
        public const string FinanceDebtBalanceFormat = "Outstanding Credit Debt: ${0:F2} (Repaid: -${1:F2})";
        public const string FinanceNetProfitFormat = "Net Profit: ${0:F2}";
        public const string FinanceSalesRepairsXpFormat = "Sales: {0} | Repairs: {1} | Rep Lv. {2} ({3} XP)";
        public const string FinancePendingLevelUpFormat = "Pending Night Level-Up: Lv. {0}";
        public const string FinanceHistoryHeader = "End-of-Day Report History";
        public const string FinanceHistoryRowFormat = "Day {0}: Core ${1:F2} / Target ${2:F2} | Ancillary ${3:F2} | Net ${4:F2} | XP {5:+0;-0;0}";
        public const string FinanceSectionSummary = "Daily Ledger Summary";
        public const string FinanceTransactionsHeader = "Today's Transactions";
        public const string FinanceHistoryEmptyTitle = "No Prior Days Archived";
        public const string FinanceHistoryEmptyBody = "Complete Day 1 and sleep in the Office Bed to record your first End-of-Day financial report.";
        public const string FinanceTransactionsEmptyBody = "No transactions recorded yet today. Sales, repairs, and orders will appear here.";

        #endregion


        #region Rival Intel & Sabotage Tab

        public const string RivalNameLuxOptic = "LuxOptic Corp";
        public const string RivalVitalityFormat = "{0:F1}% Rival Vitality";
        public const string RivalStateThriving = "Operating at full strength. Aggressive competition and Morning attack risk (Graffiti / Sidewalk Promoter).";
        public const string RivalStateStruggling = "Under financial pressure. Promoter disabled (Graffiti attacks only).";
        public const string RivalStateFailing = "Storefront boarded up. Incoming attacks disabled. Critical vitality.";
        public const string RivalStateBankrupt = "Storefront condemned and closed! Ready for Commercial Buyout ($10,000) at Rep Lv. 6.";
        public const string RivalStateAcquired = "PERMANENTLY ACQUIRED. Annexed to your optical boutique.";
        public const string RivalDismissPromoterButtonFormat = "Pay Shady Contact (${0:F2}) to Dismiss Promoter";
        public const string RivalPromoterDismissedFeedback = "Sidewalk Promoter dismissed!";
        public const string RivalAuthorizeOperationButton = "Authorize Night Operation";
        public const string RivalSabotageAuthorizedButton = "Authorized for Tonight";
        public const string RivalSabotageCompletedButton = "Completed";
        public const string RivalSabotageAuthorizedFeedbackFormat = "{0} authorized for tonight (no upfront charge; cash commits on completion).";
        public const string RivalPurchaseBuyoutButton = "Purchase Commercial Buyout Deed ($10,000)";
        public const string RivalBuyoutRequiresLevel6 = "Requires Rep Lv. 6 and 0% Rival Vitality";
        public const string RivalBuyoutCompletedTag = "Commercial Buyout Complete";
        public const string RivalCatchRiskFormat = "{0:F0}% Guard Catch Risk";
        public const string RivalCatchRiskNone = "No Risk (Legal)";
        public const string RivalOperationCostDamageFormat = "Cost: ${0:F2} | Vitality Impact: -{1:F0}%";
        public const string RivalOperationUnlockFormat = "Risk: {0} (Requires Rep Lv. {1})";
        public const string RivalNoActiveThreatsTitle = "Storefront Quiet — No Active Threats";
        public const string RivalNoActiveThreatsBody = "No LuxOptic street promoter is outside today. Morning alerts will appear here if rival activity starts.";
        public const string RivalActiveThreatTitle = "Active Threat: LuxOptic Sidewalk Promoter (-30% Optical Traffic)";
        public const string RivalBuyoutDeedBadge = "FLAGSHIP ACQUISITION DEED";

        #endregion


        #region Shop Upgrades Tab 

        public const string UpgradesInstalledButton = "Installed";
        public const string UpgradesBuyInstallButton = "Buy & Install";
        public const string UpgradesAlreadyInstalled = "This upgrade is already installed.";
        public const string UpgradesInsufficientFundsFormat = "Insufficient funds. Cost: ${0:F2}, Cash: ${1:F2}.";
        public const string UpgradesInstalledFeedback = "Upgrade installed successfully!";
        public const string UpgradesPrerequisiteRequired = "Requires prerequisite upgrade.";
        public const string UpgradesRepRequiredFormat = "Requires Reputation Level {0}.";
        public const string UpgradesCostLevelFormat = "Cost: ${0:F2} | Required Rep Lv. {1}";
        public const string UpgradesStoreCapFormat = "Store Capacity: {0} -> {1}";
        public const string UpgradesShelfCountFormat = "Display Shelf Units: {0}/{1}";
        public const string UpgradesBuyoutLockedVitality = "Requires LuxOptic Corp Vitality at 0%.";
        public const string UpgradesBuyoutLockedLevel = "Requires Reputation Level 6.";
        public const string UpgradesOwnedBadge = "INSTALLED";
        public const string UpgradesTitleCountFormat = "{0} ({1}/{2})";
        public const string UpgradesStatusSummaryFormat = "{0} | {1} | {2}";

        #endregion


        #region Stations, Inventory & Archetypes

        public const string PromptFlipSignOpen = "Flip Sign to OPEN";
        public const string PromptFlipSignClosed = "Flip Sign to CLOSED";
        public const string PromptDoorSignOpenStatus = "Shop is OPEN";
        public const string PromptDoorSignNightStatus = "Shop is CLOSED";
        public const string PromptSleepInBed = "Sleep in Office Bed (Save & Next Day)";
        public const string PromptBedNightOnly = "Can only sleep during Night Phase";
        public const string PromptGenericInteract = "Press [E] to interact";
        public const string PromptOpenLaptopHub = "Open Laptop Hub [Tab]";
        public const string PromptPickUpDeliveryBox = "Pick Up Delivery Box [F]";
        public const string PromptDropBox = "Drop Box [F]";
        public const string PromptStockShelf = "Stock Shelf [E]";
        public const string PromptStockImpulseRack = "Stock Impulse Rack [E]";
        public const string InventoryShelfSlotFull = "Shelf slot is full (max 10 units).";
        public const string InventoryImpulseSlotFull = "Impulse rack slot is full (max 10 units).";
        public const string StationSnellenPhase1Sphere = "Snellen Eye Exam — Phase 1: Sphere";
        public const string StationSnellenPhase2Cylinder = "Snellen Eye Exam — Phase 2: Cylinder";
        public const string StationSnellenPhase3Axis = "Snellen Eye Exam — Phase 3: Axis";
        public const string StationSnellenPerfectFit = "Perfect Fit (+15 XP)";
        public const string StationSnellenSloppyFit = "Sloppy Fit (-10% Discount)";
        public const string StationSnellenTitleFormat = "EYE EXAM — {0}";
        public const string StationSnellenRightEye = "RIGHT EYE (OD)";
        public const string StationSnellenLeftEye = "LEFT EYE (OS)";
        public const string StationSnellenPhaseSphere = "Phase 1: Sphere Adjustment";
        public const string StationSnellenPhaseCylinder = "Phase 2: Cylinder (Astigmatism)";
        public const string StationSnellenPhaseAxis = "Phase 3: Axis Alignment (0°-180°)";
        public const string StationSnellenEyeActive = "ACTIVE";
        public const string StationSnellenEyeOccluded = "OCCLUDED";
        public const string StationSnellenTrialOdLabel = "OD (Right)";
        public const string StationSnellenTrialOsLabel = "OS (Left)";
        public const string StationSnellenHintFarBlurry = "Customer: \"Far away is blurry...\"";
        public const string StationSnellenHintNearBlurry = "Customer: \"Can't read close up...\"";
        public const string StationSnellenHintCylinder = "Customer: \"Lines look uneven...\"";
        public const string StationSnellenHintAxis = "Customer: \"Still slanted — rotate the dial.\"";
        public const string StationSnellenFeedbackFormat = "Customer: \"{0}\"";
        public const string StationSnellenSelectSphereFirst = "Select a spherical lens (+ or -) before confirming.";
        public const string StationSnellenSphereRedHeader = "(+) RED — Convex";
        public const string StationSnellenSphereBlueHeader = "(-) BLUE — Concave";
        public const string StationSnellenCylinderHeader = "CYLINDRICAL LENSES (Rep 3+)";
        public const string StationSnellenAxisHeader = "AXIS DIAL (0°-180° — 10° Steps)";
        public const string StationSnellenNoneValue = "None";
        public const string StationSnellenNoLensValue = "No Lens";
        public const string StationSnellenConfirmButton = "Confirm Step [E]";
        public const string StationSnellenExitButton = "Exit Exam [RMB]";
        public const string StationSnellenControlsHint = "[Click / Wheel] Select Lens  |  [E] Confirm Step  |  [RMB] Exit Exam  |  [Esc] Pause";
        public const string StationCutterHoldSpaceBrake = "Hold [Space] to Brake Stress";
        public const string StationCutterWornHead = "Worn Cutter Head (<20%)";
        public const string StationCutterUnderTieredHead = "Under-Tiered Cutter Head (75% Shatter Risk)";
        public const string StationCutterShatterRetry = "Lens shattered! Drawing spare lens for retry...";
        public const string StationCutterShatterCancelled = "Lens shattered! No spare lens in stock — order cancelled.";
        public const string PromptCutterTakeGlasses = "Take Assembled Glasses [E]";
        public const string PromptCutterStartCut = "Start Lens Cut [E]";
        public const string PromptCutterStartCutWithBrake = "Start Lens Cut [E] (Hold [Space] to Brake Stress)";
        public const string PromptCutterWaitingForOrder = "Lens Cutter — No Reserved Order in Tray";
        public const string PromptCutterLoadReservedOrder = "Load Reserved Order into Cutter [E]";
        public const string PromptCutterInsertMaterials = "Insert Frame, Uncut Lens & Prescription Ticket";
        public const string PromptCutterInsertFrame = "Insert Frame";
        public const string PromptCutterInsertLens = "Insert Uncut Lens";
        public const string PromptCutterInsertTicket = "Insert Prescription Ticket";
        public const string PromptCutterSwapHead = "Swap Cutter Head on Magnetic Rack";
        public const string StationCutterBrakingActive = "Stress Brake Active (-10%/s, 0.5x Speed)";
        public const string StationCutterTier1NoStress = "N/A (Tier 1 — No Stress)";
        public const string StationCutterComplete = "Cut Complete — Glasses Ready for Checkout";
        public const string StationCutterCompletePerfectFit = "Cut Complete — Perfect Fit Ready for Checkout";
        public const string StationCutterLoadingClampsFormat = "Clamping Order ({0:F1}s)...";
        public const string StationCutterUnloadingClampsFormat = "Releasing Glasses ({0:F1}s)...";
        public const string StationCutterHeadStatusFormat = "Head: {0} ({1}/{2} uses)";
        public const string StationCutterRequiredTierFormat = "Required Head Tier: T{0}";
        public const string StationCutterPatiencePaused = "Customer Patience Paused";
        public const string StationRepairAttemptFormat = "Repair Bench — Attempt {0}/2";
        public const string StationRepairPerfect = "Perfect Repair! (+25% Tip, +5 XP)";
        public const string StationRepairUltrasonic = "Ultrasonic Deep Clean (+$10.00)";
        public const string StationRepairFailed = "Repair Failed (-5 XP)";
        public const string PromptRepairStart = "Start Repair Task [E]";
        public const string PromptRepairWaitingForCustomer = "Repair Bench — Waiting for Repair Customer";
        public const string PromptRepairInProgress = "Repair in Progress";
        public const string StationRepairTitle = "SERVICE & REPAIR BENCH";
        public const string StationRepairTier1Tag = "Tier 1";
        public const string StationRepairTier2Tag = "Tier 2 (+30% Zones, +$10 Ultrasonic)";
        public const string StationRepairTaskLooseScrew = "Loose Screw ($20.00)";
        public const string StationRepairTaskBentFrame = "Bent Frame ($25.00)";
        public const string StationRepairTaskBrokenArm = "Broken Arm ($35.00)";
        public const string StationRepairInstrLooseScrew = "Hold [E] to torque screw; release inside the green zone (bullseye = +25% tip)";
        public const string StationRepairInstrBentFrameFormat = "Bent Frame — Pass {0}/2: Press [Space] inside the center alignment zone";
        public const string StationRepairInstrBrokenArmFormat = "Target Arm: {0} {1} — Select matching arm [1]-[6], then press [E] to pin";
        public const string StationRepairScrewHoldPrompt = "Hold [E] to Tighten";
        public const string StationRepairScrewInGreen = "GREEN ZONE — Release [E]!";
        public const string StationRepairScrewInBullseye = "BULLSEYE! Release [E] now!";
        public const string StationRepairScrewOverTorque = "OVER-TORQUE!";
        public const string StationRepairScrewProgressFormat = "Torque: {0:F0}%";
        public const string StationRepairBentPass1Hit = "Pass 1 aligned! Pass 2 is 15% faster.";
        public const string StationRepairFirstStrikeSlip = "Slip! 1st attempt missed — Attempt 2/2 ready.";
        public const string StationRepairCompleteCheckoutFormat = "Repair Complete (${0:F2}) — Customer routed to Checkout";
        public const string StationRepairCompletePerfectCheckoutFormat = "Perfect Repair! (${0:F2} + ${1:F2} Tip) — Customer routed to Checkout";
        public const string StationRepairCompleteUltrasonicCheckoutFormat = "Repair Complete (${0:F2} + ${1:F2} Ultrasonic) — Customer routed to Checkout";
        public const string StationRepairCompletePerfectUltrasonicCheckoutFormat = "Perfect Repair! (${0:F2} + ${1:F2} Tip + ${2:F2} Ultrasonic) — Customer routed to Checkout";
        public const string StationRepairArmPinButton = "Pin Selected Arm [E]";
        public const string StationRepairCancelButton = "Exit Bench [RMB]";
        public const string StationRepairControlsHint = "[RMB / Q] = Exit Bench";
        public const string StationRepairSideLeft = "Left";
        public const string StationRepairSideRight = "Right";
        public const string StationRepairColorBlack = "Black";
        public const string StationRepairColorTortoise = "Tortoise";
        public const string StationRepairColorSilver = "Silver";
        public const string StationRepairBrokenArmCaddyHeader = "Bench Parts Caddy (6 Arms):";
        public const string StationCheckoutCash = "Cash Payment";
        public const string StationCheckoutCardPos = "Card / POS Payment";
        public const string StationCheckoutSmartRegister = "Smart Register (Exact Change)";
        public const string StationCheckoutImpulseAddOn = "Impulse Add-On";
        public const string PromptDeskWaitingForCustomer = "Front Desk — Waiting for Customer";
        public const string PromptDeskConfirmOrder = "Confirm Customer Order [E]";
        public const string PromptDeskOpenCheckout = "Open Cash Register [E]";
        public const string PromptDeskResumeCheckout = "Resume Cash Register [E]";
        public const string PromptDeskDropGlasses = "Place Finished Glasses in Tray [E]";
        public const string StationDeskOrderTabletTag = "Order Tablet: Pre-Filled";
        public const string StationDeskPriceSuperDeal = "Super Deal (+15 Patience, +5 XP)";
        public const string StationDeskPriceFair = "Fair Price";
        public const string StationDeskPriceMarkup = "Accepted Markup (-15 Patience, No Tips/Impulse)";
        public const string StationDeskPriceOverBudget = "Over Budget! Customer Angry (-5 XP)";
        public const string StationDeskNeedsExamFirst = "Requires Snellen Eye Exam First";
        public const string StationDeskReadyForCheckout = "Ready for Checkout Register";
        public const string StationCheckoutTitle = "CHECKOUT COUNTER & CASH REGISTER";
        public const string StationCheckoutOrderLineFormat = "ORDER: ${0:F2}";
        public const string StationCheckoutImpulseLineFormat = "IMPULSE ({0}): +${1:F2}";
        public const string StationCheckoutUltrasonicLineFormat = "ULTRASONIC CLEAN: +${0:F2}";
        public const string StationCheckoutTipLineFormat = "TIP: +${0:F2}";
        public const string StationCheckoutTotalLineFormat = "TOTAL DUE: ${0:F2}";
        public const string StationCheckoutReceivedFormat = "RECEIVED: ${0:F2}";
        public const string StationCheckoutChangeDueFormat = "CHANGE DUE: ${0:F2}";
        public const string StationCheckoutAssembledChangeFormat = "ASSEMBLED CHANGE: ${0:F2}";
        public const string StationCheckoutOpenDrawerButton = "Collect Cash & Open Drawer";
        public const string StationCheckoutDrawerOpenTag = "CASH DRAWER OPEN";
        public const string StationCheckoutPrintReceiptButton = "Print Receipt [E]";
        public const string StationCheckoutExitButton = "Exit Register [Q]";
        public const string StationCheckoutPosTapButton = "Tap Card (Contactless POS)";
        public const string StationCheckoutPosAmountFormat = "AMOUNT DUE: ${0:F2}";
        public const string StationCheckoutPosReady = "Ready — Click Tap Card or press [E]";
        public const string StationCheckoutPosProcessingFormat = "Authorizing Contactless POS... {0:F1}s";
        public const string StationCheckoutPosApproved = "POS Approved! Completing sale...";
        public const string StationCheckoutImpulseRackHeader = "COUNTERTOP IMPULSE RACK";
        public const string StationCheckoutImpulseRackEmpty = "Impulse Rack Empty (0%)";
        public const string StationCheckoutImpulseSlotFormat = "{0}: ${1:F0} (x{2})";
        public const string StationCheckoutImpulseBarkFormat = "Customer: \"I'll grab a {0} too!\" (+${1:F2})";
        public const string StationCheckoutTagPerfectFit = "Perfect Fit (+50% Tip, +15 XP)";
        public const string StationCheckoutTagSloppyFit = "Sloppy Fit (D16 Discount, $0 Tip)";
        public const string StationCheckoutTagPerfectRepair = "1st-Attempt Perfect Repair (+25% Tip, +5 XP)";
        public const string StationCheckoutTagRepairBase = "Repair Service";
        public const string StationCheckoutControlsCashHint = "[LMB] Add Change | [RMB] Remove Last / Exit | [Q] Exit (Keep Tray) | [E] Print Receipt";
        public const string StationCheckoutControlsPosHint = "[LMB / E] Tap Contactless Card | [Q / RMB] Exit Register";
        public const string StationCheckoutReceiptSuccessFormat = "Sale Completed! Collected ${0:F2} (Core ${1:F2} | Ancillary ${2:F2})";
        public const string ArchetypeBudgetConscious = "Budget-Conscious";
        public const string ArchetypeStandard = "Standard";
        public const string ArchetypeProfessional = "Professional";

        #endregion


        #region Customer Billboard, Dialogue & Desk Dispatch 

        public const string CustomerSpeakerDefault = "Customer";
        public const string CustomerServiceOptical = "Prescription Glasses";
        public const string CustomerServiceRepair = "Frame Repair";
        public const string CustomerStatusStockAvailableFormat = "${0:F2} — Stock Available";
        public const string CustomerStatusOutOfStock = "Out of Stock";
        public const string CustomerStatusRepairFeeFormat = "Repair Fee: ${0:F2}";
        public const string CustomerStatusWaitingExterior = "Waiting Outside";
        public const string CustomerStatusWaitingInterior = "Waiting in Lobby";
        public const string StationDeskItemCollectedFormat = "{0} (Collected)";
        public const string StationDeskEmptyTitle = "Reception Counter";
        public const string StationDeskEmptyBody = "Waiting for next customer order.";
        public const string StationDeskNoItemsRequired = "No retail items required for this service.";
        public const string BillboardServiceTagOptical = "RX";
        public const string BillboardServiceTagRepair = "RP";
        public const string BillboardServiceTagCheckout = "$";
        public const string BillboardMoodGlyphCalm = "OK";
        public const string BillboardMoodGlyphHurried = "!";
        public const string BillboardMoodGlyphCritical = "!!";
        public const string CustomerDialogueDefaultGreeting = "Hello! How can you help me today?";
        public const string CustomerDialogueDefaultOptical = "Hi! I would like a pair of {frame} fitted with {lens} lenses.";
        public const string CustomerDialogueDefaultRepair = "Excuse me, my glasses need a {service}. Could you fix them for me?";
        public const string CustomerChoiceDispatchExam = "[1] Let's test your vision first. Follow me to the exam chair.";
        public const string CustomerChoiceDispatchRepair = "[1] Let me take a look at the repair bench.";
        public const string CustomerChoiceNoStockDisabled = "[1] [Out of Stock] Cannot fulfill";
        public const string CustomerChoiceDismissNoStock = "[2] I'm sorry, we're currently out of stock.";
        public const string CustomerChoiceWait = "[2] Please wait a moment.";
        public const string CustomerChoiceDismissBusy = "[2] We cannot take repairs right now.";
        public const string CustomerTooltipOutOfStockFormat = "Out of stock: {0}";
        public const string StationDeskGoToExamButton = "Go to Exam Chair";
        public const string StationDeskGoToRepairButton = "Go to Repair Bench";
        public const string StationDeskStockAvailable = "All Items Available";
        public const string StationDeskCheckStock = "Out of Stock";

        #endregion


        #region Furniture Placement

        public const string PlacementNightOnly = "Furniture placement is only available during the Night Phase.";
        public const string PlacementFixedAnchorError = "Fixed shop stations cannot be moved or replaced.";
        public const string PlacementSeatingAnchorOnly = "Seating expansions snap to predefined floor-plan anchor slots.";
        public const string PlacementBlockedByObstacle = "Placement blocked by an obstacle or existing furniture.";
        public const string PlacementBlockedNavigation = "Placement rejected: would block customer access to a shop station.";
        public const string PlacementInvalidSurface = "Aim at a valid floor or wall surface within 2.5m.";
        public const string PlacementShelfCapReached = "Maximum display shelf limit reached (6/6 units).";
        public const string PlacementInsufficientFundsFormat = "Insufficient funds for placement. Cost: ${0:F2}, Cash: ${1:F2}.";
        public const string PlacementConfirmedFormat = "Placed {0} (-${1:F2}).";
        public const string PlacementRelocatedFormat = "Moved {0} to new grid position.";
        public const string PlacementInvalidItem = "Invalid furniture item for placement.";

        #endregion


        #region Exterior Rival Attacks (RIV-001)

        public const string PromptPickUpSponge = "[F] Pick Up Cleaning Sponge";
        public const string PromptDropSponge = "[F] Drop Cleaning Sponge";
        public const string PromptReturnSpongeToBucket = "[E] Return Sponge to Bucket";
        public const string PromptScrubGraffitiReady = "[Hold LMB] Scrub Graffiti";
        public const string PromptScrubGraffitiProgressFormat = "Scrubbing Graffiti... {0}%";
        public const string PromptScrubGraffitiNeedSponge = "Equip the Cleaning Sponge by the front door ([F]) to scrub graffiti";
        public const string PromptScrubGraffitiNightClosed = "Graffiti cleaning is available during Morning and Open Shop";
        public const string PromptSidewalkPromoterInfoFormat = "LuxOptic Promoter — Dismiss via Laptop Hub ($100) or 3 Super Deals ({0}/3)";
        public const string HudGraffitiCleanedToast = "Storefront spotless! Graffiti penalties removed.";
        public const string HudPromoterDismissedShadyToast = "Shady Contact paid — LuxOptic Promoter left.";
        public const string HudPromoterDismissedDealsToast = "3 Super Deals! LuxOptic Promoter left out of embarrassment.";

        #endregion

        private static readonly IReadOnlyDictionary<string, string> _allEntries =
            new ReadOnlyDictionary<string, string>(new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { nameof(HudRepLevelFormat), HudRepLevelFormat },
                { nameof(HudXpProgressFormat), HudXpProgressFormat },
                { nameof(HudCashFormat), HudCashFormat },
                { nameof(HudDebtFormat), HudDebtFormat },
                { nameof(HudObjectiveFormat), HudObjectiveFormat },
                { nameof(HudDefaultMorningObjective), HudDefaultMorningObjective },
                { nameof(HudPhaseMorning), HudPhaseMorning },
                { nameof(HudPhaseOpenFormat), HudPhaseOpenFormat },
                { nameof(HudPhaseNight), HudPhaseNight },
                { nameof(HudClosingGraceWarningFormat), HudClosingGraceWarningFormat },
                { nameof(HudEarlyClosePrompt), HudEarlyClosePrompt },
                { nameof(HudGraffitiAlert), HudGraffitiAlert },
                { nameof(HudPromoterAlert), HudPromoterAlert },
                { nameof(HudPausedIndicator), HudPausedIndicator },

                { nameof(PauseTitle), PauseTitle },
                { nameof(PauseResume), PauseResume },
                { nameof(PauseSkipGuidedPrompts), PauseSkipGuidedPrompts },
                { nameof(PauseQuitToMenu), PauseQuitToMenu },
                { nameof(PauseQuitConfirmTitle), PauseQuitConfirmTitle },
                { nameof(PauseQuitConfirmMessage), PauseQuitConfirmMessage },
                { nameof(PauseQuitConfirmAccept), PauseQuitConfirmAccept },
                { nameof(PauseQuitConfirmCancel), PauseQuitConfirmCancel },
                { nameof(PauseSettings), PauseSettings },
                { nameof(PauseHelp), PauseHelp },

                { nameof(SettingsTitle), SettingsTitle },
                { nameof(SettingsSectionAudio), SettingsSectionAudio },
                { nameof(SettingsSectionControls), SettingsSectionControls },
                { nameof(SettingsSectionVideo), SettingsSectionVideo },
                { nameof(SettingsMasterVolume), SettingsMasterVolume },
                { nameof(SettingsMusicVolume), SettingsMusicVolume },
                { nameof(SettingsSfxVolume), SettingsSfxVolume },
                { nameof(SettingsUiVolume), SettingsUiVolume },
                { nameof(SettingsMouseSensitivity), SettingsMouseSensitivity },
                { nameof(SettingsInvertY), SettingsInvertY },
                { nameof(SettingsFov), SettingsFov },
                { nameof(SettingsResolution), SettingsResolution },
                { nameof(SettingsWindowMode), SettingsWindowMode },
                { nameof(SettingsWindowModeFullscreen), SettingsWindowModeFullscreen },
                { nameof(SettingsWindowModeBorderless), SettingsWindowModeBorderless },
                { nameof(SettingsWindowModeWindowed), SettingsWindowModeWindowed },
                { nameof(SettingsVSync), SettingsVSync },
                { nameof(SettingsQualityPreset), SettingsQualityPreset },
                { nameof(SettingsQualityLow), SettingsQualityLow },
                { nameof(SettingsQualityMedium), SettingsQualityMedium },
                { nameof(SettingsQualityHigh), SettingsQualityHigh },
                { nameof(SettingsResetDefaults), SettingsResetDefaults },
                { nameof(SettingsClose), SettingsClose },
                { nameof(SettingsPercentFormat), SettingsPercentFormat },
                { nameof(SettingsSensitivityFormat), SettingsSensitivityFormat },
                { nameof(SettingsFovFormat), SettingsFovFormat },
                { nameof(SettingsSectionUpcoming), SettingsSectionUpcoming },
                { nameof(SettingsLanguageLabel), SettingsLanguageLabel },
                { nameof(SettingsLanguageDesc), SettingsLanguageDesc },
                { nameof(SettingsAccessibilityLabel), SettingsAccessibilityLabel },
                { nameof(SettingsAccessibilityDesc), SettingsAccessibilityDesc },
                { nameof(SettingsKeybindingsLabel), SettingsKeybindingsLabel },
                { nameof(SettingsKeybindingsDesc), SettingsKeybindingsDesc },
                { nameof(SettingsUpcomingBadge), SettingsUpcomingBadge },

                { nameof(EndOfDayShiftTitleFormat), EndOfDayShiftTitleFormat },
                { nameof(EndOfDayOvernightTitleFormat), EndOfDayOvernightTitleFormat },
                { nameof(EndOfDayBadgeNormalClose), EndOfDayBadgeNormalClose },
                { nameof(EndOfDayBadgeEarlyClose), EndOfDayBadgeEarlyClose },
                { nameof(EndOfDayBadgeForcedCutoff), EndOfDayBadgeForcedCutoff },
                { nameof(EndOfDayBadgeSaved), EndOfDayBadgeSaved },
                { nameof(EndOfDaySubtitleShift), EndOfDaySubtitleShift },
                { nameof(EndOfDaySubtitleOvernightFormat), EndOfDaySubtitleOvernightFormat },
                { nameof(EndOfDaySectionFinances), EndOfDaySectionFinances },
                { nameof(EndOfDaySectionOperations), EndOfDaySectionOperations },
                { nameof(EndOfDaySectionRival), EndOfDaySectionRival },
                { nameof(EndOfDaySectionLogistics), EndOfDaySectionLogistics },
                { nameof(EndOfDayLabelCoreRevenue), EndOfDayLabelCoreRevenue },
                { nameof(EndOfDayLabelTargetRevenue), EndOfDayLabelTargetRevenue },
                { nameof(EndOfDayLabelAncillaryRevenue), EndOfDayLabelAncillaryRevenue },
                { nameof(EndOfDayLabelTotalExpenses), EndOfDayLabelTotalExpenses },
                { nameof(EndOfDayLabelNetProfit), EndOfDayLabelNetProfit },
                { nameof(EndOfDayLabelEndingBalance), EndOfDayLabelEndingBalance },
                { nameof(EndOfDayLabelCreditDebt), EndOfDayLabelCreditDebt },
                { nameof(EndOfDayLabelSalesRepairs), EndOfDayLabelSalesRepairs },
                { nameof(EndOfDayLabelWalkouts), EndOfDayLabelWalkouts },
                { nameof(EndOfDayLabelReputation), EndOfDayLabelReputation },
                { nameof(EndOfDayLabelXpEarned), EndOfDayLabelXpEarned },
                { nameof(EndOfDaySalesRepairsValueFormat), EndOfDaySalesRepairsValueFormat },
                { nameof(EndOfDayReputationValueFormat), EndOfDayReputationValueFormat },
                { nameof(EndOfDayXpDeltaPositiveFormat), EndOfDayXpDeltaPositiveFormat },
                { nameof(EndOfDayXpDeltaFormat), EndOfDayXpDeltaFormat },
                { nameof(EndOfDayLevelUpBannerFormat), EndOfDayLevelUpBannerFormat },
                { nameof(EndOfDayTargetProjectedMet), EndOfDayTargetProjectedMet },
                { nameof(EndOfDayTargetProjectedMissed), EndOfDayTargetProjectedMissed },
                { nameof(EndOfDayRivalTargetMetFormat), EndOfDayRivalTargetMetFormat },
                { nameof(EndOfDayRivalBlockedFormat), EndOfDayRivalBlockedFormat },
                { nameof(EndOfDayRivalRecoveredFormat), EndOfDayRivalRecoveredFormat },
                { nameof(EndOfDayRivalBankrupt), EndOfDayRivalBankrupt },
                { nameof(EndOfDayRivalAcquired), EndOfDayRivalAcquired },
                { nameof(EndOfDayRivalProjectedFormat), EndOfDayRivalProjectedFormat },
                { nameof(EndOfDayLogisticsClearedFormat), EndOfDayLogisticsClearedFormat },
                { nameof(EndOfDayLogisticsSweptFormat), EndOfDayLogisticsSweptFormat },
                { nameof(EndOfDayLogisticsDeliveriesFormat), EndOfDayLogisticsDeliveriesFormat },
                { nameof(EndOfDayLogisticsImpulseFormat), EndOfDayLogisticsImpulseFormat },
                { nameof(EndOfDayLogisticsQuiet), EndOfDayLogisticsQuiet },
                { nameof(EndOfDayAlertGraffiti), EndOfDayAlertGraffiti },
                { nameof(EndOfDayAlertPromoter), EndOfDayAlertPromoter },
                { nameof(EndOfDayContinueToNight), EndOfDayContinueToNight },
                { nameof(EndOfDayContinueToMorningFormat), EndOfDayContinueToMorningFormat },
                { nameof(EndOfDayCurrencyFormat), EndOfDayCurrencyFormat },
                { nameof(EndOfDaySignedCurrencyPositiveFormat), EndOfDaySignedCurrencyPositiveFormat },
                { nameof(EndOfDaySignedCurrencyNegativeFormat), EndOfDaySignedCurrencyNegativeFormat },

                { nameof(Day1ChecklistTitle), Day1ChecklistTitle },
                { nameof(Day1ChecklistPhaseMorning), Day1ChecklistPhaseMorning },
                { nameof(Day1ChecklistPhaseOpen), Day1ChecklistPhaseOpen },
                { nameof(Day1ChecklistPhaseNight), Day1ChecklistPhaseNight },
                { nameof(Day1ChecklistProgressFormat), Day1ChecklistProgressFormat },
                { nameof(Day1ChecklistFooterHint), Day1ChecklistFooterHint },
                { nameof(Day1ChecklistMarkerDone), Day1ChecklistMarkerDone },
                { nameof(Day1ChecklistMarkerCurrent), Day1ChecklistMarkerCurrent },
                { nameof(Day1ChecklistMarkerPending), Day1ChecklistMarkerPending },
                { nameof(Day1StepStockShelves), Day1StepStockShelves },
                { nameof(Day1StepStockImpulse), Day1StepStockImpulse },
                { nameof(Day1StepInspectLaptop), Day1StepInspectLaptop },
                { nameof(Day1StepOpenShop), Day1StepOpenShop },
                { nameof(Day1StepServeRepair), Day1StepServeRepair },
                { nameof(Day1StepServeCashOptical), Day1StepServeCashOptical },
                { nameof(Day1StepServePosImpulse), Day1StepServePosImpulse },
                { nameof(Day1StepFinishShift), Day1StepFinishShift },
                { nameof(Day1StepReviewReport), Day1StepReviewReport },
                { nameof(Day1StepSleepSave), Day1StepSleepSave },

                { nameof(TitleGameName), TitleGameName },
                { nameof(TitleSubtitle), TitleSubtitle },
                { nameof(TitleContinueButton), TitleContinueButton },
                { nameof(TitleNewGameButton), TitleNewGameButton },
                { nameof(TitleSettingsButton), TitleSettingsButton },
                { nameof(TitleSettingsComingSoonButton), TitleSettingsComingSoonButton },
                { nameof(TitleQuitButton), TitleQuitButton },
                { nameof(TitleSaveSummaryFormat), TitleSaveSummaryFormat },
                { nameof(TitleNoSaveSummary), TitleNoSaveSummary },
                { nameof(TitleBackupRecoveredNotice), TitleBackupRecoveredNotice },
                { nameof(TitleOverwriteConfirmTitle), TitleOverwriteConfirmTitle },
                { nameof(TitleOverwriteConfirmMessage), TitleOverwriteConfirmMessage },
                { nameof(TitleOverwriteConfirmAccept), TitleOverwriteConfirmAccept },
                { nameof(TitleOverwriteConfirmCancel), TitleOverwriteConfirmCancel },

                { nameof(LaptopTitle), LaptopTitle },
                { nameof(LaptopCashFormat), LaptopCashFormat },
                { nameof(LaptopDebtFormat), LaptopDebtFormat },
                { nameof(LaptopRepFormat), LaptopRepFormat },
                { nameof(LaptopLimitedModeBanner), LaptopLimitedModeBanner },
                { nameof(LaptopLimitedModeActionBlocked), LaptopLimitedModeActionBlocked },
                { nameof(LaptopCloseButton), LaptopCloseButton },
                { nameof(LaptopTabPriceMatrix), LaptopTabPriceMatrix },
                { nameof(LaptopTabStockSupplies), LaptopTabStockSupplies },
                { nameof(LaptopTabFinancialReports), LaptopTabFinancialReports },
                { nameof(LaptopTabRivalIntel), LaptopTabRivalIntel },
                { nameof(LaptopTabShopUpgrades), LaptopTabShopUpgrades },
                { nameof(LaptopBrandTag), LaptopBrandTag },
                { nameof(LaptopLimitedModeSubtext), LaptopLimitedModeSubtext },
                { nameof(LaptopLockLimitedBadge), LaptopLockLimitedBadge },
                { nameof(LaptopLockFundsBadge), LaptopLockFundsBadge },
                { nameof(LaptopLockProgressionBadgeFormat), LaptopLockProgressionBadgeFormat },

                { nameof(PricePresetSuperDeal), PricePresetSuperDeal },
                { nameof(PricePresetSuggestedRetail), PricePresetSuggestedRetail },
                { nameof(PricePresetPlus15Margin), PricePresetPlus15Margin },
                { nameof(PricePresetAppliedFormat), PricePresetAppliedFormat },
                { nameof(PricePresetAppliedAllFormat), PricePresetAppliedAllFormat },
                { nameof(PriceSensitivitySuperDeal), PriceSensitivitySuperDeal },
                { nameof(PriceSensitivityFairPrice), PriceSensitivityFairPrice },
                { nameof(PriceSensitivityAcceptedMarkup), PriceSensitivityAcceptedMarkup },
                { nameof(PriceSensitivityOverBudget), PriceSensitivityOverBudget },
                { nameof(PriceSensitivityFixedImpulse), PriceSensitivityFixedImpulse },
                { nameof(PriceRowCostSuggestedFormat), PriceRowCostSuggestedFormat },
                { nameof(PriceRowMarginFormat), PriceRowMarginFormat },
                { nameof(PriceArchetypeAcceptanceFormat), PriceArchetypeAcceptanceFormat },
                { nameof(PriceUpdatedFeedbackFormat), PriceUpdatedFeedbackFormat },
                { nameof(PricePresetToolbarLabel), PricePresetToolbarLabel },
                { nameof(PriceStepDecrement), PriceStepDecrement },
                { nameof(PriceStepIncrement), PriceStepIncrement },
                { nameof(PriceArchetypeAccepts), PriceArchetypeAccepts },
                { nameof(PriceArchetypeRejects), PriceArchetypeRejects },
                { nameof(PriceLockedImpulseTag), PriceLockedImpulseTag },

                { nameof(StockCartEmptyError), StockCartEmptyError },
                { nameof(StockInsufficientFundsFormat), StockInsufficientFundsFormat },
                { nameof(StockEmergencyCreditSuccessFormat), StockEmergencyCreditSuccessFormat },
                { nameof(StockOrderSuccessFormat), StockOrderSuccessFormat },
                { nameof(StockNightlyCapReached), StockNightlyCapReached },
                { nameof(StockCutterHeadPrereqRequired), StockCutterHeadPrereqRequired },
                { nameof(StockOnHandTransitFormat), StockOnHandTransitFormat },
                { nameof(StockUnlockedTag), StockUnlockedTag },
                { nameof(StockLockedTag), StockLockedTag },
                { nameof(StockQuantityLabel), StockQuantityLabel },
                { nameof(StockOrderLineFormat), StockOrderLineFormat },
                { nameof(StockOrderTotalFormat), StockOrderTotalFormat },
                { nameof(StockEmergencyCreditTag), StockEmergencyCreditTag },
                { nameof(StockSubmitOrderButton), StockSubmitOrderButton },
                { nameof(StockRepayDebtButton), StockRepayDebtButton },
                { nameof(StockDebtStatusFormat), StockDebtStatusFormat },
                { nameof(StockDebtZero), StockDebtZero },
                { nameof(StockNoDebtToRepay), StockNoDebtToRepay },
                { nameof(StockInsufficientFundsForDebtFormat), StockInsufficientFundsForDebtFormat },
                { nameof(StockDebtRepaidFormat), StockDebtRepaidFormat },
                { nameof(StockEmergencyCreditCardTitle), StockEmergencyCreditCardTitle },
                { nameof(StockEmergencyCreditCardHint), StockEmergencyCreditCardHint },
                { nameof(StockTier1CreditEligibleBadge), StockTier1CreditEligibleBadge },
                { nameof(StockUnitCostFormat), StockUnitCostFormat },

                { nameof(FinanceReportHeaderFormat), FinanceReportHeaderFormat },
                { nameof(FinanceCoreRevenueFormat), FinanceCoreRevenueFormat },
                { nameof(FinanceAncillaryRevenueFormat), FinanceAncillaryRevenueFormat },
                { nameof(FinanceTargetRevenueFormat), FinanceTargetRevenueFormat },
                { nameof(FinanceStockProcurementFormat), FinanceStockProcurementFormat },
                { nameof(FinanceUpgradesFixturesFormat), FinanceUpgradesFixturesFormat },
                { nameof(FinanceSabotageFinesFormat), FinanceSabotageFinesFormat },
                { nameof(FinanceDebtBalanceFormat), FinanceDebtBalanceFormat },
                { nameof(FinanceNetProfitFormat), FinanceNetProfitFormat },
                { nameof(FinanceSalesRepairsXpFormat), FinanceSalesRepairsXpFormat },
                { nameof(FinancePendingLevelUpFormat), FinancePendingLevelUpFormat },
                { nameof(FinanceHistoryHeader), FinanceHistoryHeader },
                { nameof(FinanceHistoryRowFormat), FinanceHistoryRowFormat },
                { nameof(FinanceSectionSummary), FinanceSectionSummary },
                { nameof(FinanceTransactionsHeader), FinanceTransactionsHeader },
                { nameof(FinanceHistoryEmptyTitle), FinanceHistoryEmptyTitle },
                { nameof(FinanceHistoryEmptyBody), FinanceHistoryEmptyBody },
                { nameof(FinanceTransactionsEmptyBody), FinanceTransactionsEmptyBody },

                { nameof(RivalNameLuxOptic), RivalNameLuxOptic },
                { nameof(RivalVitalityFormat), RivalVitalityFormat },
                { nameof(RivalStateThriving), RivalStateThriving },
                { nameof(RivalStateStruggling), RivalStateStruggling },
                { nameof(RivalStateFailing), RivalStateFailing },
                { nameof(RivalStateBankrupt), RivalStateBankrupt },
                { nameof(RivalStateAcquired), RivalStateAcquired },
                { nameof(RivalDismissPromoterButtonFormat), RivalDismissPromoterButtonFormat },
                { nameof(RivalPromoterDismissedFeedback), RivalPromoterDismissedFeedback },
                { nameof(RivalAuthorizeOperationButton), RivalAuthorizeOperationButton },
                { nameof(RivalSabotageAuthorizedButton), RivalSabotageAuthorizedButton },
                { nameof(RivalSabotageCompletedButton), RivalSabotageCompletedButton },
                { nameof(RivalSabotageAuthorizedFeedbackFormat), RivalSabotageAuthorizedFeedbackFormat },
                { nameof(RivalPurchaseBuyoutButton), RivalPurchaseBuyoutButton },
                { nameof(RivalBuyoutRequiresLevel6), RivalBuyoutRequiresLevel6 },
                { nameof(RivalBuyoutCompletedTag), RivalBuyoutCompletedTag },
                { nameof(RivalCatchRiskFormat), RivalCatchRiskFormat },
                { nameof(RivalCatchRiskNone), RivalCatchRiskNone },
                { nameof(RivalOperationCostDamageFormat), RivalOperationCostDamageFormat },
                { nameof(RivalOperationUnlockFormat), RivalOperationUnlockFormat },
                { nameof(RivalNoActiveThreatsTitle), RivalNoActiveThreatsTitle },
                { nameof(RivalNoActiveThreatsBody), RivalNoActiveThreatsBody },
                { nameof(RivalActiveThreatTitle), RivalActiveThreatTitle },
                { nameof(RivalBuyoutDeedBadge), RivalBuyoutDeedBadge },

                { nameof(UpgradesInstalledButton), UpgradesInstalledButton },
                { nameof(UpgradesBuyInstallButton), UpgradesBuyInstallButton },
                { nameof(UpgradesAlreadyInstalled), UpgradesAlreadyInstalled },
                { nameof(UpgradesInsufficientFundsFormat), UpgradesInsufficientFundsFormat },
                { nameof(UpgradesInstalledFeedback), UpgradesInstalledFeedback },
                { nameof(UpgradesPrerequisiteRequired), UpgradesPrerequisiteRequired },
                { nameof(UpgradesRepRequiredFormat), UpgradesRepRequiredFormat },
                { nameof(UpgradesCostLevelFormat), UpgradesCostLevelFormat },
                { nameof(UpgradesStoreCapFormat), UpgradesStoreCapFormat },
                { nameof(UpgradesShelfCountFormat), UpgradesShelfCountFormat },
                { nameof(UpgradesBuyoutLockedVitality), UpgradesBuyoutLockedVitality },
                { nameof(UpgradesBuyoutLockedLevel), UpgradesBuyoutLockedLevel },
                { nameof(UpgradesOwnedBadge), UpgradesOwnedBadge },
                { nameof(UpgradesTitleCountFormat), UpgradesTitleCountFormat },
                { nameof(UpgradesStatusSummaryFormat), UpgradesStatusSummaryFormat },

                { nameof(PromptFlipSignOpen), PromptFlipSignOpen },
                { nameof(PromptFlipSignClosed), PromptFlipSignClosed },
                { nameof(PromptDoorSignOpenStatus), PromptDoorSignOpenStatus },
                { nameof(PromptDoorSignNightStatus), PromptDoorSignNightStatus },
                { nameof(PromptSleepInBed), PromptSleepInBed },
                { nameof(PromptBedNightOnly), PromptBedNightOnly },
                { nameof(PromptGenericInteract), PromptGenericInteract },
                { nameof(PromptOpenLaptopHub), PromptOpenLaptopHub },
                { nameof(PromptPickUpDeliveryBox), PromptPickUpDeliveryBox },
                { nameof(PromptDropBox), PromptDropBox },
                { nameof(PromptStockShelf), PromptStockShelf },
                { nameof(PromptStockImpulseRack), PromptStockImpulseRack },
                { nameof(InventoryShelfSlotFull), InventoryShelfSlotFull },
                { nameof(InventoryImpulseSlotFull), InventoryImpulseSlotFull },
                { nameof(StationSnellenPhase1Sphere), StationSnellenPhase1Sphere },
                { nameof(StationSnellenPhase2Cylinder), StationSnellenPhase2Cylinder },
                { nameof(StationSnellenPhase3Axis), StationSnellenPhase3Axis },
                { nameof(StationSnellenPerfectFit), StationSnellenPerfectFit },
                { nameof(StationSnellenSloppyFit), StationSnellenSloppyFit },
                { nameof(StationSnellenTitleFormat), StationSnellenTitleFormat },
                { nameof(StationSnellenRightEye), StationSnellenRightEye },
                { nameof(StationSnellenLeftEye), StationSnellenLeftEye },
                { nameof(StationSnellenPhaseSphere), StationSnellenPhaseSphere },
                { nameof(StationSnellenPhaseCylinder), StationSnellenPhaseCylinder },
                { nameof(StationSnellenPhaseAxis), StationSnellenPhaseAxis },
                { nameof(StationSnellenEyeActive), StationSnellenEyeActive },
                { nameof(StationSnellenEyeOccluded), StationSnellenEyeOccluded },
                { nameof(StationSnellenTrialOdLabel), StationSnellenTrialOdLabel },
                { nameof(StationSnellenTrialOsLabel), StationSnellenTrialOsLabel },
                { nameof(StationSnellenHintFarBlurry), StationSnellenHintFarBlurry },
                { nameof(StationSnellenHintNearBlurry), StationSnellenHintNearBlurry },
                { nameof(StationSnellenHintCylinder), StationSnellenHintCylinder },
                { nameof(StationSnellenHintAxis), StationSnellenHintAxis },
                { nameof(StationSnellenFeedbackFormat), StationSnellenFeedbackFormat },
                { nameof(StationSnellenSelectSphereFirst), StationSnellenSelectSphereFirst },
                { nameof(StationSnellenSphereRedHeader), StationSnellenSphereRedHeader },
                { nameof(StationSnellenSphereBlueHeader), StationSnellenSphereBlueHeader },
                { nameof(StationSnellenCylinderHeader), StationSnellenCylinderHeader },
                { nameof(StationSnellenAxisHeader), StationSnellenAxisHeader },
                { nameof(StationSnellenNoneValue), StationSnellenNoneValue },
                { nameof(StationSnellenNoLensValue), StationSnellenNoLensValue },
                { nameof(StationSnellenConfirmButton), StationSnellenConfirmButton },
                { nameof(StationSnellenExitButton), StationSnellenExitButton },
                { nameof(StationSnellenControlsHint), StationSnellenControlsHint },
                { nameof(StationCutterHoldSpaceBrake), StationCutterHoldSpaceBrake },
                { nameof(StationCutterWornHead), StationCutterWornHead },
                { nameof(StationCutterUnderTieredHead), StationCutterUnderTieredHead },
                { nameof(StationCutterShatterRetry), StationCutterShatterRetry },
                { nameof(StationCutterShatterCancelled), StationCutterShatterCancelled },
                { nameof(PromptCutterTakeGlasses), PromptCutterTakeGlasses },
                { nameof(PromptCutterStartCut), PromptCutterStartCut },
                { nameof(PromptCutterStartCutWithBrake), PromptCutterStartCutWithBrake },
                { nameof(PromptCutterWaitingForOrder), PromptCutterWaitingForOrder },
                { nameof(PromptCutterLoadReservedOrder), PromptCutterLoadReservedOrder },
                { nameof(PromptCutterInsertMaterials), PromptCutterInsertMaterials },
                { nameof(PromptCutterInsertFrame), PromptCutterInsertFrame },
                { nameof(PromptCutterInsertLens), PromptCutterInsertLens },
                { nameof(PromptCutterInsertTicket), PromptCutterInsertTicket },
                { nameof(PromptCutterSwapHead), PromptCutterSwapHead },
                { nameof(StationCutterBrakingActive), StationCutterBrakingActive },
                { nameof(StationCutterTier1NoStress), StationCutterTier1NoStress },
                { nameof(StationCutterComplete), StationCutterComplete },
                { nameof(StationCutterCompletePerfectFit), StationCutterCompletePerfectFit },
                { nameof(StationCutterLoadingClampsFormat), StationCutterLoadingClampsFormat },
                { nameof(StationCutterUnloadingClampsFormat), StationCutterUnloadingClampsFormat },
                { nameof(StationCutterHeadStatusFormat), StationCutterHeadStatusFormat },
                { nameof(StationCutterRequiredTierFormat), StationCutterRequiredTierFormat },
                { nameof(StationCutterPatiencePaused), StationCutterPatiencePaused },
                { nameof(StationRepairAttemptFormat), StationRepairAttemptFormat },
                { nameof(StationRepairPerfect), StationRepairPerfect },
                { nameof(StationRepairUltrasonic), StationRepairUltrasonic },
                { nameof(StationRepairFailed), StationRepairFailed },
                { nameof(PromptRepairStart), PromptRepairStart },
                { nameof(PromptRepairWaitingForCustomer), PromptRepairWaitingForCustomer },
                { nameof(PromptRepairInProgress), PromptRepairInProgress },
                { nameof(StationRepairTitle), StationRepairTitle },
                { nameof(StationRepairTier1Tag), StationRepairTier1Tag },
                { nameof(StationRepairTier2Tag), StationRepairTier2Tag },
                { nameof(StationRepairTaskLooseScrew), StationRepairTaskLooseScrew },
                { nameof(StationRepairTaskBentFrame), StationRepairTaskBentFrame },
                { nameof(StationRepairTaskBrokenArm), StationRepairTaskBrokenArm },
                { nameof(StationRepairInstrLooseScrew), StationRepairInstrLooseScrew },
                { nameof(StationRepairInstrBentFrameFormat), StationRepairInstrBentFrameFormat },
                { nameof(StationRepairInstrBrokenArmFormat), StationRepairInstrBrokenArmFormat },
                { nameof(StationRepairScrewHoldPrompt), StationRepairScrewHoldPrompt },
                { nameof(StationRepairScrewInGreen), StationRepairScrewInGreen },
                { nameof(StationRepairScrewInBullseye), StationRepairScrewInBullseye },
                { nameof(StationRepairScrewOverTorque), StationRepairScrewOverTorque },
                { nameof(StationRepairScrewProgressFormat), StationRepairScrewProgressFormat },
                { nameof(StationRepairBentPass1Hit), StationRepairBentPass1Hit },
                { nameof(StationRepairFirstStrikeSlip), StationRepairFirstStrikeSlip },
                { nameof(StationRepairCompleteCheckoutFormat), StationRepairCompleteCheckoutFormat },
                { nameof(StationRepairCompletePerfectCheckoutFormat), StationRepairCompletePerfectCheckoutFormat },
                { nameof(StationRepairCompleteUltrasonicCheckoutFormat), StationRepairCompleteUltrasonicCheckoutFormat },
                { nameof(StationRepairCompletePerfectUltrasonicCheckoutFormat), StationRepairCompletePerfectUltrasonicCheckoutFormat },
                { nameof(StationRepairArmPinButton), StationRepairArmPinButton },
                { nameof(StationRepairCancelButton), StationRepairCancelButton },
                { nameof(StationRepairControlsHint), StationRepairControlsHint },
                { nameof(StationRepairSideLeft), StationRepairSideLeft },
                { nameof(StationRepairSideRight), StationRepairSideRight },
                { nameof(StationRepairColorBlack), StationRepairColorBlack },
                { nameof(StationRepairColorTortoise), StationRepairColorTortoise },
                { nameof(StationRepairColorSilver), StationRepairColorSilver },
                { nameof(StationRepairBrokenArmCaddyHeader), StationRepairBrokenArmCaddyHeader },
                { nameof(StationCheckoutCash), StationCheckoutCash },
                { nameof(StationCheckoutCardPos), StationCheckoutCardPos },
                { nameof(StationCheckoutSmartRegister), StationCheckoutSmartRegister },
                { nameof(StationCheckoutImpulseAddOn), StationCheckoutImpulseAddOn },
                { nameof(PromptDeskWaitingForCustomer), PromptDeskWaitingForCustomer },
                { nameof(PromptDeskConfirmOrder), PromptDeskConfirmOrder },
                { nameof(PromptDeskOpenCheckout), PromptDeskOpenCheckout },
                { nameof(PromptDeskResumeCheckout), PromptDeskResumeCheckout },
                { nameof(PromptDeskDropGlasses), PromptDeskDropGlasses },
                { nameof(StationDeskOrderTabletTag), StationDeskOrderTabletTag },
                { nameof(StationDeskPriceSuperDeal), StationDeskPriceSuperDeal },
                { nameof(StationDeskPriceFair), StationDeskPriceFair },
                { nameof(StationDeskPriceMarkup), StationDeskPriceMarkup },
                { nameof(StationDeskPriceOverBudget), StationDeskPriceOverBudget },
                { nameof(StationDeskNeedsExamFirst), StationDeskNeedsExamFirst },
                { nameof(StationDeskReadyForCheckout), StationDeskReadyForCheckout },
                { nameof(StationCheckoutTitle), StationCheckoutTitle },
                { nameof(StationCheckoutOrderLineFormat), StationCheckoutOrderLineFormat },
                { nameof(StationCheckoutImpulseLineFormat), StationCheckoutImpulseLineFormat },
                { nameof(StationCheckoutUltrasonicLineFormat), StationCheckoutUltrasonicLineFormat },
                { nameof(StationCheckoutTipLineFormat), StationCheckoutTipLineFormat },
                { nameof(StationCheckoutTotalLineFormat), StationCheckoutTotalLineFormat },
                { nameof(StationCheckoutReceivedFormat), StationCheckoutReceivedFormat },
                { nameof(StationCheckoutChangeDueFormat), StationCheckoutChangeDueFormat },
                { nameof(StationCheckoutAssembledChangeFormat), StationCheckoutAssembledChangeFormat },
                { nameof(StationCheckoutOpenDrawerButton), StationCheckoutOpenDrawerButton },
                { nameof(StationCheckoutDrawerOpenTag), StationCheckoutDrawerOpenTag },
                { nameof(StationCheckoutPrintReceiptButton), StationCheckoutPrintReceiptButton },
                { nameof(StationCheckoutExitButton), StationCheckoutExitButton },
                { nameof(StationCheckoutPosTapButton), StationCheckoutPosTapButton },
                { nameof(StationCheckoutPosAmountFormat), StationCheckoutPosAmountFormat },
                { nameof(StationCheckoutPosReady), StationCheckoutPosReady },
                { nameof(StationCheckoutPosProcessingFormat), StationCheckoutPosProcessingFormat },
                { nameof(StationCheckoutPosApproved), StationCheckoutPosApproved },
                { nameof(StationCheckoutImpulseRackHeader), StationCheckoutImpulseRackHeader },
                { nameof(StationCheckoutImpulseRackEmpty), StationCheckoutImpulseRackEmpty },
                { nameof(StationCheckoutImpulseSlotFormat), StationCheckoutImpulseSlotFormat },
                { nameof(StationCheckoutImpulseBarkFormat), StationCheckoutImpulseBarkFormat },
                { nameof(StationCheckoutTagPerfectFit), StationCheckoutTagPerfectFit },
                { nameof(StationCheckoutTagSloppyFit), StationCheckoutTagSloppyFit },
                { nameof(StationCheckoutTagPerfectRepair), StationCheckoutTagPerfectRepair },
                { nameof(StationCheckoutTagRepairBase), StationCheckoutTagRepairBase },
                { nameof(StationCheckoutControlsCashHint), StationCheckoutControlsCashHint },
                { nameof(StationCheckoutControlsPosHint), StationCheckoutControlsPosHint },
                { nameof(StationCheckoutReceiptSuccessFormat), StationCheckoutReceiptSuccessFormat },
                { nameof(ArchetypeBudgetConscious), ArchetypeBudgetConscious },
                { nameof(ArchetypeStandard), ArchetypeStandard },
                { nameof(ArchetypeProfessional), ArchetypeProfessional },

                { nameof(PlacementNightOnly), PlacementNightOnly },
                { nameof(PlacementFixedAnchorError), PlacementFixedAnchorError },
                { nameof(PlacementSeatingAnchorOnly), PlacementSeatingAnchorOnly },
                { nameof(PlacementBlockedByObstacle), PlacementBlockedByObstacle },
                { nameof(PlacementBlockedNavigation), PlacementBlockedNavigation },
                { nameof(PlacementInvalidSurface), PlacementInvalidSurface },
                { nameof(PlacementShelfCapReached), PlacementShelfCapReached },
                { nameof(PlacementInsufficientFundsFormat), PlacementInsufficientFundsFormat },
                { nameof(PlacementConfirmedFormat), PlacementConfirmedFormat },
                { nameof(PlacementRelocatedFormat), PlacementRelocatedFormat },
                { nameof(PlacementInvalidItem), PlacementInvalidItem },

                { nameof(CustomerSpeakerDefault), CustomerSpeakerDefault },
                { nameof(CustomerServiceOptical), CustomerServiceOptical },
                { nameof(CustomerServiceRepair), CustomerServiceRepair },
                { nameof(CustomerStatusStockAvailableFormat), CustomerStatusStockAvailableFormat },
                { nameof(CustomerStatusOutOfStock), CustomerStatusOutOfStock },
                { nameof(CustomerStatusRepairFeeFormat), CustomerStatusRepairFeeFormat },
                { nameof(CustomerStatusWaitingExterior), CustomerStatusWaitingExterior },
                { nameof(CustomerStatusWaitingInterior), CustomerStatusWaitingInterior },
                { nameof(StationDeskItemCollectedFormat), StationDeskItemCollectedFormat },
                { nameof(StationDeskEmptyTitle), StationDeskEmptyTitle },
                { nameof(StationDeskEmptyBody), StationDeskEmptyBody },
                { nameof(StationDeskNoItemsRequired), StationDeskNoItemsRequired },
                { nameof(BillboardServiceTagOptical), BillboardServiceTagOptical },
                { nameof(BillboardServiceTagRepair), BillboardServiceTagRepair },
                { nameof(BillboardServiceTagCheckout), BillboardServiceTagCheckout },
                { nameof(BillboardMoodGlyphCalm), BillboardMoodGlyphCalm },
                { nameof(BillboardMoodGlyphHurried), BillboardMoodGlyphHurried },
                { nameof(BillboardMoodGlyphCritical), BillboardMoodGlyphCritical },
                { nameof(CustomerDialogueDefaultGreeting), CustomerDialogueDefaultGreeting },
                { nameof(CustomerDialogueDefaultOptical), CustomerDialogueDefaultOptical },
                { nameof(CustomerDialogueDefaultRepair), CustomerDialogueDefaultRepair },
                { nameof(CustomerChoiceDispatchExam), CustomerChoiceDispatchExam },
                { nameof(CustomerChoiceDispatchRepair), CustomerChoiceDispatchRepair },
                { nameof(CustomerChoiceNoStockDisabled), CustomerChoiceNoStockDisabled },
                { nameof(CustomerChoiceDismissNoStock), CustomerChoiceDismissNoStock },
                { nameof(CustomerChoiceWait), CustomerChoiceWait },
                { nameof(CustomerChoiceDismissBusy), CustomerChoiceDismissBusy },
                { nameof(CustomerTooltipOutOfStockFormat), CustomerTooltipOutOfStockFormat },
                { nameof(StationDeskGoToExamButton), StationDeskGoToExamButton },
                { nameof(StationDeskGoToRepairButton), StationDeskGoToRepairButton },
                { nameof(StationDeskStockAvailable), StationDeskStockAvailable },
                { nameof(StationDeskCheckStock), StationDeskCheckStock },

                { nameof(BuyoutEndingBadge), BuyoutEndingBadge },
                { nameof(BuyoutEndingTitle), BuyoutEndingTitle },
                { nameof(BuyoutEndingSequenceText), BuyoutEndingSequenceText },
                { nameof(BuyoutEndingStatsTitle), BuyoutEndingStatsTitle },
                { nameof(BuyoutEndingStatDaysLabel), BuyoutEndingStatDaysLabel },
                { nameof(BuyoutEndingStatRevenueLabel), BuyoutEndingStatRevenueLabel },
                { nameof(BuyoutEndingStatPerfectFitLabel), BuyoutEndingStatPerfectFitLabel },
                { nameof(BuyoutEndingStatReputationLabel), BuyoutEndingStatReputationLabel },
                { nameof(BuyoutEndingStatCashLabel), BuyoutEndingStatCashLabel },
                { nameof(BuyoutEndingDaysFormat), BuyoutEndingDaysFormat },
                { nameof(BuyoutEndingDaySingular), BuyoutEndingDaySingular },
                { nameof(BuyoutEndingCurrencyFormat), BuyoutEndingCurrencyFormat },
                { nameof(BuyoutEndingReputationFormat), BuyoutEndingReputationFormat },
                { nameof(BuyoutEndingReputationLevelOnlyFormat), BuyoutEndingReputationLevelOnlyFormat },
                { nameof(BuyoutEndingFreePlayNotice), BuyoutEndingFreePlayNotice },
                { nameof(BuyoutEndingContinueFreePlayButton), BuyoutEndingContinueFreePlayButton },
                { nameof(BuyoutEndingReturnToMenuButton), BuyoutEndingReturnToMenuButton },
                { nameof(BuyoutEndingDismissHint), BuyoutEndingDismissHint },

                { nameof(OnboardingTipBadge), OnboardingTipBadge },
                { nameof(OnboardingTipQueueFormat), OnboardingTipQueueFormat },
                { nameof(OnboardingTipFooterHint), OnboardingTipFooterHint },
                { nameof(PauseHelpTitle), PauseHelpTitle },
                { nameof(PauseHelpSubtitle), PauseHelpSubtitle },
                { nameof(PauseHelpBackButton), PauseHelpBackButton },
                { nameof(PauseHelpDismissHint), PauseHelpDismissHint },
                { nameof(PauseHelpStatusSeen), PauseHelpStatusSeen },
                { nameof(PauseHelpStatusGuide), PauseHelpStatusGuide },

                { nameof(OnboardingTipRep2Trigger), OnboardingTipRep2Trigger },
                { nameof(OnboardingTipRep2Title), OnboardingTipRep2Title },
                { nameof(OnboardingTipRep2Body), OnboardingTipRep2Body },
                { nameof(OnboardingTipTier2CutTrigger), OnboardingTipTier2CutTrigger },
                { nameof(OnboardingTipTier2CutTitle), OnboardingTipTier2CutTitle },
                { nameof(OnboardingTipTier2CutBody), OnboardingTipTier2CutBody },
                { nameof(OnboardingTipRep3Trigger), OnboardingTipRep3Trigger },
                { nameof(OnboardingTipRep3Title), OnboardingTipRep3Title },
                { nameof(OnboardingTipRep3Body), OnboardingTipRep3Body },
                { nameof(OnboardingTipGraffitiTrigger), OnboardingTipGraffitiTrigger },
                { nameof(OnboardingTipGraffitiTitle), OnboardingTipGraffitiTitle },
                { nameof(OnboardingTipGraffitiBody), OnboardingTipGraffitiBody },
                { nameof(OnboardingTipPromoterTrigger), OnboardingTipPromoterTrigger },
                { nameof(OnboardingTipPromoterTitle), OnboardingTipPromoterTitle },
                { nameof(OnboardingTipPromoterBody), OnboardingTipPromoterBody },
                { nameof(OnboardingTipWalkoutTrigger), OnboardingTipWalkoutTrigger },
                { nameof(OnboardingTipWalkoutTitle), OnboardingTipWalkoutTitle },
                { nameof(OnboardingTipWalkoutBody), OnboardingTipWalkoutBody },
                { nameof(OnboardingTipOutOfStockTrigger), OnboardingTipOutOfStockTrigger },
                { nameof(OnboardingTipOutOfStockTitle), OnboardingTipOutOfStockTitle },
                { nameof(OnboardingTipOutOfStockBody), OnboardingTipOutOfStockBody },
                { nameof(OnboardingTipCreditPurchaseTrigger), OnboardingTipCreditPurchaseTrigger },
                { nameof(OnboardingTipCreditPurchaseTitle), OnboardingTipCreditPurchaseTitle },
                { nameof(OnboardingTipCreditPurchaseBody), OnboardingTipCreditPurchaseBody },
                { nameof(OnboardingTipAcceptedMarkupTrigger), OnboardingTipAcceptedMarkupTrigger },
                { nameof(OnboardingTipAcceptedMarkupTitle), OnboardingTipAcceptedMarkupTitle },
                { nameof(OnboardingTipAcceptedMarkupBody), OnboardingTipAcceptedMarkupBody },
                { nameof(OnboardingTipFirstSabotageTrigger), OnboardingTipFirstSabotageTrigger },
                { nameof(OnboardingTipFirstSabotageTitle), OnboardingTipFirstSabotageTitle },
                { nameof(OnboardingTipFirstSabotageBody), OnboardingTipFirstSabotageBody },
                { nameof(OnboardingTipRep4Trigger), OnboardingTipRep4Trigger },
                { nameof(OnboardingTipRep4Title), OnboardingTipRep4Title },
                { nameof(OnboardingTipRep4Body), OnboardingTipRep4Body },

                { nameof(PromptPickUpSponge), PromptPickUpSponge },
                { nameof(PromptDropSponge), PromptDropSponge },
                { nameof(PromptReturnSpongeToBucket), PromptReturnSpongeToBucket },
                { nameof(PromptScrubGraffitiReady), PromptScrubGraffitiReady },
                { nameof(PromptScrubGraffitiProgressFormat), PromptScrubGraffitiProgressFormat },
                { nameof(PromptScrubGraffitiNeedSponge), PromptScrubGraffitiNeedSponge },
                { nameof(PromptScrubGraffitiNightClosed), PromptScrubGraffitiNightClosed },
                { nameof(PromptSidewalkPromoterInfoFormat), PromptSidewalkPromoterInfoFormat },
                { nameof(HudGraffitiCleanedToast), HudGraffitiCleanedToast },
                { nameof(HudPromoterDismissedShadyToast), HudPromoterDismissedShadyToast },
                { nameof(HudPromoterDismissedDealsToast), HudPromoterDismissedDealsToast },

                { nameof(HudDebtBadgeFormat), HudDebtBadgeFormat },
                { nameof(DeliveryBoxTitle), DeliveryBoxTitle },
                { nameof(DeliveryBoxEmpty), DeliveryBoxEmpty },
                { nameof(DeliveryBoxItemFormat), DeliveryBoxItemFormat },
                { nameof(DeliveryBoxHintPlaceAndDrop), DeliveryBoxHintPlaceAndDrop },
                { nameof(DeliveryBoxHintDropOnly), DeliveryBoxHintDropOnly }
            });

        public static IReadOnlyDictionary<string, string> AllEntries => _allEntries;

        public static bool TryGetValue(string key, out string text)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                text = null;
                return false;
            }

            return _allEntries.TryGetValue(key, out text);
        }
    }
}
