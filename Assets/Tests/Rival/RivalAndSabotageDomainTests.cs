using System;
using System.Collections.Generic;
using NUnit.Framework;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UseCases.Rival;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Rival;

namespace OpticalShop.Tests.Rival
{
    public class RivalAndSabotageDomainTests
    {
        [SetUp]
        public void SetUp()
        {
            CatalogRegistry.ResetToDefaults();
        }

        [TearDown]
        public void TearDown()
        {
            CatalogRegistry.ResetToDefaults();
        }

        [Test]
        public void Given_RivalShop_When_InitializedAndDamaged_Then_UsesLuxOpticCorpNameAndGddVitalityStatesAndSabotageSpecs()
        {
            var rival = new RivalShop();
            Assert.AreEqual("LuxOptic Corp", rival.ShopName);
            Assert.AreEqual(100f, rival.Vitality);
            Assert.AreEqual(RivalVitalityState.Thriving, rival.State);
            Assert.IsFalse(rival.BuyoutComplete);
            Assert.IsFalse(rival.IsAcquired);
            Assert.AreEqual(0, rival.LastIncomingAttackDay);

            // 100-51% -> Thriving
            rival.ApplyVitalityDamage(49f, "Boundary test");
            Assert.AreEqual(51f, rival.Vitality, 0.01f);
            Assert.AreEqual(RivalVitalityState.Thriving, rival.State);

            // 50-26% -> Struggling
            rival.ApplyVitalityDamage(1f, "Drop to 50%");
            Assert.AreEqual(50f, rival.Vitality, 0.01f);
            Assert.AreEqual(RivalVitalityState.Struggling, rival.State);
            rival.ApplyVitalityDamage(24f, "Drop to 26%");
            Assert.AreEqual(26f, rival.Vitality, 0.01f);
            Assert.AreEqual(RivalVitalityState.Struggling, rival.State);

            // 25-1% -> Failing
            rival.ApplyVitalityDamage(1f, "Drop to 25%");
            Assert.AreEqual(25f, rival.Vitality, 0.01f);
            Assert.AreEqual(RivalVitalityState.Failing, rival.State);
            rival.ApplyVitalityDamage(24f, "Drop to 1%");
            Assert.AreEqual(1f, rival.Vitality, 0.01f);
            Assert.AreEqual(RivalVitalityState.Failing, rival.State);

            // 0% -> Bankrupt
            rival.ApplyVitalityDamage(1f, "Drop to 0%");
            Assert.AreEqual(0f, rival.Vitality, 0.01f);
            Assert.AreEqual(RivalVitalityState.Bankrupt, rival.State);

            // Sabotage operation table specs (GDD §8)
            var spray = SabotageOperation.GetDefinition(SabotageType.SprayPaintFacade);
            Assert.AreEqual(2, spray.RequiredRepLevel);
            Assert.AreEqual(25.00m, spray.Cost);
            Assert.AreEqual(10f, spray.VitalityDamagePercentage);
            Assert.AreEqual(10f, spray.CatchRatePercentage);

            var block = SabotageOperation.GetDefinition(SabotageType.BlockEntrance);
            Assert.AreEqual(3, block.RequiredRepLevel);
            Assert.AreEqual(50.00m, block.Cost);
            Assert.AreEqual(20f, block.VitalityDamagePercentage);
            Assert.AreEqual(25f, block.CatchRatePercentage);

            var swap = SabotageOperation.GetDefinition(SabotageType.SwapDisplayLenses);
            Assert.AreEqual("Swap Display Lenses", swap.DisplayName);
            Assert.AreEqual(5, swap.RequiredRepLevel);
            Assert.AreEqual(120.00m, swap.Cost);
            Assert.AreEqual(35f, swap.VitalityDamagePercentage);
            Assert.AreEqual(45f, swap.CatchRatePercentage);
        }

