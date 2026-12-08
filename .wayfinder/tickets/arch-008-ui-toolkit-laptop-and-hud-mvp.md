# Ticket: Arch-008 UI Toolkit, Laptop Hub & FPS HUD MVP Architecture

## Question

How should the UI architecture be structured using the Model-View-Presenter (MVP) pattern with Unity UI Toolkit (UXML/USS) to drive the 5 Laptop Hub tabs (Price Matrix, Stock & Supplies, Financial Reports, Rival Intel & Sabotage, Shop Upgrades) and the FPS in-game HUD without tight coupling to game state?

## Type

wayfinder:task

## Resolution

Implemented pure C# Model-View-Presenter (MVP) Architecture across UI Toolkit contracts and Presenters:
- `FpsHudPresenter` & `IFpsHudView`: Passive view pattern driving FPS HUD per GDD Section 14.1 (XP bar, Reputation Level title, Cash balance, Operational timer/phase banner, Objective prompts, Closing Grace warning countdown, and Graffiti/Bouncer attack alerts).
- `LaptopHubPresenter` & `ILaptopHubView`: Central management console shell coordinating header financials and tab navigation across all 5 GDD Section 10 management tabs:
  1. `PriceMatrixTabPresenter` & `IPriceMatrixTabView`: Catalog retail pricing controls with live margin calculations (`(retail - cost) / retail`) and market sensitivity badges (`SuperDeal` +5 XP, `FairPrice`, `AcceptedMarkup`, `OverBudget` walkout risk).
  2. `StockSuppliesTabPresenter` & `IStockSuppliesTabView`: Level-gated stock ordering with live affordability verification and emergency credit procurement support at 1.2x markup when wallet balance is $0.
  3. `FinancialReportsTabPresenter` & `IFinancialReportsTabView`: Daily gross/net revenue breakdown, stock costs, sabotage/bribe expenses, sales count, transaction ledger, and benchmark comparison against $R_{\text{target}}(L) = 150 \times (1 + 0.45)^{L-1}$.
  4. `RivalIntelTabPresenter` & `IRivalIntelTabView`: Competitor vitality tracking (100%-0%), state classification (`FullOperations`, `Distressed`, `Boarded`, `Condemned`), sabotage operation dispatch (Spray Paint, Block Entrance, Tampering, Buyout Deed), and Shady Contact bouncer eviction.
  5. `ShopUpgradesTabPresenter` & `IShopUpgradesTabView`: Laboratory machine tier upgrades (Cutter T2, Cutter T3, Repair Bench T2) with level gating and wallet deduction.
- Strongly typed view models (`FpsHudViewModel`, `PriceMatrixItemViewModel`, `StockCatalogItemViewModel`, `FinancialReportViewModel`, `RivalIntelViewModel`, `ShopUpgradeCardViewModel`).
- Zero dependencies on `UnityEngine` (enables headless testing and decouples UXML/USS visual styling from domain logic).

