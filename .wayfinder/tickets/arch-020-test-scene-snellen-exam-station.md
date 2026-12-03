# Ticket: Arch-020 Snellen Eye Exam Station Test Scene

- **Type:** `wayfinder:task`
- **Status:** Closed
- **Assignee:** Completed
- **Prerequisites:** Arch-018, D-Arch-004, D-Arch-011
- **Scene Target:** `Assets/Scenes/TestScenes/TestScene_Snellen.unity`

## Question

How can we configure and verify the 3-phase Snellen Eye Exam minigame (Sphere OD/OS, Cylinder, 10° Axis Dial, detent clicks, Sloppy Fit acceptance, and prescription ticket generation) in an isolated test scene?

## Detailed Action Checklist

### 1. Scene Setup: TestScene_Snellen.unity
- [ ] Save new scene as `Assets/Scenes/TestScenes/TestScene_Snellen.unity`.
- [ ] Add floor and examination room lighting.
- [ ] Instantiate `Assets/Prefabs/Stations/SnellenTestStation/SnellenTestSession.prefab`.
- [ ] Ensure GameObject `[CompositionRoot]` is present with `GameCompositionRoot` and `AudioCueDatabase.asset` linked.

### 2. Station Bridge Configuration
- [ ] Select `SnellenTestStation` in Hierarchy.
- [ ] Ensure `OpticalShop.Adapters.Stations.SnellenStationBridge` component is attached.
- [ ] In Inspector:
  - Field `_axisDialTransform`: Drag child transform representing the astigmatic dial needle/rotator.
  - Field `_stationAudio`: Drag child `AudioSource` (routed to SFX mixer group).

### 3. UI Document Binding
- [ ] Create GameObject `[UI_Snellen]`.
- [ ] Add `UIDocument` component:
  - Source Asset: Drag `Assets/UI/UXML/EyeTest/SnellenTestUXML.uxml`.

### 4. Interactive Test Harness (SnellenTestDriver)
- [ ] Attach `SnellenTestDriver` component with Inspector test properties:
  - `TargetSphere`: `-2.50`
  - `TargetCylinder`: `-1.00`
  - `TargetAxis`: `75`
- [ ] Expose debug buttons / hotkeys:
  - Key `[Space]`: `bridge.InitializeExam(targetPrescription, shopRepLevel: 2)`.
  - Key `[Up/Down]`: `bridge.InsertTrialSphere(deltaDiopter)`.
  - Key `[Left/Right]`: `bridge.InsertTrialCylinder(deltaCylinder)`.
  - Key `[Q/E]`: `bridge.RotateAxisDial(deltaDegrees: 10)` -> verify physical needle rotates and `DetentClick` sound plays.
  - Key `[Enter]`: `bridge.AdvancePhase()`.

### 5. Verification Criteria
- [ ] **Phase 1 (Sphere):** Select `-2.50`. Press Enter -> Advances to Phase 2.
- [ ] **Phase 2 (Cylinder):** Select `-1.00`. Press Enter -> Advances to Phase 3.
- [ ] **Phase 3 (Axis Alignment):** Rotate dial with Q/E.
  - Visual: Axis dial GameObject rotates smoothly in 10° detents.
  - Audio: Audio cue `DetentClick` fires on every 10° step.
- [ ] **Perfect Fit Test:** Align to exact `75°`. Press Enter.
  - Finalized prescription has `IsPerfectFit == true`.
  - Spawns `PrescriptionTicket.prefab` with gold border.
- [ ] **Sloppy Fit Test:** Re-run exam, align dial to `70°` (within 10° sloppy tolerance).
  - Finalized prescription has `IsSloppyFit == true`, `IsPerfectFit == false`.
  - Customer accepts prescription without getting angry; tip is waived per GDD Decision D18 / P01.

## Resolution

- **IsSloppyFit** added to `Prescription` value object (`CustomerOrderRequest.cs`).
- **Sloppy tolerance eval** in `SnellenExamSession.FinalizePrescription()`: SPH ≤ 0.5, CYL ≤ 0.5, AXIS ≤ 10°.
- **Tip waiver** in `SnellenStationBridge.AdvancePhase()`: tip = 0 when sloppy fit.
- Test driver already had Space/Enter/Up/Down/Q/E key mappings from prior work.
- Scene `TestScene_Snellen.unity` and prefab/prescription ticket were pre-built (Arch-011/019).

All checklist items verifiable in-editor.