        [Test]
        public void Given_BaselineRostersLv1To6_When_RTargetComputed_Then_MatchesGddSection11ExactTotals()
        {
            ICatalogProvider catalog = InMemoryCatalogProvider.CreateDefault();

            var expectedTargets = new Dictionary<int, decimal>
            {
                [1] = 290.25m,
                [2] = 537.00m,
                [3] = 725.25m,
                [4] = 1175.25m,
                [5] = 1482.00m,
                [6] = 1905.00m
            };

            Assert.AreEqual(22.50m, EconomicBalanceModel.CalculateMeanRepairFee(1));
            Assert.AreEqual(80m / 3m, EconomicBalanceModel.CalculateMeanRepairFee(2));

            foreach (var kvp in expectedTargets)
            {
                decimal actualTarget = EconomicBalanceModel.CalculateTargetGrossRevenue(kvp.Key, catalog);
                Assert.AreEqual(kvp.Value, actualTarget, $"Catalog-derived R_target mismatch at Rep Level {kvp.Key}.");
            }

            // Promoter-suppressed Level 1 actual roster (3 optical + 1 repair instead of 4 + 1)
            decimal suppressedLv1Target = EconomicBalanceModel.CalculateTargetGrossRevenue(1, 3, 1, catalog);
            Assert.AreEqual(222.75m, suppressedLv1Target); // 0.90 * (3 * 75 + 22.50) = 0.90 * 247.50 = 222.75

            // Core Service Revenue excludes tips, impulse accessories, and Ultrasonic +$10 surcharges
            var txList = new List<WalletTransaction>
            {
                new WalletTransaction(160.00m, TransactionType.SaleFrame, "Acetate Frame", 410m),
                new WalletTransaction(55.00m, TransactionType.SaleLens, "Blue-Cut Lens", 465m),
                new WalletTransaction(107.50m, TransactionType.TipPerfectFit, "50% Perfect Fit Tip", 572.50m),
                new WalletTransaction(15.00m, TransactionType.SaleAccessory, "Hard Shell Case impulse", 587.50m),
                new WalletTransaction(35.00m, TransactionType.RepairFee, "Broken Arm base fee", 622.50m)
            };

            decimal coreRevenue = EconomicBalanceModel.CalculateCoreServiceRevenue(txList);
            Assert.AreEqual(250.00m, coreRevenue);
            Assert.IsFalse(EconomicBalanceModel.MeetsTargetGrossRevenue(coreRevenue, expectedTargets[1]));
        }

        [Test]
        public void Given_AuthorizedSabotage_When_AbortedOrCaught_Then_CashUnchargedAndCompletedRemainsFalse()
        {
            var rival = new RivalShop();
            var wallet = new Wallet(250.00m);
            var rep = new ReputationEngine(300); // Level 2

            var rivalRepo = new TestRivalRepo(rival);
            var walletRepo = new TestWalletRepo(wallet);
            var repRepo = new TestRepRepo(rep);
            var eventBus = new TestEventBus();
            var audioSpy = new TestAudioSpy();

            var authUseCase = new AuthorizeNightSabotageUseCase(rivalRepo, repRepo, eventBus);
            var completeUseCase = new CompleteNightSabotageUseCase(rivalRepo, walletRepo, eventBus, audioSpy);
            var catchUseCase = new HandleGuardCatchUseCase(rivalRepo, walletRepo, repRepo, eventBus, audioSpy);

            // Authorize via Laptop Hub: sets transient flag, charges $0
            var authRes = authUseCase.Execute(SabotageType.SprayPaintFacade);
            Assert.IsTrue(authRes.IsSuccess);
            Assert.IsTrue(rival.IsSabotageAuthorizedTonight(SabotageType.SprayPaintFacade));
            Assert.AreEqual(250.00m, wallet.Balance, "Authorization must not charge cash.");
            Assert.IsFalse(rival.IsSabotageCompleted(SabotageType.SprayPaintFacade));

            // Player aborts attempt -> no charge, remains retryable
            var abortRes = authUseCase.Abort(SabotageType.SprayPaintFacade, "Player cancelled");
            Assert.IsTrue(abortRes.IsSuccess);
            Assert.AreEqual(250.00m, wallet.Balance);
            Assert.AreEqual(100f, rival.Vitality);
            Assert.IsFalse(rival.IsSabotageCompleted(SabotageType.SprayPaintFacade));
            Assert.IsFalse(rival.SabotageCompletedToday);

            // Player retries same night and gets caught by guard -> pays $50 fine (20% of $250), NOT $25 sabotage cost, and remains retryable
            var catchRes = catchUseCase.Execute(SabotageType.SprayPaintFacade);
            Assert.IsTrue(catchRes.IsSuccess);
            Assert.IsTrue(catchRes.Value.CaughtByPatrol);
            Assert.AreEqual(50.00m, catchRes.Value.FinePaid);
            Assert.AreEqual(200.00m, wallet.Balance);
            Assert.IsFalse(rival.IsSabotageCompleted(SabotageType.SprayPaintFacade));
            Assert.IsFalse(rival.SabotageCompletedToday);
            CollectionAssert.Contains(audioSpy.PlayedCues, SoundCueId.SecurityWhistle);
            CollectionAssert.DoesNotContain(audioSpy.PlayedCues, SoundCueId.PatrolWhistle);

            // Retry same night and complete -> charges $25, sets completed, damages -10%
            var completeRes = completeUseCase.Execute(SabotageType.SprayPaintFacade);
            Assert.IsTrue(completeRes.IsSuccess);
            Assert.AreEqual(175.00m, wallet.Balance);
            Assert.AreEqual(90f, rival.Vitality, 0.01f);
            Assert.IsTrue(rival.IsSabotageCompleted(SabotageType.SprayPaintFacade));
            Assert.IsTrue(rival.SabotageCompletedToday);
            CollectionAssert.Contains(audioSpy.PlayedCues, SoundCueId.SabotageSpray);
            CollectionAssert.DoesNotContain(audioSpy.PlayedCues, SoundCueId.SabotageSuccess);

            // One-time per save: re-authorizing a completed sabotage fails
            var reAuth = authUseCase.Execute(SabotageType.SprayPaintFacade);
            Assert.IsTrue(reAuth.IsFailure);

            // Save/reload resets transient tonight authorization
            var authBlock = authUseCase.Execute(SabotageType.BlockEntrance);
            Assert.IsFalse(authBlock.IsSuccess, "Rep 2 cannot authorize Rep 3 sabotage.");
            rep.AddXP(500, "Reach Rep 3", DayPhase.Night);
            Assert.IsTrue(authUseCase.Execute(SabotageType.BlockEntrance).IsSuccess);
            Assert.IsTrue(rival.IsSabotageAuthorizedTonight(SabotageType.BlockEntrance));
            rival.LoadState(rival.Vitality, rival.BuyoutComplete, false, 0, false, rival.LastIncomingAttackDay, rival.CompletedSabotages);
            Assert.IsFalse(rival.IsSabotageAuthorizedTonight(SabotageType.BlockEntrance), "Transient authorization must not survive reload.");
        }

