using System;
using OpticalShop.Domain.DayCycle;
using DayCycleAggregate = OpticalShop.Domain.DayCycle.DayCycle;

namespace OpticalShop.Tests.DayCycle
{
    public static class DayCycleDomainTests
    {
        public static void RunAll()
        {
            TestInitialStateIsMorning();
            TestTransitionToOpenStarts480sTimer();
            TestOpenShopTickCountdown();
            TestClosingGraceWindowActivation();
            TestAdvanceToNextDayIncrementsCounter();
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition) throw new Exception($"[Assertion Failed] {message}");
        }

        public static void TestInitialStateIsMorning()
        {
            var dc = new DayCycleAggregate(1, 480f);
            Assert(dc.CurrentPhase == DayPhase.Morning, "Initial phase must be Morning.");
            Assert(dc.CurrentDay == 1, "Initial day must be 1.");
            Assert(dc.IsMorning, "IsMorning must be true.");
            Assert(!dc.IsOpen, "IsOpen must be false.");
        }

        public static void TestTransitionToOpenStarts480sTimer()
        {
            var dc = new DayCycleAggregate(1, 480f);
            var res = dc.TransitionToOpen();
            Assert(res.IsSuccess, "TransitionToOpen must succeed from Morning.");
            Assert(dc.CurrentPhase == DayPhase.Open, "Phase must be Open.");
            Assert(Math.Abs(dc.OperationalTimerRemaining - 480f) < 0.01f, "Operational clock must start at 480s.");
        }

        public static void TestOpenShopTickCountdown()
        {
            var dc = new DayCycleAggregate(1, 480f);
            dc.TransitionToOpen();
            dc.Tick(100f, activeCustomerCount: 0);
            Assert(Math.Abs(dc.OperationalTimerRemaining - 380f) < 0.01f, "Operational timer must decrement by 100s.");
        }

        public static void TestClosingGraceWindowActivation()
        {
            var dc = new DayCycleAggregate(1, 480f);
            dc.TransitionToOpen();
            // Drain the 480s timer while active customers exist
            dc.Tick(480f, activeCustomerCount: 2);
            Assert(dc.OperationalTimerRemaining <= 0f, "Timer must reach 0.");
            Assert(dc.IsGraceWindowActive, "Closing grace window must activate when active customers exist.");
            Assert(dc.CurrentPhase == DayPhase.Open, "Phase must stay Open during grace window.");

            // Tick through 60s grace window
            dc.Tick(60f, activeCustomerCount: 1);
            Assert(dc.CurrentPhase == DayPhase.Night, "Phase must transition to Night after 60s grace window expires.");
        }

        public static void TestAdvanceToNextDayIncrementsCounter()
        {
            var dc = new DayCycleAggregate(1, 480f);
            dc.TransitionToOpen();
            dc.Tick(480f, activeCustomerCount: 0);
            dc.TransitionToNight();
            Assert(dc.CurrentPhase == DayPhase.Night, "Must be in Night phase.");

            var res = dc.AdvanceToNextDay();
            Assert(res.IsSuccess, "AdvanceToNextDay must succeed from Night.");
            Assert(dc.CurrentDay == 2, "CurrentDay must increment to 2.");
            Assert(dc.CurrentPhase == DayPhase.Morning, "CurrentPhase must be Morning.");
        }
    }
}
