using Blocks.Gameplay.Customers;
using OpticalShop.Adapters.Composition;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UI;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Rival;
using UnityEditor;
using UnityEngine;

namespace OpticalShop.Editor
{
    /// <summary>
    /// Editor-only playtest shortcuts under Tools/OpticalShop/Playtest.
    /// Excluded from all player builds and never modifies runtime architecture or TimeManager.asset.
    /// </summary>
    [InitializeOnLoad]
    public static class PlaytestMenu
    {
        private const string MenuRoot = "Tools/OpticalShop/Playtest/";
        private const string ToggleSpeedPath = MenuRoot + "Toggle 5x Speed";
        private const float FastTimeScale = 5f;

        private static bool _fastSpeedEnabled;

        static PlaytestMenu()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        [MenuItem(MenuRoot + "Skip To Next Customer", false, 10)]
        private static void SkipToNextCustomer()
        {
            var gcr = GameCompositionRoot.Instance;
            if (gcr == null || !gcr.IsInitialized)
                return;

            var dayCycle = gcr.DayCycleRepository?.GetDayCycle();
            if (dayCycle == null || dayCycle.CurrentPhase != DayPhase.Open)
            {
                Debug.Log("[PlaytestMenu] Skip To Next Customer is only available during Open Shop phase.");
                return;
            }

            var cm = gcr.CustomerManager;
            if (cm == null)
                return;

            if (cm.ActiveCustomerCount > 0)
            {
                Debug.Log("[PlaytestMenu] Serve active customers inside the shop before skipping to the next spawn.");
                return;
            }

            if (cm.ActiveRoster == null)
            {
                cm.BeginOpenShopRoster();
            }

            var roster = cm.ActiveRoster;
            if (roster == null)
                return;

            float nextScheduled = float.MaxValue;
            for (int i = 0; i < roster.Entries.Count; i++)
            {
                var entry = roster.Entries[i];
                if (entry.Status == RosterEntryStatus.Pending && entry.ScheduledTimeSeconds < nextScheduled)
                {
                    nextScheduled = entry.ScheduledTimeSeconds;
                }
            }

            if (nextScheduled == float.MaxValue)
            {
                Debug.Log("[PlaytestMenu] All scheduled customers have already spawned. Press [T] for Early Close.");
                return;
            }

            float desiredDelta = Mathf.Max(0.1f, (nextScheduled - roster.ElapsedTime) + 0.15f);
            float safeMaxDelta = Mathf.Max(0.1f, dayCycle.OperationalTimerRemaining - 1f);
            float delta = Mathf.Min(desiredDelta, safeMaxDelta);

            gcr.TickClockUseCase.Execute(delta, 0);
            cm.Tick(delta);
            Debug.Log($"[PlaytestMenu] Advanced Open Shop by {delta:F1}s to next scheduled customer.");
        }

        [MenuItem(MenuRoot + "Skip To Next Customer", true)]
        private static bool ValidateSkipToNextCustomer()
        {
            return UnityEngine.Application.isPlaying
                && GameCompositionRoot.Instance != null
                && GameCompositionRoot.Instance.IsInitialized
                && !GameCompositionRoot.Instance.IsPaused
                && GameCompositionRoot.Instance.DayCycleRepository?.GetDayCycle()?.CurrentPhase == DayPhase.Open;
        }

        [MenuItem(MenuRoot + "Close Shift Now (Normal)", false, 20)]
        private static void CloseShiftNowNormal()
        {
            var gcr = GameCompositionRoot.Instance;
            var dayCycle = gcr?.DayCycleRepository?.GetDayCycle();
            if (gcr == null || dayCycle == null || dayCycle.CurrentPhase != DayPhase.Open)
                return;

            // Crossing into grace window with 0 active customers triggers a clean Normal Close -> Night.
            float delta = Mathf.Max(0.1f, dayCycle.OperationalTimerRemaining + 1f);
            gcr.TickClockUseCase.Execute(delta, 0);
            Debug.Log("[PlaytestMenu] Closed Open Shop shift cleanly -> Night Phase.");
        }

        [MenuItem(MenuRoot + "Close Shift Now (Normal)", true)]
        private static bool ValidateCloseShiftNowNormal()
        {
            return UnityEngine.Application.isPlaying
                && GameCompositionRoot.Instance != null
                && GameCompositionRoot.Instance.IsInitialized
                && !GameCompositionRoot.Instance.IsPaused
                && GameCompositionRoot.Instance.DayCycleRepository?.GetDayCycle()?.CurrentPhase == DayPhase.Open;
        }

        [MenuItem(ToggleSpeedPath, false, 30)]
        private static void ToggleFastSpeed()
        {
            if (GameCompositionRoot.Instance != null && GameCompositionRoot.Instance.IsPaused)
                return;

            _fastSpeedEnabled = !_fastSpeedEnabled;
            Time.timeScale = _fastSpeedEnabled ? FastTimeScale : 1f;
            Menu.SetChecked(ToggleSpeedPath, _fastSpeedEnabled);
            Debug.Log($"[PlaytestMenu] Time.timeScale = {Time.timeScale:F1}x");
        }

