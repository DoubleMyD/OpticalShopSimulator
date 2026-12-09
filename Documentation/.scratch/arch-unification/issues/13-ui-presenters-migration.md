# 13 — UI presenters migration: legacy presenter layer → clean MVP

Type: grilling
Status: open
Blocked by: 09, 12

## Question

Legacy UI presenter layer (Assets/UI/Scripts, 29 files): GameHUDPresenter (+GameHUDView), DeskRequestDisplayPresenter/View, CustomerDialoguePresenter/View, RepairWorkbenchPresenter/View, LensCutterPresenter/View, SnellenTestPresenter/View, BoxInterfaceController, PatienceBar, laptop controllers (StockShopController 9 InventoryManager refs, FurnitureShopController, ShopAppView, LaptopNavigationController, ItemCardElement, MoneyDisplayElement, FilterChipElement), MoneyData/RepData.

Clean side: LaptopHubPresenter + 5 tab presenters (PriceMatrix, RivalIntel, ShopUpgrades, StockSupplies, FinancialReports) + view adapters — test-scene-only.

Decide:
1. Reuse clean presenters (LaptopHub + tabs) vs port legacy ones (StockShopController etc.)? They cover overlapping domains (stock, pricing) but different UI shapes.
2. Main-scene UI wiring: GameHUDPresenter subscribes EconomyManager.OnWalletChanged — how does it switch to clean events (WalletBalanceChangedDomainEvent) without breaking during migration?
3. MoneyData/RepData (HUD data classes) — replaced by clean ViewModels (Application/UI/ViewModels.cs) or kept?
4. Which presenters are test-scene-only already (no main-scene use) and can be deleted vs migrated?

## Answer

<!-- resolution recorded here -->