        [Test]
        public void Given_AuthorizedSabotageWithInsufficientCashAtCommit_When_Completed_Then_FailsWithoutChargeOrStateChange()
        {
            var rival = new RivalShop();
            var wallet = new Wallet(20.00m); // Less than $25 Spray Paint cost
            var rep = new ReputationEngine(300); // Level 2

            var rivalRepo = new TestRivalRepo(rival);
            var walletRepo = new TestWalletRepo(wallet);
            var repRepo = new TestRepRepo(rep);

            var authUseCase = new AuthorizeNightSabotageUseCase(rivalRepo, repRepo);
            var completeUseCase = new CompleteNightSabotageUseCase(rivalRepo, walletRepo);

            Assert.IsTrue(authUseCase.Execute(SabotageType.SprayPaintFacade).IsSuccess);

            var commitRes = completeUseCase.Execute(SabotageType.SprayPaintFacade);
            Assert.IsTrue(commitRes.IsFailure);
            Assert.AreEqual(20.00m, wallet.Balance, "Wallet must remain untouched on insufficient funds at commit.");
            Assert.AreEqual(100f, rival.Vitality, "Rival vitality must remain untouched.");
            Assert.IsFalse(rival.IsSabotageCompleted(SabotageType.SprayPaintFacade));
            Assert.IsFalse(rival.SabotageCompletedToday);
        }

