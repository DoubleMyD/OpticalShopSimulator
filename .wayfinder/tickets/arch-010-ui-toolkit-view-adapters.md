# Ticket: Arch-010 UI Toolkit View Adapters

## Question

How should the passive view interfaces (`IFpsHudView`, `ILaptopHubView`, `IPriceMatrixTabView`, `IStockSuppliesTabView`, `IFinancialReportsTabView`, `IRivalIntelTabView`, `IShopUpgradesTabView`) be implemented in Unity 6 UI Toolkit using UIDocument, VisualElement queries, USS styles, and data bindings?

## Type

wayfinder:task

## Resolution

Implemented Unity 6 UI Toolkit View Adapters implementing passive view contracts and connecting to Clean Architecture Presenters:
- `FpsHudViewAdapter`: Implements `IFpsHudView`, binds `UIDocument` elements (level title, XP progress bar, cash, operational countdown/phase banner, objective hint, prompt, closing grace period banner, and graffiti/bouncer alerts), and drives `FpsHudPresenter`.
- `LaptopHubViewAdapter`: Implements `ILaptopHubView` on `UIDocument`. Coordinates top header financial indicators, Tab selection buttons, and hosts 5 sub-tab view adapters:
  1. `PriceMatrixTabViewAdapter`: Implements `IPriceMatrixTabView`. Populates scrollable catalog rows with cost/retail inputs, profit margin calculations, and real-time market sentiment badges (`SuperDeal`, `FairPrice`, `AcceptedMarkup`, `OverBudget`).
  2. `StockSuppliesTabViewAdapter`: Implements `IStockSuppliesTabView`. Renders catalog items with unlock state gates, order quantity inputs, live affordability verification, and emergency credit procurement support.
  3. `FinancialReportsTabViewAdapter`: Implements `IFinancialReportsTabView`. Visualizes daily gross revenue, target gross revenue, supply expenses, sabotage/bribe costs, net profit, and real-time transaction ledger rows.
  4. `RivalIntelTabViewAdapter`: Implements `IRivalIntelTabView`. Displays competitor shop vitality bar (100%-0%), status narrative, Shady Contact bouncer eviction button, and action cards for night sabotage operations.
  5. `ShopUpgradesTabViewAdapter`: Implements `IShopUpgradesTabView`. Renders laboratory machine tier upgrade cards (Cutter T2/T3, Repair Bench T2) with level checks and purchase action handlers.
- Decouples visual UXML/USS document layout completely from game state and business logic.
