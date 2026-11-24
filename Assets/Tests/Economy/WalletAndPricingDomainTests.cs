using System;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Tests.Economy
{
    public static class WalletAndPricingDomainTests
    {
        public static void RunAll()
        {
            TestInitialBalance();
            TestCreditIncreasesBalance();
            TestDebitEnforcesBankruptcyFloor();
            TestEmergencyStockProcurementOnCredit();
            TestPricingMatrixAndSensitivityEvaluator();
            TestReputationLevelThresholds();
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition) throw new Exception($"[Assertion Failed] {message}");
        }

        public static void TestInitialBalance()
        {
            var wallet = new Wallet(150.00m);
            Assert(wallet.Balance == 150.00m, "Wallet initial balance should be $150.00.");
            Assert(!wallet.IsBankrupt, "Wallet should not be bankrupt.");
        }

        public static void TestCreditIncreasesBalance()
        {
            var wallet = new Wallet(100.00m);
            var res = wallet.Credit(50.00m, TransactionType.SaleFrame, "Plastic Frame sale");
            Assert(res.IsSuccess, "Credit should succeed.");
            Assert(wallet.Balance == 150.00m, "Wallet balance should be $150.00.");
            Assert(wallet.History.Count == 1, "Transaction should be recorded.");
        }

        public static void TestDebitEnforcesBankruptcyFloor()
        {
            var wallet = new Wallet(50.00m);
            // Spending more than available funds should fail without dropping below $0.00
            var res = wallet.Debit(60.00m, TransactionType.StockProcurement, "Stock order");
            Assert(res.IsFailure, "Debit exceeding balance must fail.");
            Assert(wallet.Balance == 50.00m, "Balance must remain unaffected on failure.");

            // Spending exactly balance drops to $0.00
            var resExact = wallet.Debit(50.00m, TransactionType.StockProcurement, "Stock order");
            Assert(resExact.IsSuccess, "Debit exact balance must succeed.");
            Assert(wallet.Balance == 0.00m, "Balance must be exactly $0.00.");
            Assert(wallet.IsBankrupt, "Wallet must report IsBankrupt at $0.00.");
        }

        public static void TestEmergencyStockProcurementOnCredit()
        {
            var wallet = new Wallet(0.00m);
            Assert(wallet.IsBankrupt, "Wallet must be bankrupt at $0.00.");

            // Emergency credit procurement applies 1.2x markup (GDD Section 3)
            var res = wallet.ProcureOnCredit(100.00m, "Emergency Plastic Frames");
            Assert(res.IsSuccess, "ProcureOnCredit must succeed when balance is $0.00.");
            Assert(wallet.Balance == 0.00m, "Balance must stay at $0.00.");
            Assert(wallet.History.Count == 1, "Emergency credit transaction should be logged.");
        }

        public static void TestPricingMatrixAndSensitivityEvaluator()
        {
            var pricing = new PricingMatrix();
            decimal retail = pricing.GetPrice("frame_plastic");
            Assert(retail == 45.00m, "Default suggested retail for plastic frame should be $45.00.");

            var priceObj = new ProductPrice("frame_plastic", baseCost: 15.00m, suggestedRetail: 45.00m, currentPrice: 38.00m);
            // 38 < 0.90 * 45 (40.50) -> SuperDeal
            Assert(priceObj.EvaluateMarketSensitivity() == PriceSensitivityCategory.SuperDeal, "P < 0.90*Psug must evaluate to SuperDeal.");

            var fairPriceObj = new ProductPrice("frame_plastic", 15.00m, 45.00m, 45.00m);
            Assert(fairPriceObj.EvaluateMarketSensitivity() == PriceSensitivityCategory.FairPrice, "P <= Psug must evaluate to FairPrice.");

            var markupPriceObj = new ProductPrice("frame_plastic", 15.00m, 45.00m, 55.00m);
            Assert(markupPriceObj.EvaluateMarketSensitivity() == PriceSensitivityCategory.AcceptedMarkup, "1.00*Psug < P <= 1.35*Psug must evaluate to AcceptedMarkup.");

            var overBudgetObj = new ProductPrice("frame_plastic", 15.00m, 45.00m, 90.00m);
            Assert(overBudgetObj.EvaluateMarketSensitivity() == PriceSensitivityCategory.OverBudget, "P > 1.35*Psug must evaluate to OverBudget.");
        }

        public static void TestReputationLevelThresholds()
        {
            var rep = new ReputationEngine(0);
            Assert(rep.CurrentLevel == 1, "Initial level must be 1.");

            rep.AddXP(300, "Reached level 2");
            Assert(rep.CurrentLevel == 2, "300 XP must level up to 2.");

            rep.AddXP(500, "Reached level 3"); // Total: 800 XP
            Assert(rep.CurrentLevel == 3, "800 XP must level up to 3.");

            rep.AddXP(800, "Reached level 4"); // Total: 1600 XP
            Assert(rep.CurrentLevel == 4, "1600 XP must level up to 4.");

            rep.AddXP(1400, "Reached level 5"); // Total: 3000 XP
            Assert(rep.CurrentLevel == 5, "3000 XP must level up to 5.");

            rep.AddXP(2000, "Reached level 6 MAX"); // Total: 5000 XP
            Assert(rep.CurrentLevel == 6, "5000 XP must reach Level 6 MAX.");
        }
    }
}
