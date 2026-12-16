# WF-005 — Design reliable JSON persistence, save payload scope, and atomic recovery

- Type: `wayfinder:grilling`
- Status: `closed`
- Assignee: Antigravity
- Blocked by: none
- Blocks: none

## Question
How should `JsonSerializerAdapter`, `GameStateSaveData`, `LocalLowSaveStorageAdapter`, and `WorkbenchSafetyAdapter` be redesigned so that sleeping in the Office Bed atomically persists and reliably restores the complete GDD Section 12 & 20.10 state?

## Context
The current persistence pipeline has verified structural failures and coverage gaps:
1. **Broken JSON serialization (`JsonSerializerAdapter.cs` + `GameStateSaveData.cs`):**
   - `JsonSerializerAdapter` uses `UnityEngine.JsonUtility.ToJson(obj, _prettyPrint)`.
   - `GameStateSaveData` (`Assets/Scripts/Runtime/Domain/Persistence/GameStateSaveData.cs`) uses C# auto-properties (`{ get; set; }`), `decimal`, `DateTime`, and lacks `[Serializable]` attributes. `JsonUtility` ignores C# properties and does not serialize `decimal` or `DateTime`, causing runtime serialization to produce `{}`.
   - `PersistenceAndSafetyTests.TestWorkbenchSafetyTriggeredOnSave` mocks `IJsonSerializerPort` with `SimpleJsonSerializer` returning `"{\"SchemaVersion\":1}"`, masking this failure.
2. **Non-atomic overwrite & missing recovery (`LocalLowSaveStorageAdapter.cs`):**
   - `SaveAtomic` (lines 54–58) executes `File.Delete(targetPath); File.Move(tempPath, targetPath);`. A crash between delete and move destroys the committed save, and `Load` has no backup/`.tmp` recovery or schema migration/corruption handling.
   - Save directory is `Path.Combine(Application.persistentDataPath, "Saves")` (`.../Saves/save_slot_01.json`) instead of `save_slot_01.json` directly under `persistentDataPath` per GDD Section 12.
3. **Incomplete save payload (`GameStateSaveData.cs` vs GDD Section 12):**
   - Currently captures only `DayCycle`, `Wallet.Balance` + last 50 transactions, `Reputation`, `Pricing`, `RivalShop`, and `WorkbenchSafety` counts.
   - Missing from `GameStateSaveData` and `SaveGameUseCase`/`LoadGameUseCase`: `OutstandingCreditDebt`, unlocked/purchased upgrades (`Cutter T2/T3`, `Repair Bench T2`, 5 station efficiency upgrades, Lounge/Luxury Sofa seating expansions), Day 1 tutorial completion flags, `BuyoutComplete` flag, persistent end-of-day financial report history, shelf/backroom/impulse-rack inventory counts, pending next-morning orders, installed & spare `TestinaHead` durability counts, unpacked floor-box bedtime sweep into backroom, `LastIncomingAttackDay`, `SabotageCompleted[id]` flags, and placed furniture/shelf grid layout.
4. **Stubbed safety service (`WorkbenchSafetyAdapter.cs`):**
   - `EjectActiveSlotsToShelves()` only calls `Debug.Log` and returns `(0, 0)` without returning active items from `LensCutterStation` / `CustomerDeskStation` to storage.

## Resolution
**Approved Persistence, Serialization & Atomic Recovery Strategy (2026-12-13):**
1. **`[Serializable]` Public-Field DTOs for `JsonUtility`:** Refactor `GameStateSaveData` into `[Serializable]` plain public-field DTOs using invariant-culture strings / integer cents for `decimal` values and ISO-8601 strings for `DateTime`, keeping `UnityEngine.JsonUtility` in `JsonSerializerAdapter` with zero external package dependencies. Add real round-trip EditMode tests using `JsonSerializerAdapter` (replacing the `SimpleJsonSerializer` mock gap).
2. **Save Path & Atomic `.tmp` → `File.Replace` with `.bak` Recovery:** Save directly to `Application.persistentDataPath/save_slot_01.json` per GDD §12. Write to `.tmp` with `Flush(true)`, atomically swap via `File.Replace(tempPath, targetPath, backupPath)` (or safe move when creating initial save), and fall back to `.bak` with structured error reporting if the primary save is missing or corrupt.
3. **Full GDD §12 Schema v1 Payload & Bedtime Safety Sweep:** Persist the complete GDD §12 state (`DayCycle`, `Wallet.Balance` + `OutstandingCreditDebt` + transactions, `Reputation`, `Pricing`, `UnlockedUpgrades` + seating expansions, `Inventory` shelves/backroom/impulse rack/pending orders, active & spare `TestinaHead` durabilities, `RivalShop` + `LastIncomingAttackDay` + `SabotageCompleted[id]` + `BuyoutComplete`, `Day1TutorialFlags`, `FinancialReportHistory`, and `PlacedFurnitureLayout`). Implement real item ejection in `WorkbenchSafetyAdapter` and automatic bedtime unpacking of floor delivery boxes into backroom storage.

**Rationale:** Fixes total runtime save data loss caused by `JsonUtility` + auto-properties without adding package dependencies, eliminates the crash-window data-loss bug in `File.Delete`+`File.Move`, and satisfies all GDD §12 & §20.10 persistence invariants.

## Evidence
- Master GDD Sections 2, 12, 16, 20.10
- `Assets/Scripts/Runtime/Adapters/Persistence/JsonSerializerAdapter.cs`
- `Assets/Scripts/Runtime/Adapters/Persistence/LocalLowSaveStorageAdapter.cs`
- `Assets/Scripts/Runtime/Adapters/Services/WorkbenchSafetyAdapter.cs`
- `Assets/Scripts/Runtime/Domain/Persistence/GameStateSaveData.cs`
- `Assets/Scripts/Runtime/Application/UseCases/Persistence/SaveGameUseCase.cs`, `LoadGameUseCase.cs`
- `Assets/Tests/Persistence/PersistenceAndSafetyTests.cs`
