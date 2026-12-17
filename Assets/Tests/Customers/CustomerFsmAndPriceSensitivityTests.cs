using System;
using System.Collections.Generic;
using NUnit.Framework;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UseCases.Customers;
using OpticalShop.Application.UseCases.Economy;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;
using OpticalShop.Domain.Stations.Repair;

namespace OpticalShop.Tests.Customers
{
    public class CustomerFsmAndPriceSensitivityTests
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
        public void TestCustomerArchetypeMultipliers()
        {
            var r = CustomerArchetype.Risparmiatore;
            Assert.AreEqual(1.15m, r.BudgetMultiplierMax, "Risparmiatore budget multiplier must be 1.15x.");
            Assert.AreEqual(1.4f, r.BasePatienceDecayRate, "Risparmiatore decay must be 1.4 u/s.");

            var s = CustomerArchetype.Standard;
            Assert.AreEqual(1.35m, s.BudgetMultiplierMax, "Standard budget multiplier must be 1.35x.");
            Assert.AreEqual(2.0f, s.BasePatienceDecayRate, "Standard decay must be 2.0 u/s.");

            var p = CustomerArchetype.Professionista;
            Assert.AreEqual(1.80m, p.BudgetMultiplierMax, "Professionista budget multiplier must be 1.80x.");
            Assert.AreEqual(2.8f, p.BasePatienceDecayRate, "Professionista decay must be 2.8 u/s.");
        }

        [Test]
        public void TestCustomerPatienceDecayAndBuffs()
        {
            var customer = CustomerGenerator.GenerateCustomer(1, new DefaultRandomProvider(42));
            float initialPatience = customer.Patience.CurrentPatience;
            Assert.AreEqual(100f, initialPatience, "Initial patience must be 100.");

            // Standard standing decay
            customer.Patience.Tick(10f, hasActiveGraffiti: false, hasBoxClutterInLane: false, isPostClosingGrace: false);
            Assert.Less(customer.Patience.CurrentPatience, 100f, "Patience must decay while standing.");

            // Seated in lobby chair: decay reduced to 1.0 u/s (GDD Section 6)
            customer.Patience.SetSeated(true);
            float beforeSeated = customer.Patience.CurrentPatience;
            customer.Patience.Tick(10f, hasActiveGraffiti: false, hasBoxClutterInLane: false, isPostClosingGrace: false);
            Assert.AreEqual(10f, beforeSeated - customer.Patience.CurrentPatience, 0.1f, "Patience seated decay rate must be 1.0 u/s (10 units in 10s).");

            // WaitingForGlasses: 100% patience freeze while cutting (GDD Section 6)
            customer.TransitionTo(CustomerStateId.WaitingForGlasses);
            customer.Patience.SetFrozen(true);
            float beforeFrozen = customer.Patience.CurrentPatience;
            customer.Patience.Tick(20f, hasActiveGraffiti: false, hasBoxClutterInLane: false, isPostClosingGrace: false);
            Assert.AreEqual(beforeFrozen, customer.Patience.CurrentPatience, "Patience must freeze 100% during WaitingForGlasses.");
        }

        [Test]
        public void Given_PriceAtExact90Percent_When_CustomerEvaluatesAtDesk_Then_SuperDealAdds15PatienceUnitsCappedAt100()
        {
            // Acetate frame ($160) + Clear lens ($30) = $190.00 Psug; exact 90% = $171.00 ($144 + $27)
            var request = new CustomerOrderRequest(CustomerRequestType.PrescriptionGlasses, "frame_acetate_square", "lens_clear");
            var customer = new Customer(Guid.NewGuid(), CustomerArchetype.Standard, request);
            customer.Patience.SubtractPatience(20f); // 80f remaining

            var sensitivity = customer.EvaluatePriceAtDesk(framePrice: 144.00m, lensPrice: 27.00m, accessoryPrice: 0m);
            Assert.AreEqual(PriceSensitivityCategory.SuperDeal, sensitivity, "P == 0.90 * Psug must classify as SuperDeal.");
            Assert.AreEqual(95f, customer.Patience.CurrentPatience, 0.01f, "SuperDeal must restore +15 patience units.");
            Assert.IsTrue(customer.IsTipEligible);
            Assert.IsTrue(customer.IsImpulseEligible);

            // Capped at 100
            var cappedCustomer = new Customer(Guid.NewGuid(), CustomerArchetype.Standard, request);
            cappedCustomer.Patience.SubtractPatience(8f); // 92f remaining
            cappedCustomer.EvaluatePriceAtDesk(framePrice: 144.00m, lensPrice: 27.00m, accessoryPrice: 0m);
            Assert.AreEqual(100f, cappedCustomer.Patience.CurrentPatience, 0.01f, "SuperDeal patience boost must cap at 100.");
        }

