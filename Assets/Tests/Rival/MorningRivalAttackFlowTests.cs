using System;
using System.Collections.Generic;
using System.Globalization;
using NUnit.Framework;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UI;
using OpticalShop.Application.UseCases.Rival;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Rival;
using DomainDayCycle = OpticalShop.Domain.DayCycle.DayCycle;

namespace OpticalShop.Tests.Rival
{
    [TestFixture]
    public class MorningRivalAttackFlowTests
    {
        [TestCase(3)]
        [TestCase(4)]
        public void Given_ThreeOrFourGraffitiDecals_When_ScrubbedToCompletionWithSponge_Then_TotalDurationMatches5sAndClearsAllPenalties(int decalCount)
        {
            var rival = new RivalShop();
            rival.Attacks.ApplyGraffiti(decalCount);

            var dayCycle = new DomainDayCycle(initialDay: 2);
            var rivalRepo = new StubRivalRepository(rival);
            var dayCycleRepo = new StubDayCycleRepository(dayCycle);
            var eventBus = new SpyEventBus();
            var audioSpy = new SpyAudioPort();

            var cleanUseCase = new CleanGraffitiUseCase(rivalRepo, eventBus, audioSpy);
            var scrubSession = new GraffitiScrubSession(cleanUseCase, rivalRepo, dayCycleRepo);

            float expectedPerDecal = GraffitiScrubSession.TARGET_TOTAL_SCRUB_SECONDS / decalCount;
            float totalSimulatedSeconds = 0f;
            int completedCount = 0;

            for (int decalIdx = 0; decalIdx < decalCount; decalIdx++)
            {
                // Halfway scrub check
                var half = scrubSession.Tick(expectedPerDecal * 0.5f, decalIdx, isHoldingPrimaryMouse: true, isHoldingSponge: true, isPaused: false);
                totalSimulatedSeconds += expectedPerDecal * 0.5f;
                Assert.IsTrue(half.IsScrubbing);
                Assert.IsFalse(half.CompletedDecal);
                Assert.AreEqual(0.5f, half.NormalizedProgress, 0.01f);

                // Finish decal
                var done = scrubSession.Tick(expectedPerDecal * 0.5f, decalIdx, isHoldingPrimaryMouse: true, isHoldingSponge: true, isPaused: false);
                totalSimulatedSeconds += expectedPerDecal * 0.5f;
                Assert.IsTrue(done.CompletedDecal);
                Assert.AreEqual(decalIdx, done.CompletedDecalIndex);
                Assert.AreEqual(decalCount - (decalIdx + 1), done.RemainingGraffitiCount);
                completedCount++;

                if (decalIdx == decalCount - 1)
                {
                    Assert.IsTrue(done.AllGraffitiCleaned);
                }
                else
                {
                    Assert.IsFalse(done.AllGraffitiCleaned);
                }
            }

            Assert.AreEqual(decalCount, completedCount);
            Assert.AreEqual(5.0f, totalSimulatedSeconds, 0.01f);
            Assert.IsFalse(rival.Attacks.HasGraffiti);
            Assert.AreEqual(0, rival.Attacks.GraffitiCount);
            Assert.AreEqual(decalCount, audioSpy.CountCue(SoundCueId.GraffitiScrub));
            Assert.AreEqual(decalCount, eventBus.CountEvents<GraffitiCleanedDomainEvent>());
        }

