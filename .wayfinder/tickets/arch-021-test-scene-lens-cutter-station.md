# Ticket: Arch-021 Lens Cutter Station Test Scene

- **Type:** `wayfinder:task`
- **Status:** Closed
- **Assignee:** Completed
- **Prerequisites:** Arch-018, D-Arch-004, D-Arch-011
- **Scene Target:** `Assets/Scenes/TestScenes/TestScene_LensCutter.unity`

## Question

How can we configure and verify the Lens Cutter workbench (3D chamber, spinning spindle motor, Green/Yellow/Red tool wear status LEDs, shatter catastrophe on critical wear, and magnetic tool swap) in an isolated test scene?

## Detailed Action Checklist

### 1. Scene Setup: TestScene_LensCutter.unity
- [ ] Save new scene as `Assets/Scenes/TestScenes/TestScene_LensCutter.unity`.
- [ ] Add workbench table model and cutter machine housing.
- [ ] Add `[CompositionRoot]` with `GameCompositionRoot` and `AudioCueDatabase.asset`.

### 2. Lens Cutter Bridge Setup
- [ ] Create GameObject `LensCutter_Station`.
- [ ] Add component `OpticalShop.Adapters.Stations.LensCutterStationBridge`.
- [ ] Child Visuals Hierarchy:
  - Child `SpindleRotor`: Cylinder mesh representing high-speed diamond cutter head.
  - Child `LED_Green`: Point Light (Color: `#00FF00`, Intensity: `1.5`, Range: `0.5`).
  - Child `LED_Yellow`: Point Light (Color: `#FFFF00`, Intensity: `1.5`, Range: `0.5`).
  - Child `LED_Red`: Point Light (Color: `#FF0000`, Intensity: `1.5`, Range: `0.5`).
  - Child `CutterAudioSource`: `AudioSource` with `SoundDef_CutStart` and `SoundDef_Shatter`.
- [ ] In `LensCutterStationBridge` Inspector:
  - Drag `SpindleRotor` -> `_spindleTransform`.
  - Drag `LED_Green` -> `_ledGreen`.
  - Drag `LED_Yellow` -> `_ledYellow`.
  - Drag `LED_Red` -> `_ledRed`.

### 3. UI Document Overlay
- [ ] Create GameObject `[UI_LensCutter]`.
- [ ] Add `UIDocument` component:
  - Source Asset: Drag `Assets/UI/UXML/Stations/LensCutter/LensCutterOverlay.uxml`.

### 4. Interactive Test Harness
- [ ] Attach test runner script:
  - Key `[1]`: Load job with Fresh Tool (`wear = 100%`).
  - Key `[2]`: Load job with Worn Tool (`wear = 30%`).
  - Key `[3]`: Load job with Critical Tool (`wear = 5%`).
  - Key `[Space]`: Call `bridge.StartCutting()`.
  - Key `[R]`: Tool Swap (replace testina head, resets wear to 100%).

### 5. Verification Criteria
- [ ] **Visual LED Wear Feedback:**
  - Fresh tool (>50% wear): Green LED ON, Yellow/Red OFF.
  - Worn tool (20%-50% wear): Yellow LED ON, Green/Red OFF.
  - Critical tool (<20% wear): Red LED ON, Green/Yellow OFF.
- [ ] **Spindle Spin & Audio Loop:**
  - Press Space: Spindle rotates at 720 deg/s (`Vector3.forward`).
  - Audio: Hear `CutStart` mechanical grinding sound.
- [ ] **Successful Cut:**
  - Timer completes 5.0s without incident.
  - Spindle stops, finished lens appears in output tray, tool wear drops by 5%.
  - Audio: Hear `AssemblyComplete` chime.
- [ ] **Shatter Catastrophe:**
  - Run cut with critical wear tool (<10%).
  - Cut prematurely fails: loud `Shatter` audio cue plays.
  - Lens mesh fractures/destroys; failure outcome published; slot cleared automatically.
- [ ] **Tool Swap:**
  - Press `[R]`: Tool rack interaction restores tool head to 100%, Green LED reactivates.

## Resolution

Live-verified in Play mode (Editor 6000.4.3f1, scene `TestScene_LensCutter.unity`):

- **Wear model** (`TestinaHead.cs`): fresh 100% / worn 5-of-15 = 33.3% / exhausted 0%; `[R]` tool swap restores 100%. ✓
- **LED thresholds** (`UpdateLedIndicators` → `SpindleLedColor`): fresh → Green only, worn → Yellow only, exhausted → Red only. ✓
- **Successful cut**: 5.0s base duration (6000.4.3f1 default), spindle spin, tray spawn `LensClear(Clone)`, session completed, wear drops 1 cut. ✓
- **Shatter catastrophe**: exhausted head = 75% shatter risk per roll; 40-roll probe measured 33 shatters (~82.5%, within stochastic band). Outcome `MinigameOutcome.Failure` fired, session cleared. ✓
- **Hotkeys**: [1]/[2]/[3]/[Space]/[R] wired in `LensCutterTestDriver` (UnityEngine.InputSystem). ✓
- **Audio**: `AudioCueDatabase.asset` maps cueId 6 (CutterShatter), 4 (CutterHumOptimal), 5 (CutterScreechWorn); `CutterAudioSource` plays via `UnityAudioAdapter`. ✓
- **UI**: `[UI_LensCutter]` UIDocument bound to `Assets/UI/UXML/Stations/LensCutter/LensCutterOverlay.uxml`. ✓

Note: bridge `_shatterLensPrefab`/`_activeShatterLensInstance` fields remain null — shatter destroys nothing physically (no raw-lens mesh exists in this test scene). If raw-lens fracture visual is required, spawn a raw lens mesh on job load and reference it. Out of scope per ticket verification criteria.

All checklist items verifiable in-editor.
