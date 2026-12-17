using System.Collections.Generic;
using NUnit.Framework;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Stations.Repair;

namespace OpticalShop.Tests.Economy
{
    public class WalletAndPricingDomainTests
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
        public void Given_NewWallet_When_Initialized_Then_BalanceIs250AndDebtIsZero()
        {
            var wallet = new Wallet();
            Assert.AreEqual(250.00m, wallet.Balance, "Wallet starting balance must be $250.00 per GDD §3 & §20.1.");
            Assert.AreEqual(0.00m, wallet.OutstandingCreditDebt, "Initial OutstandingCreditDebt must be $0.00.");
            Assert.IsFalse(wallet.IsBankrupt, "New wallet should not be bankrupt.");
        }

        [Test]
        public void Given_Wallet_When_CreditedAndDebited_Then_UpdatesBalanceAndEnforcesZeroFloor()
        {
            var wallet = new Wallet(100.00m);
            var creditRes = wallet.Credit(50.00m, TransactionType.SaleFrame, "Plastic Frame sale");
            Assert.IsTrue(creditRes.IsSuccess, "Credit should succeed.");
            Assert.AreEqual(150.00m, wallet.Balance);

            var failDebit = wallet.Debit(160.00m, TransactionType.StockProcurement, "Overdraft order");
            Assert.IsTrue(failDebit.IsFailure, "Debit exceeding balance must fail without negative balance.");
            Assert.AreEqual(150.00m, wallet.Balance);

            var exactDebit = wallet.Debit(150.00m, TransactionType.StockProcurement, "Exact order");
            Assert.IsTrue(exactDebit.IsSuccess);
            Assert.AreEqual(0.00m, wallet.Balance);
            Assert.IsTrue(wallet.IsBankrupt);
        }

        [Test]
        public void Given_PartialCash_When_EmergencyT1StockBoughtOnCredit_Then_CashUsedFirstAndShortfallMarkedUp1_2x()
        {
            // Partial cash: $40.00 cash on hand, $100.00 Tier 1 Plastic Frame order -> $40 cash used, $60 shortfall * 1.2 = $72.00 debt
            var wallet = new Wallet(40.00m);
            var res = wallet.ProcureEmergencyOnCredit("frame_plastic_square", 100.00m, "Emergency plastic frames");
            Assert.IsTrue(res.IsSuccess, "Emergency T1 credit procurement should succeed with partial cash.");
            Assert.AreEqual(0.00m, wallet.Balance, "Available cash must be applied at face value down to $0.00.");
            Assert.AreEqual(72.00m, wallet.OutstandingCreditDebt, "Only the $60.00 shortfall should be marked up 1.2x ($72.00).");

            // Zero cash: $45.00 Tier 1 Plastic Round Frame -> full $45 shortfall * 1.2 = $54.00 added debt
            var resSecond = wallet.ProcureEmergencyOnCredit("frame_plastic_round", 45.00m, "Emergency round frames");
            Assert.IsTrue(resSecond.IsSuccess);
            Assert.AreEqual(0.00m, wallet.Balance);
            Assert.AreEqual(126.00m, wallet.OutstandingCreditDebt);

            // Sufficient cash for Tier 1 Clear Lens ($30.00 out of $50.00) -> $20.00 cash left, $0 debt added
            var cashWallet = new Wallet(50.00m);
            var resCash = cashWallet.ProcureEmergencyOnCredit("lens_clear", 30.00m, "Clear lenses");
            Assert.IsTrue(resCash.IsSuccess);
            Assert.AreEqual(20.00m, cashWallet.Balance);
            Assert.AreEqual(0.00m, cashWallet.OutstandingCreditDebt);
        }

        [Test]
        public void Given_NonT1Item_When_EmergencyCreditAttempted_Then_Fails()
        {
            var wallet = new Wallet(10.00m);
            string[] ineligibleIds =
            {
                "frame_metal_square",    // T2 Frame
                "frame_acetate_square",  // T3 Frame
                "lens_bluecut",          // T2 Lens
                "lens_photochromic",     // T3 Lens
                "acc_microfiber",        // T1 Accessory (not Frame/Lens)
                "testina_steel",         // T1 Cutter head (not Frame/Lens)
                "unknown_sku"            // Unknown ID
            };

            foreach (string itemId in ineligibleIds)
            {
                var res = wallet.ProcureEmergencyOnCredit(itemId, 20.00m, "Ineligible item");
                Assert.IsTrue(res.IsFailure, $"Emergency credit must fail for ineligible item '{itemId}'.");
            }

            Assert.AreEqual(10.00m, wallet.Balance, "Wallet balance must remain unchanged after failed emergency credit.");
            Assert.AreEqual(0.00m, wallet.OutstandingCreditDebt, "Debt must remain unchanged after failed emergency credit.");
            Assert.AreEqual(0, wallet.History.Count, "No transactions should be logged for rejected emergency credit.");
        }

