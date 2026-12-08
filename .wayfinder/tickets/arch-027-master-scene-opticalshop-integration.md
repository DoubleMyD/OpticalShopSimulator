# Ticket: Arch-027 Master Scene OpticalShop Integration & E2E Loop

- **Type:** `wayfinder:task`
- **Status:** Open
- **Assignee:** Unassigned
- **Prerequisites:** Arch-028, Arch-029, Arch-030, Arch-031, Arch-032
- **Scene Target:** `Assets/Scenes/OpticalShop.unity`

## Question

Once all subsystems (`Arch-028` through `Arch-032`) are wired into `OpticalShop.unity`, how do we connect the Door Sign (`Morning -> Open`), `OfficeBed` sleep (`Night -> Day 2 Morning` + Lens Cutter slot clearance + atomic `.tmp` save), and verify the complete Day 1 -> Day 2 end-to-end loop without exceptions or softlocks?

## Detailed Action Checklist

### 1. Master Scene Composition Root Binding
- [ ] Open `Assets/Scenes/OpticalShop.unity`.
- [ ] Locate the core manager GameObject (`Core_Director` or create `[CompositionRoot]`).
- [ ] Ensure `OpticalShop.Adapters.Composition.GameCompositionRoot` is attached:
  - Assign `AudioCueDatabase.asset` into `_audioCueDatabase`.
  - Assign AudioSource into `_audioSource`.
  - Confirm `_logDomainEvents` is checked for QA verification.

### 2. Physical Station Prefab Placement & Bridge Wiring
- [ ] **Snellen Station:** Place at exam room corner with `SnellenStationBridge` attached.
- [ ] **Lens Cutter Workbench:** Place in workshop backroom with `LensCutterStationBridge` attached.
- [ ] **Repair Bench:** Place on workshop desk with `RepairBenchStationBridge` attached.
- [ ] **Front Desk & Cash Register:** Place at shop entrance counter with `CashRegisterStationBridge` attached.
- [ ] **Display Shelves:** Place showroom shelves with snap slot triggers.
- [ ] **Office Laptop:** Place on manager desk with `LaptopHubViewAdapter` and `UIDocument`.
- [ ] **Storefront Drop Zone:** Place sidewalk transform with `PhysicalStockAdapter`.

### 3. Full-Day End-to-End Playtest Verification
- [ ] **Morning Phase (Prep):**
  - Step outside: Verify delivery boxes arrived at sidewalk drop zone.
  - Pick up box, unbox frames, snap them onto showroom display shelves.
  - Access Office Laptop Hub: Review wholesale inventory and set price markups.
- [ ] **Shop Opening:**
  - Walk to front door: Interact with Door Sign to flip from "CLOSED" to "OPEN".
  - Audio cue `FlipSign` plays; HUD timer begins 480-second countdown.
- [ ] **Customer Inflow & Service Loop:**
  - Customer 1 arrives at Front Desk:
    - Pre-service price gate: Customer accepts price.
    - Customer requests eye exam: Escort to Snellen Phoropter.
    - Perform 3-phase exam (Sphere, Cylinder, 10° Axis Dial).
    - Prescribe lenses -> walk to Lens Cutter machine.
    - Cut lenses (spindle spins, tool wear updates, finished cut chime).
    - Complete frame assembly -> customer approaches Cash Register.
    - Process payment: Tap contactless POS card reader -> $165 credited, receipt prints.
  - Customer 2 arrives with broken glasses:
    - Escort to Repair Bench.
    - Perform Loose Screw tightening timing minigame -> success (+$25).
- [ ] **Closing Grace & Night Phase:**
  - Operational timer expires at 0:00.
  - 60s Closing Grace banner appears on HUD; finish servicing any active customer.
  - Day transitions to Night: Streetlights turn on, shop lights dim.
- [ ] **Night Management & Save:**
  - Check Laptop Hub: Review daily P&L statement.
  - Walk to Office Bed: Interact to sleep.
  - Workbench safety service automatically clears cutter slot.
  - Atomic `.tmp` save file written to `%LOCALAPPDATA%`.
  - Day advances to Day 2 Morning!

### 4. Acceptance Criteria
- [ ] 100% of the game loop operates continuously without uncaught exceptions or softlocks.
- [ ] Audio, animations, UI Toolkit views, and physics snapping interact seamlessly.
- [ ] Game state survives save/load across day cycles.