        [Test]
        public void Given_WalletZeroOr500Or5000_When_CaughtByGuard_Then_AppliesClamped20PercentFineOrMinus25XpFallback()
        {
            // Wallet $0 -> -25 XP fallback (floored at CurrentLevelMinXP without de-leveling)
            var rivalZero = new RivalShop();
            var walletZero = new Wallet(0.00m);
            var repZero = new ReputationEngine(310); // Level 2 (min 300 XP)
            var catchZero = new HandleGuardCatchUseCase(new TestRivalRepo(rivalZero), new TestWalletRepo(walletZero), new TestRepRepo(repZero));

            var resZero = catchZero.Execute(SabotageType.SprayPaintFacade);
            Assert.IsTrue(resZero.IsSuccess);
            Assert.AreEqual(0.00m, resZero.Value.FinePaid);
            Assert.AreEqual(25, resZero.Value.PenaltyXPIssued);
            Assert.AreEqual(0.00m, walletZero.Balance);
            Assert.AreEqual(300, repZero.CurrentXP, "Negative XP must floor at Level 2 threshold (300 XP).");
            Assert.AreEqual(2, repZero.CurrentLevel);

            // Wallet $500 -> 20% = $100 fine
            var rival500 = new RivalShop();
            var wallet500 = new Wallet(500.00m);
            var rep500 = new ReputationEngine(300);
            var catch500 = new HandleGuardCatchUseCase(new TestRivalRepo(rival500), new TestWalletRepo(wallet500), new TestRepRepo(rep500));

            var res500 = catch500.Execute(SabotageType.SprayPaintFacade);
            Assert.IsTrue(res500.IsSuccess);
            Assert.AreEqual(100.00m, res500.Value.FinePaid);
            Assert.AreEqual(0, res500.Value.PenaltyXPIssued);
            Assert.AreEqual(400.00m, wallet500.Balance);

            // Wallet $5000 -> 20% clamped to $250 max fine
            var rival5000 = new RivalShop();
            var wallet5000 = new Wallet(5000.00m);
            var rep5000 = new ReputationEngine(300);
            var catch5000 = new HandleGuardCatchUseCase(new TestRivalRepo(rival5000), new TestWalletRepo(wallet5000), new TestRepRepo(rep5000));

            var res5000 = catch5000.Execute(SabotageType.SprayPaintFacade);
            Assert.IsTrue(res5000.IsSuccess);
            Assert.AreEqual(250.00m, res5000.Value.FinePaid);
            Assert.AreEqual(4750.00m, wallet5000.Balance);

            // Edge: Wallet $100 -> 20% = $20 clamped up to $30 min; Wallet $20 -> min($20, $30) = $20
            Assert.AreEqual(30.00m, RivalShop.CalculateGuardCatchFine(100.00m));
            Assert.AreEqual(20.00m, RivalShop.CalculateGuardCatchFine(20.00m));
        }

        [Test]
        public void Given_Day1OrCooldownUnder2Days_When_MorningTurnRuns_Then_NoIncomingAttackOccurs()
        {
            var rival = new RivalShop(initialVitality: 100f, lastIncomingAttackDay: 0);
            var rng = new ScriptedRandomProvider(doubles: new[] { 0.0, 0.0, 0.0, 0.0 }, ints: new[] { 3, 3 });
            var turnUseCase = new ProcessOvernightRivalTurnUseCase(new TestRivalRepo(rival), rng, new TestEventBus());

            // Day 1 is protected even with 0.0 roll
            var day1Res = turnUseCase.ProcessMorningTurn(1);
            Assert.IsTrue(day1Res.IsSuccess);
            Assert.IsNull(day1Res.Value.TriggeredAttack);
            Assert.AreEqual(0, rival.LastIncomingAttackDay);

            // Day 2 triggers attack -> LastIncomingAttackDay becomes 2
            var day2Res = turnUseCase.ProcessMorningTurn(2);
            Assert.IsTrue(day2Res.IsSuccess);
            Assert.AreEqual(IncomingAttackType.Graffiti, day2Res.Value.TriggeredAttack);
            Assert.AreEqual(2, rival.LastIncomingAttackDay);

            // Day 3 (3 - 2 = 1 < 2) blocked by 2-day cooldown
            var day3Res = turnUseCase.ProcessMorningTurn(3);
            Assert.IsTrue(day3Res.IsSuccess);
            Assert.IsNull(day3Res.Value.TriggeredAttack);
            Assert.AreEqual(2, rival.LastIncomingAttackDay);

            // Day 4 (4 - 2 = 2 >= 2) clears cooldown
            var day4Res = turnUseCase.ProcessMorningTurn(4);
            Assert.IsTrue(day4Res.IsSuccess);
            Assert.IsNotNull(day4Res.Value.TriggeredAttack);
            Assert.AreEqual(4, rival.LastIncomingAttackDay);

            // Failing (<= 25% vitality) blocks all incoming attacks even past cooldown
            var failingRival = new RivalShop(initialVitality: 25f, lastIncomingAttackDay: 0);
            var failingUseCase = new ProcessOvernightRivalTurnUseCase(new TestRivalRepo(failingRival), rng, new TestEventBus());
            var failingRes = failingUseCase.ProcessMorningTurn(10);
            Assert.IsTrue(failingRes.IsSuccess);
            Assert.IsNull(failingRes.Value.TriggeredAttack);
        }

