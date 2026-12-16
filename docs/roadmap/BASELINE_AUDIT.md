# Baseline Audit — Optical Shop Simulator

**Audit date:** 2026-12-13  
**Mode:** Strictly read-only (no game code, tests, assets, scenes, prefabs, ScriptableObjects, packages, or ProjectSettings modified)  
**Authoritative spec:** `docs/optical_shop_simulator_master_gdd_v5_2_personas_audit.md` (Master GDD v5.1 + Persona & Consistency Audit Addendum v5.2)

---

## 1. Repository & Toolchain Baseline (Confirmed Facts)

- **Branch:** `Clean-Architecture-Unification` (`ahead 23` of `origin/Clean-Architecture-Unification`).
- **Pre-existing working tree changes (preserved untouched):**
  - Modified: `Assets/Resources/Fonts & Materials/Kenney_Future_SDF.asset`
  - Deleted in working tree: `Documentation/**` (moved/replaced under `docs/**` prior to this audit)
  - Untracked prior to this audit: `AGENTS.md`, `.agents/skills/wayfinder/`, `docs/`
- **Unity Version (`ProjectSettings/ProjectVersion.txt`):** `6000.4.3f1 (39d1a88d4dd1)`.
- **Key Packages (`Packages/manifest.json`):**
  - `com.unity.test-framework`: `1.6.0`
  - `com.unity.inputsystem`: `1.19.0`
  - `com.unity.ai.navigation`: `2.0.12`
  - `com.unity.cinemachine`: `3.1.2`
  - `com.unity.render-pipelines.universal`: `17.4.0` (`render-pipelines.core` `17.4.0`)
  - `com.unity.pipeline`: `0.7.0-exp.1`
  - `com.unity.ugui`: `2.0.0`
  - `com.unity.timeline`: `1.8.12`
  - `com.unity.visualscripting`: `1.9.11`
  - `com.unity.ai.inference`: `2.6.1`
  - Scoped registry `package.openupm.com`: `com.ivanmurzak`, `extensions.unity`
- **Assembly Definitions (`Assets/Scripts` & `Assets/Tests`):**
  - `Assets/Scripts/Runtime/Domain/OpticalShop.Domain.asmdef` (`noEngineReferences: true`, no references)
  - `Assets/Scripts/Runtime/Application/OpticalShop.Application.asmdef` (`noEngineReferences: true`, references `OpticalShop.Domain`)
  - `Assets/Scripts/Runtime/Adapters/OpticalShop.Adapters.asmdef` (`noEngineReferences: false`, references `OpticalShop.Domain`, `OpticalShop.Application`, `Unity.InputSystem`)
  - `Assets/Tests/OpticalShop.Tests.asmdef` (Editor-only, `noEngineReferences: true`, `overrideReferences: true` with `nunit.framework.dll`, references `UnityEngine.TestRunner`, `UnityEditor.TestRunner`, `OpticalShop.Domain`, `OpticalShop.Application`)
  - Default `Assembly-CSharp` / `Assembly-CSharp-Editor` hold all remaining scripts under `Assets/Scripts/Runtime/{Components,Customers,Economy,Framework,GameEvents,Inventory,Stations}` and `Assets/Scripts/Editor/**`.
- **Scenes & Build Settings (`ProjectSettings/EditorBuildSettings.asset`):**
  - `Assets/Scenes/TestScenes/TestScene_Customers.unity` (`enabled: 1`)
  - `Assets/Scenes/OpticalShop.unity` (`enabled: 0` — disabled in Build Settings!)
  - Additional test scenes under `Assets/Scenes/TestScenes/`: `TestScene_Audio.unity`, `TestScene_CashRegister.unity`, `TestScene_DayCycle.unity`, `TestScene_LaptopHub.unity`, `TestScene_LensCutter.unity`, `TestScene_PhysicalStock.unity`, `TestScene_RepairBench.unity`, `TestScene_Snellen.unity`.
- **Test Execution Status:**
  - `24` NUnit `[Test]` methods exist across 6 EditMode files in `Assets/Tests/`. No PlayMode test assembly exists.
  - **Tests were NOT executed during this session:** `unity test . --mode EditMode` exited with code `6` (`COMMAND_FAILED`) because the project is open in a running Unity Editor (`PID 31996`) and `unity status` returned `STATUS_NO_INSTANCES`.

---

## 2. Architecture & Coupling Analysis

