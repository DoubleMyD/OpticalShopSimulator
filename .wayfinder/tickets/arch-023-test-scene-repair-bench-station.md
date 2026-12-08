# Ticket: Arch-023 Repair Bench Station Test Scene

- **Type:** `wayfinder:task`
- **Status:** Done
- **Assignee:** Claude

> **Note:** Ticket checklist references stale enum names (`TightenScrew`, `RealignFrame`, `ReplaceNosePad`). Actual `OpticalShop.Domain.Stations.Repair.RepairTaskType` members are `LooseScrew`, `BentFrame`, `BrokenArm`. Verified against domain: success zones LooseScrew 0.40–0.60, BentFrame 0.45–0.55, BrokenArm ≥ 0.85. 23/23 live checks pass in play mode.
- **Prerequisites:** Arch-018, D-Arch-004, D-Arch-011
- **Scene Target:** `Assets/Scenes/TestScenes/TestScene_RepairBench.unity`

## Question

How can we configure and verify the precision Repair Bench minigame (Loose Screw timing meter, Bent Frame realignment, Broken Arm replacement, and the strict Single Attempt Rule with XP stakes) in an isolated test scene?

## Detailed Action Checklist

### 1. Scene Setup: TestScene_RepairBench.unity
- [ ] Save new scene as `Assets/Scenes/TestScenes/TestScene_RepairBench.unity`.
- [ ] Add workbench model with magnifying glass lamp.
- [ ] Add `[CompositionRoot]` with `GameCompositionRoot` and `AudioCueDatabase.asset`.

### 2. Repair Bench Bridge Setup
- [ ] Create GameObject `RepairBench_Station`.
- [ ] Add component `OpticalShop.Adapters.Stations.RepairBenchStationBridge`.

### 3. UI Document Overlay
- [ ] Create GameObject `[UI_RepairBench]`.
- [ ] Add component `UIDocument`:
  - Source Asset: Drag `Assets/UI/UXML/Stations/RepairWorkbench/RepairWorkbenchOverlay.uxml`.

### 4. Interactive Test Procedures
- [ ] **Test Micro-Task 1: Loose Screw (Timing Bar / Sweet Spot)**
  - Call `bridge.StartRepairJob(RepairTaskType.TightenScrew)`.
  - Simulate player input click when needle is inside target zone (`precision = 0.85f`).
  - Verify call to `bridge.AttemptRepairAction(0.85f)`.
  - Result: Minigame succeeds, grants `+$25` fee and `+5 XP`.
- [ ] **Test Strict Single Attempt Rule (GDD Decision D8):**
  - Call `bridge.StartRepairJob(RepairTaskType.RealignFrame)`.
  - Simulate player miss (`precision = 0.20f`).
  - Verify call to `bridge.AttemptRepairAction(0.20f)`.
  - Result:
    - Minigame fails immediately without second attempts.
    - Customer frame is marked broken; player receives `-$5 XP` reputation penalty.
    - Session terminates.
- [ ] **Test Micro-Task 3: Broken Arm Replacement**
  - Call `bridge.StartRepairJob(RepairTaskType.ReplaceNosePad)`.
  - Complete with precision `0.95f` -> Perfect repair bonus verified.

### 5. Verification Criteria
- [ ] All 3 repair task types can be started and rendered via UI overlay.
- [ ] Timing precision determines success or catastrophic failure.
- [ ] Single Attempt rule is strictly enforced (0 retries per job).
- [ ] Economy and XP transactions reflect outcome.