        [Test]
        public void Given_ThrivingOrStrugglingRivalAfterCooldown_When_MorningRollTriggers_Then_RespectsAttackWeightsAndUpdatesLastAttackDay()
        {
            // Missed roll (>= 0.40) does NOT update LastIncomingAttackDay
            var rivalMiss = new RivalShop(initialVitality: 100f, lastIncomingAttackDay: 0);
            var rngMiss = new ScriptedRandomProvider(doubles: new[] { 0.40 });
            var ucMiss = new ProcessOvernightRivalTurnUseCase(new TestRivalRepo(rivalMiss), rngMiss, new TestEventBus());
            var missRes = ucMiss.ProcessMorningTurn(2);
            Assert.IsNull(missRes.Value.TriggeredAttack);
            Assert.AreEqual(0, rivalMiss.LastIncomingAttackDay, "Missed roll must not update LastIncomingAttackDay.");

            // Thriving: trigger (<0.40) + Graffiti (<0.60)
            var thrivingGraffiti = new RivalShop(initialVitality: 51f, lastIncomingAttackDay: 0);
            var rngThrivingGraffiti = new ScriptedRandomProvider(doubles: new[] { 0.10, 0.59 }, ints: new[] { 4 });
            var ucTG = new ProcessOvernightRivalTurnUseCase(new TestRivalRepo(thrivingGraffiti), rngThrivingGraffiti, new TestEventBus());
            var tgRes = ucTG.ProcessMorningTurn(2);
            Assert.AreEqual(IncomingAttackType.Graffiti, tgRes.Value.TriggeredAttack);
            Assert.AreEqual(2, thrivingGraffiti.LastIncomingAttackDay);
            Assert.IsTrue(thrivingGraffiti.Attacks.HasGraffiti);
            Assert.AreEqual(4, thrivingGraffiti.Attacks.GraffitiCount);

            var cleanAudioSpy = new TestAudioSpy();
            var cleanGraffiti = new CleanGraffitiUseCase(new TestRivalRepo(thrivingGraffiti), new TestEventBus(), cleanAudioSpy);
            var cleanRes = cleanGraffiti.Execute();
            Assert.IsTrue(cleanRes.IsSuccess);
            Assert.AreEqual(3, cleanRes.Value);
            CollectionAssert.Contains(cleanAudioSpy.PlayedCues, SoundCueId.GraffitiScrub);
            CollectionAssert.DoesNotContain(cleanAudioSpy.PlayedCues, SoundCueId.GraffitiSpray);

            // Thriving: trigger (<0.40) + Promoter (>=0.60)
            var thrivingPromoter = new RivalShop(initialVitality: 80f, lastIncomingAttackDay: 0);
            var rngThrivingPromoter = new ScriptedRandomProvider(doubles: new[] { 0.25, 0.60 });
            var ucTP = new ProcessOvernightRivalTurnUseCase(new TestRivalRepo(thrivingPromoter), rngThrivingPromoter, new TestEventBus());
            var tpRes = ucTP.ProcessMorningTurn(2);
            Assert.AreEqual(IncomingAttackType.SidewalkPromoter, tpRes.Value.TriggeredAttack);
            Assert.AreEqual(2, thrivingPromoter.LastIncomingAttackDay);
            Assert.IsTrue(thrivingPromoter.Attacks.HasSidewalkPromoter);

            // Struggling (50-26%): 100% Graffiti even if second double would be >= 0.60
            var struggling = new RivalShop(initialVitality: 50f, lastIncomingAttackDay: 0);
            var rngStruggling = new ScriptedRandomProvider(doubles: new[] { 0.39, 0.99 }, ints: new[] { 3 });
            var ucStruggling = new ProcessOvernightRivalTurnUseCase(new TestRivalRepo(struggling), rngStruggling, new TestEventBus());
            var sRes = ucStruggling.ProcessMorningTurn(2);
            Assert.AreEqual(IncomingAttackType.Graffiti, sRes.Value.TriggeredAttack);
            Assert.IsTrue(struggling.Attacks.HasGraffiti);
            Assert.IsFalse(struggling.Attacks.HasSidewalkPromoter);

            // Constants check per GDD §§8 & 11
            Assert.AreEqual(1.25f, IncomingAttackStatus.GRAFFITI_PATIENCE_MULTIPLIER);
            Assert.AreEqual(0.30f, IncomingAttackStatus.PROMOTER_OPTICAL_SUPPRESSION_RATE);
        }