### 2.1 Dual / Parallel Gameplay Architecture (Confirmed Fact)
The repository is mid-way through an architectural migration (`Clean-Architecture-Unification`), leaving **two parallel, partially incompatible implementations**:

1. **Clean Architecture Layer (`OpticalShop.Domain`, `OpticalShop.Application`, `OpticalShop.Adapters`):**
   - Pure C# domain models (`Wallet`, `ReputationEngine`, `PricingMatrix`, `DayCycle`, `Customer`, `CustomerGenerator`, `RivalShop`, `SnellenExamSession`, `LensCutterSession`, `RepairBenchSession`, `CashRegisterSession`).
   - Application use cases and UI presenters (`LaptopHubPresenter`, `FpsHudPresenter`, 5 tab presenters).
   - Unity adapters (`GameCompositionRoot`, `UnityDomainEventBus`, `InMemory*Repository`, `LocalLowSaveStorageAdapter`, `JsonSerializerAdapter`, `InventoryService`, `PhysicalStockAdapter`, `SnellenStationBridge`, `LensCutterStationBridge`, `RepairBenchStationBridge`, `CashRegisterStationBridge`).
2. **Legacy / Active Scene Layer (`Assembly-CSharp`: `Blocks.Gameplay.*`):**
   - `Assets/Scenes/OpticalShop.unity` wires `GameCompositionRoot`, `DayCycleStateCache`, and `FpsHudViewAdapter` from `OpticalShop.Adapters`, **combined with** `Assembly-CSharp` scene scripts: `CustomerManager`, `CustomerDeskStation`, `SnellenTestStation`, `LensCutterStation`, `RepairWorkbenchStation`, `ShopPCStation`, `DoorSignStation`, `OfficeBedStation`, `LobbyChairStation`, `DeliverySpawner`, `FurniturePlacementAddon`.
   - The `*StationBridge` adapters (`SnellenStationBridge`, `LensCutterStationBridge`, `RepairBenchStationBridge`, `CashRegisterStationBridge`) and `PhysicalStockAdapter` are **not** wired in `OpticalShop.unity`; they exist only for test drivers (`*TestDriver`).
   - `LaptopHubViewAdapter` is **not** attached in `OpticalShop.unity`, and `ShopPCStation.OnInteract` (`Assets/Scripts/Runtime/Stations/ShopApp/ShopPCStation.cs` L25–28) is an inert no-op.

### 2.2 Reflection & Untyped `object` Coupling in `GameCompositionRoot` (Confirmed Fact)
Because `OpticalShop.Adapters` cannot reference `Assembly-CSharp`, `GameCompositionRoot` (`Assets/Scripts/Runtime/Adapters/Composition/GameCompositionRoot.cs`) bridges across the assembly boundary via runtime reflection and untyped fields:
- `_itemCatalog` (`UnityEngine.Object`, L38) read via `GetField("itemId")`, `"displayName"`, `"baseCost"`, `"fairPriceMin"`, `"fairPriceMax"`, `"category"` (L180–201).
- `StationCatalog` (`object`, L75) instantiated via `Type.GetType("Blocks.Gameplay.Economy.StationCatalog, Assembly-CSharp")` and `GetMethod("Populate").Invoke(...)` (L205–211).
- `StationQuery` (`object`, L67) instantiated via `Type.GetType("Blocks.Gameplay.Stations.StationQueryService, Assembly-CSharp")` (L215–219).
- `_customerManager` (`MonoBehaviour`, L106) located via `FindFirstObjectByType(Type.GetType("Blocks.Gameplay.Customers.CustomerManager, Assembly-CSharp"))` (L127–130).
- `BindCustomerAnimationAdapter` (L141–158) resolves `CustomerStateMachine` and `CustomerId` via reflection.
- `FpsHudViewAdapter` (`Assets/Scripts/Runtime/Adapters/UI/FpsHudViewAdapter.cs` L59–66) subscribes to `CursorPromptBridge.FocusEnter`/`FocusExit` via reflection (`Type.GetType` + `GetEvent`).

---

## 3. System Inventory (per `OPTICAL_SHOP_TEST_PROFILE.md`)

Status vocabulary: `implemented and verified against GDD` | `implemented but unverified` | `partially implemented` | `missing` | `conflicting with GDD` | `intentionally out of scope`.