        [MenuItem(ToggleSpeedPath, true)]
        private static bool ValidateToggleFastSpeed()
        {
            Menu.SetChecked(ToggleSpeedPath, _fastSpeedEnabled && UnityEngine.Application.isPlaying);
            return UnityEngine.Application.isPlaying
                && (GameCompositionRoot.Instance == null || !GameCompositionRoot.Instance.IsPaused);
        }

        [MenuItem(MenuRoot + "Setup Ready For Buyout (Lv6, 0% Rival, $15k)", false, 40)]
        private static void SetupReadyForBuyout()
        {
            var gcr = GameCompositionRoot.Instance;
            if (gcr == null || !gcr.IsInitialized)
                return;

            var rep = gcr.ReputationRepository?.GetReputationEngine();
            if (rep != null)
            {
                int targetXp = ReputationEngine.Levels[ReputationEngine.MAX_LEVEL - 1].XPRequired;
                int delta = targetXp - rep.CurrentXP;
                if (delta > 0)
                {
                    rep.AddXP(delta, "Playtest Buyout Boost", DayPhase.Night);
                }
                rep.ApplyDeferredLevelUp();
                gcr.ReputationRepository.SaveReputationEngine(rep);
                gcr.EventBus?.PublishAll(rep.DomainEvents);
                rep.ClearDomainEvents();
            }

            var wallet = gcr.WalletRepository?.GetWallet();
            if (wallet != null && wallet.Balance < 15000.00m)
            {
                decimal topUp = 15000.00m - wallet.Balance;
                wallet.Credit(topUp, TransactionType.SaleFrame, "Playtest Buyout Cash Top-Up");
                gcr.WalletRepository.SaveWallet(wallet);
                gcr.EventBus?.PublishAll(wallet.DomainEvents);
                wallet.ClearDomainEvents();
            }

            var rival = gcr.RivalRepository?.GetRivalShop();
            if (rival != null)
            {
                rival.LoadState(
                    vitality: 0f,
                    buyoutComplete: false,
                    hasGraffiti: false,
                    graffitiCount: 0,
                    hasSidewalkPromoter: false,
                    lastIncomingAttackDay: rival.LastIncomingAttackDay,
                    completedSabotages: rival.CompletedSabotages);
                gcr.RivalRepository.SaveRivalShop(rival);
            }

            var progression = gcr.ShopProgressionRepository?.GetProgression();
            if (progression != null)
            {
                progression.SetBuyoutComplete(false);
                if (progression.LifetimePerfectFitCount == 0)
                {
                    progression.SetLifetimePerfectFitCount(12);
                }
                gcr.ShopProgressionRepository.SaveProgression(progression);
            }

            Debug.Log("[PlaytestMenu] Ready for Buyout: Rep Lv6, LuxOptic Vitality 0%, Wallet >= $15,000. Open Laptop Hub ([Tab]) -> Rival Intel -> Purchase Commercial Buyout Deed.");
        }

        [MenuItem(MenuRoot + "Setup Ready For Buyout (Lv6, 0% Rival, $15k)", true)]
        private static bool ValidateSetupReadyForBuyout()
        {
            return UnityEngine.Application.isPlaying
                && GameCompositionRoot.Instance != null
                && GameCompositionRoot.Instance.IsInitialized
                && !GameCompositionRoot.Instance.IsPaused;
        }

        [MenuItem(MenuRoot + "Trigger Next Onboarding Tip", false, 50)]
        private static void TriggerNextOnboardingTip()
        {
            var gcr = GameCompositionRoot.Instance;
            if (gcr == null || !gcr.IsInitialized)
                return;

            var tipsView = gcr.OnboardingTipsView;
            var progression = gcr.ShopProgressionRepository?.GetProgression();
            if (tipsView == null || progression == null)
            {
                Debug.LogWarning("[PlaytestMenu] OnboardingTipsViewAdapter not found in active scene.");
                return;
            }

            if (progression.SkipGuidedPrompts)
            {
                Debug.Log("[PlaytestMenu] Skip Guided Prompts is enabled — disable it in Pause Menu to preview automatic onboarding popups.");
                return;
            }

            string nextTipId = null;
            for (int i = 0; i < OnboardingTipCatalog.AllTips.Count; i++)
            {
                string id = OnboardingTipCatalog.AllTips[i].Id;
                if (!progression.HasSeenOnboardingTip(id))
                {
                    nextTipId = id;
                    break;
                }
            }

            if (nextTipId == null)
            {
                progression.ClearSeenOnboardingTips();
                gcr.ShopProgressionRepository.SaveProgression(progression);
                nextTipId = OnboardingTipCatalog.AllTips[0].Id;
                Debug.Log("[PlaytestMenu] All 11 onboarding tips were already seen — reset SeenOnboardingTips for preview.");
            }

            tipsView.TryTriggerTip(nextTipId);
            Debug.Log($"[PlaytestMenu] Triggered onboarding tip '{nextTipId}'.");
        }

