# Ticket: Arch-002 Macro Loop & Phase Orchestration

## Question

How should the 3 daily phases (Morning untimed prep, Open Shop 480s countdown + 60s closing grace, Night untimed exploration/management) be orchestrated in code to decouple time tracking, station activation gating, customer spawning, and day advancement?

## Type

wayfinder:task

## Resolution

Implemented pure C# `DayCycle` aggregate root and application use cases:
- `DayCycle`: Manages `CurrentDay`, `CurrentPhase`, `OperationalTimerRemaining` (480s), and `ClosingGraceTimerRemaining` (60s). Enforces valid phase transitions (`TransitionToOpen`, `Tick`, `TransitionToNight`, `AdvanceToNextDay`).
- `DayCycleEvents`: Raises domain events `PhaseChangedDomainEvent`, `DayAdvancedDomainEvent`, `ClosingGraceStartedDomainEvent`, `OperationalClockTickedDomainEvent`.
- `OpenShopUseCase`, `TickOperationalClockUseCase`, `AdvanceDayUseCase`: Coordinates phase operations and triggers decoupled audio cues via `IAudioPort`.
- Zero dependencies on `UnityEngine`.
