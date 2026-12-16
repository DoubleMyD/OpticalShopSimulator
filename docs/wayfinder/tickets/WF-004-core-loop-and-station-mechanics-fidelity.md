# WF-004 — Align core loop, customer flow, and station minigame rules with GDD v5.1

- Type: `wayfinder:grilling`
- Status: `closed`
- Assignee: Antigravity
- Blocked by: [WF-001 — Unify clean architecture domain layer with scene runtime stations and customer FSM](WF-001-dual-architecture-unification-strategy.md)
- Blocks: [WF-009 — Sequence missing MVP subsystems and main-scene cutover](WF-009-missing-mvp-subsystems-scoping-and-cutover.md)

## Question
For each gameplay discrepancy between the existing Domain/Station code and Master GDD v5.1 (customer roster & pool capacity, Snellen exam bands & flow, Lens Cutter testina wear & stress/shatter model, Repair Bench two-strike & tiered fees, and Checkout Cash Register vs Desk Bowl autocomplete), should we migrate all rules to the GDD v5.1 specification or stage any legacy behavior as temporary?

## Context
Observed discrepancies across core loop and station systems:
1. **Day cycle, capacity & customer roster (`DayCycle.cs`, `CustomerManager.cs`, `CustomerRequestGenerator.cs`, `CustomerPatience.cs`, `PatienceDecayCalculator.cs`, `Customer.cs`):**
   - `DayCycle` hardcodes `STORE_CUSTOMER_CAP = 4` and has no `[T]` Early Close trigger when all spawned customers are cleared before 480s.
   - `CustomerManager` spawns indefinitely via `SpawnRoutine()` (`WaitForSeconds`) instead of a finite `Baseline Roster` (`5..16`) scheduled across `[0, 450s]` with Day 1 scripted first 3 customers and `round(N*0.20)` repair quota + 1-active-repair cap.
   - `CustomerRequestGenerator` generates `RequestType.SnellenTest` (exam-only), `RequestType.AccessoryPurchase` (standalone walk-in), and `IsFashionFrame` (skips eye exam), whereas GDD Section 6 states every optical customer goes through `[SnellenExamState]` and accessories are checkout impulse pickups only. It also ignores on-hand stock (`ExitNeutralState` when out of stock) and Professional highest-in-stock lens tier rules.
   - `CustomerPatience` (MonoBehaviour) / `PatienceDecayCalculator` multiply standing decay by `2.0x` (`baseRate * 2.0`) and graffiti by `1.5x`; `Customer.TickPatience` transitions depleted customers to `ExitAngry` (-5 XP semantics in Domain vs -15 XP in `CustomerWorkflowController`) instead of a distinct `ExitWalkout` (-15 XP) vs `ExitNeutral` (0 XP).
2. **Snellen Eye Exam (`SnellenExamSession.cs`, `SnellenTestStepRunner.cs`, `SnellenTestConfig.cs`):**
   - `SnellenExamSession` uses `deltaSphere <= 0.25f` for Perfect Fit (GDD §20.3: exact step), skips modulo 180° axis wrap-around (`180° ≡ 0°`), skips Cylinder/Axis if target cylinders are 0 at Rep 3+, and marks large errors (>0.50 D) as neither Perfect nor Sloppy.
   - `SnellenTestConfig` & `SnellenTestStepRunner` allow wide tolerances (`1.50 D` at Rep 1–2, `5°` axis steps) and fail the exam on tolerance miss (whereas GDD §7.1 D4 guarantees Sloppy Fit never fails the exam).
   - Efficiency upgrades (`Auto-Phoropter`, `Digital Refractor`) pre-sets are not implemented.
3. **Lens Cutter (`Domain.Stations.Cutter.LensCutterSession`, `LensCutterStation.cs`, `Blocks.Gameplay.Stations.LensCutter.LensCutterSession`, `LensCutterConfig.cs`):**
   - Domain `LensCutterSession` has `TestinaHead` (`15/12/10` cuts) but no Tier 2/3 stress bar (`+15%/s`, `+20%/s`, `[Space]` brake `-10%/s` & `0.5x` speed, `100%` immediate shatter, `75%` end-of-cut shatter roll), and `StartCut()` rolls shatter immediately without consuming a cut.
   - Scene `LensCutterStation` / `LensCutterSession` implements a continuous `dS/dt` thermal model with `SetMachineTier` clamped to `1..2`, no `TestinaHead` consumable durability or magnetic tool rack, requires manual pickup/insertion of frame/lens/ticket instead of auto-reserved order tray, and has no spare-lens retry / `ExitNeutralState` cancellation or `Auto-Feed Clamp` upgrade.
4. **Repair Bench (`RepairBenchSession.cs`, `RepairWorkbenchStation.cs`, `RepairWorkbenchSession.cs`, `RepairWorkbenchConfig.cs`):**
   - Both Domain and legacy implementations enforce a **Single Attempt Rule** instead of GDD Section 7.3 **Two-Strike Tolerance** (and 2 passes per attempt on Bent Frame).
   - Fees are flat `$25.00` instead of `$20 / $25 / $35`, without 1st-attempt bullseye (`+25% tip`, `+5 XP`), without Repair Bench T2 (`+30%` target zones, `+$10` Ultrasonic Deep Clean), and legacy `RepairWorkbenchStation` credits cash directly instead of routing customers to `[CheckoutCashRegisterState]`.
