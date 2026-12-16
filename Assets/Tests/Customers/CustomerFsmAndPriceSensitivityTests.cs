using System;
using NUnit.Framework;
using OpticalShop.Domain.Common;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Tests.Customers
{
    public class CustomerFsmAndPriceSensitivityTests
    {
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
        public void TestPreServicePriceSensitivityGate()
        {
            var request = new CustomerOrderRequest(CustomerRequestType.PrescriptionGlasses, "frame_plastic_square", "lens_clear");
            var customer = new Customer(Guid.NewGuid(), CustomerArchetype.Standard, request);

            // Psug: Plastic frame ($45) + Clear lens ($30) = $75.00
            // Standard BudgetMax: 75 * 1.35 = $101.25

            // 1. SuperDeal: $60.00 < 0.90 * $75 ($67.50)
            var superDeal = customer.EvaluatePriceAtDesk(framePrice: 35.00m, lensPrice: 25.00m, accessoryPrice: 0m);
            Assert.AreEqual(PriceSensitivityCategory.SuperDeal, superDeal, "Offered price < 0.90*Psug must evaluate to SuperDeal.");

            // 2. FairPrice: $75.00 == $75.00
            var customerFair = new Customer(Guid.NewGuid(), CustomerArchetype.Standard, request);
            var fairPrice = customerFair.EvaluatePriceAtDesk(framePrice: 45.00m, lensPrice: 30.00m, accessoryPrice: 0m);
            Assert.AreEqual(PriceSensitivityCategory.FairPrice, fairPrice, "Offered price == Psug must evaluate to FairPrice.");

            // 3. AcceptedMarkup: $85.00 <= $101.25
            var customerMarkup = new Customer(Guid.NewGuid(), CustomerArchetype.Standard, request);
            var markup = customerMarkup.EvaluatePriceAtDesk(framePrice: 55.00m, lensPrice: 30.00m, accessoryPrice: 0m);
            Assert.AreEqual(PriceSensitivityCategory.AcceptedMarkup, markup, "Offered price between Psug and BudgetMax must evaluate to AcceptedMarkup.");

            // 4. OverBudget: $120.00 > $101.25
            var customerOver = new Customer(Guid.NewGuid(), CustomerArchetype.Standard, request);
            var overBudget = customerOver.EvaluatePriceAtDesk(framePrice: 80.00m, lensPrice: 40.00m, accessoryPrice: 0m);
            Assert.AreEqual(PriceSensitivityCategory.OverBudget, overBudget, "Offered price > BudgetMax must evaluate to OverBudget.");
            Assert.AreEqual(CustomerStateId.ExitAngry, customerOver.CurrentState, "OverBudget rejection must transition customer to ExitAngry.");
        }
    }
}