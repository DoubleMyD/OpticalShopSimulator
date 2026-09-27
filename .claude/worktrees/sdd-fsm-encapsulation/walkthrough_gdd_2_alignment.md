# Walkthrough: Optical Shop Simulator — GDD Alignment & Gameplay Systems

We have fully implemented and aligned the core gameplay loops, crafting systems, station mechanics, and customer patience engine to match the **[GDD](file:///d:/OpticalShop_Simulator/OpticalShopSimulator/Documents/GDD_2_OpticalShopSimulator.md)**.

---

## 1. Phase 1: Macro Game Loop & Door Sign State Machine

* **[PhaseManager.cs](file:///d:/OpticalShop_Simulator/OpticalShopSimulator/Assets/Scripts/Runtime/Stations/PhaseManager.cs)**:
  * Replaced hardcoded morning auto-timer with an untimed Morning phase (`TimerRemaining = Mathf.Infinity`).
  * Timed Open phase (8–10 mins / 600s), auto-transitioning to Night phase when the timer reaches 0.
  * Untimed Night phase, concluding only when the player sleeps in the office bed via `AdvanceToNextDay()`.
  * Added `CurrentDay` tracker, `OnDayChanged` event, `NormalizedOpenProgress`, and morning delivery box spawning.
* **[DoorSignStation.cs](file:///d:/OpticalShop_Simulator/OpticalShopSimulator/Assets/Scripts/Runtime/Stations/DoorSign/DoorSignStation.cs)**:
  * Interactive entrance sign station. Interacting flips the sign visual to "OPEN" and triggers `PhaseManager.Instance.TransitionToOpen()`.
* **[OfficeBedStation.cs](file:///d:/OpticalShop_Simulator/OpticalShopSimulator/Assets/Scripts/Runtime/Stations/OfficeBed/OfficeBedStation.cs)**:
  * Backroom bed station interactive during Night phase to save and advance day.
* **[ClockPhaseBridge.cs](file:///d:/OpticalShop_Simulator/OpticalShopSimulator/Assets/Scripts/Runtime/Stations/Clock/ClockPhaseBridge.cs)**:
  * Sweeps business hours synchronously with `NormalizedOpenProgress`.

---

## 2. Phase 2: Lens Cutter Machine & Glasses Assembly

* **[GlassesItemData.cs](file:///d:/OpticalShop_Simulator/OpticalShopSimulator/Assets/Scripts/Runtime/Stations/LensCutter/GlassesItemData.cs)** & **[GlassesItem.cs](file:///d:/OpticalShop_Simulator/OpticalShopSimulator/Assets/Scripts/Runtime/Stations/LensCutter/GlassesItem.cs)**:
  * Encapsulates composite frame, lens, prescription value, perfect fit status, and retail price calculation.
  * Pickable world object with dynamic `ItemDataProxy` attachment.
* **[LensCutterConfig.cs](file:///d:/OpticalShop_Simulator/OpticalShopSimulator/Assets/Scripts/Runtime/Stations/LensCutter/LensCutterConfig.cs)** & **[LensCutterSession.cs](file:///d:/OpticalShop_Simulator/OpticalShopSimulator/Assets/Scripts/Runtime/Stations/LensCutter/LensCutterSession.cs)**:
  * Implements mechanical stress differential equation: $\frac{dS}{dt} = R_{\text{cut}} \times C_{\text{material}} - K_{\text{cooling}}$.
  * Real-time `[Space]` damping input to dissipate heat.
  * Shatter probability rolls: $P_{\text{shatter}} = \frac{S(t) - 75}{100}$ when stress exceeds 75%.
* **[LensCutterStation.cs](file:///d:/OpticalShop_Simulator/OpticalShopSimulator/Assets/Scripts/Runtime/Stations/LensCutter/LensCutterStation.cs)**:
  * Multi-slot workbench accepting raw frame and uncut lens, running minigame session, and outputting finished `GlassesItem`.
* **[PlacementData.cs](file:///d:/OpticalShop_Simulator/OpticalShopSimulator/Assets/Scripts/Runtime/Stations/Placement/PlacementData.cs)** & **[BowlComponent.cs](file:///d:/OpticalShop_Simulator/OpticalShopSimulator/Assets/Scripts/Runtime/Stations/CustomerDesk/BowlComponent.cs)**:
  * `CustomerRequestFilter` validates composite IDs `$"glasses_{frameId}_{lensId}"`.
  * `BowlComponent` detects assembled glasses, awards **1.5× price & XP multiplier** for Perfect Fit, and rewards +10 base XP.

---

## 3. Phase 3: Repair Workbench Implementation

* **[RepairTaskType.cs](file:///d:/OpticalShop_Simulator/OpticalShopSimulator/Assets/Scripts/Runtime/Stations/RepairWorkbench/RepairTaskType.cs)**:
  * Defines the 3 GDD Section 7 micro-tasks: `LooseScrew`, `BentFrame`, `BrokenArm`.
* **[RepairWorkbenchConfig.cs](file:///d:/OpticalShop_Simulator/OpticalShopSimulator/Assets/Scripts/Runtime/Stations/RepairWorkbench/RepairWorkbenchConfig.cs)**:
  * Configures tolerances, oscillation speeds, fill rates, $25.00 base repair fee, +5 XP success reward, and -5 XP failure penalty.
* **[RepairWorkbenchSession.cs](file:///d:/OpticalShop_Simulator/OpticalShopSimulator/Assets/Scripts/Runtime/Stations/RepairWorkbench/RepairWorkbenchSession.cs)**:
  * **Loose Screw**: Hold `[E]` to fill circular meter, release inside green target zone (`0.65 - 0.85` for T1, `0.50 - 0.90` for T2). Overfilling past 1.0 strips thread and fails.
  * **Bent Frame**: Needle oscillates via sine wave; press `[Space]` when aligned with center target zone ($\pm 0.18$ for T1, $\pm 0.28$ for T2).
  * **Broken Arm**: Tray presents replacement arm styles; player selects the matching arm (keys `[1]`, `[2]`, `[3]` or UI/click API `SelectArmOption`).
* **[RepairWorkbenchStation.cs](file:///d:/OpticalShop_Simulator/OpticalShopSimulator/Assets/Scripts/Runtime/Stations/RepairWorkbench/RepairWorkbenchStation.cs)**:
  * Workbench `StationComponent` managing walk-in repair customers dispatched from the front desk, launching randomized micro-tasks, awarding $25 and +5 XP on success, applying -5 XP penalty on failure, and transitioning customer FSM.

---

## 4. Phase 4: Customer Seating & Dynamic Patience Multipliers

* **[LobbyChairStation.cs](file:///d:/OpticalShop_Simulator/OpticalShopSimulator/Assets/Scripts/Runtime/Stations/LobbyChair/LobbyChairStation.cs)**:
  * StationComponent for shop seating units (chairs, benches). Allows waiting customers to sit down.
* **[CustomerPatience.cs](file:///d:/OpticalShop_Simulator/OpticalShopSimulator/Assets/Scripts/Runtime/Customers/Patience/CustomerPatience.cs)**:
  * Implemented GDD Section 6 Dynamic Decay Formula:
    $$D_{\text{current}} = D_{\text{base}} \times M_{\text{posture}} \times M_{\text{graffiti}} \times M_{\text{bouncer}}$$
  * $D_{\text{base}} = 2.0\text{ units/sec}$ (50-second lifespan from 100 max pool).
  * $M_{\text{posture}} = 1.0$ if Seated, $2.0$ if Standing in aisle/queue.
  * $M_{\text{graffiti}} = 1.5$ if uncleaned graffiti is present on exterior facade.
* **[CustomerStates.cs](file:///d:/OpticalShop_Simulator/OpticalShopSimulator/Assets/Scripts/Runtime/Customers/FSM/CustomerStates.cs)** & **[CustomerManager.cs](file:///d:/OpticalShop_Simulator/OpticalShopSimulator/Assets/Scripts/Runtime/Customers/CustomerManager.cs)**:
  * Sets posture multiplier dynamically when sitting vs standing.
  * Deducts -5 XP reputation penalty when customer patience runs out and enters `ExitAngryState`.
