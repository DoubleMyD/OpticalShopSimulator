# Optical Shop Simulator — Test Profile

## Authority
The existing Master GDD in the repository is authoritative for exact rules, formulas, timings, prices, thresholds and edge cases. Do not guess constants. When a value is needed, cite the exact GDD section.

## Audit status vocabulary
For each area, classify it as: implemented and verified against GDD; implemented but unverified; partially implemented; missing; conflicting with GDD; or intentionally out of scope.

## Systems to inventory
- **Economy/progression:** cash, revenue, expenses, XP, level progression, unlocks, purchase affordability, price matrix, markup/discount, day-end accounting.
- **Customers/service:** generation/archetypes, FSM transitions, capacity, queues, assignment, patience, grace period, walkouts, completion/payment/satisfaction.
- **Inventory/products:** stock, consumption/replenishment, frame/lens compatibility, product selection, impulse/add-on stock, zero-stock behavior.
- **Stations/minigames:** Snellen test and trial-frame phases; lens cutter, scoring and tool wear; repair bench; checkout/cash register/exact change; cancellation/interruption/reset.
- **Rival/sabotage:** LuxOptic Corp vitality/progression, attack scheduling, authorization, execution, interruption, completion and payment semantics.
- **Day phases/win:** opening, service, closing, night/sleep, phase guards, recovery, unlock matrix, primary and secondary victory conditions.
- **Persistence:** save boundary, temporary file/atomic replacement, load validation/recovery, crash/restart behavior, schema evolution.
- **Presentation/integration:** player interaction/input, UI synchronization, audio definitions/wiring, scene/prefab/ScriptableObject references, lifecycle.

## Known GDD validation concern to verify
The supplied GDD extract reports a Level 4 balance exception: 50% organic rival target hit rate in the 95%-served / 20%-Sloppy-Fit simulation, below the 65% minimum validation target. This is an open issue, not a resolved parameter. Verify the current GDD section and figures before acting. Do not invent replacement SKU weights.

## Test matrix
Create `docs/roadmap/TEST_MATRIX.md` after the audit. For each requirement record GDD section, implementation location, test layer, test name/planned test, status, deterministic setup/seed, observed result and evidence.

## Edge-case prompts (not claims of defects)
Check exact patience/grace thresholds; invalid FSM transitions; stock reaching zero mid-flow; customer leaving during a minigame; tool wear thresholds; exact-change boundaries; rival attacks at day boundaries; sabotage interrupted at night; authorization versus completion; save interruption before commit; missing/corrupt/old saves; duplicate XP/payment events; reload/restart mid-day.

## Simulation evidence
Record code revision, configuration version, seed or seed set, scenario assumptions, run count, metric distributions, GDD thresholds and reproducible test entry point. Do not tune parameters before confirming the simulation matches the GDD assumptions.