| Area | Primary Locations | Audit Status | Key Findings & Evidence |
|---|---|---|---|
| **Economy / Progression** | `Domain/Economy/{Wallet,ReputationEngine,PricingMatrix,ProductPrice,CatalogRegistry,UnlockMatrix,EconomicBalanceModel}.cs`, `Application/UseCases/Economy/*`, `Application/UI/Tabs/*`, `Stations/SnellenTest/SnellenTestStation.cs` | **Conflicting with GDD** | `Wallet` defaults to `$150.00` (GDD §3/§20.1: `$250.00`) and lacks `OutstandingCreditDebt` + shortfall `1.2x` logic. `ReputationEngine` uses GDD v3.0 `Levels` traffic (`6..30`) and revenue (`$150..$961.46`), allows level drops on negative XP, applies level-ups immediately instead of at Night start, awards flat `+5 XP` on repairs, and deducts `-50 XP` on `$0` patrol catch (GDD §3: `-25 XP`). `EconomicBalanceModel` uses `150 * 1.45^(L-1)` instead of GDD §11 catalog-derived `R_target = 0.90 * R_expected`. `SnellenTestStation.HandleTicketGenerated` directly credits `$250/$100` cash + `15/8` XP for the exam itself (GDD §7.1: `$0` direct payout). `ProductPrice` uses `< 0.90` instead of `<= 0.90` for Super Deal. `ShopUpgradesTabPresenter` stores 3 upgrades in an in-memory `HashSet<string>` without persisting or applying them, and lacks the 5 efficiency upgrades, seating expansions, and fixtures. |
| **Customers / Service** | `Domain/Customers/{Customer,CustomerArchetype,CustomerGenerator,CustomerPatience,CustomerOrderRequest}.cs`, `Customers/{CustomerManager,CustomerRequestGenerator,CustomerWorkflowController,Patience/CustomerPatience}.cs`, `Customers/FSM/*`, `Customers/Domain/Services/PatienceDecayCalculator.cs` | **Conflicting with GDD** | Dual FSMs (`Domain.Customers.Customer` vs `CustomerStateMachine`). `CustomerManager` spawns via infinite `WaitForSeconds` loop with fixed `maxConcurrentCustomers = 4` instead of finite Baseline Roster (`5..16` in `[0,450s]`, `round(N*0.20)` repair quota, 1-active-repair cap, `4->6->8` pool capacity, Day 1 scripted 3 customers). `CustomerRequestGenerator` generates exam-only (`SnellenTest`), standalone `AccessoryPurchase`, and exam-skipping `IsFashionFrame` requests (GDD §6: every optical customer takes the exam; accessories are checkout impulse only), ignores stock availability (`ExitNeutralState`), and ignores Professional highest-lens-tier rule. `Customer.EvaluatePriceAtDesk` includes impulse accessory in `BudgetMax` check and applies `-15%` patience instead of `-15` units on Accepted Markup. `CustomerPatience` / `PatienceDecayCalculator` apply `2.0x` standing multiplier and `1.5x` graffiti multiplier (GDD §6/§8: `1.25x` graffiti). `ExitWalkoutState` (-15 XP) and `ExitNeutralState` (0 XP) are not separated from `ExitAngryState` in Domain. |
| **Inventory / Products** | `Data/Economy/Catalog/SItemCatalog.asset`, `Data/Economy/Catalog/Items/*.asset`, `Domain/Economy/{CatalogRegistry,UnlockMatrix}.cs`, `Adapters/Inventory/{InventoryService,PhysicalStockAdapter}.cs`, `Inventory/{DeliverySpawner,DeliveryBox}.cs`, `Stations/Shelves/ShelfInteractable.cs`, `Application/UI/Tabs/StockSuppliesTabPresenter.cs` | **Conflicting with GDD** | `SItemCatalog.asset` defines 12 items (`frame_plastic_square`, `lens_bluecat` typo, etc.) whose `baseCost`, `fairPriceMin..Max` midpoints (`$35`, `$27.50`, `$97.50`, `$7.50`, `$10.50`), and `requiredUnlock` disagree with GDD §4 & §13 and break GDD §7.1's exact-change proof (`P_sug` ending in `$0`/`$5`). `CatalogRegistry.Populate` calls `_itemsById.Clear()`, erasing `testina_*` and `buyout_deed`. `UnlockMatrix` checks `"frame_plastic"` etc., falling through `default: return true` for all 12 SO IDs. `StockSuppliesTabPresenter.SubmitOrder` debits cash without calling `InventoryService.OrderItems` and hardcodes `CurrentShelfStock = 0`. No automatic Morning refill of Countertop Impulse Rack from backroom, no order-confirmation reservation into Lens Cutter tray, and no spare-lens shatter draw / cancel-to-stock. |
| **Stations / Minigames** | `Domain/Stations/{Snellen,Cutter,Repair,CashRegister}/*`, `Adapters/Stations/*`, `Stations/{SnellenTest,LensCutter,RepairWorkbench,CustomerDesk}/*` | **Conflicting with GDD** | **Snellen:** `SnellenExamSession` uses `<= 0.25` sphere perfect tol (GDD §20.3: exact step), lacks mod-180° axis wrap-around, and skips Cyl/Axis if target cyl is 0 at Rep 3+; scene `SnellenTestConfig` uses `1.50 D` Rep 1–2 tol, `5°` axis steps, and fails exam on miss (violating D4). **Lens Cutter:** Domain `LensCutterSession` has `TestinaHead` (`15/12/10` cuts) but lacks T2/T3 stress bar/brake and rolls shatter at `StartCut` without consuming durability; scene `LensCutterStation` uses continuous `dS/dt`, clamps tier to `1..2`, lacks `TestinaHead`/magnetic rack, requires manual pickup insertion, and multiplies price by `1.5x` on Perfect Fit. **Repair Bench:** Both Domain `RepairBenchSession` and scene `RepairWorkbenchSession` enforce Single Attempt Rule (GDD §7.3: Two-Strike Tolerance) and flat `$25` fee (`$20/$25/$35` in GDD §7.3), missing 1st-attempt bullseye (`+25% tip`, `+5 XP`), T2 `+30%` / `+$10` Ultrasonic, and register checkout routing. **Checkout:** `OpticalShop.unity` uses `BowlComponent` + `DeskTransactionManager` autocomplete; `CashRegisterSession` / `CashRegisterStationBridge` are not wired in `OpticalShop.unity` and lack GDD §20.9 cash-offer step roll, impulse trigger (`45%/65%`), and `Smart Register`. |
| **Rival / Sabotage** | `Domain/Rival/{RivalShop,RivalVitalityState,SabotageOperation,IncomingAttack}.cs`, `Application/UseCases/Rival/*`, `Application/UI/Tabs/RivalIntelTabPresenter.cs` | **Conflicting with GDD** (Domain) / **Missing** (3D gameplay) | Competitor named `"Luce & Visione Megastore"` (GDD: `"LuxOptic Corp"`). `LabMachineTampering` vs `"Swap Display Lenses"`. `ExecuteNightSabotageUseCase` debits cash and executes immediately from UI (violating D26: transient authorization flag, cost/completion on 3D success) and uses old catch fine (`30% min $50`, `-50 XP` vs `20% [$30..$250]`, `-25 XP`). `ProcessOvernightRivalTurnUseCase` lacks `R_target` check, 2-day cooldown, Day 1 protection, and single-attack weighting (`40%` roll -> `60%` Graffiti / `40%` Promoter); uses `$150` Shady Contact (`$100` in GDD §8) and `50%` bouncer (`30%` optical suppression). **3D Night Guard patrol, flashlight cone, exterior Sabotage Nodes, Morning Graffiti decals/sponge, and Sidewalk Promoter NPC** are **Missing**. |
| **Day Phases / Win** | `Domain/DayCycle/{DayCycle,DayPhase}.cs`, `Application/UseCases/DayCycle/*`, `Adapters/DayCycle/*`, `Stations/{DoorSign,OfficeBed,Clock}/*` | **Partially implemented** | `Morning -> Open (480s) -> Closing Grace (60s) -> Night -> AdvanceDay` works in Domain (`DayCycle`) and is wired to `DoorSignStation`, `OfficeBedStation`, and `ClockPhaseBridge` via `DayCycleStateCache`. **Missing:** `[T]` Early Close prompt/action, forced walkout cleanup at 540s returning unfinished station items, dynamic `StoreCap` (`4 -> 6 -> 8`), Day 1 onboarding checklist & scripted customers, `[Esc]` Pause menu (clock freeze), and Commercial Buyout ending / Free Play screen (GDD §20.13). |
| **Persistence** | `Domain/Persistence/GameStateSaveData.cs`, `Application/UseCases/Persistence/{SaveGameUseCase,LoadGameUseCase}.cs`, `Adapters/Persistence/{JsonSerializerAdapter,LocalLowSaveStorageAdapter}.cs`, `Adapters/Services/WorkbenchSafetyAdapter.cs` | **Conflicting with GDD** / **Broken at runtime** | `JsonSerializerAdapter` uses `JsonUtility.ToJson`, which serializes **none** of `GameStateSaveData`'s C# auto-properties, `decimal`, or `DateTime` (outputs `{}`). `LocalLowSaveStorageAdapter.SaveAtomic` calls `File.Delete(targetPath)` before `File.Move(tempPath, targetPath)` (non-atomic window, no backup recovery) and saves to `Saves/save_slot_01.json`. `WorkbenchSafetyAdapter` is a logging stub. `GameStateSaveData` omits credit debt, upgrades, inventory, cutter heads, pending orders, tutorial flags, financial report history, `BuyoutComplete`, `LastIncomingAttackDay`, `SabotageCompleted[id]`, and placed furniture layout (GDD §12). |
| **Presentation / Integration** | `Adapters/Composition/GameCompositionRoot.cs`, `Adapters/UI/*`, `Adapters/Audio/*`, `Framework/Addons/{InteractionAddon,FurniturePlacementAddon}.cs`, `Audio/AudioCueDatabase.asset`, `Scenes/OpticalShop.unity` | **Partially implemented** / **Conflicting with GDD** | `GameCompositionRoot` sets `Application.targetFrameRate = 10` (L162). `LaptopHubViewAdapter` is absent from `OpticalShop.unity`; `ShopPCStation` is inert; `LaptopHubViewAdapter` lacks Open-phase Limited Mode. `InteractionAddon.raycastDistance = 5f` (GDD §5: `2.5m`). `FurniturePlacementAddon` uses `0.25m` grid / `45°` rotation (GDD §20.8: `0.5m` / `90°`), leaves cost as `// TODO`, and lacks `NavMeshObstacle` reachability validation. `SoundCueId` has 21 values vs 30 `SoundDef_*` cues in GDD §15; `AudioCueDatabase.asset` duplicates clip GUIDs; `UnityAudioAdapter` lacks `AudioMixerGroup` routing; music system (§20.15), EN/IT localization (§20.14), accessibility (§20.11), and Settings menu (§20.10) are **Missing**. |

