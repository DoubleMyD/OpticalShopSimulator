# 04 — Test harness upgrade: what verification the migration needs

Type: task
Status: resolved — execution in progress (Claude, 2026-12-11)

## Question

Current test setup: pure-C# hand-rolled harness (`Assets/Tests/`, `noEngineReferences: true`, references Domain+Application only, 6 suites, zero `[Test]` attributes, `TestHarnessRunner.Main()` console entry). No coverage for Application use cases beyond domain, no Adapters coverage, no Unity Test Framework.

Record facts:
1. Can the current harness actually run? (no .csproj evidence checked; is there a runner script / how is `TestHarnessRunner.Main()` invoked?)
2. What would migration verification need: use-case-level tests (would need references to Adapters or mocked ports), event-bus tests, or just more domain coverage?
3. Would Unity Test Framework (NUnit) be the right upgrade, or keep the hand-rolled console harness? Note the asmdef is Editor-only with noEngineReferences — adding Unity Test Framework would change that.
4. Which existing suites cover which legacy subsystems (so the map can reuse them as regression nets during migration)?

## Answer

Resolved by AFK subagent (2026-12-09). Facts verified against the working tree.

### 1. Can the harness actually run? — Compiles YES, runs NO.

- `Assets/Tests/TestHarnessRunner.cs` has `public static int Main(string[])`, but the Unity-generated `OpticalShop.Tests.csproj` (repo root) is `OutputType: Library`, `TargetFramework: netstandard2.1`, `NoStdLib:true`. It is a Unity-managed file ("do not modify").
- `dotnet build OpticalShop.Tests.csproj` → **succeeds, 0 errors / 0 warnings** (dotnet 10.0.401 available). Emits `Temp/bin/Debug/OpticalShop.Tests.dll`.
- `dotnet run --project OpticalShop.Tests.csproj` → **fails**: "current OutputType is 'Library'" — a library TFM is not executable. There is **no `.sln`**, **no Exe csproj**, and **no Unity `[MenuItem]` that calls `Main()`**. The only Editor menu is `OpticalShop/Setup Arch-019 Day Cycle Test Scene` (builds a scene; does not run the harness).
- **Conclusion:** `Main()` is effectively dead code today. It cannot be invoked via `dotnet run`, and Unity never executes it. The only ways to actually run it are (a) load the built DLL under `mono`/`dotnet exec` manually, or (b) add a separate Exe runner project / convert to NUnit (see §5). The harness is a compile-time-only assertion net, not a runnable suite.

### 2. Coverage matrix (24 hand-rolled test methods, zero `[Test]`, each suite has a private `Assert(bool,msg)` that throws)

| Suite | File | Tests | Clean-side types exercised | Mocks/Ports used |
|---|---|---|---|---|
| DayCycle | `DayCycle/DayCycleDomainTests.cs` | 5 | `Domain.DayCycle.DayCycle`, `DayPhase`, operational timer, grace window, `AdvanceToNextDay` | none |
| Wallet & Pricing | `Economy/WalletAndPricingDomainTests.cs` | 6 | `Domain.Economy.Wallet` (credit/debit/bankruptcy/`ProcureOnCredit`), `TransactionType`, `PricingMatrix`, `ProductPrice.EvaluateMarketSensitivity`, `ReputationEngine` (XP/levels) | none |
| Customer FSM & Price Sensitivity | `Customers/CustomerFsmAndPriceSensitivityTests.cs` | 3 | `CustomerArchetype`, `CustomerGenerator`, `Patience` (decay/seated/frozen), `CustomerStateId`, `Customer.EvaluatePriceAtDesk`, `PriceSensitivityCategory`, `CustomerOrderRequest` | none |
| Station Sessions | `Stations/StationSessionsDomainTests.cs` | 5 | `SnellenExamSession`+`Prescription`+`ExamPhase` (fit rules), `LensCutterSession`+`TestinaHead` (wear/safety clear), `RepairBenchSession` (single-attempt), `CashRegisterSession` (change/receipt) | none |
| Rival & Sabotage | `Rival/RivalAndSabotageDomainTests.cs` | 4 | `Domain.Rival.RivalShop` (vitality/states/recovery/`AcquireShop`), `RivalVitalityState` | none |
| Persistence & Safety | `Persistence/PersistenceAndSafetyTests.cs` | 1 | **`Application.UseCases.Persistence.SaveGameUseCase`** (only Application-level test) | **`MockStoragePort` (`ISaveStoragePort`), `MockWorkbenchSafetyService`, `SimpleJsonSerializer`, + 5 repo doubles** (`IDayCycleRepository`, `IWalletRepository`, `IReputationRepository`, `IPricingRepository`, `IRivalShopRepository`) |

The Persistence suite is the **only** place with port mocks and the **only** Application-layer coverage. It establishes the mocking precedent (in-memory dictionary storage, throwaway serializer) that new use-case tests would reuse.

### 3. What's missing for migration verification