        [Test]
        public void Given_AcceptedMarkup_When_Evaluated_Then_AppliesMinus15PatienceUnitsAndZeroTip()
        {
            // Plastic frame ($45) + Clear lens ($30) = $75.00 Psug; Standard BudgetMax = $101.25
            var request = new CustomerOrderRequest(CustomerRequestType.PrescriptionGlasses, "frame_plastic_square", "lens_clear");
            var customer = new Customer(Guid.NewGuid(), CustomerArchetype.Standard, request);
            customer.Patience.SubtractPatience(20f); // Start at 80f so -15 units (65f) is distinct from -15% (68f)

            var sensitivity = customer.EvaluatePriceAtDesk(framePrice: 55.00m, lensPrice: 30.00m, accessoryPrice: 0m);
            Assert.AreEqual(PriceSensitivityCategory.AcceptedMarkup, sensitivity);
            Assert.AreEqual(65f, customer.Patience.CurrentPatience, 0.01f, "AcceptedMarkup must subtract 15 patience units (not 15%).");
            Assert.IsFalse(customer.IsTipEligible, "AcceptedMarkup must disable cash tips.");
            Assert.IsFalse(customer.IsImpulseEligible, "AcceptedMarkup must set impulse purchase chance to 0%.");
            Assert.AreEqual(0m, customer.CalculateOpticalPerfectFitTip(85.00m, isPerfectFit: true));
            Assert.AreEqual(0f, customer.GetImpulsePurchaseChance(isPerfectFit: true));

            // Floored at 0 when starting below 15 units
            var lowPatienceCustomer = new Customer(Guid.NewGuid(), CustomerArchetype.Standard, request);
            lowPatienceCustomer.Patience.SubtractPatience(90f); // 10f remaining
            lowPatienceCustomer.EvaluatePriceAtDesk(framePrice: 55.00m, lensPrice: 30.00m, accessoryPrice: 0m);
            Assert.AreEqual(0f, lowPatienceCustomer.Patience.CurrentPatience, 0.01f, "AcceptedMarkup penalty must floor at 0.");

            // Checkout with AcceptedMarkup + PerfectFit disables tip ($0) while still awarding +15 XP Perfect Fit bonus
            var walletRepo = new TestWalletRepo(new Wallet());
            var repRepo = new TestRepRepo(new ReputationEngine(0));
            var saleUseCase = new ProcessSaleTransactionUseCase(walletRepo, repRepo, eventBus: null);
            var saleResult = saleUseCase.Execute(new ProcessSaleTransactionRequest
            {
                SaleAmount = 85.00m,
                TipAmount = 42.50m,
                TransactionType = TransactionType.SaleFrame,
                ItemDescription = "Optical order with markup",
                IsSuperDeal = false,
                IsPerfectFit = true,
                IsAcceptedMarkup = true,
                HasActiveGraffiti = false,
                CurrentPhase = DayPhase.Night
            });

            Assert.IsTrue(saleResult.IsSuccess);
            Assert.AreEqual(85.00m, saleResult.Value.TotalCollected, "AcceptedMarkup must zero out cash tip even if PerfectFit.");
            Assert.AreEqual(25, saleResult.Value.CurrentXP, "AcceptedMarkup must still award +10 sale +15 Perfect Fit XP.");
        }