        [MenuItem(MenuRoot + "Trigger Next Onboarding Tip", true)]
        private static bool ValidateTriggerNextOnboardingTip()
        {
            return UnityEngine.Application.isPlaying
                && GameCompositionRoot.Instance != null
                && GameCompositionRoot.Instance.IsInitialized
                && !GameCompositionRoot.Instance.IsPaused;
        }

        [MenuItem(MenuRoot + "Trigger Morning Graffiti Attack (4 Decals)", false, 60)]
        private static void TriggerMorningGraffitiAttack()
        {
            var gcr = GameCompositionRoot.Instance;
            var rival = gcr?.RivalRepository?.GetRivalShop();
            if (gcr == null || !gcr.IsInitialized || rival == null)
                return;

            rival.Attacks.CleanAllGraffiti();
            rival.Attacks.ApplyGraffiti(4);
            gcr.RivalRepository.SaveRivalShop(rival);
            gcr.EventBus?.Publish(new IncomingAttackTriggeredDomainEvent(
                IncomingAttackType.Graffiti,
                "Playtest: LuxOptic Corp tagged your storefront with 4 graffiti decals."));
            gcr.MorningRivalAttackController?.RefreshVisualState();

            Debug.Log("[PlaytestMenu] Triggered 4-decal Exterior Graffiti attack. Grab the Cleaning Sponge ([F]) by the front door and [Hold LMB] to scrub.");
        }

        [MenuItem(MenuRoot + "Trigger Morning Graffiti Attack (4 Decals)", true)]
        private static bool ValidateTriggerMorningGraffitiAttack() => ValidateRivalPlaytestAction();

        [MenuItem(MenuRoot + "Trigger Sidewalk Promoter Attack", false, 61)]
        private static void TriggerSidewalkPromoterAttack()
        {
            var gcr = GameCompositionRoot.Instance;
            var rival = gcr?.RivalRepository?.GetRivalShop();
            if (gcr == null || !gcr.IsInitialized || rival == null)
                return;

            rival.Attacks.DeployPromoter();
            gcr.RivalRepository.SaveRivalShop(rival);
            gcr.ActiveDailyRoster?.SetPromoterActive(true);
            gcr.EventBus?.Publish(new IncomingAttackTriggeredDomainEvent(
                IncomingAttackType.SidewalkPromoter,
                "Playtest: LuxOptic Corp deployed a Sidewalk Promoter outside your storefront."));
            gcr.MorningRivalAttackController?.RefreshVisualState();

            Debug.Log("[PlaytestMenu] Triggered Sidewalk Promoter attack. Dismiss via Laptop Hub -> Rival Intel ($100 Shady Contact) or 3 Super Deal checkouts.");
        }

        [MenuItem(MenuRoot + "Trigger Sidewalk Promoter Attack", true)]
        private static bool ValidateTriggerSidewalkPromoterAttack() => ValidateRivalPlaytestAction();

        [MenuItem(MenuRoot + "Clear Active Rival Attacks", false, 62)]
        private static void ClearActiveRivalAttacks()
        {
            var gcr = GameCompositionRoot.Instance;
            var rival = gcr?.RivalRepository?.GetRivalShop();
            if (gcr == null || !gcr.IsInitialized || rival == null)
                return;

            if (rival.Attacks.HasGraffiti)
            {
                gcr.CleanGraffitiUseCase?.Execute(cleanAll: true);
            }

            if (rival.Attacks.HasSidewalkPromoter)
            {
                rival.Attacks.DismissPromoter();
                gcr.RivalRepository.SaveRivalShop(rival);
                gcr.EventBus?.Publish(new BouncerDismissedDomainEvent(0m, dismissedBySuperDeals: false));
            }

            gcr.MorningRivalAttackController?.ResetSpongeToBucket();
            gcr.MorningRivalAttackController?.RefreshVisualState();

            Debug.Log("[PlaytestMenu] Cleared all active Morning Rival Attacks.");
        }

        [MenuItem(MenuRoot + "Clear Active Rival Attacks", true)]
        private static bool ValidateClearActiveRivalAttacks() => ValidateRivalPlaytestAction();

        private static bool ValidateRivalPlaytestAction()
        {
            return UnityEngine.Application.isPlaying
                && GameCompositionRoot.Instance != null
                && GameCompositionRoot.Instance.IsInitialized
                && !GameCompositionRoot.Instance.IsPaused;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode || state == PlayModeStateChange.EnteredEditMode)
            {
                _fastSpeedEnabled = false;
                Time.timeScale = 1f;
                Menu.SetChecked(ToggleSpeedPath, false);
            }
        }
    }
}