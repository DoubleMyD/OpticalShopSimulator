# WF-008 — Investigate Level 4 organic rival target hit-rate and catalog-derived simulation

- Type: `wayfinder:research`
- Status: `closed`
- Assignee: Antigravity
- Blocked by: [WF-002 — Establish single source of truth for catalog, pricing, and unlocks](WF-002-single-source-of-truth-for-catalog-pricing-unlocks.md), [WF-003 — Reconcile economy, reputation, and rival balance rules with Master GDD v5.1/v5.2](WF-003-economy-reputation-and-rival-balance-reconciliation.md)
- Blocks: none

## Question
Once the catalog-derived `R_target(L) = 0.90 * R_expected(L)` model and GDD Section 20.2 archetype/SKU weights are implemented deterministically in Domain, does a multi-seed simulation reproduce the GDD Section 20.16 calibration results (including the Level 4 50% hit-rate exception in the 95%-served / 20%-Sloppy-Fit scenario), and what minimal weight or target adjustments satisfy the ≥65% validation target?

## Context
- Master GDD Section 18 & 20.16 and `docs/project/OPTICAL_SHOP_TEST_PROFILE.md` explicitly flag an open balance exception:
  - *"Level 4 reaches only a 50% organic target hit rate in the 95%-served / 20%-Sloppy-Fit simulation, below the 65% minimum validation target. This is an open balance issue, not a resolved parameter; tune and re-simulate the Level 4 SKU/archetype weights before calling the economy fully validated."*
- Currently, `EconomicBalanceModel.cs` does not even implement the catalog-derived formula of GDD Section 11 (it uses `150.00 * (1 + 0.45)^(L - 1)`), and `CustomerGenerator.cs` does not implement GDD Section 20.2's level-scaled archetype weights or SKU weights.
- Rules in `AGENTS.md` and `OPTICAL_SHOP_TEST_PROFILE.md` forbid inventing replacement SKU weights without matching the GDD simulation model and recording seed sets, run counts, assumptions, and metric distributions.

## Resolution
**Verified Simulation Results & Approved Balance Strategy (2026-12-16):**

