# WF-003 — Reconcile economy, reputation, and rival balance rules with Master GDD v5.1/v5.2

- Type: `wayfinder:grilling`
- Status: `closed`
- Assignee: Antigravity
- Blocked by: [WF-002 — Establish single source of truth for catalog, pricing, and unlocks](WF-002-single-source-of-truth-for-catalog-pricing-unlocks.md)
- Blocks: [WF-008 — Investigate Level 4 organic rival target hit-rate and catalog-derived simulation](WF-008-level-4-balance-and-catalog-simulation.md)

## Question
Should all Domain, Application, and legacy Station economy/reputation/rival behaviors be brought into strict compliance with Master GDD v5.1/v5.2 (replacing remaining GDD v3.0 formulas and prototype payouts), and are there any intentional prototype deviations to keep?

## Context
Multiple economy, reputation, and rival rules in code and tests currently reflect an older GDD (v3.0) or prototype rules and conflict with Master GDD v5.1/v5.2:
1. **Starting cash & debt (`Wallet.cs`, `InMemoryWalletRepository.cs`, `GameStateSaveData.cs`, `WalletAndPricingDomainTests.cs`):** Code/tests initialize Wallet to `$150.00`; GDD Sections 3 & 20.1 specify `$250.00`. `Wallet.ProcureOnCredit` only permits credit when `Balance <= 0` and records a $0 wallet transaction without tracking `OutstandingCreditDebt` or applying the GDD Section 3 shortfall rule (cash applied at face value, only shortfall marked up `1.2x` into `OutstandingCreditDebt`, restricted to emergency Plastic Frames / Clear Lenses).
2. **Reputation XP & level rules (`ReputationEngine.cs`, `SnellenTestStation.cs`):**
   - `ReputationEngine.Levels` lists old v3.0 traffic (`6, 10, 14, 18, 24, 30`) and target revenue (`$150..$961.46`) instead of GDD Section 11 (`5, 7, 9, 11, 13, 16` and catalog-derived `R_target`).
   - `ReputationEngine.AddXP` allows levels to drop (`RecalculateLevel` resets from 0) and applies level-ups immediately during Open Shop, whereas GDD Section 3 specifies level never decreases, negative XP deltas floor at the current level's threshold, and Open-phase level-ups defer to Night start.
   - `RecordPatrolBrokePenalty` deducts `-50 XP` instead of `-25 XP` (GDD Section 3 & 8).
   - `RecordRepairJob` awards `+5 XP` flat instead of `+5 XP` (Loose Screw/Bent Frame) / `+8 XP` (Broken Arm) + `+5 XP` Perfect Repair bonus (GDD Section 3 & 7.3).
   - `SnellenTestStation.HandleTicketGenerated` awards `$250` / `$100` cash and `15` / `8` XP directly upon completing the eye exam (`TransactionType.EyeExam`), whereas GDD Sections 3 & 7.1 pay `$0` for the exam itself and award `+50% Cash Tip` + `+15 XP` at checkout.
3. **Price sensitivity boundaries (`Customer.cs`, `ProductPrice.cs`):**
   - Super Deal uses `< 0.90m * Psug` instead of `<= 0.90m * Psug` (GDD Section 3 & 6).
   - `Customer.EvaluatePriceAtDesk` includes `ImpulseAccessoryId` in `suggestedTotal` and `QuotedPriceTotal`, whereas GDD Sections 6 & 7.4 exclude impulse accessories from the Front Desk `Budget Max` gate.
   - `AcceptedMarkup` applies `-15%` of current patience (`ApplyPercentagePenalty(0.15f)`) instead of `-15` patience units (GDD Section 6).
4. **Rival & sabotage mechanics (`RivalShop.cs`, `SabotageOperation.cs`, `IncomingAttack.cs`, `EconomicBalanceModel.cs`, `ExecuteNightSabotageUseCase.cs`, `ProcessOvernightRivalTurnUseCase.cs`, `DismissBouncerUseCase.cs`):**
   - Competitor named `"Luce & Visione Megastore"` instead of `"LuxOptic Corp"`; `LabMachineTampering` instead of `"Swap Display Lenses"`; enum names `FullOperations`/`Distressed`/`Boarded`/`Condemned` vs `Thriving`/`Struggling`/`Failing`/`Bankrupt`.
   - `EconomicBalanceModel` uses `150 * 1.45^(L-1)` instead of GDD Section 11 catalog-derived `R_target = 0.90 * R_expected` based on actual spawned optical and repair counts.
   - `ExecuteNightSabotageUseCase` deducts cash up front and rolls catch risk immediately in the Laptop UI instead of GDD Section 8 Decision D26 (transient session authorization flag; cost and one-time `SabotageCompleted[id]` commit only upon 3D execution completion) and uses old catch fine (`30% min $50`, `-50 XP`) instead of `min(wallet, clamp(20% of wallet, $30, $250))` and `-25 XP`.
   - `ProcessOvernightRivalTurnUseCase` unconditionally adds `+5%` recovery (ignoring `R_target` and completed sabotage), has no 2-day cooldown (`CurrentDay - LastIncomingAttackDay >= 2`) or Day 1 protection, rolls Graffiti and Bouncer independently with old probabilities (`40%/25%` and `20%/10%`) instead of 40% total at Morning start (`60%` Graffiti / `40%` Promoter when Thriving; `100%` Graffiti when Struggling), and uses `$150` Shady Contact (`$100` in GDD §8), `1.5x` graffiti patience (`1.25x` in GDD §6/§8), and `0.5x` bouncer spawn (`30%` optical suppression in GDD §8/§11).

