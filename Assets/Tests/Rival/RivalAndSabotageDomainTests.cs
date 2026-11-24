using System;
using OpticalShop.Domain.Rival;

namespace OpticalShop.Tests.Rival
{
    public static class RivalAndSabotageDomainTests
    {
        public static void RunAll()
        {
            TestRivalInitialVitalityAndStates();
            TestVitalityDamageTransitions();
            TestDailyNaturalRecovery();
            TestCommercialBuyoutConditions();
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition) throw new Exception($"[Assertion Failed] {message}");
        }

        public static void TestRivalInitialVitalityAndStates()
        {
            var rival = new RivalShop("rival_primary", "Luce & Visione", 100f);
            Assert(rival.Vitality == 100f, "Initial vitality must be 100%.");
            Assert(rival.State == RivalVitalityState.FullOperations, "100% vitality must be FullOperations.");
            Assert(!rival.IsAcquired, "Rival must not be acquired initially.");
        }

        public static void TestVitalityDamageTransitions()
        {
            var rival = new RivalShop("rival_primary", "Luce & Visione", 100f);

            // -55% damage -> 45% vitality (Distressed: 50% - 26%)
            rival.ApplyVitalityDamage(55f, "Sabotage");
            Assert(Math.Abs(rival.Vitality - 45f) < 0.1f, "Vitality should be 45%.");
            Assert(rival.State == RivalVitalityState.Distressed, "45% vitality must transition to Distressed.");

            // -25% damage -> 20% vitality (Boarded: 25% - 1%)
            rival.ApplyVitalityDamage(25f, "Sabotage");
            Assert(Math.Abs(rival.Vitality - 20f) < 0.1f, "Vitality should be 20%.");
            Assert(rival.State == RivalVitalityState.Boarded, "20% vitality must transition to Boarded.");

            // -20% damage -> 0% vitality (Condemned: 0%)
            rival.ApplyVitalityDamage(20f, "Sabotage");
            Assert(rival.Vitality == 0f, "Vitality should be 0%.");
            Assert(rival.State == RivalVitalityState.Condemned, "0% vitality must transition to Condemned.");
        }

        public static void TestDailyNaturalRecovery()
        {
            var rival = new RivalShop("rival_primary", "Luce & Visione", 40f);
            rival.ApplyDailyNaturalRecovery();
            // Recovers +5% up to max 100%
            Assert(Math.Abs(rival.Vitality - 45f) < 0.1f, "Daily recovery must add +5% vitality.");
        }

        public static void TestCommercialBuyoutConditions()
        {
            var rival = new RivalShop("rival_primary", "Luce & Visione", 20f);

            // Cannot buyout while vitality > 0%
            var failBuyout = rival.AcquireShop(10000.00m);
            Assert(failBuyout.IsFailure, "Buyout must fail when vitality is above 0%.");

            // Damage down to 0%
            rival.ApplyVitalityDamage(20f, "Final Sabotage");
            Assert(rival.State == RivalVitalityState.Condemned, "Must be condemned.");

            // Insufficient buyout price
            var cheapBuyout = rival.AcquireShop(5000.00m);
            Assert(cheapBuyout.IsFailure, "Buyout must fail if offered less than $10,000.");

            // Valid Buyout
            var successBuyout = rival.AcquireShop(10000.00m);
            Assert(successBuyout.IsSuccess, "Buyout of condemned rival for $10,000 must succeed.");
            Assert(rival.IsAcquired, "Rival must be permanently acquired.");
        }
    }
}
