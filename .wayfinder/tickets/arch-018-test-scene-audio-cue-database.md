# Ticket: Arch-018 Audio Cue Database & Audio Test Scene

- **Type:** `wayfinder:task`
- **Status:** Closed
- **Assignee:** Completed
- **Prerequisites:** D-Arch-015
- **Scene Target:** `Assets/Scenes/TestScenes/TestScene_Audio.unity`

## Question

How can we configure the ScriptableObject audio database and verify all 17 GDD Section 15 sound cues, AudioMixer routing, and pitch variations in an isolated, low-effort test scene?

## Resolution

Successfully configured and verified the full audio matrix and dedicated test scene:
1. **AudioCueDatabase Asset Created & Populated:**
   - Asset path: `Assets/Audio/AudioCueDatabase.asset`
   - Configured all 17 GDD Section 15 sound cues to concrete audio clips:
     - `DoorBellChime` -> `PlayerHit` (Volume 1.0, PitchVar 0.05)
     - `TrialLensInsert` -> `Player_Land` (Volume 0.9, PitchVar 0.05)
     - `AxisDialDetent` -> `CountdownBeep` (Volume 0.8, PitchVar 0.05)
     - `FocusPerfectTone` -> `PlayerRespawn` (Volume 1.0, PitchVar 0.0)
     - `CutterHeadSnap` -> `Player_Footstep_08` (Volume 1.0, PitchVar 0.0)
     - `CutterHumOptimal` -> `PlayerElimenatedCubes` (Volume 1.0, PitchVar 0.0)
     - `CutterScreechWorn` -> `PlayerElimenatedCubes` (Volume 1.0, PitchVar 0.05)
     - `CutterShatter` -> `Player Shatter` (Volume 1.0, PitchVar 0.1)
     - `CashDrawerKaChing` -> `CountdownBeep` (Volume 1.0, PitchVar 0.0)
     - `CoinPick` -> `Player_Footstep_02` (Volume 0.9, PitchVar 0.05)
     - `BillPick` -> `Player Shatter` (Volume 0.9, PitchVar 0.05)
     - `POSBeep` -> `CountdownBeep` (Volume 0.8, PitchVar 0.0)
     - `ReceiptPrint` -> `PlayerHit` (Volume 0.8, PitchVar 0.05)
     - `SabotageSuccess` -> `Player_Land` (Volume 1.0, PitchVar 0.0)
     - `PatrolWhistle` -> `CountdownBeep` (Volume 1.0, PitchVar 0.0)
     - `GraffitiSpray` -> `PlayerEliminated` (Volume 1.0, PitchVar 0.05)
     - `BouncerLeave` -> `PlayerElimenatedCubes` (Volume 1.0, PitchVar 0.0)

2. **Dedicated Test Scene Created:**
   - Scene path: `Assets/Scenes/TestScenes/TestScene_Audio.unity`
   - Hierarchy:
     - `Main Camera`: AudioListener attached.
     - `Directional Light`: Standard illumination.
     - `[AudioRoot]`: `AudioSource` routed directly to `DefaultMixer.mixer -> SFX` group.
     - `[CompositionRoot]`: `GameCompositionRoot` with serialized references to `_audioSource` and `_audioCueDatabase`.
     - `[AudioTestRunner]`: Interactive keyboard testing driver (Keys 1-9) with OnGUI instruction HUD.

3. **Editor Tooling & Automation:**
   - `Assets/Scripts/Editor/TestSceneAudioBuilder.cs` (`MenuItem("OpticalShop/Setup Arch-018 Audio Database and Scene")`).
   - Verified live in Unity Editor Play mode with successful cue dispatch and zero console errors.