        [Test]
        public void Given_PromoterActive_When_DismissedByShadyContactOr3SuperDeals_Then_ClearsPromoterAndCharges100OnlyForContact()
        {
            // Path 1: Shady Contact ($100.00)
            var rivalContact = new RivalShop();
            rivalContact.Attacks.DeployPromoter();
            var walletContact = new Wallet(250.00m);
            var dismissContact = new DismissBouncerUseCase(new TestRivalRepo(rivalContact), new TestWalletRepo(walletContact), new TestEventBus());

            var contactRes = dismissContact.Execute();
            Assert.IsTrue(contactRes.IsSuccess);
            Assert.IsFalse(rivalContact.Attacks.HasSidewalkPromoter);
            Assert.AreEqual(150.00m, walletContact.Balance, "Shady Contact must charge $100.00.");

            // Path 2: 3 Super Deal checkouts while Promoter active (free)
            var rivalDeals = new RivalShop();
            rivalDeals.Attacks.DeployPromoter();
            var walletDeals = new Wallet(250.00m);
            var dismissDeals = new DismissBouncerUseCase(new TestRivalRepo(rivalDeals), new TestWalletRepo(walletDeals), new TestEventBus());

            Assert.IsFalse(dismissDeals.RecordSuperDealCheckout().Value);
            Assert.IsTrue(rivalDeals.Attacks.HasSidewalkPromoter);
            Assert.AreEqual(1, rivalDeals.Attacks.PromoterSuperDealCount);

            Assert.IsFalse(dismissDeals.RecordSuperDealCheckout().Value);
            Assert.IsTrue(rivalDeals.Attacks.HasSidewalkPromoter);
            Assert.AreEqual(2, rivalDeals.Attacks.PromoterSuperDealCount);

            Assert.IsTrue(dismissDeals.RecordSuperDealCheckout().Value);
            Assert.IsFalse(rivalDeals.Attacks.HasSidewalkPromoter);
            Assert.AreEqual(0, rivalDeals.Attacks.PromoterSuperDealCount);
            Assert.AreEqual(250.00m, walletDeals.Balance, "3 Super Deals dismissal must charge $0.");
        }

