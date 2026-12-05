using UnityEngine;
using OpticalShop.Adapters.Stations;
using OpticalShop.Domain.Stations.Snellen;

public class SnellenLiveTest
{
    public static bool Go()
    {
        Debug.Log("=== LIVE SCENE TEST ===");

        var driver = GameObject.Find("[SnellenTester]")?.GetComponent<SnellenTestDriver>();
        if (driver == null) { Debug.LogError("FAIL: no driver"); return false; }

        var bridge = driver.GetComponent<SnellenStationBridge>();
        if (bridge == null) { Debug.LogError("FAIL: no bridge"); return false; }

        // Exam 1: perfect fit (target sphere -2.5, cyl -1.0, axis 75; dial 70 -> delta 5 = perfect)
        Debug.Log("--- EXAM 1: PERFECT FIT ---");
        driver.StartExam();
        RunExam(bridge);
        var rx1 = bridge.LatestPrescription;
        bool perfectOk = rx1 != null && rx1.IsPerfectFit && !rx1.IsSloppyFit;
        Debug.Log(perfectOk ? "PASS: perfect fit" : "FAIL: perfect fit (perfect=" + (rx1 == null ? "null" : rx1.IsPerfectFit.ToString()) + " sloppy=" + (rx1 == null ? "null" : rx1.IsSloppyFit.ToString()) + ")");
        if (!perfectOk) return false;

        // Exam 2: sloppy fit (OS sphere -2.0 -> delta 0.5 within SPH_SLOP, not perfect)
        Debug.Log("--- EXAM 2: SLOPPY FIT ---");
        driver.StartExam();
        RunExam(bridge, osSphere: -2.0f);
        var rx2 = bridge.LatestPrescription;
        bool sloppyOk = rx2 != null && rx2.IsSloppyFit && !rx2.IsPerfectFit;
        Debug.Log(sloppyOk ? "PASS: sloppy fit" : "FAIL: sloppy fit (perfect=" + (rx2 == null ? "null" : rx2.IsPerfectFit.ToString()) + " sloppy=" + (rx2 == null ? "null" : rx2.IsSloppyFit.ToString()) + ")");
        if (!sloppyOk) return false;

        Debug.Log("=== ALL PHASES COMPLETE ===");
        return true;
    }

    // Drive the 6-phase exam: apply each phase's trial value while the session is IN that phase, then advance.
    private static void RunExam(SnellenStationBridge bridge, float osSphere = -2.5f)
    {
        var phaseCount = 0;
        while (bridge.IsSessionActive)
        {
            switch (bridge.ActiveSession.CurrentPhase)
            {
                case ExamPhase.SphereOD: bridge.InsertTrialSphere(-2.5f); break;
                case ExamPhase.CylinderOD: bridge.InsertTrialCylinder(-1.0f); break;
                case ExamPhase.AxisOD: bridge.RotateAxisDial(70); break;
                case ExamPhase.SphereOS: bridge.InsertTrialSphere(osSphere); break;
                case ExamPhase.CylinderOS: bridge.InsertTrialCylinder(-1.0f); break;
                case ExamPhase.AxisOS: bridge.RotateAxisDial(70); break;
            }
            bridge.AdvancePhase();
            phaseCount++;
            Debug.Log("  Phase " + phaseCount + " advanced");
        }
    }
}