        [Test]
        public void Given_OrderPlusImpulse_When_BudgetMaxEvaluated_Then_ImpulseExcluded()
        {
            // Plastic frame ($45) + Clear lens ($30) = $75.00 Psug; Risparmiatore BudgetMax = 75 * 1.15 = $86.25.
            // With Hard Shell Case ($15) included, Psug would be $90 and BudgetMax would be $103.50.
            // Offering $50 + $37 = $87.00 exceeds $86.25 (OverBudget), whereas $87 + $15 = $102.00 would falsely pass $103.50.
            var request = new CustomerOrderRequest(CustomerRequestType.PrescriptionGlasses, "frame_plastic_square", "lens_clear", "acc_case");
            var customerOver = new Customer(Guid.NewGuid(), CustomerArchetype.Risparmiatore, request);

            var overResult = customerOver.EvaluatePriceAtDesk(framePrice: 50.00m, lensPrice: 37.00m, accessoryPrice: 15.00m);
            Assert.AreEqual(75.00m * 1.15m, customerOver.CustomerBudgetMax, "BudgetMax must exclude impulse accessory Psug.");
            Assert.AreEqual(87.00m, customerOver.QuotedPriceTotal, "QuotedPriceTotal must exclude impulse accessory price.");
            Assert.AreEqual(PriceSensitivityCategory.OverBudget, overResult);
            Assert.AreEqual(CustomerStateId.ExitAngry, customerOver.CurrentState);

            // At FairPrice ($45 + $30 = $75) plus $15 impulse accessory, gate must stay FairPrice (not AcceptedMarkup)
            var customerFair = new Customer(Guid.NewGuid(), CustomerArchetype.Risparmiatore, request);
            var fairResult = customerFair.EvaluatePriceAtDesk(framePrice: 45.00m, lensPrice: 30.00m, accessoryPrice: 15.00m);
            Assert.AreEqual(PriceSensitivityCategory.FairPrice, fairResult);
            Assert.IsTrue(customerFair.IsTipEligible);
            Assert.IsTrue(customerFair.IsImpulseEligible);
        }

        [Test]
        public void Given_OverBudgetPrice_When_EvaluatedAtDesk_Then_TransitionsToExitAngry()
        {
            var request = new CustomerOrderRequest(CustomerRequestType.PrescriptionGlasses, "frame_plastic_square", "lens_clear");
            var customer = new Customer(Guid.NewGuid(), CustomerArchetype.Standard, request);
            var customerRepo = new TestCustomerRepo(customer);
            var pricing = new PricingMatrix();
            pricing.SetPrice("frame_plastic_square", 80.00m);
            pricing.SetPrice("lens_clear", 40.00m);
            var pricingRepo = new TestPricingRepo(pricing);
            var repRepo = new TestRepRepo(new ReputationEngine(50));

            var useCase = new EvaluateCustomerPriceUseCase(customerRepo, pricingRepo, repRepo, eventBus: null);
            var result = useCase.Execute(customer.Id);

            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(PriceSensitivityCategory.OverBudget, result.Value);
            Assert.AreEqual(CustomerStateId.ExitAngry, customer.CurrentState);
            Assert.AreEqual(45, repRepo.GetReputationEngine().CurrentXP, "OverBudget rejection must apply -5 XP penalty.");
        }

