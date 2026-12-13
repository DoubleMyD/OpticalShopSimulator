# 01 — Audio migration strategy: IAudioPort shape, SoundCueId surface, positional audio

Type: grilling
Status: resolved
Assignee: Claude (main session, 2026-12-09)

## Question

Legacy audio flows through `CoreDirector.RequestAudio(SoundDef)` (static, 21 call sites) into a `SoundSystem` that supports positional audio (`WithPosition`, `AttachedTo`, `Play(volume)`). Clean side has `IAudioPort.PlayCue(SoundCueId, volume)` — 2D only, no pooling, no spatial support, and `SoundCueId` (17 values) lacks the repair-bench and Snellen cues the old doc listed.

Decide:

1. Does `IAudioPort` need position/volume parameters (positional 3D cues), or do positional cues stay on a Unity-only bridge that legacy callers keep until 06?
2. What is the final `SoundCueId` surface — which cues from the old doc's list (ScrewTighten, FrameAlignClick, SolderHiss, RepairSuccess, ChartSlideNext, PatientCorrectBeep, PatientWrongBeep, ExamCompletedChime) actually exist in the codebase's 19 SoundDef assets and need mapping?
3. Does `UnityAudioAdapter` need the old doc's AudioSource pool (it currently has none), and is pooling worth it now or only when positional/multi-source demand appears?
4. Does the SoundDef→SoundCueId mapping need an editor-time conversion tool (batch), or manual per-cue migration during 06?

## Resolution (2026-12-09)

Standing preference applied: prefer polished solutions over minimum-diff.

1. **Positional 3D support** — extend `IAudioPort` now (option a). New method: `PlayCue(SoundCueId cueId, float volume = 1f, Vector3? position = null, Transform? follow = null)`. Null position = current 2D behavior (existing 17 cues unchanged); position = 3D one-shot at world position; follow = attached AudioSource (mirrors legacy `WithPosition`/`AttachedTo` mutual exclusivity). Adapter (`UnityAudioAdapter`) implements; no Unity-only bridge.
2. **SoundCueId surface** — final enum = current 17 + `ExamCompletedChime` (option a). The 5 repair/align/slide cues (ScrewTighten, FrameAlignClick, SolderHiss, RepairSuccess, ChartSlideNext) are net-new content work, out of this map. PatientCorrect/WrongBeep are mapping decisions on existing bowl assets, resolved in DB. `AudioCueDatabase.asset` (populated by `TestSceneAudioBuilder`) is the existing SoundDef→SoundCueId bridge — reuse, don't rebuild.
3. **AudioSource pooling** — defer (option c). No pool now; single-source `PlayOneShot` + pitch jitter stays. Upgrade knob if positional/multi-source overlap becomes audible.
4. **SoundDef→SoundCueId conversion** — manual per-site (option c). 16 live call sites across 9 files; no batch tool. Findings table + existing DB = lookup.
5. **`Stop`/`ForceSolo`** — add `StopCue(SoundCueId)` to `IAudioPort` (option a). Clean adapter stops AudioSources playing that cue's clip. Needed before 06 (only `PlaySoundEffect.cs:86` uses `ForceSolo`; that file lands in 15, but the clean port must cover the capability).
6. **Footstep's 9-clip pool** — clip list (option b). `AudioCueDatabase` row gains a clip list; adapter picks randomly (not last) per playback. Multi-clip SoundDefs (Footstep ×9, Eliminated ×4) both get list rows.
7. **AttachedTo** — `follow` param (option a), as in (1). 5 attached sites covered by one port method.
8. **OfficeBedStation null SoundDef** — map to cue with default clip (option b, polished preference). Create DB row for a sleep cue pointing at a default clip; 06 rewires the call to `PlayCue`.
9. **Migration sequencing** — split (option b). AFK ticket "audio port extension" first (port method, adapter positional + StopCue, DB clip lists + ExamCompletedChime + sleep cue), then 06 rewires the 16 call sites. Audio port work unblocks 08/12 (inventory/box UI cues) beyond 06.
10. **Cue→asset mapping authority** — `AudioCueDatabase` = single source of truth (option a). SoundDef assets + `SoundSystem` framework quarantined in 18 (never deleted, per quarantine policy).
11. **ExamCompletedChime** — add to SoundCueId + DB row pointing at existing `SoundDef_ExamComplete` clip (option a). No new clip art; distinct chime later = content work.

