using System;
using NUnit.Framework;
using OpticalShop.Application.Ports;
using OpticalShop.Application.UseCases.Customers;
using OpticalShop.Application.UseCases.Economy;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.DayCycle;
using OpticalShop.Domain.Economy;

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
    }
}