        [Test]
        public void Given_OutstandingCreditDebt_When_Repaid_Then_DeductsCashAndReducesDebt()
        {
            var wallet = new Wallet(10.00m);
            Assert.IsTrue(wallet.ProcureEmergencyOnCredit("lens_clear", 60.00m, "Emergency lenses").IsSuccess);
            Assert.AreEqual(0.00m, wallet.Balance);
            Assert.AreEqual(60.00m, wallet.OutstandingCreditDebt); // $50 shortfall * 1.2 = $60

            // Invalid repayments fail safely
            Assert.IsTrue(wallet.RepayCreditDebt(0m).IsFailure);
            Assert.IsTrue(wallet.RepayCreditDebt(-5m).IsFailure);
            Assert.IsTrue(wallet.RepayCreditDebt(10m).IsFailure, "Cannot repay when cash is insufficient.");

            // Earn cash and repay partially, then in full (no interest)
            wallet.Credit(100.00m, TransactionType.SaleFrame, "Sales");
            Assert.IsTrue(wallet.RepayCreditDebt(70.00m).IsFailure, "Cannot repay more than outstanding debt.");

            Assert.IsTrue(wallet.RepayCreditDebt(25.00m).IsSuccess);
            Assert.AreEqual(75.00m, wallet.Balance);
            Assert.AreEqual(35.00m, wallet.OutstandingCreditDebt);

            Assert.IsTrue(wallet.RepayCreditDebt(35.00m).IsSuccess);
            Assert.AreEqual(40.00m, wallet.Balance);
            Assert.AreEqual(0.00m, wallet.OutstandingCreditDebt);

            Assert.IsTrue(wallet.RepayCreditDebt(1.00m).IsFailure, "Cannot repay when debt is $0.00.");
        }

        [Test]
        public void Given_ReputationEngine_When_LevelTableInspected_Then_MatchesGddSections11And13()
        {
            Assert.AreEqual(6, ReputationEngine.Levels.Count);
            int[] expectedXp = { 0, 300, 800, 1600, 3000, 5000 };
            int[] expectedTraffic = { 5, 7, 9, 11, 13, 16 };

            for (int i = 0; i < ReputationEngine.Levels.Count; i++)
            {
                Assert.AreEqual(i + 1, ReputationEngine.Levels[i].Level);
                Assert.AreEqual(expectedXp[i], ReputationEngine.Levels[i].XPRequired);
                Assert.AreEqual(expectedTraffic[i], ReputationEngine.Levels[i].TargetDailyTraffic);
            }

            var rep = new ReputationEngine(0);
            Assert.AreEqual(1, rep.CurrentLevel);

            rep.AddXP(300, "Level 2");
            Assert.AreEqual(2, rep.CurrentLevel);
            rep.AddXP(500, "Level 3");
            Assert.AreEqual(3, rep.CurrentLevel);
            rep.AddXP(800, "Level 4");
            Assert.AreEqual(4, rep.CurrentLevel);
            rep.AddXP(1400, "Level 5");
            Assert.AreEqual(5, rep.CurrentLevel);
            rep.AddXP(2000, "Level 6 MAX");
            Assert.AreEqual(6, rep.CurrentLevel);
        }

