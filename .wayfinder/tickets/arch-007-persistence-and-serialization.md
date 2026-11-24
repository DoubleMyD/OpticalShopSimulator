# Ticket: Arch-007 Data Persistence, Save Slots & Workbench Safety

## Question

How should the save system be designed to implement atomic JSON persistence triggered by sleeping in the Office Bed, serialize multi-subsystem states (wallet, XP, unlocked catalog, rival vitality, shop layout, day counter), and guarantee workbench slot safety (clearing active cutter slots to shelves on save)?

## Type

wayfinder:task

## Resolution

Implemented pure C# Persistence Architecture, Atomic Storage Ports, and Save/Load Use Cases:
- `GameStateSaveData` & Subsystem DTOs: Strongly typed serializable DTOs capturing `DayCycleSaveData`, `WalletSaveData` (with transaction ledger), `ReputationSaveData`, `PricingSaveData`, `RivalShopSaveData`, and `WorkbenchSafetySaveData`.
- `SaveSlotMetadata`: Value object tracking slot display name, in-game day, cash balance, reputation level, and UTC save timestamp.
- `ISaveStoragePort`: Hexagonal port defining atomic persistence using temporary `.tmp` file swap semantics, eliminating partial write corruptions.
- `IWorkbenchSafetyService`: Hexagonal port enforcing the GDD Section 12 Workbench Safety Rule, automatically ejecting and clearing active cutter lenses and frame jigs into storage shelves before state serialization.
- `IJsonSerializerPort`: Decoupled JSON serialization abstraction allowing interchangeable serialization engines without engine coupling.
- `SaveGameUseCase`: Orchestrates workbench safety reset, gathers multi-subsystem states from repositories, serializes to JSON, persists atomically, and publishes `GameSavedDomainEvent`.
- `LoadGameUseCase`: Validates save slot existence, deserializes JSON, rehydrates domain entities (`DayCycle`, `Wallet`, `ReputationEngine`, `PricingMatrix`, `RivalShop`), synchronizes repositories, and publishes `GameLoadedDomainEvent`.
- Zero dependencies on `UnityEngine`.

