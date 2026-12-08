# Ticket: Arch-001 Clean Core Decoupling & Architectural Layers

## Question

How should the project structure its architectural layers, dependency boundaries, and interface contracts to eliminate the monolithic singletons and tight UnityEngine coupling present in `assets/scripts/Runtime`?

## Type

wayfinder:grilling

## Resolution

Adopt a 4-layer Clean Architecture + Hexagonal Ports & Adapters layout:
1. **Domain (Pure C#):** Contains entities, value objects, domain events, and state machines with zero references to `UnityEngine`.
2. **Application (Use Cases):** Contains business workflows orchestrating domain models and ports.
3. **Adapters:** Translates between Unity engine events/inputs/UI and application use cases.
4. **Infrastructure / Presentation:** Houses MonoBehaviours, NavMeshAgents, URP Shaders, AudioMixer emitters, and System.IO persistence.

