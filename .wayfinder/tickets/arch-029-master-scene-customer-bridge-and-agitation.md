# Ticket: Arch-029 Customer Domain-to-Scene Bridge, Agitation & Animator Wiring

- **Type:** `wayfinder:task`
- **Status:** In Progress
- **Assignee:** Antigravity
- **Prerequisites:** D-Arch-024
- **Scene Target:** `Assets/Scenes/OpticalShop.unity`

## Question

How should `CustomerManager` / `Ccasual_Female_K` in `OpticalShop.unity` bind to pure C# `Customer` aggregates and `CustomerAnimationAdapter`, and how should the 25% patience agitation threshold, `City F Animator.controller` `IsAgitated` transitions, and `Customer_patience_bar_billboard.uxml` be wired without conflicting with legacy `Blocks.Gameplay` patience components?

## Scope & Findings from Arch-024
- `CustomerAnimationAdapter` currently sets `IsAgitated = true` only on `CustomerPatienceDepletedDomainEvent` (0% patience), whereas GDD/Arch-024 specifies agitation at 25% patience.
- `City F Animator.controller` has the `IsAgitated` bool parameter defined, but no animator state/transition wired to it.
- Legacy `Blocks.Gameplay` patience/FSM components on `Ccasual_Female_K` throw unconfigured errors if left active alongside the clean-architecture stack.
- `Customer_patience_bar_billboard.uxml` and `FurnitureChair.prefab` seating alignment were deferred in `TestScene_Customers.unity` and need to be bound for `OpticalShop.unity`.
