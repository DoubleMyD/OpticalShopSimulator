# Ticket: Arch-004 Station Minigame Unified Framework

## Question

How should the interactive stations (Snellen 3-phase exam, Lens Cutter with tool wear & shatter, Repair Bench 3 micro-tasks, and Cash Register dual-channel checkout) share a common lifecycle architecture while isolating their unique minigame logic, input handling, and tactile feedback?

## Type

wayfinder:task

## Resolution

Implemented a unified, pure C# session framework (`IStationSession`, `MinigameOutcome`) and station sessions:
- `SnellenExamSession`: 3-phase trial frame sequence (Sphere OD/OS, Astigmatic dial Cylinder, 10° detent Axis alignment) with Decision D4 Sloppy Fit Rule (customer never fails/soft-locks; accepts with waived tips if within sloppy range).
- `LensCutterSession` & `TestinaHead`: 3 testina types (Steel, Carbide, Diamond) with wear cycles, LED states (Green/Yellow/Red), 40% cutting slowdown under 20% wear, and 75% shatter probability on 0% wear or material mismatch. Includes workbench slot safety reset on save.
- `RepairBenchSession`: 3 micro-tasks (Loose Screw meter, Bent Frame central dial, Broken Arm snap) enforcing the Single Attempt Rule ($25 fee & +5 XP on success, -5 XP on failure).
- `CashRegisterSession`: Dual-channel checkout (Contactless POS ~30% vs Cash ~70% with mechanical Ka-Ching drawer, change calculation, tactile bill/coin assembly, and receipt printing).
- Application use cases: `ExecuteRepairMinigameUseCase`, `FinalizeCashRegisterCheckoutUseCase`, `ProcessLensCutProgressUseCase` wired to `Wallet`, `ReputationEngine`, and `IAudioPort`.
