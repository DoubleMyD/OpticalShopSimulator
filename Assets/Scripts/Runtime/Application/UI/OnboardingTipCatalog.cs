using System;
using System.Collections.Generic;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Application.UI
{
    /// <summary>
    /// Canonical persistent IDs for the 11 one-time progressive onboarding tips (GDD §20.12, UI-006).
    /// Stored in ShopProgressionState.SeenOnboardingTips.
    /// </summary>
    public static class OnboardingTipIds
    {
        public const string ReachRep2 = "tip_reach_rep_2";
        public const string FirstTier2Cut = "tip_first_tier2_cut";
        public const string ReachRep3 = "tip_reach_rep_3";
        public const string FirstGraffiti = "tip_first_graffiti";
        public const string FirstSidewalkPromoter = "tip_first_sidewalk_promoter";
        public const string FirstWalkout = "tip_first_walkout";
        public const string FirstOutOfStock = "tip_first_out_of_stock";
        public const string FirstCreditPurchase = "tip_first_credit_purchase";
        public const string FirstAcceptedMarkup = "tip_first_accepted_markup";
        public const string FirstSabotageUnlocked = "tip_first_sabotage_unlocked";
        public const string ReachRep4 = "tip_reach_rep_4";
    }

    public sealed class OnboardingTipDefinition
    {
        public string Id { get; }
        public string TriggerText { get; }
        public string TitleText { get; }
        public string BodyText { get; }

        public OnboardingTipDefinition(string id, string triggerText, string titleText, string bodyText)
        {
            Id = id;
            TriggerText = triggerText;
            TitleText = titleText;
            BodyText = bodyText;
        }
    }

    /// <summary>
    /// Authoritative ordered catalog of all 11 progressive onboarding tips (Master GDD §20.12).
    /// Pure C# — zero UnityEngine references.
    /// </summary>
    public static class OnboardingTipCatalog
    {
        public const int TipCount = 11;

        private static readonly OnboardingTipDefinition[] _allTips =
        {
            new OnboardingTipDefinition(
                OnboardingTipIds.ReachRep2,
                UiStringKeys.OnboardingTipRep2Trigger,
                UiStringKeys.OnboardingTipRep2Title,
                UiStringKeys.OnboardingTipRep2Body),
            new OnboardingTipDefinition(
                OnboardingTipIds.FirstTier2Cut,
                UiStringKeys.OnboardingTipTier2CutTrigger,
                UiStringKeys.OnboardingTipTier2CutTitle,
                UiStringKeys.OnboardingTipTier2CutBody),
            new OnboardingTipDefinition(
                OnboardingTipIds.ReachRep3,
                UiStringKeys.OnboardingTipRep3Trigger,
                UiStringKeys.OnboardingTipRep3Title,
                UiStringKeys.OnboardingTipRep3Body),
            new OnboardingTipDefinition(
                OnboardingTipIds.FirstGraffiti,
                UiStringKeys.OnboardingTipGraffitiTrigger,
                UiStringKeys.OnboardingTipGraffitiTitle,
                UiStringKeys.OnboardingTipGraffitiBody),
            new OnboardingTipDefinition(
                OnboardingTipIds.FirstSidewalkPromoter,
                UiStringKeys.OnboardingTipPromoterTrigger,
                UiStringKeys.OnboardingTipPromoterTitle,
                UiStringKeys.OnboardingTipPromoterBody),
            new OnboardingTipDefinition(
                OnboardingTipIds.FirstWalkout,
                UiStringKeys.OnboardingTipWalkoutTrigger,
                UiStringKeys.OnboardingTipWalkoutTitle,
                UiStringKeys.OnboardingTipWalkoutBody),
            new OnboardingTipDefinition(
                OnboardingTipIds.FirstOutOfStock,
                UiStringKeys.OnboardingTipOutOfStockTrigger,
                UiStringKeys.OnboardingTipOutOfStockTitle,
                UiStringKeys.OnboardingTipOutOfStockBody),
            new OnboardingTipDefinition(
                OnboardingTipIds.FirstCreditPurchase,
                UiStringKeys.OnboardingTipCreditPurchaseTrigger,
                UiStringKeys.OnboardingTipCreditPurchaseTitle,
                UiStringKeys.OnboardingTipCreditPurchaseBody),
            new OnboardingTipDefinition(
                OnboardingTipIds.FirstAcceptedMarkup,
                UiStringKeys.OnboardingTipAcceptedMarkupTrigger,
                UiStringKeys.OnboardingTipAcceptedMarkupTitle,
                UiStringKeys.OnboardingTipAcceptedMarkupBody),
            new OnboardingTipDefinition(
                OnboardingTipIds.FirstSabotageUnlocked,
                UiStringKeys.OnboardingTipFirstSabotageTrigger,
                UiStringKeys.OnboardingTipFirstSabotageTitle,
                UiStringKeys.OnboardingTipFirstSabotageBody),
            new OnboardingTipDefinition(
                OnboardingTipIds.ReachRep4,
                UiStringKeys.OnboardingTipRep4Trigger,
                UiStringKeys.OnboardingTipRep4Title,
                UiStringKeys.OnboardingTipRep4Body)
        };

        private static readonly Dictionary<string, OnboardingTipDefinition> _byId = BuildLookup();

        public static IReadOnlyList<OnboardingTipDefinition> AllTips => _allTips;

        public static bool TryGetTip(string tipId, out OnboardingTipDefinition definition)
        {
            if (string.IsNullOrWhiteSpace(tipId))
            {
                definition = null;
                return false;
            }

            return _byId.TryGetValue(tipId, out definition);
        }

        public static List<HelpTipEntryViewModel> BuildHelpEntries(ShopProgressionState progression)
        {
            var list = new List<HelpTipEntryViewModel>(_allTips.Length);
            for (int i = 0; i < _allTips.Length; i++)
            {
                var def = _allTips[i];
                bool seen = progression != null && progression.HasSeenOnboardingTip(def.Id);
                list.Add(new HelpTipEntryViewModel
                {
                    TipId = def.Id,
                    TriggerText = def.TriggerText,
                    TitleText = def.TitleText,
                    BodyText = def.BodyText,
                    StatusBadgeText = seen ? UiStringKeys.PauseHelpStatusSeen : UiStringKeys.PauseHelpStatusGuide,
                    IsSeen = seen
                });
            }

            return list;
        }

        private static Dictionary<string, OnboardingTipDefinition> BuildLookup()
        {
            var map = new Dictionary<string, OnboardingTipDefinition>(_allTips.Length, StringComparer.Ordinal);
            for (int i = 0; i < _allTips.Length; i++)
            {
                map[_allTips[i].Id] = _allTips[i];
            }

            return map;
        }
    }
}
