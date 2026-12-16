using NUnit.Framework;
using OpticalShop.Domain.Economy;

namespace OpticalShop.Tests.Economy
{
    public class WalletAndPricingDomainTests
    {
        [Test]
        public void TestInitialBalance()
        {
            var wallet = new Wallet(150.00m);
            Assert.AreEqual(150.00m, wallet.Balance, "Wallet initial balance should be $150.00.");
            Assert.IsFalse(wallet.IsBankrupt, "Wallet should not be bankrupt.");
        }

        [Test]
        public void TestCreditIncreasesBalance()
        {
            var wallet = new Wallet(100.00m);
            var res = wallet.Credit(50.00m, TransactionType.SaleFrame, "Plastic Frame sale");
            Assert.IsTrue(res.IsSuccess, "Credit should succeed.");
            Assert.AreEqual(150.00m, wallet.Balance, "Wallet balance should be $150.00.");
            Assert.AreEqual(1, wallet.History.Count, "Transaction should be recorded.");
        }

        [Test]
        public void TestDebitEnforcesBankruptcyFloor()
        {
            var wallet = new Wallet(50.00m);
            // Spending more than available funds should fail without dropping below $0.00
            var res = wallet.Debit(60.00m, TransactionType.StockProcurement, "Stock order");
            Assert.IsTrue(res.IsFailure, "Debit exceeding balance must fail.");
            Assert.AreEqual(50.00m, wallet.Balance, "Balance must remain unaffected on failure.");

            // Spending exactly balance drops to $0.00
            var resExact = wallet.Debit(50.00m, TransactionType.StockProcurement, "Stock order");
            Assert.IsTrue(resExact.IsSuccess, "Debit exact balance must succeed.");
            Assert.AreEqual(0.00m, wallet.Balance, "Balance must be exactly $0.00.");
            Assert.IsTrue(wallet.IsBankrupt, "Wallet must report IsBankrupt at $0.00.");
        }

        [Test]
        public void TestEmergencyStockProcurementOnCredit()
        {
            var wallet = new Wallet(0.00m);
            Assert.IsTrue(wallet.IsBankrupt, "Wallet must be bankrupt at $0.00.");

            // Emergency credit procurement applies 1.2x markup (GDD Section 3)
            var res = wallet.ProcureOnCredit(100.00m, "Emergency Plastic Frames");
            Assert.IsTrue(res.IsSuccess, "ProcureOnCredit must succeed when balance is $0.00.");
            Assert.AreEqual(0.00m, wallet.Balance, "Balance must stay at $0.00.");
            Assert.AreEqual(1, wallet.History.Count, "Emergency credit transaction should be logged.");
        }

        [Test]
        public void TestPricingMatrixAndSensitivityEvaluator()
        {
            var pricing = new PricingMatrix();
            decimal retail = pricing.GetPrice("frame_plastic_square");
            Assert.AreEqual(45.00m, retail, "Default suggested retail for plastic frame should be $45.00.");

            var priceObj = new ProductPrice("frame_plastic", baseCost: 15.00m, suggestedRetail: 45.00m, currentPrice: 38.00m);
            // 38 < 0.90 * 45 (40.50) -> SuperDeal
            Assert.AreEqual(PriceSensitivityCategory.SuperDeal, priceObj.EvaluateMarketSensitivity(), "P < 0.90*Psug must evaluate to SuperDeal.");

            var fairPriceObj = new ProductPrice("frame_plastic", 15.00m, 45.00m, 45.00m);
            Assert.AreEqual(PriceSensitivityCategory.FairPrice, fairPriceObj.EvaluateMarketSensitivity(), "P <= Psug must evaluate to FairPrice.");

            var markupPriceObj = new ProductPrice("frame_plastic", 15.00m, 45.00m, 55.00m);
            Assert.AreEqual(PriceSensitivityCategory.AcceptedMarkup, markupPriceObj.EvaluateMarketSensitivity(), "1.00*Psug < P <= 1.35*Psug must evaluate to AcceptedMarkup.");

            var overBudgetObj = new ProductPrice("frame_plastic", 15.00m, 45.00m, 90.00m);
            Assert.AreEqual(PriceSensitivityCategory.OverBudget, overBudgetObj.EvaluateMarketSensitivity(), "P > 1.35*Psug must evaluate to OverBudget.");
        }

        [Test]
        public void TestReputationLevelThresholds()
        {
            var rep = new ReputationEngine(0);
            Assert.AreEqual(1, rep.CurrentLevel, "Initial level must be 1.");

            rep.AddXP(300, "Reached level 2");
            Assert.AreEqual(2, rep.CurrentLevel, "300 XP must level up to 2.");

            rep.AddXP(500, "Reached level 3"); // Total: 800 XP
            Assert.AreEqual(3, rep.CurrentLevel, "800 XP must level up to 3.");

            rep.AddXP(800, "Reached level 4"); // Total: 1600 XP
            Assert.AreEqual(4, rep.CurrentLevel, "1600 XP must level up to 4.");

            rep.AddXP(1400, "Reached level 5"); // Total: 3000 XP
            Assert.AreEqual(5, rep.CurrentLevel, "3000 XP must level up to 5.");

            rep.AddXP(2000, "Reached level 6 MAX"); // Total: 5000 XP
            Assert.AreEqual(6, rep.CurrentLevel, "5000 XP must reach Level 6 MAX.");
        }
    }
}