        [Test]
        public void Given_GraffitiScrubInProgress_When_LmbReleasedAimChangedOrSpongeDropped_Then_ResetsProgressWithoutCleaning()
        {
            var rival = new RivalShop();
            rival.Attacks.ApplyGraffiti(4);

            var dayCycle = new DomainDayCycle(initialDay: 2);
            var rivalRepo = new StubRivalRepository(rival);
            var dayCycleRepo = new StubDayCycleRepository(dayCycle);
            var cleanUseCase = new CleanGraffitiUseCase(rivalRepo, new SpyEventBus());
            var scrubSession = new GraffitiScrubSession(cleanUseCase, rivalRepo, dayCycleRepo);

            // Start scrubbing decal 0 (4 decals -> 1.25s each)
            var progress = scrubSession.Tick(0.625f, targetDecalIndex: 0, isHoldingPrimaryMouse: true, isHoldingSponge: true, isPaused: false);
            Assert.IsTrue(progress.IsScrubbing);
            Assert.AreEqual(0.5f, progress.NormalizedProgress, 0.01f);

            // Release LMB -> resets progress cleanly
            var released = scrubSession.Tick(0.1f, targetDecalIndex: 0, isHoldingPrimaryMouse: false, isHoldingSponge: true, isPaused: false);
            Assert.IsFalse(released.IsScrubbing);
            Assert.AreEqual(0f, released.NormalizedProgress, 0.001f);
            Assert.AreEqual(4, rival.Attacks.GraffitiCount);

            // Scrub decal 0 halfway, then switch aim to decal 1 -> restarts from 0 on decal 1
            scrubSession.Tick(0.625f, targetDecalIndex: 0, isHoldingPrimaryMouse: true, isHoldingSponge: true, isPaused: false);
            var switched = scrubSession.Tick(0.25f, targetDecalIndex: 1, isHoldingPrimaryMouse: true, isHoldingSponge: true, isPaused: false);
            Assert.AreEqual(1, switched.ActiveDecalIndex);
            Assert.AreEqual(0.2f, switched.NormalizedProgress, 0.01f);
            Assert.AreEqual(4, rival.Attacks.GraffitiCount);

            // Drop sponge -> resets progress cleanly
            var dropped = scrubSession.Tick(0.5f, targetDecalIndex: 1, isHoldingPrimaryMouse: true, isHoldingSponge: false, isPaused: false);
            Assert.IsFalse(dropped.IsScrubbing);
            Assert.AreEqual(0f, dropped.NormalizedProgress, 0.001f);
            Assert.AreEqual(4, rival.Attacks.GraffitiCount);
        }

        [Test]
        public void Given_GraffitiScrubInProgress_When_PausedOrInNightPhase_Then_PauseHoldsProgressAndNightBlocksCleaning()
        {
            var rival = new RivalShop();
            rival.Attacks.ApplyGraffiti(4);

            var dayCycle = new DomainDayCycle(initialDay: 2);
            var rivalRepo = new StubRivalRepository(rival);
            var dayCycleRepo = new StubDayCycleRepository(dayCycle);
            var cleanUseCase = new CleanGraffitiUseCase(rivalRepo, new SpyEventBus());
            var scrubSession = new GraffitiScrubSession(cleanUseCase, rivalRepo, dayCycleRepo);

            // Open Shop phase also allows cleaning (GDD §2)
            Assert.IsTrue(dayCycle.TransitionToOpen().IsSuccess);
            var openProgress = scrubSession.Tick(0.5f, targetDecalIndex: 0, isHoldingPrimaryMouse: true, isHoldingSponge: true, isPaused: false);
            Assert.IsTrue(openProgress.IsScrubbing);
            Assert.AreEqual(0.4f, openProgress.NormalizedProgress, 0.01f);

            // Pause freezes progress without resetting
            dayCycle.SetPaused(true);
            var paused = scrubSession.Tick(1.0f, targetDecalIndex: 0, isHoldingPrimaryMouse: true, isHoldingSponge: true, isPaused: true);
            Assert.IsFalse(paused.IsScrubbing);
            Assert.IsFalse(paused.CompletedDecal);
            Assert.AreEqual(0.4f, paused.NormalizedProgress, 0.01f);
            Assert.AreEqual(4, rival.Attacks.GraffitiCount);
            dayCycle.SetPaused(false);

            // Night phase blocks cleaning and resets scrub progress (GDD §2)
            Assert.IsTrue(dayCycle.TransitionToNight().IsSuccess);
            var nightAttempt = scrubSession.Tick(2.0f, targetDecalIndex: 0, isHoldingPrimaryMouse: true, isHoldingSponge: true, isPaused: false);
            Assert.IsFalse(nightAttempt.IsScrubbing);
            Assert.IsFalse(nightAttempt.CompletedDecal);
            Assert.AreEqual(0f, nightAttempt.NormalizedProgress, 0.001f);
            Assert.AreEqual(4, rival.Attacks.GraffitiCount);
        }