        [Test]
        public void Given_ZeroInStockLenses_When_CustomerEntersFrontDesk_Then_ExitsNeutralWithZeroXp()
        {
            var customer = CustomerGenerator.GenerateOpticalCustomer(
                snapshottedRepLevel: 3,
                randomProvider: new DefaultRandomProvider(101),
                deferOrderUntilFrontDesk: true);

            Assert.IsTrue(customer.OrderRequest.RequiresEyeExam, "Every optical customer must require SnellenExam.");
            Assert.IsFalse(customer.OrderRequest.HasGeneratedOpticalOrder);

            var customerRepo = new TestCustomerRepo(customer);
            var repRepo = new TestRepRepo(new ReputationEngine(50));
            var catalog = InMemoryCatalogProvider.CreateDefault();
            var transitionUseCase = new TransitionCustomerStateUseCase(customerRepo, eventBus: null, repRepo, catalog);

            // Frames in stock, zero lenses in stock
            var stockWithZeroLenses = new Dictionary<string, int>
            {
                { "frame_plastic_square", 3 },
                { "frame_metal_square", 2 }
            };

            var res = transitionUseCase.ExecuteEnterFrontDesk(
                customer.Id,
                snapshottedRepLevel: 3,
                randomProvider: new DefaultRandomProvider(202),
                onHandStock: stockWithZeroLenses);

            Assert.IsTrue(res.IsSuccess);
            Assert.IsFalse(res.Value, "Order generation must fail cleanly when zero unlocked lenses are in stock.");
            Assert.AreEqual(CustomerStateId.ExitNeutral, customer.CurrentState);
            Assert.IsTrue(customer.IsFinished);
            Assert.AreEqual(50, repRepo.GetReputationEngine().CurrentXP, "ExitNeutral out-of-stock must apply 0 XP penalty.");

            // Also verify zero in-stock frames produces ExitNeutral with 0 XP
            var customerNoFrames = CustomerGenerator.GenerateOpticalCustomer(
                snapshottedRepLevel: 1,
                randomProvider: new DefaultRandomProvider(102),
                deferOrderUntilFrontDesk: true);
            var noFrameRepo = new TestCustomerRepo(customerNoFrames);
            var noFrameUseCase = new TransitionCustomerStateUseCase(noFrameRepo, eventBus: null, repRepo, catalog);
            var stockWithZeroFrames = new Dictionary<string, int> { { "lens_clear", 4 } };

            var noFrameRes = noFrameUseCase.ExecuteEnterFrontDesk(
                customerNoFrames.Id,
                snapshottedRepLevel: 1,
                randomProvider: new DefaultRandomProvider(203),
                onHandStock: stockWithZeroFrames);

            Assert.IsTrue(noFrameRes.IsSuccess);
            Assert.IsFalse(noFrameRes.Value);
            Assert.AreEqual(CustomerStateId.ExitNeutral, customerNoFrames.CurrentState);
            Assert.AreEqual(50, repRepo.GetReputationEngine().CurrentXP);
        }

        [Test]
        public void Given_GraffitiAndGraceActive_When_WaitingForGlassesAndCutterActive_Then_FreezeOverridesToZero()
        {
            var opticalRequest = new CustomerOrderRequest(CustomerRequestType.PrescriptionGlasses, "frame_plastic_square", "lens_clear");
            var waitingGlassesCustomer = new Customer(Guid.NewGuid(), CustomerArchetype.Standard, opticalRequest);
            waitingGlassesCustomer.TransitionTo(CustomerStateId.WaitingForGlasses);

            var snellenCustomer = new Customer(Guid.NewGuid(), CustomerArchetype.Standard, opticalRequest);
            snellenCustomer.TransitionTo(CustomerStateId.AtSnellenExam);

            var repairRequest = new CustomerOrderRequest(CustomerRequestType.GlassesRepair, null, null, null, 0);
            var waitingRepairCustomer = new Customer(Guid.NewGuid(), CustomerArchetype.Standard, repairRequest);
            waitingRepairCustomer.TransitionTo(CustomerStateId.WaitingForRepair);

            var repo = new TestMultiCustomerRepo(waitingGlassesCustomer, snellenCustomer, waitingRepairCustomer);
            var repRepo = new TestRepRepo(new ReputationEngine(100));
            var tickUseCase = new TickCustomerPatienceUseCase(repo, repRepo, eventBus: null);

            // While cutter is active, WaitingForGlasses freezes (0 u/s), whereas AtSnellenExam & WaitingForRepair are seated (1.0 * 1.25 * 1.20 * 2.00 = 3.0 u/s)
            tickUseCase.Execute(
                deltaTime: 10f,
                isLensCutterOperating: true,
                hasActiveGraffiti: true,
                hasBoxClutterInLane: true,
                isPostClosingGrace: true);

            Assert.AreEqual(100f, waitingGlassesCustomer.Patience.CurrentPatience, 0.001f, "Cutter interaction must freeze WaitingForGlasses patience to 0 even with graffiti/blocked/grace active.");
            Assert.AreEqual(70f, snellenCustomer.Patience.CurrentPatience, 0.001f, "AtSnellenExam must NOT freeze during cutter interaction (3.0 u/s * 10s = 30).");
            Assert.AreEqual(70f, waitingRepairCustomer.Patience.CurrentPatience, 0.001f, "WaitingForRepair must NOT freeze during cutter interaction (3.0 u/s * 10s = 30).");

            // Stopping cutter resumes normal seated decay (3.0 u/s) on WaitingForGlasses
            tickUseCase.Execute(
                deltaTime: 10f,
                isLensCutterOperating: false,
                hasActiveGraffiti: true,
                hasBoxClutterInLane: true,
                isPostClosingGrace: true);

            Assert.AreEqual(70f, waitingGlassesCustomer.Patience.CurrentPatience, 0.001f, "Exiting cutter must resume seated decay with active multipliers.");
        }

