using System;
using OpticalShop.Domain.Customers;
using OpticalShop.Domain.Stations.CashRegister;
using OpticalShop.Domain.Stations.Cutter;
using OpticalShop.Domain.Stations.Repair;
using OpticalShop.Domain.Stations.Snellen;

namespace OpticalShop.Tests.Stations
{
    public static class StationSessionsDomainTests
    {
        public static void RunAll()
        {
            TestSnellenSloppyFitRule();
            TestLensCutterWearAndSafetyClear();
            TestRepairBenchSingleAttemptRule();
            TestCashRegisterChangeAndReceipt();
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition) throw new Exception($"[Assertion Failed] {message}");
        }

        public static void TestSnellenSloppyFitRule()
        {
            var targetRx = new Prescription(sphereOD: -1.50f, sphereOS: -2.00f, cylinderOD: 0f, cylinderOS: 0f, axisOD: 0, axisOS: 0);
            var session = new SnellenExamSession(targetRx, shopRepLevel: 1);

            // Phase 1: OD Sphere
            session.SelectSphere(-1.50f);
            session.AdvancePhase();

            // Phase 2: OS Sphere
            session.SelectSphere(-2.25f); // Sloppy fit (-0.25 delta within tolerance)
            session.AdvancePhase();

            Assert(session.CurrentPhase == ExamPhase.Completed, "Exam should complete after both spheres.");
            var rx = session.FinalizePrescription();
            // Customer accepts eyeglasses, sloppy fit accepted per Decision D4!
            Assert(rx != null, "Prescription must finalize successfully under sloppy fit rule.");
        }

        public static void TestLensCutterWearAndSafetyClear()
        {
            var head = new TestinaHead(TestinaType.Steel);
            Assert(head.MaxCuts == 15, "Steel head must have 15 max cuts.");
            Assert(head.WearPercentage == 1.0f, "New head wear percentage must be 1.0.");

            var session = new LensCutterSession(head);
            session.LoadMaterials("frame_plastic", "lens_clear", materialTier: 1);
            Assert(session.IsActive, "Session must be active with materials loaded.");

            // Clear slots on save (Workbench Safety Rule)
            session.ClearSlotsOnSave();
            Assert(session.InsertedFrameId == null, "Mounted frame must be cleared on save.");
            Assert(session.InsertedLensId == null, "Mounted lens must be cleared on save.");
            Assert(!session.IsActive, "Session must deactivate safely on save.");
        }

        public static void TestRepairBenchSingleAttemptRule()
        {
            var session = new RepairBenchSession(RepairTaskType.LooseScrew);
            Assert(!session.HasAttempted, "Initial attempt flag must be false.");

            // Attempt 1: In the green zone (0.50f)
            var outcome = session.AttemptTask(0.50f);
            Assert(outcome.IsSuccess, "Green zone timing must succeed.");
            Assert(session.HasAttempted, "Attempt must be marked completed.");

            // Attempt 2: Prohibited by Single Attempt Rule
            var secondOutcome = session.AttemptTask(0.50f);
            Assert(!secondOutcome.IsSuccess, "Second attempt must be rejected under Single Attempt Rule.");
        }

        public static void TestCashRegisterChangeAndReceipt()
        {
            // Sale: $35.00, Tip: $5.00 -> TotalDue: $40.00. Customer gives $50.00 cash -> ChangeDue: $10.00
            var session = new CashRegisterSession(35.00m, 5.00m, PaymentChannel.Cash, 50.00m);
            Assert(session.ChangeDue == 10.00m, "Change due must be $10.00.");
            Assert(!session.CanPrintReceipt, "Cannot print receipt until change is assembled.");

            session.OpenCashDrawer();
            Assert(session.IsDrawerOpen, "Drawer must open.");

            session.AddChange(10.00m);
            Assert(session.AssembledChange == 10.00m, "Assembled change must equal $10.00.");
            Assert(session.CanPrintReceipt, "Receipt can now be printed.");

            var printRes = session.PrintReceipt();
            Assert(printRes.IsSuccess, "Print receipt must succeed.");
            Assert(session.IsReceiptPrinted, "Receipt must be marked printed.");
        }
    }
}
