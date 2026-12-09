# 17 — Main scene cutover: progressive rewiring plan

Type: grilling
Status: open
Blocked by: 05, 06, 07, 08, 09, 10, 11, 12, 13, 14, 15, 16

## Question

Main scene `OpticalShop.unity` (805KB, 121 unique GUIDs) still runs the legacy loop: PhaseManager, CoreDirector, StationRegistry, InventoryManager, EconomyManager, CustomerManager, BoxInterfaceController all wired as scene components. Legacy GameObjects/prefabs reference them.

Decide the concrete cutover sequence:
1. Which subsystem gets rewired first (likely audio/events — least gameplay risk), and what is the dual-wiring strategy per subsystem (both stacks live, bridge subscribes)?
2. When does each legacy MonoBehaviour component get removed from the scene (per-subsystem: after its last caller moves)?
3. Rollback points: what is revertible at each step (scene snapshot? git branch per subsystem?).
4. Final state: composition root + clean stack only; legacy components gone; test scenes still pass as regression net.

## Answer

<!-- resolution recorded here -->