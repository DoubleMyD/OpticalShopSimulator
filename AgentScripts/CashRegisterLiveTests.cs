using System;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace OpticalShop.AgentScripts
{
    /// <summary>
    /// Live playmode verification of the Cash Register & Checkout Counter (Arch-022).
    /// Drives both payment channels, exact-change assembly, negative validation,
    /// wallet balance, and SaleCompletedDomainEvent dispatch.
    /// </summary>
    public static class CashRegisterLiveTests
    {
        private static readonly StringBuilder Log = new StringBuilder();
        private static int _failures;

        private static void Check(bool condition, string label)
        {
            Log.AppendLine((condition ? "PASS" : "FAIL") + " - " + label);
            if (!condition) _failures++;
        }

        private static object GetPrivate(object target, string fieldName)
        {
            var f = target.GetType().GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public);
            return f != null ? f.GetValue(target) : null;
        }

        private static void SetPrivate(object target, string fieldName, object value)
        {
            var f = target.GetType().GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public);
            if (f != null) f.SetValue(target, value);
        }

        public static string Run()
        {
            Log.Clear();
            _failures = 0;

            var bridgeGo = UnityEngine.GameObject.Find("DeskStation/CashRegister_Station");
            Check(bridgeGo != null, "CashRegister_Station GameObject exists");
            if (bridgeGo == null) return Summary();

            var bridgeType = Type.GetType("OpticalShop.Adapters.Stations.CashRegisterStationBridge, OpticalShop.Adapters");
            var bridge = bridgeGo.GetComponent(bridgeType);
            Check(bridge != null, "CashRegisterStationBridge component attached");
            if (bridge == null) return Summary();

            var bridgeTypeFull = bridge.GetType();
            var startCheckout = bridgeTypeFull.GetMethod("StartCheckout");
            var addChangeBill = bridgeTypeFull.GetMethod("AddChangeBill");
            var finalize = bridgeTypeFull.GetMethod("FinalizeCheckoutAndPrint");
            var activeSessionProp = bridgeTypeFull.GetProperty("ActiveSession");
            var isSessionActiveProp = bridgeTypeFull.GetProperty("IsSessionActive");
            Check(startCheckout != null && addChangeBill != null && finalize != null, "Bridge public API methods resolvable");

            // Event capture: subscribe SaleCompletedDomainEvent on the composition root bus
            var compRootType = Type.GetType("OpticalShop.Adapters.Composition.GameCompositionRoot, OpticalShop.Adapters");
            var compRoot = UnityEngine.GameObject.Find("Core_Director")?.GetComponent(compRootType);
            Check(compRoot != null, "GameCompositionRoot exists on Core_Director");

            var busProp = compRootType?.GetProperty("EventBus");
            var bus = busProp?.GetValue(compRoot) as OpticalShop.Application.Ports.IDomainEventBus;
            Check(bus != null, "UnityDomainEventBus available");

            var saleCompletedType = Type.GetType("OpticalShop.Domain.Stations.CashRegister.SaleCompletedDomainEvent, OpticalShop.Domain");
            Check(saleCompletedType != null, "SaleCompletedDomainEvent type exists");
            int saleEventCount = 0;
            object lastSaleEvent = null;
            if (bus != null && saleCompletedType != null)
            {
                var subscribe = bus.GetType().GetMethod("Subscribe").MakeGenericMethod(saleCompletedType);
                Action<object> handler = evt => { saleEventCount++; lastSaleEvent = evt; };
                subscribe.Invoke(bus, new object[] { handler });
            }

            // ---- Test Channel 1: Contactless POS ----
            decimal balanceBefore = 0m;
            var walletProp = compRootType?.GetProperty("WalletRepository");
            var walletRepo = walletProp?.GetValue(compRoot);
            var getWallet = walletRepo?.GetType().GetMethod("GetWallet");
            var wallet = getWallet?.Invoke(walletRepo, null);
            var balanceProp = wallet?.GetType().GetProperty("Balance");
            balanceBefore = balanceProp != null ? (decimal)balanceProp.GetValue(wallet) : 0m;

            startCheckout.Invoke(bridge, new object[] { 120m, 15m, Enum.Parse(Type.GetType("OpticalShop.Domain.Stations.CashRegister.PaymentChannel, OpticalShop.Domain"), "ContactlessPOS"), 0m });
            Check((bool)isSessionActiveProp.GetValue(bridge), "POS channel: session active");
            var session1 = activeSessionProp.GetValue(bridge);
            Check(session1 != null, "POS channel: session created");
            var sessionType = session1.GetType();
            Check((decimal)sessionType.GetProperty("TotalDue").GetValue(session1) == 135m, "POS channel: TotalDue = 135 (120 sale + 15 tip)");
            Check((bool)sessionType.GetProperty("IsDrawerOpen").GetValue(session1) == false, "POS channel: drawer NOT opened");
            Check((bool)sessionType.GetProperty("CanPrintReceipt").GetValue(session1) == true, "POS channel: receipt printable immediately");

            // ---- Test Channel 2: Cash with change assembly ----
            startCheckout.Invoke(bridge, new object[] { 65m, 0m, Enum.Parse(Type.GetType("OpticalShop.Domain.Stations.CashRegister.PaymentChannel, OpticalShop.Domain"), "Cash"), 100m });
            Check((bool)isSessionActiveProp.GetValue(bridge), "Cash channel: session active");
            var session2 = activeSessionProp.GetValue(bridge);
            Check(session2 != null, "Cash channel: session created");
            Check((decimal)sessionType.GetProperty("ChangeDue").GetValue(session2) == 35m, "Cash channel: ChangeDue = 35 (100 tendered - 65 due)");
            Check((bool)sessionType.GetProperty("IsDrawerOpen").GetValue(session2) == true, "Cash channel: drawer open");
            Check((bool)sessionType.GetProperty("CanPrintReceipt").GetValue(session2) == false, "Cash channel: receipt NOT printable before change assembled");

            addChangeBill.Invoke(bridge, new object[] { 20m });
            Check((decimal)sessionType.GetProperty("AssembledChange").GetValue(session2) == 20m, "Cash channel: assembled 20, remaining 15");
            addChangeBill.Invoke(bridge, new object[] { 10m });
            Check((decimal)sessionType.GetProperty("AssembledChange").GetValue(session2) == 30m, "Cash channel: assembled 30, remaining 5");
            addChangeBill.Invoke(bridge, new object[] { 5m });
            Check((decimal)sessionType.GetProperty("AssembledChange").GetValue(session2) == 35m, "Cash channel: assembled 35 exact");
            Check((bool)sessionType.GetProperty("CanPrintReceipt").GetValue(session2) == true, "Cash channel: receipt printable after exact change");

            // ---- Negative validation: wrong change must fail ----
            // New cash session: 65 sale, 100 tendered -> 35 due; assemble only 30 -> finalize must fail
            startCheckout.Invoke(bridge, new object[] { 65m, 0m, Enum.Parse(Type.GetType("OpticalShop.Domain.Stations.CashRegister.PaymentChannel, OpticalShop.Domain"), "Cash"), 100m });
            var session3 = activeSessionProp.GetValue(bridge);
            addChangeBill.Invoke(bridge, new object[] { 20m });
            addChangeBill.Invoke(bridge, new object[] { 10m });
            Check((decimal)sessionType.GetProperty("AssembledChange").GetValue(session3) == 30m, "Negative: assembled 30 of 35 due");
            finalize.Invoke(bridge, new object[] { Guid.NewGuid(), false });
            // Session must still be active (checkout failed)
            Check((bool)isSessionActiveProp.GetValue(bridge), "Negative: session still active after failed finalize");

            // ---- Negative session must remain open until correct change is assembled ----
            // (Ticket: "Drawer remains open until correct change is assembled.")
            Check((bool)isSessionActiveProp.GetValue(bridge), "Negative: drawer/session remains open until correct change");
            addChangeBill.Invoke(bridge, new object[] { 5m });
            finalize.Invoke(bridge, new object[] { Guid.NewGuid(), false });
            Check(!(bool)isSessionActiveProp.GetValue(bridge), "Negative session cleared after correct change");

            balanceBefore = balanceProp != null ? (decimal)balanceProp.GetValue(wallet) : 0m;
            startCheckout.Invoke(bridge, new object[] { 120m, 15m, Enum.Parse(Type.GetType("OpticalShop.Domain.Stations.CashRegister.PaymentChannel, OpticalShop.Domain"), "ContactlessPOS"), 0m });
            finalize.Invoke(bridge, new object[] { Guid.NewGuid(), false });
            var balanceAfter = balanceProp != null ? (decimal)balanceProp.GetValue(wallet) : 0m;
            Check(balanceAfter - balanceBefore == 135m, $"Wallet increased by 135 after POS sale (before={balanceBefore}, after={balanceAfter})");
            Check(saleEventCount >= 1, "SaleCompletedDomainEvent dispatched at least once");

            // Cash finalize with correct change also dispatches event + credits wallet
            balanceBefore = balanceProp != null ? (decimal)balanceProp.GetValue(wallet) : 0m;
            startCheckout.Invoke(bridge, new object[] { 65m, 0m, Enum.Parse(Type.GetType("OpticalShop.Domain.Stations.CashRegister.PaymentChannel, OpticalShop.Domain"), "Cash"), 100m });
            var s = activeSessionProp.GetValue(bridge);
            addChangeBill.Invoke(bridge, new object[] { 20m });
            addChangeBill.Invoke(bridge, new object[] { 10m });
            addChangeBill.Invoke(bridge, new object[] { 5m });
            finalize.Invoke(bridge, new object[] { Guid.NewGuid(), false });
            balanceAfter = balanceProp != null ? (decimal)balanceProp.GetValue(wallet) : 0m;
            Check(balanceAfter - balanceBefore == 65m, $"Wallet increased by 65 after cash sale (before={balanceBefore}, after={balanceAfter})");

            return Summary();
        }

        private static string Summary()
        {
            return $"CashRegister live tests: {_failures} failure(s)\n{Log}";
        }
    }
}