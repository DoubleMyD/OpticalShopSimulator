# Ticket: Arch-019 Day Cycle & Macro Loop Test Scene

- **Type:** `wayfinder:task`
- **Status:** Closed
- **Assignee:** Completed
- **Prerequisites:** Arch-018, D-Arch-002, D-Arch-009
- **Scene Target:** `Assets/Scenes/TestScenes/TestScene_DayCycle.unity`

## Question

How can we verify the complete Day Cycle Macro Loop (Morning setup -> Sign flip to Open -> 480s countdown -> 60s Closing Grace -> Night Phase -> Bed sleep & state persistence) in an isolated test scene with minimal visual props?

## Detailed Action Checklist

### 1. Scene Setup: TestScene_DayCycle.unity
- [x] Save new scene as `Assets/Scenes/TestScenes/TestScene_DayCycle.unity`.
- [x] Add 3D plane for floor (scale 20, 1, 20) with default material and `MeshCollider`.
- [x] Add Directional Light representing daylight (`SunLight`).
- [x] Place Player prefab: Drag `Assets/Prefabs/Player/CPlayerCapsule.prefab` onto floor at position `(0, 1, 0)`.

### 2. Composition Root Setup
- [x] Create empty GameObject `[CompositionRoot]`.
- [x] Add component `OpticalShop.Adapters.Composition.GameCompositionRoot`.
- [x] In Inspector:
  - Drag `[CompositionRoot]` (or an AudioSource child) into `_audioSource`.
  - Drag `Assets/Audio/AudioCueDatabase.asset` into `_audioCueDatabase`.
  - Check `_logDomainEvents` = `true`.

### 3. Interactive Triggers
- [x] Create GameObject `DoorSign_Interactable`:
  - Position: `(2, 1, 3)`.
  - Add 3D Cube (scale `0.4, 0.6, 0.1`) with text/material "CLOSED / OPEN".
  - Add `BoxCollider` (Size: `1.5, 1.5, 1.5`, IsTrigger: `true`).
  - Add trigger script: On Player interaction (Key `E`), invoke `GameCompositionRoot.Instance.OpenShopUseCase.Execute()`.
- [x] Create GameObject `Bed_Interactable`:
  - Position: `(-4, 0.5, 3)`.
  - Add 3D Cube (scale `2, 0.6, 1.2`) representing bed.
  - Add `BoxCollider` (Size: `2.5, 1.5, 2`, IsTrigger: `true`).
  - Add trigger script: On Player interaction (Key `E`), invoke `GameCompositionRoot.Instance.AdvanceDayUseCase.Execute()`.

### 4. UI Toolkit HUD Setup
- [x] Create GameObject `[UI_HUD]`.
- [x] Add component `UIDocument`:
  - Panel Settings: Drag project default `PanelSettings`.
  - Source Asset: Drag `Assets/UI/UXML/HUD/GameHUD.uxml`.
- [x] Add component `OpticalShop.Adapters.UI.FpsHudViewAdapter`.

### 5. Verification Criteria
- [x] **Morning Phase Test:** Enter Playmode. Verify HUD shows "Morning", clock at 08:00, timer paused.
- [x] **Open Shop Test:** Walk to `DoorSign_Interactable`, press `E`.
  - Audio: Hear `FlipSign` cue sound.
  - State: HUD flips to "Open", clock displays countdown (starts at 480s).
- [x] **Closing Grace Test:** Fast-forward time (press debug key `[T]` to advance 470s).
  - Clock reaches 0 -> Phase changes to `ClosingGrace`.
  - HUD displays warning banner: "60s Closing Grace remaining".
- [x] **Night Phase Test:** Advance 60s -> Phase shifts to `Night`.
  - Light intensity drops to night mode (ambient blue).
- [x] **Sleep & Day Advancement Test:** Walk to `Bed_Interactable`, press `E`.
  - Persistence: Verify atomic `.tmp` swap creates save file in `%LOCALAPPDATA%`.
  - Day counter increments from Day 1 to Day 2.
  - Phase resets to `Morning`.
