# Snellen Eye Test Minigame Design

## Context

The Exam Chair + Phoropter station triggers a minigame where the player acts as an optometrist adjusting lens values. In reality, the patient looks through the phoropter while the doctor adjusts from behind — so the player sees the **back of the machine** with the adjustment dial in reach, and watches a Snellen chart on the far wall blur/sharpens live based on their adjustments. The design uses UI Toolkit for all UI elements.

## Architecture: EyeTestSession Pattern (Approach C)

All three minigames (Snellen, Lens Cutter, Repair Bench) share the same lifecycle pattern: `EyeTestSession` manages the flow, visual/audio components react to its state events. This is the recommended template for all future minigames.

```
ExamChairStation.Interact() → EyeTestSession.Start(target)
    PhoropterDial.drag → OnValueChanged(float value)
        EyeTestSession.currentValue = value
            SnellenChartBlur.Update(proximityToTarget)
            EyeTestUIOverlay.Update(dial + tolerance ring)
            AudioCue.Play(distance threshold crossed)
    Player releases dial → EyeTestSession.Complete(proximity check)
        ExamChairData.GenerateTicket(perfectFit) → EconomyManager.AddItem() / ReputationManager.GainXP()
```

## Components (4 files)

### 1. `EyeTestSession.cs` — Game Manager Singleton

**File:** `Assets/Scripts/Runtime/Stations/EyeTestSession.cs`

- Lifecycle: `Start()` locks player input, generates random target (-6 to +6 diopters), starts minigame flow
- During gameplay: checks distance between dial value and target each frame, triggers audio cues at thresholds
- On completion: `Complete(success)`, calculates Perfect Fit bonus, returns PrescriptionTicket
- **Event interface:** `OnSessionStarted`, `OnValueChanged`, `OnSessionCompleted` — allows other components to react without direct references

### 2. `PhoropterDial.cs` — Drag-to-Rotate Dial Component

**File:** `Assets/Scripts/Runtime/Stations/EyeTestSession.cs` (attached to dial mesh)

- Click-and-drag a circular knob in the scene
- Uses raycast from mouse to dial plane, converts distance to diopter value (-10 to +10 range)
- Spins the visual dial object as player drags
- Raises `OnValueChanged(value)` event each frame with current dial position
- **Reuse:** Similar drag-to-rotate pattern works for Lens Cutter's stress meter later

### 3. `SnellenChartBlur.cs` — Shader Driver on Wall Chart

**File:** `Assets/Scripts/Runtime/Stations/EyeTestSession.cs` (attached to chart mesh on wall)

- Reads current dial value vs target from EyeTestSession
- Computes proximity: distance 0 = perfect match, 1+ = very far
- Passes computed blur amount (0.0 to 1.0) to UnsharpMask shader's `BlurAmount` property
- Distance 0-25% of tolerance → sharp. Beyond tolerance → max blur
- Uses custom URP-compatible UnsharpMask or EdgeDetect shader

### 4. `EyeTestUIOverlay.cs` — UI Toolkit Overlay Panel

**File:** `Assets/Scripts/Runtime/Stations/EyeTestSession.cs` (attached to UIDocument)

- Visible during the minigame only. Hides on completion.
- Shows: current lens value (e.g. "-3.5 D"), tolerance ring (green/yellow/red), Stop button alternative
- Implemented as **UI Toolkit VisualElement tree** (not uGUI Canvas). Uses `UIDocument` component for rendering.

## Tolerance Tiers (from ReputationManager)

| Reputation | Tolerance | Description |
|------------|-----------|-------------|
| Rep 1-2 | ±5.0 diopters | Wide — forgiving for new players |
| Rep 3-4 | ±2.0 diopters | Moderate |
| Rep 5+ | ±0.5 diopters | Tight — requires precision |

## Audio Cue Thresholds

| Distance from Target | Audio Cue |
|---------------------|-----------|
| > tolerance (outside range) | "Too blurry!" |
| Within 1.5× tolerance | "Getting better..." |
| Within tolerance (inside range) | "That's it! / Perfect!" |
| Exactly at target (±0.1) | "Perfect Fit!" (bonus sound) |

## Data Flow

```
ExamChairStation.Interact() → EyeTestSession.Start(targetPrescription)
    PhoropterDial.drag → OnValueChanged(float value)
        EyeTestSession.currentValue = value
            SnellenChartBlur.Update(proximityToTarget) — drives shader
            EyeTestUIOverlay.Update(dial + tolerance ring) — UI Toolkit
            AudioCue.Play(distance threshold crossed) — audio feedback
    Player releases dial → EyeTestSession.Complete(proximity check)
        ExamChairData.GenerateTicket(perfectFit) → PrescriptionTicket { MyopiaValue, PerfectFit }
        ReputationManager.GainXP(perfectFit ? bonus : standard)
        EconomyManager.AddItem(ticket → used by Lens Cutter)
```

## Shader: UnsharpMask for Snellen Chart

- Custom URP 2D shader attached to chart MeshRenderer material
- One float property: `BlurAmount` (0 = sharp, 1 = max blur)
- Lerp between original texture and downscaled+upscaled copy based on proximity percentage
- Proximity 0-25% of tolerance → BlurAmount = 0. Beyond tolerance → BlurAmount = 1.0

## Scope & Boundaries

- **In scope:** Session manager, dial input component, shader driver, UI Toolkit overlay panel, audio cue system
- **Out of scope:** The actual Snellen chart texture art (use placeholder), the phoropter 3D model (already exists as station prefab)
- **No persistent data:** Each session generates new random target. No save/load needed for minigame state
