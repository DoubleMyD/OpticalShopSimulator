using System;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace OpticalShop.AgentScripts
{
    /// <summary>
    /// Live verification of the Repair Bench minigame (Arch-023).
    /// Drives all 3 task types, precision success/failure zones, the strict
    /// Single Attempt Rule (GDD Decision D8), wallet +$25 credit, and reputation XP stakes.
    /// </summary>
    public static class RepairBenchLiveTests
    {
        private static readonly StringBuilder Log = new StringBuilder();
        private static int _failures;

        private static void Check(bool condition, string label)
        {
            Log.AppendLine((condition ? "PASS" : "FAIL") + " - " + label);
            if (!condition) _failures++;
        }

        private static object GetProp(object target, string name)
        {
            var p = target?.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
            return p != null ? p.GetValue(target) : null;
        }

        public static string Run()
        {
            Log.Clear();
            _failures = 0;

            var bridgeGo = UnityEngine.GameObject.Find("RepairBench_Station");
            Check(bridgeGo != null, "RepairBench_Station GameObject exists");
            if (bridgeGo == null) return Summary();

            var bridgeType = Type.GetType("OpticalShop.Adapters.Stations.RepairBenchStationBridge, OpticalShop.Adapters");
            var bridge = bridgeGo.GetComponent(bridgeType);
            Check(bridge != null, "RepairBenchStationBridge component attached");
            if (bridge == null) return Summary();

            var bridgeTypeFull = bridge.GetType();
            var startRepairJob = bridgeTypeFull.GetMethod("StartRepairJob");
            var attemptRepairAction = bridgeTypeFull.GetMethod("AttemptRepairAction");
            var activeSessionProp = bridgeTypeFull.GetProperty("ActiveSession");
            var isSessionActiveProp = bridgeTypeFull.GetProperty("IsSessionActive");
            Check(startRepairJob != null && attemptRepairAction != null, "Bridge public API methods resolvable");

            var compRootType = Type.GetType("OpticalShop.Adapters.Composition.GameCompositionRoot, OpticalShop.Adapters");
            var compRoot = UnityEngine.GameObject.Find("Core_Director")?.GetComponent(compRootType);
            Check(compRoot != null, "GameCompositionRoot exists on Core_Director");
            if (compRoot == null) return Summary();

            var useCaseProp = compRootType.GetProperty("RepairMinigameUseCase");
            Check(useCaseProp?.GetValue(compRoot) != null, "RepairMinigameUseCase wired by composition root");

            var taskType = Type.GetType("OpticalShop.Domain.Stations.Repair.RepairTaskType, OpticalShop.Domain");
            var walletRepo = compRootType.GetProperty("WalletRepository")?.GetValue(compRoot);
            var reputationRepo = compRootType.GetProperty("ReputationRepository")?.GetValue(compRoot);
            var getWallet = walletRepo?.GetType().GetMethod("GetWallet");
            var wallet = getWallet?.Invoke(walletRepo, null);
            var balanceProp = wallet?.GetType().GetProperty("Balance");
            var getRepEngine = reputationRepo?.GetType().GetMethod("GetReputationEngine");
            var repEngine = getRepEngine?.Invoke(reputationRepo, null);
            var xpProp = repEngine?.GetType().GetProperty("CurrentXP");
            decimal balanceBefore = balanceProp != null ? (decimal)balanceProp.GetValue(wallet) : 0m;
            int xpBefore = xpProp != null ? (int)xpProp.GetValue(repEngine) : 0;

            // ---- T1: Loose Screw — green zone success (0.40-0.60) ----
            startRepairJob.Invoke(bridge, new object[] { Enum.Parse(taskType, "LooseScrew") });
            Check((bool)isSessionActiveProp.GetValue(bridge), "T1 LooseScrew: session active after start");
            var s1 = activeSessionProp.GetValue(bridge);
            Check(s1 != null, "T1 LooseScrew: session created");
            attemptRepairAction.Invoke(bridge, new object[] { 0.50f });
            Check((bool)GetProp(s1, "IsSuccess") == true, "T1 LooseScrew: precision 0.50 succeeds");
            Check((bool)isSessionActiveProp.GetValue(bridge) == false, "T1 LooseScrew: session terminated after attempt");
            decimal balanceAfter = balanceProp != null ? (decimal)balanceProp.GetValue(wallet) : 0m;
            Check(balanceAfter - balanceBefore == 25m, $"T1 LooseScrew: wallet +$25 (before={balanceBefore}, after={balanceAfter})");
            int xpAfter = xpProp != null ? (int)xpProp.GetValue(repEngine) : 0;
            Check(xpAfter - xpBefore == 5, $"T1 LooseScrew: XP +5 (before={xpBefore}, after={xpAfter})");

            // ---- Strict Single Attempt Rule: second attempt on completed session is a no-op ----
            balanceBefore = balanceProp != null ? (decimal)balanceProp.GetValue(wallet) : 0m;
            xpBefore = xpProp != null ? (int)xpProp.GetValue(repEngine) : 0;
            attemptRepairAction.Invoke(bridge, new object[] { 0.50f });
            balanceAfter = balanceProp != null ? (decimal)balanceProp.GetValue(wallet) : 0m;
            xpAfter = xpProp != null ? (int)xpProp.GetValue(repEngine) : 0;
            Check(balanceAfter == balanceBefore && xpAfter == xpBefore, "Single Attempt Rule: post-completion attempt is no-op (no double credit)");

            // ---- T2: Bent Frame — miss outside 0.45-0.55 fails, -5 XP, session ends ----
            startRepairJob.Invoke(bridge, new object[] { Enum.Parse(taskType, "BentFrame") });
            Check((bool)isSessionActiveProp.GetValue(bridge), "T2 BentFrame: session active after start");
            var s2 = activeSessionProp.GetValue(bridge);
            attemptRepairAction.Invoke(bridge, new object[] { 0.20f });
            Check((bool)GetProp(s2, "IsSuccess") == false, "T2 BentFrame: precision 0.20 fails");
            Check((bool)isSessionActiveProp.GetValue(bridge) == false, "T2 BentFrame: session terminated after failed attempt");
            xpAfter = xpProp != null ? (int)xpProp.GetValue(repEngine) : 0;
            Check(xpAfter - xpBefore == -5, $"T2 BentFrame: XP -5 on failure (before={xpBefore}, after={xpAfter})");

            // ---- Single Attempt Rule on failure: retry must not re-apply penalty ----
            xpBefore = xpProp != null ? (int)xpProp.GetValue(repEngine) : 0;
            attemptRepairAction.Invoke(bridge, new object[] { 0.50f });
            xpAfter = xpProp != null ? (int)xpProp.GetValue(repEngine) : 0;
            Check(xpAfter == xpBefore, "Single Attempt Rule: retry after failure is no-op (no extra penalty)");

            // ---- T3: Broken Arm — precision >= 0.85 succeeds ----
            startRepairJob.Invoke(bridge, new object[] { Enum.Parse(taskType, "BrokenArm") });
            var s3 = activeSessionProp.GetValue(bridge);
            attemptRepairAction.Invoke(bridge, new object[] { 0.95f });
            Check((bool)GetProp(s3, "IsSuccess") == true, "T3 BrokenArm: precision 0.95 succeeds");
            balanceAfter = balanceProp != null ? (decimal)balanceProp.GetValue(wallet) : 0m;
            Check(balanceAfter - balanceBefore == 25m, $"T3 BrokenArm: wallet +$25 (before={balanceBefore}, after={balanceAfter})");

            // ---- Boundary: LooseScrew green zone edges are inclusive (0.40-0.60) ----
            startRepairJob.Invoke(bridge, new object[] { Enum.Parse(taskType, "LooseScrew") });
            var s4 = activeSessionProp.GetValue(bridge);
            attemptRepairAction.Invoke(bridge, new object[] { 0.60f });
            Check((bool)GetProp(s4, "IsSuccess") == true, "Boundary: LooseScrew 0.60 (upper edge) succeeds");
            startRepairJob.Invoke(bridge, new object[] { Enum.Parse(taskType, "LooseScrew") });
            var s5 = activeSessionProp.GetValue(bridge);
            attemptRepairAction.Invoke(bridge, new object[] { 0.61f });
            Check((bool)GetProp(s5, "IsSuccess") == false, "Boundary: LooseScrew 0.61 (outside zone) fails");

            // ---- Economy totals: 2 successful repairs = +$50; XP = +5 -5 +5 = +5 ----
            balanceBefore = balanceProp != null ? (decimal)balanceProp.GetValue(wallet) : 0m;
            xpBefore = xpProp != null ? (int)xpProp.GetValue(repEngine) : 0;
            startRepairJob.Invoke(bridge, new object[] { Enum.Parse(taskType, "LooseScrew") });
            attemptRepairAction.Invoke(bridge, new object[] { 0.50f });
            startRepairJob.Invoke(bridge, new object[] { Enum.Parse(taskType, "BrokenArm") });
            attemptRepairAction.Invoke(bridge, new object[] { 0.95f });
            balanceAfter = balanceProp != null ? (decimal)balanceProp.GetValue(wallet) : 0m;
            xpAfter = xpProp != null ? (int)xpProp.GetValue(repEngine) : 0;
            Check(balanceAfter - balanceBefore == 50m, $"Economy: 2 successful repairs credit +$50 total (delta={balanceAfter - balanceBefore})");
            Check(xpAfter - xpBefore == 10, $"Economy: 2 successful repairs award +10 XP total (delta={xpAfter - xpBefore})");

            return Summary();
        }

        private static string Summary()
        {
            return $"RepairBench live tests: {_failures} failure(s)\n{Log}";
        }
    }
}