        [Test]
        public void Given_NegativeXp_When_Applied_Then_FloorsAtCurrentLevelThresholdWithoutDeLeveling()
        {
            var rep = new ReputationEngine(350); // Level 2 (min XP 300)
            Assert.AreEqual(2, rep.CurrentLevel);

            // Massive penalty floors at 300 XP without dropping to Level 1
            rep.AddXP(-500, "Severe penalty", DayPhase.Open);
            Assert.AreEqual(2, rep.CurrentLevel, "Reputation level must never decrease.");
            Assert.AreEqual(300, rep.CurrentXP, "Negative XP must floor at current level threshold (300).");

            // Verify GDD §3 XP ledger entries
            var ledgerRep = new ReputationEngine(200);
            ledgerRep.RecordSuccessfulSale(isSuperDeal: true, isPerfectFit: true, hadGraffitiActive: false); // +10 +5 +15 = +30 -> 230
            Assert.AreEqual(230, ledgerRep.CurrentXP);

            ledgerRep.RecordRepairJob(RepairTaskType.LooseScrew, success: true, isFirstAttemptPerfect: false); // +5 -> 235
            Assert.AreEqual(235, ledgerRep.CurrentXP);

            ledgerRep.RecordRepairJob(RepairTaskType.BentFrame, success: true, isFirstAttemptPerfect: true); // +5 +5 = +10 -> 245
            Assert.AreEqual(245, ledgerRep.CurrentXP);

            ledgerRep.RecordRepairJob(RepairTaskType.BrokenArm, success: true, isFirstAttemptPerfect: true); // +8 +5 = +13 -> 258
            Assert.AreEqual(258, ledgerRep.CurrentXP);

            ledgerRep.RecordRepairJob(RepairTaskType.BrokenArm, success: false); // -5 -> 253
            Assert.AreEqual(253, ledgerRep.CurrentXP);

            ledgerRep.RecordPriceRejection(); // -5 -> 248
            Assert.AreEqual(248, ledgerRep.CurrentXP);

            ledgerRep.RecordOutOfStock(); // 0 -> 248
            Assert.AreEqual(248, ledgerRep.CurrentXP);

            ledgerRep.RecordGraffitiCheckoutPenalty(); // -5 -> 243
            Assert.AreEqual(243, ledgerRep.CurrentXP);

            ledgerRep.RecordAngryWalkout(); // -15 -> 228
            Assert.AreEqual(228, ledgerRep.CurrentXP);

            ledgerRep.RecordPatrolBrokePenalty(); // -25 -> 203
            Assert.AreEqual(203, ledgerRep.CurrentXP);
        }

        [Test]
        public void Given_OpenShopPhase_When_XpCrossesNextThreshold_Then_LevelUpDefersUntilNightStart()
        {
            var rep = new ReputationEngine(280);
            Assert.AreEqual(1, rep.CurrentLevel);

            // Crossing 300 XP during Open phase defers level-up until Night start
            rep.AddXP(70, "Open phase sales", DayPhase.Open);
            Assert.AreEqual(350, rep.CurrentXP);
            Assert.AreEqual(1, rep.CurrentLevel, "CurrentLevel must remain snapshotted during DayPhase.Open.");
            Assert.AreEqual(2, rep.PendingLevel, "PendingLevel should track earned Level 2.");
            Assert.IsTrue(rep.HasPendingLevelUp);
            Assert.AreEqual(1.0f, rep.NormalizedLevelProgress, 0.0001f, "HUD progress bar stays full until Night start.");

            // Applying at Night start advances level
            bool applied = rep.ApplyDeferredLevelUp();
            Assert.IsTrue(applied, "ApplyDeferredLevelUp should return true when a level-up was pending.");
            Assert.AreEqual(2, rep.CurrentLevel);
            Assert.AreEqual(2, rep.PendingLevel);
            Assert.IsFalse(rep.HasPendingLevelUp);

            Assert.IsFalse(rep.ApplyDeferredLevelUp(), "Second ApplyDeferredLevelUp call should return false.");
        }

        [Test]
        public void Given_PriceAtExact90Percent_When_Evaluated_Then_ClassifiedAsSuperDeal()
        {
            // Clear lens: Psug = $30.00, 0.90 * 30 = $27.00
            var exactLensDeal = new ProductPrice("lens_clear", 10.00m, 30.00m, 27.00m);
            Assert.AreEqual(PriceSensitivityCategory.SuperDeal, exactLensDeal.EvaluateSensitivity(50.00m));
            Assert.AreEqual(PriceSensitivityCategory.SuperDeal, exactLensDeal.EvaluateMarketSensitivity());

            // Acetate frame: Psug = $160.00, 0.90 * 160 = $144.00
            var exactFrameDeal = new ProductPrice("frame_acetate_square", 60.00m, 160.00m, 144.00m);
            Assert.AreEqual(PriceSensitivityCategory.SuperDeal, exactFrameDeal.EvaluateSensitivity(200.00m));
            Assert.AreEqual(PriceSensitivityCategory.SuperDeal, exactFrameDeal.EvaluateMarketSensitivity());

            // $28.00 > $27.00 -> FairPrice
            var fairLens = new ProductPrice("lens_clear", 10.00m, 30.00m, 28.00m);
            Assert.AreEqual(PriceSensitivityCategory.FairPrice, fairLens.EvaluateSensitivity(50.00m));
            Assert.AreEqual(PriceSensitivityCategory.FairPrice, fairLens.EvaluateMarketSensitivity());
        }