        [Test]
        public void Given_MorningOpenNightPhases_When_VisualStateEvaluated_Then_GraffitiAndPromoterVisibilityMatchGddRules()
        {
            var rival = new RivalShop();
            rival.Attacks.ApplyGraffiti(4);
            rival.Attacks.DeployPromoter();

            var dayCycle = new DomainDayCycle(initialDay: 2);

            // Morning Phase: 4 decals visible (clamped to 3 if slot pool is 3), cleaning allowed, Promoter visible outside
            var morningState = MorningAttackVisualState.Evaluate(rival, dayCycle, maxGraffitiDecalSlots: 3);
            Assert.IsTrue(morningState.HasActiveGraffiti);
            Assert.AreEqual(4, morningState.ActiveGraffitiCount);
            Assert.AreEqual(3, morningState.VisibleGraffitiDecalCount);
            Assert.IsTrue(morningState.IsGraffitiCleaningAllowed);
            Assert.IsTrue(morningState.IsSpongeHighlighted);
            Assert.IsTrue(morningState.IsSidewalkPromoterVisible);
            Assert.IsFalse(morningState.IsPromoterSuppressionActive);

            // Open Phase: graffiti still cleanable, Promoter suppression active
            Assert.IsTrue(dayCycle.TransitionToOpen().IsSuccess);
            var openState = MorningAttackVisualState.Evaluate(rival, dayCycle, maxGraffitiDecalSlots: 4);
            Assert.AreEqual(4, openState.VisibleGraffitiDecalCount);
            Assert.IsTrue(openState.IsGraffitiCleaningAllowed);
            Assert.IsTrue(openState.IsSidewalkPromoterVisible);
            Assert.IsTrue(openState.IsPromoterSuppressionActive);

            // Night Phase: cleaning blocked, Promoter hidden
            Assert.IsTrue(dayCycle.TransitionToNight().IsSuccess);
            var nightState = MorningAttackVisualState.Evaluate(rival, dayCycle, maxGraffitiDecalSlots: 4);
            Assert.IsTrue(nightState.HasActiveGraffiti);
            Assert.IsFalse(nightState.IsGraffitiCleaningAllowed);
            Assert.IsFalse(nightState.IsSpongeHighlighted);
            Assert.IsFalse(nightState.IsSidewalkPromoterVisible);
            Assert.IsFalse(nightState.IsPromoterSuppressionActive);
        }

        [Test]
        public void Given_ActiveSidewalkPromoter_When_DismissedByShadyContactOrThreeSuperDeals_Then_VisualStateHidesPromoter()
        {
            // Path 1: Shady Contact ($100)
            var rivalContact = new RivalShop();
            rivalContact.Attacks.DeployPromoter();
            var walletContact = new Wallet(250.00m);
            var dayCycle = new DomainDayCycle(initialDay: 2);
            Assert.IsTrue(dayCycle.TransitionToOpen().IsSuccess);

            Assert.IsTrue(MorningAttackVisualState.Evaluate(rivalContact, dayCycle).IsSidewalkPromoterVisible);

            var dismissUseCase = new DismissBouncerUseCase(
                new StubRivalRepository(rivalContact),
                new StubWalletRepository(walletContact),
                new SpyEventBus());
            Assert.IsTrue(dismissUseCase.Execute().IsSuccess);

            var afterContact = MorningAttackVisualState.Evaluate(rivalContact, dayCycle);
            Assert.IsFalse(afterContact.HasActiveSidewalkPromoter);
            Assert.IsFalse(afterContact.IsSidewalkPromoterVisible);
            Assert.AreEqual(0, afterContact.PromoterSuperDealCount);

            // Path 2: 3 Super Deals
            var rivalDeals = new RivalShop();
            rivalDeals.Attacks.DeployPromoter();
            var dealsUseCase = new DismissBouncerUseCase(
                new StubRivalRepository(rivalDeals),
                new StubWalletRepository(new Wallet(250.00m)),
                new SpyEventBus());

            dealsUseCase.RecordSuperDealCheckout();
            dealsUseCase.RecordSuperDealCheckout();
            var midDeals = MorningAttackVisualState.Evaluate(rivalDeals, dayCycle);
            Assert.IsTrue(midDeals.IsSidewalkPromoterVisible);
            Assert.AreEqual(2, midDeals.PromoterSuperDealCount);

            Assert.IsTrue(dealsUseCase.RecordSuperDealCheckout().Value);
            var afterDeals = MorningAttackVisualState.Evaluate(rivalDeals, dayCycle);
            Assert.IsFalse(afterDeals.IsSidewalkPromoterVisible);
            Assert.AreEqual(0, afterDeals.PromoterSuperDealCount);
        }

