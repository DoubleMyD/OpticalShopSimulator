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
            TestSnellenPerfectFitRule();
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

            // Phase 1: OD Sphere — exact
            session.SelectSphere(-1.50f);
            session.AdvancePhase();

            // Phase 2: OS Sphere — sloppy: delta 0.50 (within SPH_SLOP 0.5, outside perfect 0.25)
            session.SelectSphere(-2.50f);
            session.AdvancePhase();

            Assert(session.CurrentPhase == ExamPhase.Completed, "Exam should complete after both spheres.");
            var rx = session.FinalizePrescription();
            // D4 Forgiving Fit Rule: customer accepts; fit flagged sloppy, not perfect
            Assert(rx != null, "Prescription must finalize successfully under sloppy fit rule.");
            Assert(rx.IsSloppyFit, "Sphere delta 0.50 must set IsSloppyFit.");
            Assert(!rx.IsPerfectFit, "Sloppy fit must not qualify as perfect fit.");
        }

        public static void TestSnellenPerfectFitRule()
        {
            var targetRx = new Prescription(sphereOD: -1.50f, sphereOS: -2.00f, cylinderOD: -1.00f, cylinderOS: -1.00f, axisOD: 75, axisOS: 75);
            var session = new SnellenExamSession(targetRx, shopRepLevel: 3);
            Assert(session.IsAstigmatismRequired, "Rep 3 + cylinder must require the astigmatism phases.");

            // Drive all 6 phases with exact values (axis 70 vs target 75 = delta 5, within perfect tolerance)
            session.SelectSphere(-1.50f); session.AdvancePhase();   // SphereOD -> CylinderOD
            session.SelectCylinder(-1.00f); session.AdvancePhase(); // CylinderOD -> AxisOD
            session.RotateAxis(70); session.AdvancePhase();          // AxisOD -> SphereOS
            session.SelectSphere(-2.00f); session.AdvancePhase();   // SphereOS -> CylinderOS
            session.SelectCylinder(-1.00f); session.AdvancePhase(); // CylinderOS -> AxisOS
            session.RotateAxis(70); session.AdvancePhase();          // AxisOS -> Completed

            Assert(session.CurrentPhase == ExamPhase.Completed, "Exam should complete after all phases.");
            var rx = session.FinalizePrescription();
            Assert(rx.IsPerfectFit, "Exact fit must set IsPerfectFit.");
            Assert(!rx.IsSloppyFit, "Perfect fit must not be flagged sloppy.");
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