        [Test]
        public void Given_SabotageCompletedTodayAndMissedTarget_When_DailyResolutionRuns_Then_NoRecoveryOccursAndBankruptNeverRecovers()
        {
            var rival = new RivalShop(initialVitality: 60f);
            var wallet = new Wallet(250.00m);
            var rep = new ReputationEngine(300); // Level 2
            var rivalRepo = new TestRivalRepo(rival);
            var walletRepo = new TestWalletRepo(wallet);
            var repRepo = new TestRepRepo(rep);
            var rng = new ScriptedRandomProvider(doubles: new[] { 0.99 }); // no morning attack

            var auth = new AuthorizeNightSabotageUseCase(rivalRepo, repRepo);
            var audioSpy = new TestAudioSpy();
            var complete = new CompleteNightSabotageUseCase(rivalRepo, walletRepo, audioPort: audioSpy);
            var turn = new ProcessOvernightRivalTurnUseCase(rivalRepo, rng, new TestEventBus());

            // Day 1: Complete sabotage (-10% -> 50%) AND miss R_target -> SabotageCompletedToday blocks +5% recovery
            Assert.IsTrue(auth.Execute(SabotageType.SprayPaintFacade).IsSuccess);
            Assert.IsTrue(complete.Execute(SabotageType.SprayPaintFacade).IsSuccess);
            Assert.AreEqual(50f, rival.Vitality, 0.01f);
            CollectionAssert.Contains(audioSpy.PlayedCues, SoundCueId.SabotageSpray);
            CollectionAssert.DoesNotContain(audioSpy.PlayedCues, SoundCueId.SabotageSuccess);

            var day1End = turn.ResolveEndOfDay(coreServiceRevenue: 100.00m, targetGrossRevenue: 290.25m);
            Assert.IsTrue(day1End.IsSuccess);
            Assert.IsTrue(day1End.Value.RecoveryBlockedBySabotage);
            Assert.AreEqual(50f, rival.Vitality, 0.01f, "Sabotage completed today must block +5% recovery.");
            Assert.IsFalse(rival.SabotageCompletedToday, "Daily transient flag must reset at day end.");

            // Day 2: No sabotage completed, hit R_target -> -5% organic pressure (50% -> 45%)
            var day2End = turn.ResolveEndOfDay(coreServiceRevenue: 290.25m, targetGrossRevenue: 290.25m);
            Assert.IsTrue(day2End.Value.TargetMet);
            Assert.AreEqual(45f, rival.Vitality, 0.01f);

            // Day 3: No sabotage completed, miss R_target -> +5% recovery (45% -> 50%)
            var day3End = turn.ResolveEndOfDay(coreServiceRevenue: 200.00m, targetGrossRevenue: 290.25m);
            Assert.IsFalse(day3End.Value.TargetMet);
            Assert.IsFalse(day3End.Value.RecoveryBlockedBySabotage);
            Assert.AreEqual(50f, rival.Vitality, 0.01f);

            // Stacks with sabotage when target is met on the same day
            rep.AddXP(500, "Reach Rep 3", DayPhase.Night);
            Assert.IsTrue(auth.Execute(SabotageType.BlockEntrance).IsSuccess);
            Assert.IsTrue(complete.Execute(SabotageType.BlockEntrance).IsSuccess); // 50% -> 30%
            CollectionAssert.Contains(audioSpy.PlayedCues, SoundCueId.SabotageGlue);
            CollectionAssert.DoesNotContain(audioSpy.PlayedCues, SoundCueId.SabotageSuccess);
            var stackedEnd = turn.ResolveEndOfDay(coreServiceRevenue: 537.00m, targetGrossRevenue: 537.00m); // 30% -> 25%
            Assert.AreEqual(25f, stackedEnd.Value.VitalityAfter, 0.01f);

            // 0% Bankrupt is terminal and never recovers
            var bankruptRival = new RivalShop(initialVitality: 0f);
            var bankruptTurn = new ProcessOvernightRivalTurnUseCase(new TestRivalRepo(bankruptRival), rng, new TestEventBus());
            var bankruptRes = bankruptTurn.ResolveEndOfDay(coreServiceRevenue: 0m, targetGrossRevenue: 290.25m);
            Assert.IsTrue(bankruptRes.Value.Skipped);
            Assert.AreEqual(0f, bankruptRival.Vitality);
            Assert.AreEqual(RivalVitalityState.Bankrupt, bankruptRival.State);

            // SwapDisplayLenses completion plays SabotageLabelSwap
            var swapRival = new RivalShop(initialVitality: 80f);
            var swapWallet = new Wallet(500.00m);
            var swapRep = new ReputationEngine(3000); // Level 5
            var swapRivalRepo = new TestRivalRepo(swapRival);
            var swapAudioSpy = new TestAudioSpy();
            var swapAuth = new AuthorizeNightSabotageUseCase(swapRivalRepo, new TestRepRepo(swapRep));
            var swapComplete = new CompleteNightSabotageUseCase(swapRivalRepo, new TestWalletRepo(swapWallet), audioPort: swapAudioSpy);
            Assert.IsTrue(swapAuth.Execute(SabotageType.SwapDisplayLenses).IsSuccess);
            Assert.IsTrue(swapComplete.Execute(SabotageType.SwapDisplayLenses).IsSuccess);
            CollectionAssert.Contains(swapAudioSpy.PlayedCues, SoundCueId.SabotageLabelSwap);
            CollectionAssert.DoesNotContain(swapAudioSpy.PlayedCues, SoundCueId.SabotageSuccess);
        }