        [Test]
        public void Given_PatienceModifiers_When_TickedStandingAndSeated_Then_Applies125xGraffiti120xBlocked200xGraceAndZeroAtCheckout()
        {
            var request = new CustomerOrderRequest(CustomerRequestType.PrescriptionGlasses, "frame_plastic_square", "lens_clear");
            var customer = new Customer(Guid.NewGuid(), CustomerArchetype.Standard, request);
            customer.TransitionTo(CustomerStateId.LobbyQueuing);

            // Graffiti only while standing (2.0 * 1.25 = 2.5 u/s -> 10s = 25 units)
            customer.TickPatience(10f, isLensCutterOperating: false, hasGraffiti: true, hasBlockedLanes: false, isClosingGrace: false);
            Assert.AreEqual(75f, customer.Patience.CurrentPatience, 0.001f, "Graffiti multiplier must be 1.25x (not 1.5x).");

            // Standing multiplicative stack (2.0 * 1.25 * 1.20 * 2.00 = 6.0 u/s -> 5s = 30 units)
            customer.TickPatience(5f, isLensCutterOperating: false, hasGraffiti: true, hasBlockedLanes: true, isClosingGrace: true);
            Assert.AreEqual(45f, customer.Patience.CurrentPatience, 0.001f);

            // Seated multiplicative stack (1.0 * 1.25 * 1.20 * 2.00 = 3.0 u/s -> 5s = 15 units)
            customer.TransitionTo(CustomerStateId.AtSnellenExam);
            customer.TickPatience(5f, isLensCutterOperating: false, hasGraffiti: true, hasBlockedLanes: true, isClosingGrace: true);
            Assert.AreEqual(30f, customer.Patience.CurrentPatience, 0.001f);

            // CheckoutCashRegister has 0 decay
            customer.TransitionTo(CustomerStateId.AtCheckoutRegister);
            customer.TickPatience(60f, isLensCutterOperating: false, hasGraffiti: true, hasBlockedLanes: true, isClosingGrace: true);
            Assert.AreEqual(30f, customer.Patience.CurrentPatience, 0.001f, "Patience must not decay in CheckoutCashRegisterState.");
        }

        [Test]
        public void Given_ExitStates_When_Triggered_Then_AppliesDistinctWalkoutNeutralAngryXpAndWalkoutOnceOnly()
        {
            var opticalReq = new CustomerOrderRequest(CustomerRequestType.PrescriptionGlasses, "frame_plastic_square", "lens_clear");
            var walkoutCustomer = new Customer(Guid.NewGuid(), CustomerArchetype.Professionista, opticalReq);
            walkoutCustomer.TransitionTo(CustomerStateId.LobbyQueuing);

            var closingCustomer = new Customer(Guid.NewGuid(), CustomerArchetype.Standard, opticalReq);
            closingCustomer.TransitionTo(CustomerStateId.AtFrontDesk);

            var repairReq = new CustomerOrderRequest(CustomerRequestType.GlassesRepair, null, null, null, (int)RepairTaskType.LooseScrew);
            var failedRepairCustomer = new Customer(Guid.NewGuid(), CustomerArchetype.Standard, repairReq);
            failedRepairCustomer.TransitionTo(CustomerStateId.WaitingForRepair);

            var repo = new TestMultiCustomerRepo(walkoutCustomer, closingCustomer, failedRepairCustomer);
            var repRepo = new TestRepRepo(new ReputationEngine(100));
            var tickUseCase = new TickCustomerPatienceUseCase(repo, repRepo, eventBus: null);
            var transitionUseCase = new TransitionCustomerStateUseCase(repo, eventBus: null, repRepo);

            // Deplete walkoutCustomer patience -> ExitWalkout (-15 XP once)
            tickUseCase.Execute(deltaTime: 40f, isLensCutterOperating: false, hasActiveGraffiti: false, hasBoxClutterInLane: false, isPostClosingGrace: false);
            Assert.AreEqual(CustomerStateId.ExitWalkout, walkoutCustomer.CurrentState);
            Assert.AreEqual(85, repRepo.GetReputationEngine().CurrentXP);
            Assert.IsFalse(walkoutCustomer.TryMarkWalkoutPenaltyApplied(), "Walkout XP penalty must only apply once.");

            // Forced closing at 540s walks out remaining unfinished customers (-15 XP each, once)
            int forcedCount = tickUseCase.ForceClosingWalkouts(DayPhase.Open);
            Assert.AreEqual(2, forcedCount);
            Assert.AreEqual(CustomerStateId.ExitWalkout, closingCustomer.CurrentState);
            Assert.AreEqual(CustomerStateId.ExitWalkout, failedRepairCustomer.CurrentState);
            Assert.AreEqual(55, repRepo.GetReputationEngine().CurrentXP);

            // Re-running ForceClosingWalkouts does nothing
            Assert.AreEqual(0, tickUseCase.ForceClosingWalkouts(DayPhase.Open));
            Assert.AreEqual(55, repRepo.GetReputationEngine().CurrentXP);

            // Separate failed repair (2nd strike) -> ExitAngry (-5 XP)
            var failedRepair2 = new Customer(Guid.NewGuid(), CustomerArchetype.Standard, repairReq);
            failedRepair2.TransitionTo(CustomerStateId.WaitingForRepair);
            var failRepo = new TestCustomerRepo(failedRepair2);
            var failTransition = new TransitionCustomerStateUseCase(failRepo, eventBus: null, repRepo);
            Assert.IsTrue(failTransition.ExecuteFailedRepairExit(failedRepair2.Id).IsSuccess);
            Assert.AreEqual(CustomerStateId.ExitAngry, failedRepair2.CurrentState);
            Assert.AreEqual(50, repRepo.GetReputationEngine().CurrentXP, "Failed repair must apply -5 XP and transition to ExitAngry.");
        }

