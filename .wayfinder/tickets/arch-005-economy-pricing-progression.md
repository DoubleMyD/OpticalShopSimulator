# Ticket: Arch-005 Economy, Pricing Matrix & Progression

## Question

How should the player wallet (with zero-floor bankruptcy protection & credit markup), dynamic catalog pricing matrix, XP reputation engine (with GDD v3.0 reward/penalty matrix), and Unlock Matrix (Levels 1-6) be modeled cleanly without coupling to MonoBehaviours?

## Type

wayfinder:task

## Resolution

Implemented pure C# Economy Domain Aggregates, Value Objects, and Application Services:
- `Wallet`: Aggregate root with Bankruptcy Protection (zero floor $0.00). Emergency stock procurement on credit with 1.2x markup.
- `ProductItem` & `CatalogRegistry`: Value objects and canonical catalog matching GDD Section 4 & Section 7.2.
- `PricingMatrix` & `ProductPrice`: Margin calculations and Market Price Sensitivity evaluator (SuperDeal, FairPrice, AcceptedMarkup, OverBudget).
- `ReputationEngine` & `ReputationLevel`: Levels 1-6 with exact GDD thresholds (0, 300, 800, 1600, 3000, 5000 XP) and exact XP rule methods (+10 sale, +15 perfect fit, +5 repair, +5 super deal, -15 walkout, -5 graffiti, -5 price reject).
- `UnlockMatrix`: Domain service evaluating unlocked catalog items, cutter testine, and sabotage missions.
- `EconomicBalanceModel`: Formula R_target(L) = 150.00 * (1 + 0.45)^(L - 1).
- Use cases: `ProcessSaleTransactionUseCase`, `UpdateProductPriceUseCase`, `GetEconomicStatusUseCase`.
