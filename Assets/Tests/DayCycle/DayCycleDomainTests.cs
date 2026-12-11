using System;
using NUnit.Framework;
using OpticalShop.Domain.DayCycle;
using DayCycleAggregate = OpticalShop.Domain.DayCycle.DayCycle;

namespace OpticalShop.Tests.DayCycle
{
    public class DayCycleDomainTests
    {
        [Test]
        public void TestInitialStateIsMorning()
        {
            var dc = new DayCycleAggregate(1, 480f);
            Assert.AreEqual(DayPhase.Morning, dc.CurrentPhase, "Initial phase must be Morning.");
            Assert.AreEqual(1, dc.CurrentDay, "Initial day must be 1.");
            Assert.IsTrue(dc.IsMorning, "IsMorning must be true.");
            Assert.IsFalse(dc.IsOpen, "IsOpen must be false.");
        }

        [Test]
        public void TestTransitionToOpenStarts480sTimer()
        {
            var dc = new DayCycleAggregate(1, 480f);
            var res = dc.TransitionToOpen();
            Assert.IsTrue(res.IsSuccess, "TransitionToOpen must succeed from Morning.");
            Assert.AreEqual(DayPhase.Open, dc.CurrentPhase, "Phase must be Open.");
            Assert.AreEqual(480f, dc.OperationalTimerRemaining, 0.01f, "Operational clock must start at 480s.");
        }

        [Test]
        public void TestOpenShopTickCountdown()
        {
            var dc = new DayCycleAggregate(1, 480f);
            dc.TransitionToOpen();
            dc.Tick(100f, activeCustomerCount: 0);
            Assert.AreEqual(380f, dc.OperationalTimerRemaining, 0.01f, "Operational timer must decrement by 100s.");
        }

        [Test]
        public void TestClosingGraceWindowActivation()
        {
            var dc = new DayCycleAggregate(1, 480f);
            dc.TransitionToOpen();
            // Drain the 480s timer while active customers exist
            dc.Tick(480f, activeCustomerCount: 2);
            Assert.LessOrEqual(dc.OperationalTimerRemaining, 0f, "Timer must reach 0.");
            Assert.IsTrue(dc.IsGraceWindowActive, "Closing grace window must activate when active customers exist.");
            Assert.AreEqual(DayPhase.Open, dc.CurrentPhase, "Phase must stay Open during grace window.");

            // Tick through 60s grace window
            dc.Tick(60f, activeCustomerCount: 1);
            Assert.AreEqual(DayPhase.Night, dc.CurrentPhase, "Phase must transition to Night after 60s grace window expires.");
        }

        [Test]
        public void TestAdvanceToNextDayIncrementsCounter()
        {
            var dc = new DayCycleAggregate(1, 480f);
            dc.TransitionToOpen();
            dc.Tick(480f, activeCustomerCount: 0);
            dc.TransitionToNight();
            Assert.AreEqual(DayPhase.Night, dc.CurrentPhase, "Must be in Night phase.");

            var res = dc.AdvanceToNextDay();
            Assert.IsTrue(res.IsSuccess, "AdvanceToNextDay must succeed from Night.");
            Assert.AreEqual(2, dc.CurrentDay, "CurrentDay must increment to 2.");
            Assert.AreEqual(DayPhase.Morning, dc.CurrentPhase, "CurrentPhase must be Morning.");
        }
    }
}