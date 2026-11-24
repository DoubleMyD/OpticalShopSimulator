# Ticket: Arch-003 Customer AI, FSM & Perception Engine

## Question

How should the Customer AI be decomposed to support the GDD v3.0 7-state FSM, the front desk Pre-Service Price Sensitivity Gate (Super Deal, Fair, Markup, Over Budget), archetype multipliers (Risparmiatore, Standard, Professionista), environmental sensors (seated buff, graffiti penalty, walking lane box clutter), and patience freeze rules?

## Type

wayfinder:task

## Resolution

Implemented pure C# Customer Domain Models, Aggregates, and Application Use Cases:
- `Customer`: Aggregate root with 7-state FSM (`Spawned`, `LobbyQueuing`, `AtFrontDesk`, `AtSnellenExam`, `WaitingForGlasses`, `AtCheckoutRegister`, `ExitSatisfied`, `ExitAngry`).
- `CustomerArchetype`: Value objects matching GDD Section 6 (`Risparmiatore` 1.15x budget, 1.4 u/s decay; `Standard` 1.35x budget, 2.0 u/s decay; `Professionista` 1.80x budget, 2.8 u/s decay).
- `CustomerPatience`: Manages decay with Seated buff ($1.0\text{ u/sec}$), Lens Cutter patience freeze (100% frozen while in `WaitingForGlasses`), Graffiti penalty ($1.5\times$), Box clutter penalty ($1.2\times$), and post-grace closing penalty ($2.0\times$).
- `EvaluateCustomerPriceUseCase`: Executes pre-service price sensitivity check at Front Desk before any work starts.
- `CustomerGenerator`: Domain service scaling customer requests and prescription complexity (Sphere only vs Cylinder/Axis at Rep 3+) by shop reputation level.
- `SpawnCustomerUseCase`, `TickCustomerPatienceUseCase`, `TransitionCustomerStateUseCase`.
- Zero dependencies on `UnityEngine`.
