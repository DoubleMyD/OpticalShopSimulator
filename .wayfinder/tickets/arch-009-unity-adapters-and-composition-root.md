# Ticket: Arch-009 Unity Adapters & Composition Root

## Question

How should the pure C# domain and application layer be wired into the Unity scene lifecycle (Composition Root, service binding, repository storage in `%APPDATA%/LocalLow`, event bus dispatching, and SoundDef audio playback) without reintroducing static God singletons?

## Type

wayfinder:task

## Resolution

Implemented the Unity Adapter layer and Composition Root adhering to Clean Architecture & Hexagonal Ports & Adapters:
- `OpticalShop.Adapters.asmdef`: Dedicated assembly definition bridging pure C# core (`OpticalShop.Domain`, `OpticalShop.Application`) with the Unity Engine runtime.
- `GameCompositionRoot`: Scene-level composition root attached to manager GameObject. Initializes all repositories, event buses, audio adapters, storage ports, and application use cases on `Awake()`. Drives the 480s operational timer & 60s closing grace period via `TickOperationalClockUseCase` in `Update(Time.deltaTime, activeCustomers)`.
- `UnityDomainEventBus`: In-memory decoupled publish-subscribe bus implementing `IDomainEventBus` with strongly typed event subscriptions and error-isolated handler dispatch.
- `UnityAudioAdapter`: Implements `IAudioPort`, mapping domain `SoundCueId` triggers into spatial/one-shot `AudioSource` playback with development fallbacks.
- `LocalLowSaveStorageAdapter`: Implements `ISaveStoragePort` targeting `%APPDATA%/LocalLow/[Studio]/OpticalShopSimulator/Saves` using atomic `.tmp` file writing and replacement to prevent partial write corruptions.
- `JsonSerializerAdapter`: Implements `IJsonSerializerPort` using Unity's `JsonUtility`.
- In-Memory Repositories:
  - `InMemoryDayCycleRepository`: Implements `IDayCycleRepository`
  - `InMemoryWalletRepository`: Implements `IWalletRepository`
  - `InMemoryReputationRepository`: Implements `IReputationRepository`
  - `InMemoryPricingRepository`: Implements `IPricingRepository`
  - `InMemoryRivalShopRepository`: Implements `IRivalShopRepository`
  - `InMemoryCustomerRepository`: Implements `ICustomerRepository`
- `WorkbenchSafetyAdapter`: Implements `IWorkbenchSafetyService`, enforcing GDD Section 12 Workbench Safety Rule by clearing active cutter blanks and jigs back into storage shelves before saving.