---

## 4. Major Technical Risks (Facts vs Hypotheses)

1. **Silent total save-data loss at runtime (Confirmed Fact):** `JsonUtility.ToJson(GameStateSaveData)` drops all auto-properties and `decimal` fields, masked in tests by `SimpleJsonSerializer`. Additionally, `File.Delete` before `File.Move` risks save loss on crash.
2. **10 FPS frame-rate cap in Composition Root (Confirmed Fact):** `GameCompositionRoot.InitializeCompositionRoot()` sets `UnityEngine.Application.targetFrameRate = 10` (`L162`).
3. **Catalog / Unlock silent breakage (Confirmed Fact):** `CatalogRegistry.Populate()` clears `testina_*` and `buyout_deed`, and SO IDs bypass `UnlockMatrix.IsStockUnlocked` via `default: return true`.
4. **Nondeterministic RNG & unisolated static/time state (Confirmed Fact):** Static `new System.Random()` in `CustomerGenerator` and `LensCutterSession` (Domain), plus `UnityEngine.Random` in `CustomerRequestGenerator`, `SnellenTestStation`, `LensCutterSession` (MonoBehaviour), `RepairWorkbenchStation`/`Session`, `PhysicalStockAdapter`, and `DeliverySpawner`. `CatalogRegistry` and static `Active` / static events on `SnellenTestSession`, `LensCutterSession`, and `RepairWorkbenchSession` create order-dependent state leaks.
5. **Broken Laptop stock/upgrade loops (Confirmed Fact):** `StockSuppliesTabPresenter.SubmitOrder` charges cash without enqueuing deliveries in `InventoryService`; `ShopUpgradesTabPresenter` charges cash into a non-persisted `HashSet` with no effect on stations.
6. **Runtime null/reflection fragility (Confirmed Fact / Hypothesis on scene impact):** `GameCompositionRoot` uses `Type.GetType("..., Assembly-CSharp")` and `object` casts. *Hypothesis:* renaming or moving any of those types or namespaces breaks wiring silently at runtime without compile errors.
7. **Level 4 economy balance deficit (Confirmed GDD Exception):** Master GDD §§18 & 20.16 report Level 4 achieves only a 50% organic target hit rate in the 95%-served / 20%-Sloppy-Fit simulation (below the 65% target).
8. **Zero runtime verification of active scene & PlayMode flows (Confirmed Fact):** No PlayMode tests exist, and EditMode tests could not run in this session due to Editor lock (`PID 31996`).