        [Test]
        public void Given_PricingMatrix_When_NonIntegerOrAccessoryPriceSet_Then_EnforcesWholeDollarAndFixedImpulse()
        {
            var pricing = new PricingMatrix();
            Assert.AreEqual(45.00m, pricing.GetPrice("frame_plastic_square"));
            Assert.AreEqual(8.00m, pricing.GetPrice("acc_microfiber"));

            // Fractional dollar price rejected for frames/lenses
            Assert.IsTrue(pricing.SetPrice("frame_plastic_square", 45.50m).IsFailure);
            Assert.IsTrue(pricing.SetPrice("lens_clear", 27.25m).IsFailure);
            Assert.AreEqual(45.00m, pricing.GetPrice("frame_plastic_square"));

            // Whole-dollar step succeeds
            Assert.IsTrue(pricing.SetPrice("frame_plastic_square", 44.00m).IsSuccess);
            Assert.AreEqual(44.00m, pricing.GetPrice("frame_plastic_square"));

            // Impulse accessories fixed at Psug
            Assert.IsTrue(pricing.SetPrice("acc_microfiber", 9.00m).IsFailure);
            Assert.IsTrue(pricing.SetPrice("acc_microfiber", 8.00m).IsSuccess);
            Assert.AreEqual(8.00m, pricing.GetPrice("acc_microfiber"));
        }

        [Test]
        public void Given_PricingMatrixPresets_When_Applied_Then_FloorRoundsSuperDealAndPlus15Margin()
        {
            var pricing = new PricingMatrix();

            // Accessories reject presets
            Assert.IsTrue(pricing.ApplyPreset("acc_microfiber", PricePreset.SuperDealMinus10).IsFailure);

            // -10% Super Deal floors to integer dollar <= 0.90 * Psug
            pricing.ApplyPresetToAllOpticalSkus(PricePreset.SuperDealMinus10);
            Assert.AreEqual(40.00m, pricing.GetPrice("frame_plastic_square"));  // floor(40.50)
            Assert.AreEqual(76.00m, pricing.GetPrice("frame_metal_square"));    // floor(76.50)
            Assert.AreEqual(144.00m, pricing.GetPrice("frame_acetate_square")); // floor(144.00)
            Assert.AreEqual(27.00m, pricing.GetPrice("lens_clear"));            // floor(27.00)
            Assert.AreEqual(49.00m, pricing.GetPrice("lens_bluecut"));          // floor(49.50)
            Assert.AreEqual(85.00m, pricing.GetPrice("lens_photochromic"));     // floor(85.50)
            Assert.AreEqual(8.00m, pricing.GetPrice("acc_microfiber"));

            // +15% Margin floors per SKU so any frame + lens combination stays <= 1.15 * combined Psug
            pricing.ApplyPresetToAllOpticalSkus(PricePreset.MarginPlus15);
            Assert.AreEqual(51.00m, pricing.GetPrice("frame_plastic_square"));  // floor(51.75)
            Assert.AreEqual(97.00m, pricing.GetPrice("frame_metal_square"));    // floor(97.75)
            Assert.AreEqual(184.00m, pricing.GetPrice("frame_acetate_square")); // floor(184.00)
            Assert.AreEqual(34.00m, pricing.GetPrice("lens_clear"));            // floor(34.50)
            Assert.AreEqual(63.00m, pricing.GetPrice("lens_bluecut"));          // floor(63.25)
            Assert.AreEqual(109.00m, pricing.GetPrice("lens_photochromic"));    // floor(109.25)

            var frames = new List<ProductItem>();
            var lenses = new List<ProductItem>();
            foreach (var item in CatalogRegistry.AllItems.Values)
            {
                if (item.Category == ItemCategory.Frame) frames.Add(item);
                else if (item.Category == ItemCategory.Lens) lenses.Add(item);
            }

            foreach (var frame in frames)
            {
                foreach (var lens in lenses)
                {
                    decimal combinedConfigured = pricing.GetPrice(frame.Id) + pricing.GetPrice(lens.Id);
                    decimal combinedMax = 1.15m * (frame.SuggestedRetail + lens.SuggestedRetail);
                    Assert.LessOrEqual(combinedConfigured, combinedMax,
                        $"+15% Margin preset must keep {frame.Id}+{lens.Id} <= Budget-Conscious 1.15x limit.");
                }
            }
        }
    }
}
