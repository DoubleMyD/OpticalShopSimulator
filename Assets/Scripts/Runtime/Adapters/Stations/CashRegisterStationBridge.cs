using System;
using OpticalShop.Adapters.Composition;
using OpticalShop.Domain.Stations;
using OpticalShop.Domain.Stations.CashRegister;
using UnityEngine;

namespace OpticalShop.Adapters.Stations
{
    /// <summary>
    /// Unity bridge for the Checkout Counter & Cash Register (GDD Section 7 & Section 14.4).
    /// Handles Contactless POS (~30%) vs Cash Drawer (~70%), change assembly, and receipt printing.
    /// </summary>
    public class CashRegisterStationBridge : StationBridgeBase<CashRegisterSession>
    {
        [Header("Cash Drawer Physical Elements")]
        [SerializeField] private Animator _cashDrawerAnimator;

        public void StartCheckout(decimal saleTotal, decimal tipAmount, PaymentChannel channel, decimal cashGiven = 0m)
        {
            var session = new CashRegisterSession(saleTotal, tipAmount, channel, cashGiven);
            StartSession(session);

            if (channel == PaymentChannel.Cash)
            {
                session.OpenCashDrawer();
                if (_cashDrawerAnimator != null)
                {
                    _cashDrawerAnimator.SetTrigger("OpenDrawer");
                }
            }
        }

        public void AddChangeBill(decimal denomination)
        {
            if (!IsSessionActive) return;
            ActiveSession.AddChange(denomination);
        }

        public void RemoveChangeBill(decimal denomination)
        {
            if (!IsSessionActive) return;
            ActiveSession.RemoveChange(denomination);
        }

        public void FinalizeCheckoutAndPrint(Guid customerId, bool hasActiveGraffiti)
        {
            if (!IsSessionActive) return;

            var compRoot = GameCompositionRoot.Instance;
            if (compRoot?.CheckoutUseCase != null)
            {
                var result = compRoot.CheckoutUseCase.Execute(ActiveSession, customerId, hasActiveGraffiti);
                if (result.IsSuccess)
                {
                    var outcome = MinigameOutcome.Success(ActiveSession.TotalDue, 10, false, "Scontrino stampato e pagamento incassato.");
                    CompleteSession(outcome);
                }
                else
                {
                    Debug.LogWarning($"[CashRegisterBridge] Checkout failed: {result.Error}");
                }
            }
            else
            {
                var printRes = ActiveSession.PrintReceipt();
                if (printRes.IsSuccess)
                {
                    var outcome = MinigameOutcome.Success(ActiveSession.TotalDue, 10, false, "Scontrino stampato.");
                    CompleteSession(outcome);
                }
            }
        }
    }
}