### 1. Simulation Evidence (per `OPTICAL_SHOP_TEST_PROFILE.md`)
- **Code revision:** `f57181823e6ba050cbecf0320e6f26204d7bde6e` (`Clean-Architecture-Unification`)
- **Configuration version:** Master GDD v5.1 / Addendum v5.2 (`docs/optical_shop_simulator_master_gdd_v5_2_personas_audit.md` §§4, 7.1, 7.3, 11, 13, 18, 20.2, 20.16), `TargetFactor F = 0.90`
- **PRNG & Seed set:** `.NET System.Random` (`seed + level * 100`), 5 seeds `{ 42, 1337, 2026, 9001, 31415 }` × `15,000` simulated days per seed = **`75,000` days per level**
- **Scenario assumptions:** Suggested-retail pricing (`P_configured = P_sug`); baseline roster `N_base = { 5, 7, 9, 11, 13, 16 }` with `N_repair = round(N_base * 0.20, AwayFromZero)` and `N_optical = N_base - N_repair`; independent per-customer walkout survival (`100%`, `95%`, `90%`) and Sloppy Fit rate (`0%`, `20%`, `30%`, discounting optical orders to `max(P_wholesale, 0.90 * P_sug)`); tips/impulse/surcharges excluded from Core Service Revenue per GDD §11.
- **Planned automated test entry point:** `OpticalShop.Tests.Economy.EconomyBalanceSimulationTests` (pure C# EditMode suite in `OpticalShop.Tests`).

### 2. Baseline Verification vs Master GDD §20.16
| Level | `R_target` (`F=0.90`) | Sim Ticket/Exp Ratio (GDD §20.16) | Hit Rate: 100% Served (GDD) | Hit Rate: 95% Served + 20% Sloppy [Seed Min–Max] (GDD) | Hit Rate: 90% Served + 30% Sloppy (GDD) |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **1** | `$290.25` | `1.000` (`1.000`) | `100.0%` (`100%`) | `80.7%` `[80.2–81.1%]` (`81%`) | `62.7%` (`63%`) |
| **2** | `$537.00` | `1.001` (`1.001`) | `89.2%` (`89%`) | `65.1%` `[64.5–65.8%]` (`65%`) | `46.5%` (`47%`) |
| **3** | `$725.25` | `1.021` (`1.022`) | `92.0%` (`92%`) | `70.1%` `[69.6–70.9%]` (`70%`) | `50.5%` (`50%`) |
| **4** | `$1,175.25` | `0.969` (`0.967`) | `71.8%` (`72%`) | **`50.9%` `[50.8–51.1%]` (`50%`)** | `35.0%` (`35%`) |
| **5** | `$1,482.00` | `0.993` (`0.993`) | `79.6%` (`79%`) | **`58.1%` `[57.6–58.8%]` (`58%`)** | `40.8%` (`40%`) |
| **6** | `$1,905.00` | `1.019` (`1.020`) | `88.8%` (`89%`) | `67.3%` `[66.9–67.8%]` (`67%`) | `47.3%` (`47%`) |

- **Analytical root cause:** At Level 4, Acetate Frames (`$160`, vs `$45`/`$85`) unlock, raising the uniform benchmark frame mean to `$96.67`, while GDD §20.2 weights (`35%` Budget `55/30/15`, `45%` Standard `30/45/25`, `20%` Professional `15/40/45`) yield a `25.50%` Acetate share (`35.75%` T1, `38.75%` T2) and a `$89.825` runtime frame mean (`-$6.84` per optical customer, only partially offset by `+$2.31` on 2-tier lenses). Both Level 4 (`50.9%`) and Level 5 (`58.1%`) sit below GDD §18's `65–80%` organic hit-rate validation target.

### 3. Candidate Adjustments Recorded for Future Playtest/Balance Pass
- **Candidate A2 (3-tier Frame weights only: Budget `45/35/20`, Standard `25/45/30`, Professional `10/35/55`, `F = 0.90`):** Raises 95%-served / 20%-Sloppy-Fit hit rates to **Lv4 `65.2%` `[64.8–65.5%]`**, **Lv5 `70.1%` `[69.5–70.7%]`**, and **Lv6 `79.1%` `[78.8–79.3%]`**, placing every level inside `65–81%` without changing `F` or 1/2-tier weights.
- **Candidate C (`TargetFactor F = 0.85` globally, unchanged §20.2 weights):** Yields Lv1 `81.5%`, Lv2 `78.4%`, Lv3 `82.7%`, **Lv4 `66.6%`**, **Lv5 `72.8%`**, Lv6 `81.4%` (slightly exceeds `80%` at Lv1, Lv3, Lv6).

### 4. Approved Decision
- **Keep GDD §20.2 baseline weights and `F = 0.90` unchanged during code stabilization.** Implement the deterministic catalog-derived `EconomicBalanceModel`, §20.2 `CustomerGenerator` weights, and `EconomyBalanceSimulationTests` in `OpticalShop.Tests` asserting the verified GDD §20.16 baseline first. Defer parameter retuning (using Candidate A2 / C above as starting points) to a post-stabilization playtest & balance pass per Master GDD Addendum v5.2.

## Evidence
- Master GDD Sections 11, 18, 20.2, 20.16, and Addendum v5.2 (`docs/optical_shop_simulator_master_gdd_v5_2_personas_audit.md`)
- `docs/project/OPTICAL_SHOP_TEST_PROFILE.md` ("Known GDD validation concern to verify", "Simulation evidence")
- `Assets/Scripts/Runtime/Domain/Economy/EconomicBalanceModel.cs`
- `Assets/Scripts/Runtime/Domain/Customers/CustomerGenerator.cs`