        [Test]
        public void Given_Gdd202ArchetypeAndSkuWeights_When_SampledDeterministically_Then_MatchesTierFirstWeightsAndProfessionalHighestInStockLens()
        {
            var catalog = InMemoryCatalogProvider.CreateDefault();
            var rng = new DefaultRandomProvider(2026);
            const int samples = 4000;

            // 1. Archetype spawn weights at Level 1 (50/50/0) and Level 4 (35/45/20)
            int lv1Budget = 0, lv1Standard = 0, lv1Pro = 0;
            for (int i = 0; i < samples; i++)
            {
                var arch = CustomerGenerator.RollArchetype(1, rng);
                if (arch.Type == CustomerArchetypeType.Risparmiatore) lv1Budget++;
                else if (arch.Type == CustomerArchetypeType.Standard) lv1Standard++;
                else lv1Pro++;
            }
            Assert.AreEqual(0, lv1Pro, "Level 1 must spawn 0% Professional customers.");
            Assert.AreEqual(0.50, (double)lv1Budget / samples, 0.03);
            Assert.AreEqual(0.50, (double)lv1Standard / samples, 0.03);

            int lv4Budget = 0, lv4Standard = 0, lv4Pro = 0;
            for (int i = 0; i < samples; i++)
            {
                var arch = CustomerGenerator.RollArchetype(4, rng);
                if (arch.Type == CustomerArchetypeType.Risparmiatore) lv4Budget++;
                else if (arch.Type == CustomerArchetypeType.Standard) lv4Standard++;
                else lv4Pro++;
            }
            Assert.AreEqual(0.35, (double)lv4Budget / samples, 0.03);
            Assert.AreEqual(0.45, (double)lv4Standard / samples, 0.03);
            Assert.AreEqual(0.20, (double)lv4Pro / samples, 0.03);

            // 2. Professional lens always selects highest in-stock unlocked tier
            for (int i = 0; i < 25; i++)
            {
                Assert.IsTrue(CustomerGenerator.TryRollSkuForCategory(
                    ItemCategory.Lens,
                    CustomerArchetypeType.Professionista,
                    snapshottedRepLevel: 6,
                    randomProvider: rng,
                    catalogProvider: catalog,
                    getOnHandStock: null,
                    out string lensLv6));
                Assert.AreEqual("lens_photochromic", lensLv6);

                // If T3 photochromic is out of stock, Professional picks T2 bluecut
                Func<string, int> noT3LensStock = id => id == "lens_photochromic" ? 0 : 5;
                Assert.IsTrue(CustomerGenerator.TryRollSkuForCategory(
                    ItemCategory.Lens,
                    CustomerArchetypeType.Professionista,
                    snapshottedRepLevel: 6,
                    randomProvider: rng,
                    catalogProvider: catalog,
                    getOnHandStock: noT3LensStock,
                    out string fallbackLens));
                Assert.AreEqual("lens_bluecut", fallbackLens);
            }

            // 3. Tier-first Frame weights at Level 4 (3 tiers x 2 variants each): Budget 55/30/15, Professional 15/40/45
            int budgetT1 = 0, budgetT2 = 0, budgetT3 = 0;
            for (int i = 0; i < samples; i++)
            {
                Assert.IsTrue(CustomerGenerator.TryRollSkuForCategory(
                    ItemCategory.Frame,
                    CustomerArchetypeType.Risparmiatore,
                    snapshottedRepLevel: 4,
                    randomProvider: rng,
                    catalogProvider: catalog,
                    getOnHandStock: null,
                    out string frameId));
                Assert.IsTrue(catalog.TryGetItem(frameId, out var item));
                if (item.Tier == 1) budgetT1++;
                else if (item.Tier == 2) budgetT2++;
                else budgetT3++;
            }
            Assert.AreEqual(0.55, (double)budgetT1 / samples, 0.03, "Tier-first sampling must preserve 55% T1 share despite 2 variants/tier.");
            Assert.AreEqual(0.30, (double)budgetT2 / samples, 0.03);
            Assert.AreEqual(0.15, (double)budgetT3 / samples, 0.03);

            // 4. Level 1 repairs never roll BrokenArm (index 2)
            for (int i = 0; i < 100; i++)
            {
                int task = CustomerGenerator.RollRepairTaskIndex(1, rng);
                Assert.That(task == 0 || task == 1, "Level 1 repair must only roll LooseScrew (0) or BentFrame (1).");
            }
        }