        [Test]
        public void Given_RivalAt0VitalityAndRep6_When_BuyoutPurchased_Then_SetsBuyoutCompleteAndDisablesRival()
        {
            var rival = new RivalShop(initialVitality: 20f);
            rival.Attacks.ApplyGraffiti(3);
            rival.Attacks.DeployPromoter();

            var wallet = new Wallet(12000.00m);
            var rep = new ReputationEngine(3000); // Level 5

            var rivalRepo = new TestRivalRepo(rival);
            var walletRepo = new TestWalletRepo(wallet);
            var repRepo = new TestRepRepo(rep);
            var buyoutAudioSpy = new TestAudioSpy();
            var buyoutUseCase = new PurchaseBuyoutDeedUseCase(rivalRepo, walletRepo, repRepo, new TestEventBus(), buyoutAudioSpy);

            // Fails while Rep < 6
            Assert.IsTrue(buyoutUseCase.Execute().IsFailure);

            // Reach Rep 6, still fails while Vitality > 0%
            rep.AddXP(2000, "Reach Rep 6", DayPhase.Night);
            Assert.AreEqual(6, rep.CurrentLevel);
            Assert.IsTrue(buyoutUseCase.Execute().IsFailure);

            // Drop Vitality to 0%
            rival.ApplyVitalityDamage(20f, "Organic pressure");
            Assert.AreEqual(RivalVitalityState.Bankrupt, rival.State);

            // Insufficient cash fails cleanly
            var poorBuyout = new PurchaseBuyoutDeedUseCase(rivalRepo, new TestWalletRepo(new Wallet(9999.00m)), repRepo);
            Assert.IsTrue(poorBuyout.Execute().IsFailure);
            Assert.IsFalse(rival.BuyoutComplete);

            // Valid Buyout at Rep 6 + 0% Vitality + $10,000
            var success = buyoutUseCase.Execute();
            Assert.IsTrue(success.IsSuccess);
            Assert.IsTrue(rival.BuyoutComplete);
            Assert.IsTrue(rival.IsAcquired);
            Assert.AreEqual(2000.00m, wallet.Balance);
            Assert.IsFalse(rival.Attacks.HasGraffiti);
            Assert.IsFalse(rival.Attacks.HasSidewalkPromoter);
            CollectionAssert.Contains(buyoutAudioSpy.PlayedCues, SoundCueId.LevelUp);
            CollectionAssert.DoesNotContain(buyoutAudioSpy.PlayedCues, SoundCueId.SabotageSuccess);

            // All rival mechanics permanently disabled after BuyoutComplete
            var auth = new AuthorizeNightSabotageUseCase(rivalRepo, repRepo);
            Assert.IsTrue(auth.Execute(SabotageType.SprayPaintFacade).IsFailure);
            Assert.IsTrue(rival.ApplyVitalityDamage(10f, "Post-buyout").IsFailure);
            var rng = new ScriptedRandomProvider(doubles: new[] { 0.0, 0.0 });
            var turn = new ProcessOvernightRivalTurnUseCase(rivalRepo, rng, new TestEventBus());
            var postBuyoutTurn = turn.Execute(coreServiceRevenue: 0m, targetGrossRevenue: 1905.00m, nextMorningDay: 10);
            Assert.IsTrue(postBuyoutTurn.IsSuccess);
            Assert.IsFalse(postBuyoutTurn.Value.GraffitiSpawned);
            Assert.IsFalse(postBuyoutTurn.Value.PromoterSpawned);
            Assert.AreEqual(0f, rival.Vitality);
        }

        private sealed class TestRivalRepo : IRivalShopRepository
        {
            private RivalShop _rival;
            public TestRivalRepo(RivalShop rival) => _rival = rival;
            public RivalShop GetRivalShop() => _rival;
            public void SaveRivalShop(RivalShop rivalShop) => _rival = rivalShop;
        }

        private sealed class TestWalletRepo : IWalletRepository
        {
            private Wallet _wallet;
            public TestWalletRepo(Wallet wallet) => _wallet = wallet;
            public Wallet GetWallet() => _wallet;
            public void SaveWallet(Wallet wallet) => _wallet = wallet;
        }

        private sealed class TestRepRepo : IReputationRepository
        {
            private ReputationEngine _rep;
            public TestRepRepo(ReputationEngine rep) => _rep = rep;
            public ReputationEngine GetReputationEngine() => _rep;
            public void SaveReputationEngine(ReputationEngine reputationEngine) => _rep = reputationEngine;
        }

        private sealed class TestEventBus : IDomainEventBus
        {
            public readonly List<IDomainEvent> Published = new List<IDomainEvent>();
            public void Publish<TEvent>(TEvent domainEvent) where TEvent : IDomainEvent => Published.Add(domainEvent);
        }

        private sealed class TestAudioSpy : IAudioPort
        {
            public readonly List<SoundCueId> PlayedCues = new List<SoundCueId>();
            public void PlayCue(SoundCueId cueId, float volume = 1f) => PlayedCues.Add(cueId);
            public void StopCue(SoundCueId cueId) { }
        }

        private sealed class ScriptedRandomProvider : IRandomProvider
        {
            private readonly Queue<double> _doubles;
            private readonly Queue<int> _ints;

            public ScriptedRandomProvider(IEnumerable<double> doubles = null, IEnumerable<int> ints = null)
            {
                _doubles = doubles != null ? new Queue<double>(doubles) : new Queue<double>();
                _ints = ints != null ? new Queue<int>(ints) : new Queue<int>();
            }

            public int Next(int minInclusive, int maxExclusive)
            {
                if (_ints.Count > 0)
                {
                    int val = _ints.Dequeue();
                    return Math.Max(minInclusive, Math.Min(maxExclusive - 1, val));
                }
                return minInclusive;
            }

            public double NextDouble()
            {
                return _doubles.Count > 0 ? _doubles.Dequeue() : 0.99;
            }

            public float Range(float minInclusive, float maxInclusive)
            {
                double t = NextDouble();
                return (float)(minInclusive + (maxInclusive - minInclusive) * t);
            }
        }
    }
}
