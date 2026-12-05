using System;
using OpticalShop.Adapters.Composition;
using OpticalShop.Domain.Stations.CashRegister;
using UnityEngine;

namespace OpticalShop.Adapters.Stations
{
    /// <summary>
    /// Interactive test harness for the Cash Register & Checkout Counter (Arch-022).
    /// Drives both payment channels, exact-change assembly, and negative validation.
    /// Hotkeys: [1] Card checkout ($120 sale + $15 tip), [2] Cash checkout ($65 sale, $100 tendered),
    /// [3] Add change bill, [4] Finalize & print, [5] Negative validation (wrong change).
    /// Uses UnityEngine.InputSystem.
    /// </summary>
    [RequireComponent(typeof(CashRegisterStationBridge))]
    public class CashRegisterTestDriver : MonoBehaviour
    {
        [Header("Test Values")]
        [Tooltip("Sale total for card channel test")]
        [SerializeField] private decimal cardSaleTotal = 120m;
        [Tooltip("Tip for card channel test")]
        [SerializeField] private decimal cardTip = 15m;
        [Tooltip("Sale total for cash channel test")]
        [SerializeField] private decimal cashSaleTotal = 65m;
        [Tooltip("Cash tendered by customer for cash test")]
        [SerializeField] private decimal cashTendered = 100m;

        private CashRegisterStationBridge _bridge;
        private Guid _testCustomerId;
        private bool _sessionActive;
#if ENABLE_INPUT_SYSTEM
        private UnityEngine.InputSystem.Keyboard _kb;
#endif

        private void Awake()
        {
            _bridge = GetComponent<CashRegisterStationBridge>();
            _testCustomerId = Guid.NewGuid();
        }

        private void OnEnable()
        {
#if ENABLE_INPUT_SYSTEM
            _kb = UnityEngine.InputSystem.Keyboard.current;
#endif
        }

        #region Inspector Buttons

        [ContextMenu("Start Card Checkout ($120 sale + $15 tip)")]
        public void StartCardCheckout()
        {
            _bridge.StartCheckout(cardSaleTotal, cardTip, PaymentChannel.ContactlessPOS);
            _sessionActive = true;
            Debug.Log($"[CashRegisterTestDriver] Card checkout started: sale=${cardSaleTotal}, tip=${cardTip}, total=${cardSaleTotal + cardTip}");
        }

        [ContextMenu("Start Cash Checkout ($65 sale, $100 tendered)")]
        public void StartCashCheckout()
        {
            _bridge.StartCheckout(cashSaleTotal, 0m, PaymentChannel.Cash, cashTendered);
            _sessionActive = true;
            Debug.Log($"[CashRegisterTestDriver] Cash checkout started: sale=${cashSaleTotal}, tendered=${cashTendered}, change due=${cashTendered - cashSaleTotal}");
        }

        [ContextMenu("Add Change Bill")]
        public void AddChangeBill()
        {
            if (!_sessionActive || _bridge.ActiveSession == null) return;
            var s = _bridge.ActiveSession;
            decimal remaining = s.ChangeDue - s.AssembledChange;
            if (remaining <= 0)
            {
                Debug.Log("[CashRegisterTestDriver] Change already exact.");
                return;
            }

            // Add the largest standard denomination that does not overshoot
            decimal[] bills = { 50m, 20m, 10m, 5m, 1m };
            foreach (var bill in bills)
            {
                if (bill <= remaining + 0.001m)
                {
                    _bridge.AddChangeBill(bill);
                    Debug.Log($"[CashRegisterTestDriver] Added ${bill} bill. Assembled: ${s.AssembledChange}, due: ${s.ChangeDue}, remaining: ${s.ChangeDue - s.AssembledChange}");
                    return;
                }
            }
            Debug.Log("[CashRegisterTestDriver] No bill fits remaining change.");
        }

        [ContextMenu("Finalize & Print Receipt")]
        public void FinalizeCheckout()
        {
            if (!_sessionActive) return;
            _bridge.FinalizeCheckoutAndPrint(_testCustomerId, hasActiveGraffiti: false);
            _sessionActive = false;
            Debug.Log($"[CashRegisterTestDriver] Checkout finalized. Wallet balance: ${GameCompositionRoot.Instance?.WalletRepository?.GetWallet()?.Balance}");
        }

        [ContextMenu("Negative Validation: Wrong Change ($30 instead of $35)")]
        public void NegativeValidation()
        {
            // Start cash checkout with $35 due, assemble only $30, attempt finalize -> must fail
            _bridge.StartCheckout(65m, 0m, PaymentChannel.Cash, 100m);
            _sessionActive = true;
            _bridge.AddChangeBill(20m);
            _bridge.AddChangeBill(10m);
            Debug.Log($"[CashRegisterTestDriver] Negative test: assembled ${_bridge.ActiveSession?.AssembledChange}, due ${_bridge.ActiveSession?.ChangeDue}");
            _bridge.FinalizeCheckoutAndPrint(_testCustomerId, hasActiveGraffiti: false);
            _sessionActive = false;
            Debug.Log("[CashRegisterTestDriver] Negative validation attempted. Expect failure log from bridge.");
        }

        #endregion

        private void Update()
        {
#if !ENABLE_INPUT_SYSTEM
            return;
#endif
            if (_kb == null) return;

            if (_kb.digit1Key.wasPressedThisFrame) StartCardCheckout();
            if (_kb.digit2Key.wasPressedThisFrame) StartCashCheckout();
            if (_kb.digit3Key.wasPressedThisFrame) AddChangeBill();
            if (_kb.digit4Key.wasPressedThisFrame) FinalizeCheckout();
            if (_kb.digit5Key.wasPressedThisFrame) NegativeValidation();
        }
    }
}