5. **Checkout & Cash Register (`CashRegisterSession.cs`, `CashRegisterStationBridge.cs`, `CustomerDeskStation.cs`, `DeskTransactionManager.cs`):**
   - `OpticalShop.unity` uses `BowlComponent` + `DeskTransactionManager` auto-complete (which multiplies price by `1.5x` on Perfect Fit in `LensCutterSession`/`DeskTransactionManager` instead of applying Sloppy Fit discount or `+50%` Tip on eligible prices!).
   - `CashRegisterSession` lacks GDD §20.9 cash-offer step roll, impulse add-on trigger (45% / 65%, 0% on Accepted Markup), and `Smart Register` one-click exact change, and `CashRegisterStationBridge` is not wired into `OpticalShop.unity`.

## Resolution
**Approved Core Loop & Station Mechanics Alignment (2026-12-13):**
Adopt full Master GDD v5.1 rules across all customer flow and station minigames (migrated via the strangler delegation pattern approved in [WF-001](WF-001-dual-architecture-unification-strategy.md)):
1. **Customer Roster, Capacity & Exit States (GDD §§2, 6, 20.2):** Replace infinite `SpawnRoutine` with a finite `Baseline Roster` (`5..16`) scheduled in `[0, 450s]`, `round(N*0.20)` repair quota + 1-active-repair cap, dynamic `StoreCap` (`4 -> 6 -> 8` via seating expansions), Day 1 scripted first 3 customers, mandatory Snellen exam for all optical orders (retiring `SnellenTest`-only, standalone `AccessoryPurchase`, and `IsFashionFrame` requests), `1.25x` graffiti patience, and distinct `ExitWalkout` (`-15 XP`), `ExitNeutral` (`0 XP` out-of-stock), and `ExitAngry` (`-5 XP`) states.
2. **Snellen Eye Exam & Sloppy Fit (GDD §§7.1, 20.3):** Enforce `0.50 D` Sphere exact Perfect Fit, `-0.50..-2.00 D` Cylinder (`±0.25 D` Perfect), `10°` Axis steps modulo `180°` (`180° ≡ 0°`), never fail exam on miss (Sloppy Fit discount applied at Checkout preserving the exact-change proof), plus `Auto-Phoropter` / `Digital Refractor` pre-sets.
3. **Lens Cutter & Repair Bench (GDD §§7.2–7.3, 20.4–20.5):**
   - *Lens Cutter:* Implement `TestinaHead` (`15/12/10` cuts) + magnetic rack, T1 no stress bar, T2/T3 stress (`+15%/s`, `+20%/s`, `[Space]` brake `-10%/s` & `0.5x` speed, `100%` immediate shatter, `75%` end-of-cut shatter roll consuming 1 cut), auto-reserved order tray (replacing manual pickup loading), spare-lens retry / `ExitNeutral`, and `Auto-Feed Clamp`.
   - *Repair Bench:* Implement Two-Strike Tolerance (2 attempts, Bent Frame 2 passes per attempt), `$20 / $25 / $35` fees, 1st-attempt bullseye (`+25%` tip, `+5` XP), T2 `+30%` target zones + `+$10` Ultrasonic Deep Clean, and route completed repairs to Checkout Register.
4. **Checkout & Cash Register (GDD §§7.4, 20.9):** Cut over from `BowlComponent` autocomplete and `1.5x` Perfect Fit multiplier to the Cash Register flow (`$50..10¢` change assembly, `A = (floor(T/step)+1)*step` cash offer, `30%` POS / `70%` Cash, `45%/65%` impulse add-on, `Smart Register`, and Sloppy Fit discount).

**Rationale:** Ensures gameplay, economy, and exact-change guarantees match Master GDD v5.1 end-to-end and unblocks [WF-009 — Sequence missing MVP subsystems and main-scene cutover](WF-009-missing-mvp-subsystems-scoping-and-cutover.md).

## Evidence
- Master GDD Sections 2, 4, 6, 7.1–7.4, 10, 11, 17, 20.2–20.5, 20.7, 20.9
- `Assets/Scripts/Runtime/Domain/DayCycle/DayCycle.cs`
- `Assets/Scripts/Runtime/Customers/CustomerManager.cs`, `CustomerRequestGenerator.cs`, `CustomerWorkflowController.cs`, `Patience/CustomerPatience.cs`, `Domain/Services/PatienceDecayCalculator.cs`
- `Assets/Scripts/Runtime/Domain/Customers/Customer.cs`, `CustomerPatience.cs`
- `Assets/Scripts/Runtime/Domain/Stations/**`
- `Assets/Scripts/Runtime/Stations/SnellenTest/**`, `LensCutter/**`, `RepairWorkbench/**`, `CustomerDesk/**`
- `Assets/Tests/Stations/StationSessionsDomainTests.cs`, `Assets/Tests/Customers/CustomerFsmAndPriceSensitivityTests.cs`