- **Application use-case tests: 1 of 19 covered.** `SaveGameUseCase` is tested; the other 18 (`OpenShop`, `AdvanceDay`, `TickOperationalClock`, `ProcessSaleTransaction`, `UpdateProductPrice`, `GetEconomicStatus`, `EvaluateCustomerPrice`, `TickCustomerPatience`, `TransitionCustomerState`, `SpawnCustomer`, `ExecuteRepairMinigame`, `ProcessLensCutProgress`, `FinalizeCashRegisterCheckout`, `ExecuteNightSabotage`, `DismissBouncer`, `CleanGraffiti`, `ProcessOvernightRivalTurn`, `LoadGame`) have **zero** tests. They need port mocks like the Persistence suite already uses.
- **Event-bus tests: none.** `IDomainEventBus` / `Adapters/Events/UnityDomainEventBus.cs` and the `*DomainEvent` types (`DayCycleEvents`, `RivalDomainEvents`, `CustomerDomainEvents`, etc.) are never asserted. No suite verifies an event is raised/consumed.
- **Adapter tests: none.** Entire `Adapters/` tree (Audio, UI, Inventory, Repositories, Services, Composition) is untested by this harness.
- **Legacy subsystems with NO clean-side coverage:** `InventoryManager` (only `InventoryDomainEvents` exists, no clean domain logic or test), **audio** (`Adapters/Audio/*` — interactive `AudioTestRunner` MonoBehaviour is a manual hotkey demo, not an automated test), and **events** (event bus). Note `PhaseManager`, `EconomyManager`, `CustomerManager` (legacy) *do* have clean-side equivalents that ARE tested (DayCycle, Wallet/Economy, Customers) — but there is **no bridge/regression test** proving legacy and clean behave identically during migration; the clean tests validate the new side only.
- **Interactive "test runners" are not automated tests:** `DayCycleTestRunner.cs` and `AudioTestRunner.cs` (Adapters) are MonoBehaviour hotkey/visual demos driven by the two scene builders — manual, not CI-runnable.

### 4. Unity Test Framework option — already installed, zero new deps

- `Packages/manifest.json` already includes **`com.unity.test-framework: 1.6.0`**. The generated csproj already references `nunit.framework.dll` (`com.unity.ext.nunit`) and `UnityEngine.TestRunner.dll` / `UnityEditor.TestRunner.dll` — i.e. NUnit + the runner are compiled into the project today.
- `Assets/MCPForUnity/Editor/Services/TestRunnerService.cs` already drives Unity's `ITestRunnerApi` (the Editor Test Runner), proving the runner API is wired and usable.
- **Current asmdef** (`Assets/Tests/OpticalShop.Tests.asmdef`): `includePlatforms:[Editor]`, `noEngineReferences:true`, references `OpticalShop.Domain` + `OpticalShop.Application` only, `autoReferenced:false`. It does **not** reference the test framework, which is why the 6 suites use hand-rolled `Assert` instead of `[Test]`/`NUnit.Assert`.
- **Switching to NUnit/Unity Test Framework requires:** (1) add `"UnityEngine.TestRunner"` + `"UnityEditor.TestRunner"` to the asmdef `references`, and set `"precompiledReferences":["nunit.framework.dll"]` (or rely on the test-framework assembly defs); (2) convert each `private static void Test*()` + `Assert(bool,msg)` into `[Test] public void` + `NUnit.Framework.Assert.*` (mechanical, ~24 methods); (3) delete `TestHarnessRunner.Main()` — the Editor Test Runner / `dotnet test`-style batchmode replaces it. `noEngineReferences:true` can stay for pure-domain tests (NUnit tests don't require UnityEngine), so domain coverage stays engine-independent; only tests that need the engine would drop that flag.
- **No existing project `[Test]`/NUnit test files exist** — the only `NUnit`/`TestTools` hits are the MCP `TestRunnerService` infrastructure, not tests.

### 5. Recommendation — adopt Unity Test Framework (NUnit); keep domain tests engine-independent

Migrate to the Unity Test Framework rather than keep the hand-rolled console harness. The factual basis: the framework is **already installed** (`com.unity.test-framework 1.6.0`), NUnit and the runner assemblies are **already compiled and referenced**, and MCPForUnity already drives the Editor Test Runner API — so migration adds **no new dependency**, only an asmdef reference and a mechanical `[Test]` conversion of 24 methods. The hand-rolled harness has no runner and, as shown in §1, **cannot even be executed** (`OutputType: Library`); its `Main()` is dead code, so "keep the console harness" means maintaining a suite that only ever compile-checks. NUnit gives a real runner (Editor Test Runner UI + batchmode for CI), per-test granularity, and standard assertions for free. Keep `noEngineReferences:true` on the pure Domain/Application suites so migration tests stay fast and engine-free; the mocking precedent in `PersistenceAndSafetyTests` (in-memory `ISaveStoragePort`, throwaway serializer, repo doubles) transfers directly to the 18 untested use cases. The one gap NUnit alone won't close is a legacy↔clean regression bridge — that needs new differential tests, not a framework choice.
## Execution log

- 2026-12-11 (step 16, commit 0592e39): hand-rolled suite converted to Unity Test Framework — 24/24 [Test] green.
- 2026-12-11 (step 17, commit c67590c): TestScene_Customers GCR gap closed. Fog claim was stale — scene carried a GameCompositionRoot (Core_Director GO) since initial commit but `_itemCatalog` unwired and no CustomerManager. Wired: GCR `_itemCatalog` = SItemCatalog.asset; CustomerManager GO (Ccasual_Female_K prefab, spawn/departure = Waypoints/SpawnPoint, baseSpawnInterval 3, cap 4, decay 0.05); DeskStation prefab instance + `availableStations`. Note: bare-AddComponent desk Awake NREs (`transactionManager` null) — prefab required. Play-mode verified: GCR init, CustomerManager resolved via GCR, desk+queue present, 0 console errors.
- 2026-12-11: exit-gate TestScenes pass — all 9 TestScene_* opened + play-mode smoke: 0 console errors each. (No per-scene test runners exist; the "pass" = clean boot. Batchmode `unity test` unnecessary.)
- Unity lesson: `System.Array.CreateInstance(fieldType, n)` inside the pipeline eval context returns a JAGGED array (SetValue silently misbehaves); use `new StationComponent[n]` for typed arrays in eval scripts.
