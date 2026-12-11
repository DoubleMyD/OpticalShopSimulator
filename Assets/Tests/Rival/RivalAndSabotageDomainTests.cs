using NUnit.Framework;
using OpticalShop.Domain.Rival;

namespace OpticalShop.Tests.Rival
{
    public class RivalAndSabotageDomainTests
    {
        [Test]
        public void TestRivalInitialVitalityAndStates()
        {
            var rival = new RivalShop("rival_primary", "Luce & Visione", 100f);
            Assert.AreEqual(100f, rival.Vitality, "Initial vitality must be 100%.");
            Assert.AreEqual(RivalVitalityState.FullOperations, rival.State, "100% vitality must be FullOperations.");
            Assert.IsFalse(rival.IsAcquired, "Rival must not be acquired initially.");
        }

        [Test]
        public void TestVitalityDamageTransitions()
        {
            var rival = new RivalShop("rival_primary", "Luce & Visione", 100f);

            // -55% damage -> 45% vitality (Distressed: 50% - 26%)
            rival.ApplyVitalityDamage(55f, "Sabotage");
            Assert.AreEqual(45f, rival.Vitality, 0.1f, "Vitality should be 45%.");
            Assert.AreEqual(RivalVitalityState.Distressed, rival.State, "45% vitality must transition to Distressed.");

            // -25% damage -> 20% vitality (Boarded: 25% - 1%)
            rival.ApplyVitalityDamage(25f, "Sabotage");
            Assert.AreEqual(20f, rival.Vitality, 0.1f, "Vitality should be 20%.");
            Assert.AreEqual(RivalVitalityState.Boarded, rival.State, "20% vitality must transition to Boarded.");

            // -20% damage -> 0% vitality (Condemned: 0%)
            rival.ApplyVitalityDamage(20f, "Sabotage");
            Assert.AreEqual(0f, rival.Vitality, "Vitality should be 0%.");
            Assert.AreEqual(RivalVitalityState.Condemned, rival.State, "0% vitality must transition to Condemned.");
        }

        [Test]
        public void TestDailyNaturalRecovery()
        {
            var rival = new RivalShop("rival_primary", "Luce & Visione", 40f);
            rival.ApplyDailyNaturalRecovery();
            // Recovers +5% up to max 100%
            Assert.AreEqual(45f, rival.Vitality, 0.1f, "Daily recovery must add +5% vitality.");
        }

        [Test]
        public void TestCommercialBuyoutConditions()
        {
            var rival = new RivalShop("rival_primary", "Luce & Visione", 20f);

            // Cannot buyout while vitality > 0%
            var failBuyout = rival.AcquireShop(10000.00m);
            Assert.IsTrue(failBuyout.IsFailure, "Buyout must fail when vitality is above 0%.");

            // Damage down to 0%
            rival.ApplyVitalityDamage(20f, "Final Sabotage");
            Assert.AreEqual(RivalVitalityState.Condemned, rival.State, "Must be condemned.");

            // Insufficient buyout price
            var cheapBuyout = rival.AcquireShop(5000.00m);
            Assert.IsTrue(cheapBuyout.IsFailure, "Buyout must fail if offered less than $10,000.");

            // Valid Buyout
            var successBuyout = rival.AcquireShop(10000.00m);
            Assert.IsTrue(successBuyout.IsSuccess, "Buyout of condemned rival for $10,000 must succeed.");
            Assert.IsTrue(rival.IsAcquired, "Rival must be permanently acquired.");
        }
    }
}