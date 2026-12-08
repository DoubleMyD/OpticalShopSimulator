# Ticket: Arch-012 Legacy Deprecation & Scene Migration

## Question

How should the legacy monolithic singletons in `Assets/Scripts/Runtime` (`PhaseManager`, `CoreDirector`, `StationRegistry`, and tightly coupled customer/station inspectors) be phased out and migrated to `GameCompositionRoot` and the new Clean Architecture adapters without breaking existing scene bindings?

## Type

wayfinder:task

## Resolution

Adopted a non-breaking Facade & Composition Root migration roadmap bridging legacy scene MonoBehaviours to the Clean Architecture core:
- `GameCompositionRoot` serves as the authoritative Scene Composition Root. It is attached to the manager hierarchy, instantiating repositories, event buses, audio adapters, and use cases on `Awake()`.
- Legacy Facade Strategy (`PhaseManager`):
  - Retain `PhaseManager` as a backward-compatibility facade in the scene during transitional builds.
  - Queries (`CurrentPhase`, `CurrentDay`, `TimerRemaining`) and actions (`StartOpenPhase()`, `StartNightPhase()`) delegate internally to `GameCompositionRoot.Instance.DayCycleRepository.GetDayCycle()` and `OpenShopUseCase` / `AdvanceDayUseCase`.
  - Guarantees existing inspector event references (`onPhaseStart`, `onTimerUpdated`) and door sign triggers continue functioning without scene file corruption.
- Component Demarcation:
  - `CoreDirector`: Demoted from monolithic coordinator to pure Presentation/Infrastructure provider (owning the Unity AudioMixer pool and Cinemachine camera impulse triggers).
  - `StationRegistry`: Refactored to act as a physical lookup registry for `StationBridgeBase` instances, decoupled from business logic and minigame rules.
  - `InventoryManager` & `DeliverySpawner`: Bridged to `IDomainEventBus` via `PhysicalStockAdapter`, ensuring Morning Phase cardboard box spawning is driven by Clean Architecture domain events.
- Zero breaking changes to existing scene GUIDs and YAML asset bindings.