        private class TestWalletRepo : IWalletRepository
        {
            private Wallet _w;
            public TestWalletRepo(Wallet w) => _w = w;
            public Wallet GetWallet() => _w;
            public void SaveWallet(Wallet wallet) => _w = wallet;
        }

        private class TestRepRepo : IReputationRepository
        {
            private ReputationEngine _re;
            public TestRepRepo(ReputationEngine re) => _re = re;
            public ReputationEngine GetReputationEngine() => _re;
            public void SaveReputationEngine(ReputationEngine engine) => _re = engine;
        }

        private class TestPricingRepo : IPricingRepository
        {
            private PricingMatrix _pm;
            public TestPricingRepo(PricingMatrix pm) => _pm = pm;
            public PricingMatrix GetPricingMatrix() => _pm;
            public void SavePricingMatrix(PricingMatrix pm) => _pm = pm;
        }

        private class TestCustomerRepo : ICustomerRepository
        {
            private Customer _c;
            public TestCustomerRepo(Customer c) => _c = c;
            public Customer GetCustomerById(Guid id) => _c != null && _c.Id == id ? _c : null;
            public void AddCustomer(Customer customer) => _c = customer;
            public void RemoveCustomer(Guid id) { if (_c != null && _c.Id == id) _c = null; }
            public int ActiveCount => _c == null ? 0 : 1;
            public System.Collections.Generic.IReadOnlyList<Customer> GetActiveCustomers() =>
                _c == null ? Array.Empty<Customer>() : new[] { _c };
        }

        private class TestMultiCustomerRepo : ICustomerRepository
        {
            private readonly Dictionary<Guid, Customer> _customers = new Dictionary<Guid, Customer>();

            public TestMultiCustomerRepo(params Customer[] customers)
            {
                if (customers == null) return;
                foreach (var c in customers)
                {
                    if (c != null) _customers[c.Id] = c;
                }
            }

            public Customer GetCustomerById(Guid id) => _customers.TryGetValue(id, out var c) ? c : null;
            public void AddCustomer(Customer customer) { if (customer != null) _customers[customer.Id] = customer; }
            public void RemoveCustomer(Guid id) => _customers.Remove(id);
            public int ActiveCount => _customers.Count;
            public IReadOnlyList<Customer> GetActiveCustomers() => new List<Customer>(_customers.Values);
        }
    }
}