New ticket: **19 — Audio port extension** (AFK), prerequisite for 06 and unblocks 08/12 audio cues.

## Findings (AFK research — pending)

> Facts only; the decision below is the user's. Paths are relative to `D:\OpticalShop_Simulator\OpticalShopSimulator`.

### 1. SoundDef ScriptableObject inventory

`SoundDef` is `Blocks.Gameplay.Core.SoundDef` (`Assets\Scripts\Runtime\Framework\SoundSystem\SoundDef.cs`). It holds a `List<AudioClip> clips` plus pitch/volume/distance/filter config. **19 SoundDef assets exist**, all under `Assets\Audio\Sounddefs\` (none elsewhere; no assets in `Assets\Resources\`). Every clip GUID below resolves to a real audio file.

| # | Asset (path under `Assets\Audio\Sounddefs\`) | Clip field | Clips (count) → resolved file |
|---|---|---|---|
| 1 | `Default\SoundDef_CountdownBeep.asset` | clips | 1 → `Clips\UI and HUD\CountdownBeep.wav` |
| 2 | `Default\SoundDef_Eliminated.asset` | clips | 4 → `PlayerEliminated.wav` (×2), `Player Shatter.wav`, `PlayerElimenatedCubes.wav` |
| 3 | `Default\SoundDef_Footstep.asset` | clips | 9 → `Player_Footstep_01..09.wav` |
| 4 | `Default\SoundDef_PlayerHit.asset` | clips | 1 → `Player\Hit Dead And Respawn\PlayerHit.wav` |
| 5 | `Default\SoundDef_PlayerSpawn.asset` | clips | 1 → `Player\Hit Dead And Respawn\PlayerRespawn.wav` |
| 6 | `Stations\DeskStation\SoundDef_CorrectItemPlacedInBowl.asset` | clips | 1 → `OthersAssets\Starter Assets\...\Sfx\Player_Footstep_02.wav` |
| 7 | `Stations\DeskStation\SoundDef_CustomerArrivedAtDesk.asset` | clips | 1 → `Player\Hit Dead And Respawn\PlayerRespawn.wav` |
| 8 | `Stations\DeskStation\SoundDef_CustomerLeavesSatisfied.asset` | clips | 1 → `OthersAssets\Starter Assets\...\Sfx\Player_Land.wav` |
| 9 | `Stations\DeskStation\SoundDef_CustomerLeavesUnsatisfied.asset` | clips | 1 → `Player\Hit Dead And Respawn\PlayerElimenatedCubes.wav` |
| 10 | `Stations\DeskStation\SoundDef_WrongItemPlacedInBowl.asset` | clips | 1 → `Player\Hit Dead And Respawn\Player Shatter.wav` |
| 11 | `Stations\LensCutter\SoundDef_AssemblyComplete.asset` | clips | 1 → `OthersAssets\Starter Assets\...\Sfx\Player_Footstep_08.wav` |
| 12 | `Stations\LensCutter\SoundDef_CutStart.asset` | clips | 1 → `Player\Hit Dead And Respawn\PlayerElimenatedCubes.wav` |
| 13 | `Stations\LensCutter\SoundDef_Shatter.asset` | clips | 1 → `Player\Hit Dead And Respawn\Player Shatter.wav` |
| 14 | `Stations\SnellenTest\SoundDef_DetentClick.asset` | clips | 1 → `Clips\UI and HUD\CountdownBeep.wav` |
| 15 | `Stations\SnellenTest\SoundDef_ExamCancel.asset` | clips | 1 → `Player\Hit Dead And Respawn\PlayerEliminated.wav` |
| 16 | `Stations\SnellenTest\SoundDef_ExamComplete.asset` | clips | 1 → `Player\Hit Dead And Respawn\PlayerRespawn.wav` |
| 17 | `Stations\SnellenTest\SoundDef_PatientAngry.asset` | clips | 1 → `Player\Hit Dead And Respawn\PlayerElimenatedCubes.wav` |
| 18 | `Stations\SnellenTest\SoundDef_StepConfirm.asset` | clips | 1 → `Player\Footsteps And Landing\Player_Land.wav` |
| 19 | `Utility\SoundDef_FlipSign.asset` | clips | 1 → `Player\Hit Dead And Respawn\PlayerHit.wav` |

Note: all 19 use the single field name `clips`. Clip audio is placeholder stock (footstep/land/shatter/respawn/eliminated), reused across cues. Only `SoundDef_Eliminated` and `SoundDef_Footstep` carry multi-clip lists; the other 17 are single-clip.

**Parallel clean-side asset (not a SoundDef):** `Assets\Audio\AudioCueDatabase.asset` (`OpticalShop.Adapters.Audio.AudioCueDatabase`) holds 17 `SoundCueEntry { cueId, clip, defaultVolume, pitchVariation }` rows — one per `SoundCueId`, already populated by `Assets\Scripts\Editor\TestSceneAudioBuilder.cs` (menu "OpticalShop/Setup Arch-018 Audio Database and Scene"). That builder maps each `SoundCueId` to a `SoundDef.clips[0]` or a direct `.wav`, e.g. `TrialLensInsert → SoundDef_StepConfirm`, `AxisDialDetent → SoundDef_DetentClick`, `FocusPerfectTone → SoundDef_ExamComplete`, `CutterHeadSnap → SoundDef_AssemblyComplete`, `CutterScreechWorn → SoundDef_PatientAngry`. This is the existing SoundDef→SoundCueId bridge.

### 2. Current `SoundCueId` enum (17 values)

`Assets\Scripts\Runtime\Application\Ports\IAudioPort.cs`, in order:
1. TrialLensInsert
2. AxisDialDetent
3. FocusPerfectTone
4. CutterHeadSnap
5. CutterHumOptimal
6. CutterScreechWorn
7. CutterShatter
8. DoorBellChime
9. CashDrawerKaChing
10. CoinPick
11. BillPick
12. POSBeep
13. ReceiptPrint
14. SabotageSuccess
15. PatrolWhistle
16. GraffitiSpray
17. BouncerLeave

`IAudioPort` has a single method: `void PlayCue(SoundCueId cueId, float volume = 1f)`. No position, no clip list, no `Stop`.

### 3. `CoreDirector.RequestAudio(SoundDef)` call sites

`RequestAudio` is `CoreDirector.RequestAudio(SoundDef)` (`Assets\Scripts\Runtime\Components\CoreDirector.cs:85`) returning a `SoundRequestBuilder`. Grep finds **19 textual hits**: 1 method definition, 2 commented-out, leaving **16 live call sites** (the ticket's "21" is approximate). Live sites with their resolved SoundDef field → asset:

| File:line | Field | SoundDef asset |
|---|---|---|
| `Components\CPlayerController.cs:299` | `footstepSoundDef` | `SoundDef_Footstep` (via `Prefabs\Player\CPlayerCapsule.prefab`) |
| `Framework\Interactions\Effects\PlaySoundEffect.cs:82` | `soundToPlay` | per-instance `[SerializeField]` (generic interactable; not scene-assigned) |
| `Framework\Interactions\Effects\TeleportEffect.cs:148` | `teleportStartSFX` | per-instance `[SerializeField]` (generic; not scene-assigned) |
| `Framework\Interactions\Effects\TeleportEffect.cs:178` | `teleportEndSFX` | per-instance `[SerializeField]` (generic; not scene-assigned) |
| `Stations\CustomerDesk\BowlComponent.cs:59` | `correctItemSound` | `SoundDef_CorrectItemPlacedInBowl` (`Prefabs\Stations\DeskStation.prefab`) |
| `Stations\CustomerDesk\BowlComponent.cs:75` | `wrongItemSound` | `SoundDef_WrongItemPlacedInBowl` (`Prefabs\Stations\DeskStation.prefab`) |
| `Stations\CustomerDesk\CustomerDeskStation.cs:137` | `sound` (= satisfied/unsatisfied) | `SoundDef_CustomerLeavesSatisfied` / `SoundDef_CustomerLeavesUnsatisfied` (`DeskStation.prefab`) |
| `Stations\CustomerDesk\CustomerDeskStation.cs:159` | `customerArrivesSound` | `SoundDef_CustomerArrivedAtDesk` (`DeskStation.prefab`) |
| `Stations\DoorSign\DoorSignStation.cs:186` | `flipSoundDef` | `SoundDef_FlipSign` (`Scenes\OpticalShop.unity`) |
| `Stations\LensCutter\LensCutterStation.cs:386` | `cutStartSoundDef` | `SoundDef_CutStart` (`OpticalShop.unity`) |
| `Stations\LensCutter\LensCutterStation.cs:429` | `assemblyCompleteSoundDef` | `SoundDef_AssemblyComplete` (`OpticalShop.unity`) |
| `Stations\LensCutter\LensCutterStation.cs:445` | `shatterSoundDef` | `SoundDef_Shatter` (`OpticalShop.unity`) |
| `Stations\OfficeBed\OfficeBedStation.cs:67` | `sleepSoundDef` | **null** — scene has `sleepSoundDef: {fileID: 0}` (`OpticalShop.unity:1990`) |
| `Stations\SnellenTest\Session\WheelDetentInput.cs:122` | `_config.soundDef_detentClick` | `SoundDef_DetentClick` (`Data\Stations\SnellenTest\SnellenTestConfig.asset`) |
| `Stations\SnellenTest\Session\WheelDetentInput.cs:127` | `_config.soundDef_stepConfirm` | `SoundDef_StepConfirm` (`SnellenTestConfig.asset`) |
| `Stations\SnellenTest\Session\WheelDetentInput.cs:137` | `_config.soundDef_examCancel` | `SoundDef_ExamCancel` (`SnellenTestConfig.asset`) |

Commented-out (not live): `WheelDetentInput.cs:86` (dup detent click), `OLDFrameworkReference\CorePlayerManager.cs:309` (respawnSFX).

Two Snellen `SoundDef` fields are declared in `SnellenTestConfig.cs` (`soundDef_examComplete`, `soundDef_patientAngry`) and assigned in `SnellenTestConfig.asset`, but have **no `RequestAudio` call site** — they are only consumed indirectly by the clean-side `TestSceneAudioBuilder` mapping.

### 4. Old-doc cues MISSING from `SoundCueId` — do they exist as assets?

| Old-doc cue | In `SoundCueId`? | SoundDef asset exists? | Note |
|---|---|---|---|
| ScrewTighten | No | **No** — no such asset; RepairWorkbench has zero audio code | Would need a new clip + asset |
| FrameAlignClick | No | **No** — no such asset | Would need a new clip + asset |
| SolderHiss | No | **No** — no such asset | Would need a new clip + asset |
| RepairSuccess | No | **No** — no such asset | Would need a new clip + asset |
| ChartSlideNext | No | **No** — no such asset | Would need a new clip + asset |
| PatientCorrectBeep | No | **No dedicated asset**, but conceptually covered — `SoundDef_CorrectItemPlacedInBowl` exists (bowl "correct" cue); `SnellenTestConfig.soundDef_patientAngry` covers the wrong side | Mapping decision, not new art |
| PatientWrongBeep | No | **No dedicated asset** — `SoundDef_WrongItemPlacedInBowl` / `SoundDef_PatientAngry` exist | Mapping decision |
| ExamCompletedChime | Partially — `FocusPerfectTone` is a similar concept | **Yes** — `SoundDef_ExamComplete.asset` exists | Maps cleanly to a new/existing cue |

Summary: of the 8 old-doc cues, **only `ExamCompletedChime` has a backing SoundDef asset** (`SoundDef_ExamComplete`). `PatientCorrectBeep`/`PatientWrongBeep` have bowl-equivalent assets (`CorrectItemPlacedInBowl`/`WrongItemPlacedInBowl`) but no Snellen-specific ones. The five repair/align/slide cues (ScrewTighten, FrameAlignClick, SolderHiss, RepairSuccess, ChartSlideNext) have **no asset and no code path at all** — they are net-new work, not migrations.

### 5. Positional (3D) vs plain 2D usage

`SoundRequestBuilder` exposes `.WithPosition(Vector3)`, `.AttachedTo(Transform)`, `.ForceSolo()`, `.AsReserved(...)`, `.Play(float volume=1)`. Live call-site breakdown:

**Positional (attach or explicit position) — 8 sites:**
- `CPlayerController.cs:299` footstep — `.AttachedTo(transform).Play()`
- `PlaySoundEffect.cs:82` — `.WithPosition(position)` or `.AttachedTo(transform)` depending on `attachToObject` flag
- `TeleportEffect.cs:148` teleportStart — `.WithPosition(position).Play(sfxVolume)`
- `TeleportEffect.cs:178` teleportEnd — `.WithPosition(position).Play(sfxVolume)`
- `BowlComponent.cs:59` correctItem — `.WithPosition(soundSource.position).Play()`
- `BowlComponent.cs:75` wrongItem — `.WithPosition(soundSource.position).Play()`
- `CustomerDeskStation.cs:137` depart — `.AttachedTo(departedTransform).Play()`
- `CustomerDeskStation.cs:159` arrive — `.WithPosition(soundSource.position).Play()`

**Plain 2D (no position) — 8 sites:**
- `DoorSignStation.cs:186` flipSign
- `LensCutterStation.cs:386` cutStart
- `LensCutterStation.cs:429` assemblyComplete
- `LensCutterStation.cs:445` shatter
- `OfficeBedStation.cs:67` sleep (also null asset)
- `WheelDetentInput.cs:122` detentClick (volume only)
- `WheelDetentInput.cs:127` stepConfirm (volume only)
- `WheelDetentInput.cs:137` examCancel (volume only)

Roughly half the live sites are positional. Most positional cues are player/customer/station-anchored world sounds; the Snellen wheel and lens-cutter feedback are 2D UI/interaction sounds.

### 6. Does `UnityAudioAdapter` support position?

**No.** `Assets\Scripts\Runtime\Adapters\Audio\UnityAudioAdapter.cs` implements only `PlayCue(SoundCueId cueId, float volume)`. It holds a single `AudioSource _audioSource` (optional) and a `Dictionary<SoundCueId, CueSetting>` of `{Clip, DefaultVolume, PitchVariation}`. Playback path:
- If an `AudioSource` is injected → `_audioSource.PlayOneShot(clip, volume)` (with pitch jitter). This is a **single 2D source**; no position argument, no pooling.
- Else if `Camera.main` → `AudioSource.PlayClipAtPoint(clip, Camera.main.transform.position, volume)` — a throwaway 3D point-clip **at the camera**, not at any cue position.
- Else → `Debug.Log` fallback.

There is **no position parameter, no `AttachedTo`, no transform tracking, and no AudioSource pool**. The old `SoundSystem`/`SoundEmitter`/`SoundGameObject` pooling stack (`Assets\Scripts\Runtime\Framework\SoundSystem\`) is entirely separate and not reachable from `IAudioPort`. `AudioCueDatabase.PopulateAdapter(adapter)` only calls `RegisterClip` — it wires clips/volume/pitch, never position.

### Relevant files (absolute)
- `D:\OpticalShop_Simulator\OpticalShopSimulator\Assets\Scripts\Runtime\Application\Ports\IAudioPort.cs`
- `D:\OpticalShop_Simulator\OpticalShopSimulator\Assets\Scripts\Runtime\Adapters\Audio\UnityAudioAdapter.cs`
- `D:\OpticalShop_Simulator\OpticalShopSimulator\Assets\Scripts\Runtime\Adapters\Audio\AudioCueDatabase.cs`
- `D:\OpticalShop_Simulator\OpticalShopSimulator\Assets\Scripts\Runtime\Framework\SoundSystem\SoundDef.cs` (+ `SoundSystem.cs`, `SoundEmitter.cs`, `SoundGameObject.cs`, `SoundRequestBuilder.cs`)
- `D:\OpticalShop_Simulator\OpticalShopSimulator\Assets\Scripts\Runtime\Components\CoreDirector.cs` (RequestAudio at :85)
- `D:\OpticalShop_Simulator\OpticalShopSimulator\Assets\Scripts\Editor\TestSceneAudioBuilder.cs` (existing SoundDef→SoundCueId mapping)
- `D:\OpticalShop_Simulator\OpticalShopSimulator\Assets\Audio\AudioCueDatabase.asset` (17 populated entries)
- `D:\OpticalShop_Simulator\OpticalShopSimulator\Assets\Audio\Sounddefs\**` (19 SoundDef assets)
- Call sites: `CPlayerController.cs`, `PlaySoundEffect.cs`, `TeleportEffect.cs`, `BowlComponent.cs`, `CustomerDeskStation.cs`, `DoorSignStation.cs`, `LensCutterStation.cs`, `OfficeBedStation.cs`, `WheelDetentInput.cs`