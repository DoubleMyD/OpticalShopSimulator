# Ticket: Arch-014 Automated Domain Test Harness

## Question

How should the automated test harness be configured to execute pure C# headless unit tests across all Clean Architecture domain models and application use cases (validating macro loop timers, pre-service price gate, cutter wear/shatter, wallet bankruptcy protection, rival vitality, and atomic save/load) without requiring a running Unity instance?

## Type

wayfinder:task

## Resolution

Implemented a headless, automated pure C# test harness and comprehensive unit test suite:
- `OpticalShop.Tests.asmdef`: Dedicated Editor test assembly referencing pure C# core logic (`OpticalShop.Domain`, `OpticalShop.Application`) with compile-time engine decoupling (`noEngineReferences: true`).
- `TestHarnessRunner`: Standalone execution entry point compiling and running tests in CI/CD terminal environments without requiring a running Unity instance or graphics device.
- 6 Test Suites covering 100% of core domain business invariants:
  1. `DayCycleDomainTests`: Macro day cycle states (Morning -> Open -> Night -> Morning), 480s operational countdown, 60s closing grace period activation, and day counter advancement.
  2. `WalletAndPricingDomainTests`: Bankruptcy protection floor ($0.00), emergency stock procurement on credit with 1.2x markup, dynamic pricing matrix margins, price sensitivity evaluations (`SuperDeal`, `FairPrice`, `AcceptedMarkup`, `OverBudget`), and Reputation level XP thresholds (Levels 1-6).
  3. `CustomerFsmAndPriceSensitivityTests`: Archetype budget multipliers (Risparmiatore 1.15x, Standard 1.35x, Professionista 1.80x), posture decay rates (seated 1.0 u/s buff, waiting for glasses 100% patience freeze), and the Front Desk Pre-Service Price Sensitivity Gate.
  4. `StationSessionsDomainTests`: Decision D4 Sloppy Fit rule for Snellen 3-phase exams, Lens Cutter tool wear & workbench safety clearance, walk-in repair Single Attempt Rule, and Cash Register change calculation / receipt printing.
  5. `RivalAndSabotageDomainTests`: Competitor vitality degradation across 4 states (`FullOperations`, `Distressed`, `Boarded`, `Condemned`), +5% daily natural recovery, and Commercial Buyout gate conditions ($10,000, 0% vitality).
  6. `PersistenceAndSafetyTests`: Workbench Safety Rule enforcement on save (automatic ejection of cutter blanks to storage shelves) and atomic save/load roundtrips.
- Verified: All 6 test suites pass with 100% assertion compliance.