## Resolution
**Approved Economy, Reputation & Rival Balance Reconciliation (2026-12-13):**
1. **Strict Master GDD v5.1 Compliance for Wallet, Reputation & Price Gate:**
   - **Wallet:** Set starting balance to `$250.00` (GDD §§3, 20.1) and implement `OutstandingCreditDebt` tracking with `1.2x` markup on the shortfall only (cash applied at face value first), restricted to emergency Plastic Frames and Clear Lenses.
   - **ReputationEngine:** Update `Levels` traffic (`5, 7, 9, 11, 13, 16`), enforce no de-leveling (floor negative XP at current level threshold), defer Open-phase level-ups to Night start, set `$0` patrol fallback penalty to `-25 XP`, and award repair XP per GDD §7.3 (`+5`/`+8` + `+5` 1st-attempt Perfect Repair bonus).
   - **Price Gate:** Use `<= 0.90 * P_sug` for Super Deal, exclude impulse accessories from Front Desk `Budget Max` checks, and apply `-15` patience units (floored at `0`) on `AcceptedMarkup`.
2. **Remove Direct Exam-Chair Payouts:** Remove the `$250`/`$100` cash & XP payout (`TransactionType.EyeExam`) from `SnellenTestStation.HandleTicketGenerated`; optical revenue, `+50%` Perfect Fit cash tip (on eligible prices), and `+15 XP` are awarded at Checkout per GDD §§3 & 7.1.
3. **Strict Master GDD §§8–11 Compliance for Rival & Sabotage:**
   - Rename rival to `LuxOptic Corp`, `LabMachineTampering` to `Swap Display Lenses`, and align vitality states (`Thriving`, `Struggling`, `Failing`, `Bankrupt`).
   - Replace `150 * 1.45^(L-1)` in `EconomicBalanceModel` with GDD §11's catalog-derived `R_target(L) = 0.90 * R_expected(L)` using the snapshotted level and actual spawned optical/repair counts.
   - Implement Decision D26 transient session authorization (`SabotageAuthorizedTonight[id]`) with cash deduction and one-time `SabotageCompleted[id]` commit only upon 3D execution completion; catch fine `min(wallet, clamp(20% of wallet, $30, $250))` with `-25 XP` fallback; `R_target` & completed-sabotage check before `+5%` overnight recovery; Day 1 protection + 2-day cooldown + `40%` single-attack Morning roll (`60%` Graffiti / `40%` Promoter when Thriving, `100%` Graffiti when Struggling); `$100` Shady Contact, `1.25x` graffiti patience, and `30%` optical Promoter suppression.
4. **Test Alignment:** Update outdated EditMode tests (`WalletAndPricingDomainTests`, `RivalAndSabotageDomainTests`) to verify GDD v5.1/v5.2 rules during implementation.

**Rationale:** Eliminates all remaining GDD v3.0 formulas and prototype payout artifacts, ensures internal economic consistency (GDD §18), and unblocks [WF-008 — Investigate Level 4 organic rival target hit-rate and catalog-derived simulation](WF-008-level-4-balance-and-catalog-simulation.md).

## Evidence
- Master GDD Sections 3, 6, 7.1, 7.3, 7.4, 8, 9, 10, 11, 13, 17 (D8, D11, D14–D16, D21, D26), 20.1, 20.6
- `Assets/Scripts/Runtime/Domain/Economy/Wallet.cs`, `ReputationEngine.cs`, `EconomicBalanceModel.cs`, `ProductPrice.cs`
- `Assets/Scripts/Runtime/Domain/Customers/Customer.cs`
- `Assets/Scripts/Runtime/Domain/Rival/RivalShop.cs`, `SabotageOperation.cs`, `IncomingAttack.cs`
- `Assets/Scripts/Runtime/Application/UseCases/Rival/ExecuteNightSabotageUseCase.cs`, `ProcessOvernightRivalTurnUseCase.cs`, `DismissBouncerUseCase.cs`
- `Assets/Scripts/Runtime/Stations/SnellenTest/SnellenTestStation.cs`
- `Assets/Tests/Economy/WalletAndPricingDomainTests.cs`, `Assets/Tests/Rival/RivalAndSabotageDomainTests.cs`
