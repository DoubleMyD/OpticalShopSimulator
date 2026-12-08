# Ticket: Arch-006 Sabotage & Rival Shop Dynamics

## Question

How should the rival shop vitality state machine (100%-0%), overnight incoming attacks (graffiti, bouncer), night phase outgoing sabotage operations (spray paint, block entrance, tampering), night patrol guard catch/bribe checks, and the commercial buyout deed ($10,000) be structured as a decoupled subsystem?

## Type

wayfinder:task

## Resolution

Implemented pure C# Rival Shop & Sabotage Domain Aggregates, Value Objects, and Application Use Cases:
- `RivalShop`: Aggregate root tracking `Vitality` (100% to 0%), state transitions (`FullOperations`, `Distressed`, `Boarded`, `Condemned`), daily natural recovery (+5%/day), incoming attacks, and Commercial Buyout acquisition ($10,000).
- `SabotageOperation`: Strongly typed value objects matching GDD Section 8 table:
  - `SprayPaintFacade` (Rep Level 2, $25, -10% Vitality, 10% Catch Rate)
  - `BlockEntrance` (Rep Level 3, $50, -20% Vitality, 25% Catch Rate)
  - `LabMachineTampering` (Rep Level 5, $120, -35% Vitality, 45% Catch Rate)
  - `CommercialBuyout` (Rep Level 6, $10,000, 0% catch rate, requires 0% rival vitality)
- `IncomingAttackStatus`: Incoming attack tracker:
  - Graffiti: Exterior tags causing 1.5x customer patience decay until cleaned with sponge.
  - Rival Bouncer: Front entrance blocker reducing customer spawn rate by 50%, dismissed by paying Shady Contact ($150.00).
- `ExecuteNightSabotageUseCase`: Validates unlock requirements via `UnlockMatrix`, charges operation costs, performs decoupled detection rolls via `IRandomProvider`, applies Night Security Bribe rules (30% wallet balance, min $50; if $0 balance, penalizes -50 XP without negative cash), and damages rival vitality.
- `DismissBouncerUseCase`: Coordinates Shady Contact bouncer eviction for $150.00.
- `CleanGraffitiUseCase`: Cleans wall tags to restore standard customer patience decay rates.
- `ProcessOvernightRivalTurnUseCase`: Automates overnight natural recovery (+5%) and conditioned counter-sabotage attack rolls.
- Zero dependencies on `UnityEngine`.

