# 09 — EconomyManager migration: biggest hotspot (66 refs, 20 files)

Type: grilling
Status: open
Blocked by: 02, 19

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