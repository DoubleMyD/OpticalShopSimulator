# Ticket: Arch-028 Master Scene Composition Root & Legacy Coexistence

- **Type:** `wayfinder:task`
- **Status:** Done
- **Assignee:** Completed

> **Note:** Verified in Play mode (`OpticalShop.unity`, 16/16 live checks). Added `[CompositionRoot]` GameObject with `GameCompositionRoot`, `AudioSource`, `_audioCueDatabase = Assets/Audio/AudioCueDatabase.asset`, and `_logDomainEvents = true` (leaving `GameManager`'s `DontDestroyOnLoad` `CoreDirector` and `EconomyManager`'s `PhaseManager` intact without double-ticking in `Morning` phase). All repositories, `UnityDomainEventBus`, `UnityAudioAdapter`, and use cases initialized cleanly (`IsInitialized == true`).
- **Prerequisites:** D-Arch-012, D-Arch-017, D-Arch-018
- **Scene Target:** `Assets/Scenes/OpticalShop.unity`

## Question

How do we wire `GameCompositionRoot` (with `AudioCueDatabase.asset` and `AudioSource`) into `OpticalShop.unity` and ensure legacy scene managers (`GameManager`, `StationManager`, `InventoryManager`, `EconomyManager`, `CustomerManager`) delegate to or coexist with it without double-ticking `DayCycle` or duplicating wallet/reputation state?

## Scope & Findings to Address
- `OpticalShop.unity` currently has zero clean-architecture components (`GameCompositionRoot == null`) and relies on legacy managers (`GameManager`, `EconomyManager`, `CustomerManager`, `StationManager`, `InventoryManager`).
- Decide/verify per D-Arch-012 whether `GameCompositionRoot` lives on `GameManager` or a dedicated `Core_Director` GameObject, wire `_audioCueDatabase` (`Assets/Audio/AudioCueDatabase.asset`) and `_audioSource`, and verify Play-mode initialization with zero duplicate ticks or null-reference errors.
