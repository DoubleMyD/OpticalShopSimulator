# 13 — UI presenters migration: legacy presenter layer → clean MVP

Type: grilling
Status: resolved (executed 2026-12-11 — 17 step 11; checklist verified; compile clean + play-mode smoke, zero new errors)
Assignee: Claude (main session, 2026-12-09)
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

## Resolution (2026-12-09, grilling — user confirmed all rounds)

Facts verified first: main scene wires legacy GameHUDPresenter+GameHUDView (GameHUD.uxml), LensCutterPresenter/View, RepairWorkbenchPresenter/View, laptop trio (ShopAppView+StockShopController+FurnitureShopController+LaptopNavigationController, ShopUXML.uxml via ShopPCStation), BoxInterface (12), DeskStation prefab (DeskRequestDisplayPresenter + CustomerDialoguePresenter), customer prefab (billboard + patience bar). 0/9 TestScenes use legacy presenters. Clean side: FpsHudPresenter+FpsHudViewAdapter and LaptopHubPresenter+5 tab presenters exist, wired only via `GameCompositionRoot.Instance` in TestScene_LaptopHub/TestScene_DayCycle. GCR exposes no InventoryService/StationQueryService/CatalogRegistry wiring yet (08/09 not executed). Legacy laptop deps: StockShopController → EconomyManager + InventoryManager static events (OnShelfStockChanged consumer = StockShopController only); FurnitureShopController → EconomyManager + FurniturePlacementAddon (cost deduction = TODO stub :193, no seating expansions in code, GDD 20.1 prices furniture). SnellenTestPresenter+SnellenTestView: zero scene/prefab refs (main-scene Snellen UI uses EyeTestUIOverlay/EyeTestView, different scripts). `UIConstants.cs` shared by surviving views (patience, dialogue, desk, lenscutter, repair) — survives. Clean FpsHudViewAdapter queries element names that exist in GameHUD.uxml (`lbl-rep-level`, `lbl-prompt`, `grace-warning-banner`) — one uxml serves both stacks.

### Decisions

1. **Clean laptop hub wins; legacy laptop trio quarantined.** Reuse clean LaptopHubViewAdapter + 5 tab adapters in main scene (cutover = 17). Quarantine: ShopAppView, StockShopController, FurnitureShopController, LaptopNavigationController, ItemCardElement, FilterChipElement, MoneyDisplayElement. `OnShelfStockChanged` dies with StockShopController (08 already drops it — no new domain event). ShopAppView's EconomyManager canAfford reads die with it.

2. **Furniture shop = fog, not 13.** Clean laptop has no furniture tab; legacy furniture flow is a stub (no cost deduction, seating expansions never wired, GDD 20.1 pricing unimplemented). FurnitureShopController + FurniturePlacementAddon wiring quarantined; feature graduates as map fog (clean tab or legacy re-wire).

3. **GameHUD → clean FpsHud stack.** Main scene HUD swaps to FpsHudViewAdapter (clean, GCR-resolved, covers rep/xp/clock/cash/objective/grace/rival warnings). GameHUDPresenter + GameHUDView quarantined. MoneyData/RepData stay legacy-side (09 moves them to Domain) until GameHUDView retires, then quarantine with the 09 sweep.

4. **Cursor prompt survives via clean adapter.** FpsHudViewAdapter gains a cursor-prompt listener (input-side, 02 rule: input/UI stay adapter-side); cursor-pointer visibility + minigame input-map switch GameEvents ride 15/17.

5. **Remaining legacy presenters survive.** DeskRequestDisplayPresenter (no `.Instance`; inventory/economy rewires ride 08/09), CustomerDialoguePresenter (11 settled), LensCutter/RepairWorkbench presenters (session static events, no `.Instance`, untouched), billboard trio (CustomerManager/SnellenTestStation consumers, legacy-side per 10), BoxInterface (12). UIConstants.cs survives (shared by surviving views).

6. **Snellen dead pair quarantined.** SnellenTestPresenter.cs + SnellenTestView.cs: zero scene/prefab refs (main-scene Snellen UI = EyeTestUIOverlay/EyeTestView). Quarantine both.

7. **13 = decision + quarantine + test-scene wiring; 17 = main-scene swap.** Actual main-scene GameObject swaps (HUD → FpsHudViewAdapter, laptop trio → LaptopHubViewAdapter + LaptopHub.uxml UIDocument) ride 17-main-scene-cutover.

### 13 checklist (execution order)

1. Quarantine (archive folder, excluded from runtime asmdefs): GameHUDPresenter.cs, GameHUDView.cs, ShopAppView.cs, StockShopController.cs, FurnitureShopController.cs, LaptopNavigationController.cs, ItemCardElement.cs, FilterChipElement.cs, MoneyDisplayElement.cs, SnellenTestPresenter.cs, SnellenTestView.cs. (MoneyData/RepData wait for 09.)
2. FpsHudViewAdapter: add cursor-prompt listener (adapter-side input event), minigame input-map switch deferred (15/17).
3. Main scene cutover rides 17: swap GameHUD GameObject → FpsHudViewAdapter (GameHUD.uxml reused — element names shared); laptop GameObject → LaptopHubViewAdapter + 5 tab adapters (LaptopHub.uxml UIDocument).
4. Verify: dotnet build clean; TestScene_LaptopHub/TestScene_DayCycle unaffected; main scene HUD renders (after 17).