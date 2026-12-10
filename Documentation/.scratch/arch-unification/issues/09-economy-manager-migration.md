# 09 — EconomyManager migration: biggest hotspot (66 refs, 20 files)

Type: grilling
Status: resolved
Blocked by: 02, 19
Assignee: Claude (2026-12-09)

## Question

`EconomyManager` (global namespace — no namespace at all, hidden coupling channel; 66 `.Instance` refs in 20 files; hotspots: CustomerRequestGenerator 11, ShopPCStation 8, DeskTransactionManager 8, SnellenTestStation 5, RepairWorkbenchStation 5). Facade over plain-C# WalletManager/PricingManager/ReputationManager + SO data (SGlassesItemDefinition, SItemCatalog).

Clean side: Wallet/PricingMatrix/ReputationEngine aggregates + InMemory repos + 3 use cases (ProcessSale, UpdatePrice, GetEconomicStatus) + Save/Load use cases.

Decide:
1. Which EconomyManager methods have NO clean equivalent — catalog lookups (`GetCatalogEntry`, `GetItemsByCategory` over SGlassesItemDefinition), `GetMarketSensitivity`, `TryGetFairRange`, `AddReputationXP`, `SetPlayerPrice`? What is the target for each (clean repo method? port? stays)?
2. How do UI presenters switch: GameHUDPresenter (OnWalletChanged/OnRepChanged), StockShopController (9 refs), ShopPCStation (8 refs), DeskTransactionManager (8 refs) — clean view-models/presenters, or bridge?
3. Save split-brain: legacy `SavePricing/LoadPricing/LoadWalletBalance/LoadReputationXP` (no caller-side save controller found) vs clean SaveGameUseCase — which owns persistence? (Related fog: save split-brain in map.)
4. Catalog data: SGlassesItemDefinition/SItemCatalog ScriptableObjects — do they stay as Unity data (fine, adapters) or move to clean CatalogRegistry (which exists in Domain)?

## Answer

<!-- resolution recorded here -->

## Resolution (2026-12-09, grilling — user confirmed all, 7 rounds)

Facts verified first: 66 EconomyManager `.Instance` refs in 20 files (hotspots CustomerRequestGenerator 11, ShopPCStation 8, DeskTransactionManager 8, SnellenTestStation 5, RepairWorkbenchStation 5). EconomyManager facade: `OnWalletChanged(float)`/`OnRepChanged(RepData)` events, auto-XP hook (`_wallet.OnTransactionRecorded += tx => tx.Amount > 0 && _reputation.AddXP(tx.Amount * 0.5f)`), 16+ methods, serialized `SWalletDefaults`/`SItemCatalog`/`SReputationTable`. Clean side: `Wallet` (decimal, `WalletBalanceChangedDomainEvent`), `ReputationEngine` (int XP, 6 levels, explicit ops + generic `AddXP(amount, reason)`), `PricingMatrix` (ctor seeds from CatalogRegistry), `CatalogRegistry` (static, 13 code items), `UnlockMatrix` (GDD Section 13 gates), clean `TransactionType` (13 values, no EyeExam), `SaveGameUseCase`/`LoadGameUseCase` (atomic JSON v1, all 6 slices). Two `ItemCategory` enums: legacy global per-item vs clean broad (Frame/Lens/Accessory/…). SO assets: 12 item assets (`Assets/Data/Economy/`), ids `frame_plastic_square` … `acc_case`, each with fairPriceMin/Max + previewPrefab + uiSprite. RepairWorkbenchStation uses legacy `RepairWorkbenchSession` (MonoBehaviour) — separate from clean `RepairBenchSession` (test-harness only). `SnellenTestStation:148` is a dead method (zero callers).

### Decisions