        [Test]
        public void Given_RivalAttackUiStringKeys_When_QueriedInRegistry_Then_AllNewKeysAreRegisteredAndNonEmpty()
        {
            string[] expectedKeys =
            {
                nameof(UiStringKeys.PromptPickUpSponge),
                nameof(UiStringKeys.PromptDropSponge),
                nameof(UiStringKeys.PromptReturnSpongeToBucket),
                nameof(UiStringKeys.PromptScrubGraffitiReady),
                nameof(UiStringKeys.PromptScrubGraffitiProgressFormat),
                nameof(UiStringKeys.PromptScrubGraffitiNeedSponge),
                nameof(UiStringKeys.PromptScrubGraffitiNightClosed),
                nameof(UiStringKeys.PromptSidewalkPromoterInfoFormat),
                nameof(UiStringKeys.HudGraffitiCleanedToast),
                nameof(UiStringKeys.HudPromoterDismissedShadyToast),
                nameof(UiStringKeys.HudPromoterDismissedDealsToast)
            };

            for (int i = 0; i < expectedKeys.Length; i++)
            {
                Assert.IsTrue(
                    UiStringKeys.TryGetValue(expectedKeys[i], out string val),
                    $"Missing UiStringKeys registry entry for '{expectedKeys[i]}'.");
                Assert.IsFalse(string.IsNullOrWhiteSpace(val), $"UiStringKeys entry '{expectedKeys[i]}' must not be empty.");
            }

            string scrubFormatted = string.Format(CultureInfo.InvariantCulture, UiStringKeys.PromptScrubGraffitiProgressFormat, 50);
            StringAssert.Contains("50%", scrubFormatted);

            string promoterFormatted = string.Format(CultureInfo.InvariantCulture, UiStringKeys.PromptSidewalkPromoterInfoFormat, 2);
            StringAssert.Contains("2/3", promoterFormatted);
        }

        private sealed class StubRivalRepository : IRivalShopRepository
        {
            private RivalShop _rival;
            public StubRivalRepository(RivalShop rival) => _rival = rival;
            public RivalShop GetRivalShop() => _rival;
            public void SaveRivalShop(RivalShop rivalShop) => _rival = rivalShop;
        }

        private sealed class StubDayCycleRepository : IDayCycleRepository
        {
            private DomainDayCycle _dayCycle;
            public StubDayCycleRepository(DomainDayCycle dayCycle) => _dayCycle = dayCycle;
            public DomainDayCycle GetDayCycle() => _dayCycle;
            public void SaveDayCycle(DomainDayCycle dayCycle) => _dayCycle = dayCycle;
        }

        private sealed class StubWalletRepository : IWalletRepository
        {
            private Wallet _wallet;
            public StubWalletRepository(Wallet wallet) => _wallet = wallet;
            public Wallet GetWallet() => _wallet;
            public void SaveWallet(Wallet wallet) => _wallet = wallet;
        }

        private sealed class SpyEventBus : IDomainEventBus
        {
            private readonly List<IDomainEvent> _events = new List<IDomainEvent>();

            public void Publish<TEvent>(TEvent domainEvent) where TEvent : IDomainEvent
            {
                if (domainEvent != null)
                {
                    _events.Add(domainEvent);
                }
            }

            public int CountEvents<TEvent>() where TEvent : IDomainEvent
            {
                int count = 0;
                for (int i = 0; i < _events.Count; i++)
                {
                    if (_events[i] is TEvent)
                        count++;
                }
                return count;
            }
        }

        private sealed class SpyAudioPort : IAudioPort
        {
            private readonly List<SoundCueId> _played = new List<SoundCueId>();

            public void PlayCue(SoundCueId cueId, float volume = 1f) => _played.Add(cueId);
            public void StopCue(SoundCueId cueId) { }

            public int CountCue(SoundCueId cueId)
            {
                int count = 0;
                for (int i = 0; i < _played.Count; i++)
                {
                    if (_played[i] == cueId)
                        count++;
                }
                return count;
            }
        }
    }
}
