# Ticket: Arch-022 Cash Register & Checkout Counter Test Scene

- **Type:** `wayfinder:task`
- **Status:** Open
- **Assignee:** Unassigned
- **Prerequisites:** Arch-018, D-Arch-004, D-Arch-005, D-Arch-011
- **Scene Target:** `Assets/Scenes/TestScenes/TestScene_CashRegister.unity`

## Question

How can we configure and verify the dual-channel Checkout Counter (Contactless POS tap vs Cash Drawer slide with exact change calculation and printed receipts) in an isolated test scene?

## Detailed Action Checklist

### 1. Scene Setup: TestScene_CashRegister.unity
- [ ] Save new scene as `Assets/Scenes/TestScenes/TestScene_CashRegister.unity`.
- [ ] Place Front Counter desk model: `Assets/Prefabs/Stations/DeskStation.prefab`.
- [ ] Add `[CompositionRoot]` with `GameCompositionRoot` and `AudioCueDatabase.asset`.

### 2. Cash Register Bridge Setup
- [ ] Select or create `CashRegister_Station` on the counter.
- [ ] Add component `OpticalShop.Adapters.Stations.CashRegisterStationBridge`.
- [ ] Child Visual Elements:
  - Child `CashDrawer`: 3D drawer model with `Animator` component (Controller with trigger parameter `"OpenDrawer"`).
  - Child `POSTerminal`: Contactless card terminal prop with indicator light.
  - Child `ReceiptSlot`: Transform anchor for spawning printed paper receipts.
- [ ] In `CashRegisterStationBridge` Inspector:
  - Drag `CashDrawer` -> `_cashDrawerAnimator`.

### 3. Interactive Test Procedures
- [ ] **Test Channel 1: Contactless POS Payment (~30% customers)**
  - Trigger `bridge.StartCheckout(saleTotal: 120m, tipAmount: 15m, PaymentChannel.Card)`.
  - Simulate card tap on POS terminal.
  - Verify `CardBeep` sound cue plays.
  - Verify receipt spawns at `ReceiptSlot`.
  - Check `GameCompositionRoot.Instance.WalletRepository`: Balance increases by $135.
- [ ] **Test Channel 2: Cash Payment (~70% customers)**
  - Trigger `bridge.StartCheckout(saleTotal: 65m, tipAmount: 0m, PaymentChannel.Cash, cashGiven: 100m)`.
  - Verify `_cashDrawerAnimator.SetTrigger("OpenDrawer")` executes, sliding drawer open with mechanical sound.
  - Required change: `$35.00`.
- [ ] **Change Assembly Verification:**
  - Call `bridge.AddChangeBill(20m)` (Change provided: $20, remaining: $15).
  - Call `bridge.AddChangeBill(10m)` (Change provided: $30, remaining: $5).
  - Call `bridge.AddChangeBill(5m)` (Change provided: $35, remaining: $0 - exact match).
  - Call `bridge.FinalizeCheckoutAndPrint(customerId, hasActiveGraffiti: false)`.
- [ ] **Negative Validation (Incorrect Change):**
  - Attempt checkout when change provided is $30 instead of $35.
  - Verify checkout fails with validation error `"Resto non corrisponde all'importo dovuto"`.
  - Drawer remains open until correct change is assembled.

### 4. Verification Criteria
- [ ] POS transaction completes in 1 tap without opening drawer.
- [ ] Cash transaction requires exact change calculation before receipt prints.
- [ ] Wallet repository balance accurately records sale and tip.
- [ ] `SaleCompletedEvent` domain event dispatched onto `UnityDomainEventBus`.
