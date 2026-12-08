# Ticket: Arch-011 Station MonoBehaviour Bridges

## Question

How should existing scene GameObjects and interactables (Snellen chart & phoropter, Lens Cutter workbench, Repair Bench, Checkout Register) bridge Unity physics, raycast interaction, and 3D animations into the decoupled `IStationSession` domain instances?

## Type

wayfinder:task

## Resolution

Implemented Unity Station MonoBehaviour Bridges connecting physical 3D scene interactables to pure C# `IStationSession` instances:
- `StationBridgeBase<TSession>`: Generic base class for station interactables. Coordinates session initiation, anchor transforms, player camera targets, cancellation via `TerminateSession()`, and `OnSessionCompleted` outcome dispatch.
- `SnellenStationBridge`: Bridges physical Phoropter & Trial Frame GameObjects to `SnellenExamSession`. Manages discrete 10° axis dial rotation, sphere/cylinder lens insertion, and evaluation of the Decision D4 Sloppy Fit rule.
- `LensCutterStationBridge`: Bridges the Lens Cutter Workbench to `LensCutterSession`. Simulates physical spindle rotation, tracks tool wear state across 3 LED indicators (Green/Yellow/Red), executes `TickCut(deltaTime)` through `ProcessLensCutProgressUseCase`, detects blade shatter events, and hooks into `WorkbenchSafetyAdapter.EjectActiveSlotsToShelves()`.
- `RepairBenchStationBridge`: Bridges walk-in repair interactions to `RepairBenchSession`. Coordinates precision input for the 3 micro-tasks (Loose Screw meter, Bent Frame dial, Broken Arm snap) and enforces the GDD Section 7.3 Single Attempt Rule.
- `CashRegisterStationBridge`: Bridges the Checkout Desk to `CashRegisterSession`. Triggers cash drawer animations on cash transactions, allows tactile assembly/removal of change denominations, and finalizes checkout via `FinalizeCashRegisterCheckoutUseCase`.