1. **EconomyManager dies with no facade and no bridge** (02 rule). Quarantined whole. Every `.Instance` site rewired in 09 (mutation sites) or to the ticket owning it (split rule, decision 12).
2. **SO catalog becomes single source.** `GameCompositionRoot` gains a serialized `SItemCatalog` field + `CatalogRegistry.Populate()` called in `InitializeCompositionRoot()` **before repos construct** (PricingMatrix ctor seeds from CatalogRegistry) — mirrors 19's `AudioCueDatabase.PopulateAdapter`. `ProductItem` unchanged (Domain is noEngineReferences); Unity consumers read SO assets directly for `previewPrefab`/`uiSprite`.
3. **Ids: SO assets win, clean registry adopts SO ids** (`frame_plastic_square` etc.) — no asset edits. `testina_*` + `buyout_deed` stay code-only (buyout_deed used by `ExecuteNightSabotageUseCase` via SabotageOperation + UnlockMatrix; testina only by UnlockMatrix).
4. **Category mapping at Populate:** SO legacy category int → clean ItemCategory (FramePlastic/Metal/PremiumAcetate → Frame, Lens* → Lens, Accessory* → Accessory, RepairJob/SabotagePenalty/Other → Special). `CategoryPlacementFilter` stays legacy-side (rides 15).
5. **Reputation: explicit ops only — auto-XP dies** (double-count). Station sites award XP through their own use cases (`ProcessSaleTransactionUseCase` → RecordSuccessfulSale; `ExecuteRepairMinigameUseCase` → RecordRepairJob); own `AddReputationXP` calls die. Non-sale XP via generic `AddXP(amount, reason)`. Eye exam: new `TransactionType.EyeExam` + `IWalletRepository.Credit` + `ReputationEngine.AddXP` (Snellen rewardRep = money×0.06/0.08; perfect-fit → `IsPerfectFit` flag).
6. **Unlocks: `UnlockMatrix` wins** (category-level, GDD Section 13). `ReputationEngine` gains no `IsUnlocked` (Q17). Legacy per-item `IsUnlocked`/`requiredUnlock` path dies with the facade.
7. **SuggestedRetail = (fairPriceMin + fairPriceMax) / 2** from SO; market sensitivity from `ProductPrice.EvaluateMarketSensitivity`/`EvaluateSensitivity`.
8. **Persistence: clean SaveGameUseCase/LoadGameUseCase own all persistence** (map fog closed). Legacy `SavePricing`/`LoadPricing`/`LoadWalletBalance`/`LoadReputationXP`/`GetWalletBalanceForSave`/`GetReputationXPForSave`/`SavePricing` die. `EconomyManager` save methods already have no caller-side controller; 05's DayCycleInteractable (SaveGameUseCase on bed sleep) stands.
9. **Dead legacy methods die:** `GetCurrentSuccessTolerance` (zero callers), `SetReputationLevel`, `GetProgressToNextRepLevel` (presenter reads clean rep level instead), `IsReady`, `WalletBalance` property (→ repository read). `SuggestedRetail` legacy fallback replaced per decision 7.
10. **GameHUDPresenter rides 09 (Q9/Q27):** wait `GameCompositionRoot.Instance`, subscribe `WalletBalanceChangedDomainEvent`/`ReputationChangedDomainEvent` on the bus, initial values from repos. `RepData` (Blocks.Gameplay.Core) + `MoneyData` move to clean Domain. `GameHUDView` untouched (13 owns presenters broadly, but the wiring switch is 09 per Q27).
11. **UI/station rewiring:** StockShopController:306 `Spend` → `wallet.Debit(StockProcurement)` via `IWalletRepository` in 09; `ReputationManager` field + `OnLevelUp` + `WalletBalance` + `IsUnlocked` ride 13. LensCutterSession:190-191 `GetSalePrice` → `PricingRepository` via GCR; `GlassesItemData` stays Unity-side. ShopPCStation sale calls ride 09 (08's ConsumeFromShelf fix unchanged).
12. **Split rule (09/10/13/16):** ALL economy mutations ride 09 regardless of file — `CustomerManager` rep-level reads (:98/:194/:206 spawn-interval/request-gen) ride 10; station rep-level reads (`SnellenTestStation`:148/:173, `StepRunner`:109) ride 09; editor tools (`CustomerFSMInspector`:237/:347, `CustomerDeskInspector`:380) ride 16; laptop UI rest rides 13. `CustomerManager:212` uses `eco.GetSalePrice` (pricing read), not a rep-level read.
13. **Quarantine list** (archive folder, excluded from runtime asmdefs — path per 18): `EconomyManager.cs`, `WalletManager.cs`, `PricingManager.cs`, `ReputationManager.cs`, `SWalletDefaults.cs`, `SReputationTable.cs`, `SReputationLevel.cs`, `UnlockType.cs`, `ItemCatalogEntry.cs`, legacy `WalletTransaction.cs` (with its global `ItemCategory` enum). KEEP: `SGlassesItemDefinition.cs`, `SItemCatalog.cs`, `SItemDefinition.cs` (SO assets still live).

### 09 checklist (execution order)

1. Domain: add `TransactionType.EyeExam`; `RepData`+`MoneyData` → clean Domain; catalog ids rewritten to SO ids in `CatalogRegistry` (testina/buyout_deed stay code-only).
2. Adapters: GCR serialized `SItemCatalog` field; `CatalogRegistry.Populate()` in `InitializeCompositionRoot()` before repo construction (SO int category → clean ItemCategory per decision 4).
3. Rewire mutation sites → repos/use cases: ShopPCStation, DeskTransactionManager (ProcessEconomyTransaction → ProcessSale; XP via use case, `IsPerfectFit` for perfect-fit), RepairWorkbenchStation (→ ExecuteRepairMinigameUseCase XP; own AddReputationXP dies), SnellenTestStation (+StepRunner — EyeExam flow via repo Credit + AddXP), StockShopController:306 Spend (wallet.Debit via repo), CustomerStates:144 + CustomerWorkflowController:269/:325 (AddReputationXP → AddXP).
4. Rewire read sites: LensCutterSession:190-191 (PricingRepository via GCR), CustomerDialogueFormatter (catalog display name), DeliveryBoxUnboxProvider:78 (SO asset read), GameHUDPresenter (bus + GCR wait + repos; RepData/MoneyData move).
5. Ride-along: `CustomerFSMInspector`/`CustomerDeskInspector` editor refs ride 16 (no 09 edit); CustomerManager rep-level reads ride 10 (no 09 edit); StockShopController rep-level ride 13.
6. Quarantine the 10-file list (decision 13) — archive folder, excluded from runtime asmdefs (path per 18).
7. Verify: dotnet build clean; TestScenes pass (clean stack untouched); main scene opens, no missing scripts; save/load round-trip via SaveGameUseCase.