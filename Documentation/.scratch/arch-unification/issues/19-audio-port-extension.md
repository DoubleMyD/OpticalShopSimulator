# 19 — Audio port extension: positional cues, StopCue, clip lists, DB rows

Type: task
Status: resolved
Assignee: Claude (subagent, 2026-12-09)
Blocked by: (none — prerequisite for 06; unblocks 05/08/09/12 audio cues)

## Question

AFK work, mechanical once 01 resolution is applied. No decision left — the decisions live in [01's resolution](01-audio-migration-strategy.md). Build the clean-side audio surface that 06 (CoreDirector migration) and 08/12 (inventory/box UI cues) need:

1. **`IAudioPort`** (`Application/Ports/IAudioPort.cs`): change `PlayCue(SoundCueId, float)` to `PlayCue(SoundCueId cueId, float volume = 1f, Vector3? position = null, Transform? follow = null)`; add `void StopCue(SoundCueId cueId)`. Null position = current 2D behavior (existing callers unaffected); position = 3D one-shot at world position; follow = attached AudioSource (mirrors legacy `WithPosition`/`AttachedTo` mutual exclusivity).
2. **`UnityAudioAdapter`**: implement positional path (3D one-shot at position, or attach-and-follow a pooled AudioSource), `StopCue` (stop AudioSources playing that cue's clip), and random-not-last clip selection for multi-clip cue rows. No pool required (deferred per 01 — single-source + `PlayClipAtPoint` fallback stays for 2D).
3. **`SoundCueId` enum**: add `ExamCompletedChime` (+1 → 18 values). The 5 repair/align/slide cues stay OUT (net-new content, not migration).
4. **`AudioCueDatabase`**: clip-list rows for multi-clip cues (`SoundDef_Footstep` ×9, `SoundDef_Eliminated` ×4); new rows: `ExamCompletedChime` → `SoundDef_ExamComplete` clip, sleep cue → default clip (OfficeBedStation null-SoundDef site, per 01 Q8). Existing 17 rows stay as-is.
5. **`TestSceneAudioBuilder`**: extend mapping so the 18 cues are populated for the test harness.

Out of scope: rewiring the 16 `RequestAudio` call sites (that is 06), SoundDef asset deletion (quarantine in 18).

## Resolution (2026-12-09, AFK subagent)

Built. All four assemblies (`OpticalShop.Application`, `OpticalShop.Adapters`, `OpticalShop.Tests`, `Assembly-CSharp-Editor`) compile with **0 errors** via `dotnet build` on the Unity-generated csprojs, and a Unity 6000.4.3f1 batchmode import recompiled scripts cleanly with no `error CS` lines and no asset import failures.

### What was built

**1. `IAudioPort`** (`Assets\Scripts\Runtime\Application\Ports\IAudioPort.cs`)
- `SoundCueId`: **21 values** — original 17 + `ExamCompletedChime` (18) + `SleepSnore` (19) + `Footstep` (20) + `Eliminated` (21). See deviation note below.
- Port keeps the 2-arg `PlayCue(SoundCueId, float volume = 1f)` (unchanged — all 15 existing callers compile as-is) plus new `void StopCue(SoundCueId)`.
- **The 4-arg positional `PlayCue` does NOT live on the interface.** `OpticalShop.Application` has `noEngineReferences: true`, so `Vector3`/`Transform` cannot be named there (verified by compile error CS0246). The positional surface is an extension method in the Adapters assembly instead (see 2).

**2. `UnityAudioAdapter`** (`Assets\Scripts\Runtime\Adapters\Audio\UnityAudioAdapter.cs`)
- `PlayCue(SoundCueId, float)` — interface impl, delegates to the 4-arg overload with null position/follow (2D behavior preserved).
- `PlayCue(SoundCueId, float, Vector3?, Transform?)` — positional: `follow` (attached looping source) wins over `position` (one-shot `PlayClipAtPoint` at the world position); both null → existing 2D path (injected `PlayOneShot` + pitch jitter, `PlayClipAtPoint` at camera fallback).
- `StopCue(SoundCueId)` — destroys the cue's follow-source GameObject if present. **Ceiling (ponytail comment in file):** with no pool, StopCue cannot reach one-shots on the injected `_audioSource` or `PlayClipAtPoint`'s throwaway sources; only attach-and-follow sources are tracked/stoppable.
- `RegisterClips(cueId, AudioClip[], ...)` added; `RegisterClip` delegates to it.
- **Random-not-last** clip selection for multi-clip rows (`PickClip`), matching legacy `SoundDef.RandomNotLast`.
- Follow sources: one looping `AudioSource` (`spatialBlend = 1`) parented to the target transform, reused on re-trigger (clip/volume updated, re-parented, replayed if stopped) — mirrors legacy `AttachedTo`.

**3. `UnityAudioAdapterExtensions`** (NEW: `Assets\Scripts\Runtime\Adapters\Audio\UnityAudioAdapterExtensions.cs`)
- `PlayCue(this IAudioPort, SoundCueId, float, Vector3?, Transform?)` — the positional surface over the pure port. Dispatches to `UnityAudioAdapter`'s 4-arg overload; degrades to 2D for any other `IAudioPort` implementation (there are none today). No default values on the extension params to avoid overload-ambiguity with the adapter's 2-arg overload.

**4. `AudioCueDatabase`** (`Assets\Scripts\Runtime\Adapters\Audio\AudioCueDatabase.cs` + `Assets\Audio\AudioCueDatabase.asset`)
- `SoundCueEntry` gains `public List<AudioClip> clips` (nullable; empty/absent for single-clip cues). Existing 17 rows untouched — serialized `clips: []` on them.
- `PopulateAdapter` registers clip-list rows via `RegisterClips`, single-clip via `RegisterClip`.
- DB now has **21 rows** (17 existing + 4 new): `ExamCompletedChime` → `SoundDef_ExamComplete` clip; `SleepSnore` → default clip `Player_Footstep_01.wav` (placeholder — no dedicated sleep clip asset exists); `Footstep` → 9-clip list from `SoundDef_Footstep.asset`; `Eliminated` → 4-clip list from `SoundDef_Eliminated.asset`. Asset hand-edited in Unity YAML format (verified list syntax against `SoundDef_*.asset` conventions); regenerates identically via the editor builder.

**5. `TestSceneAudioBuilder`** (`Assets\Scripts\Editor\TestSceneAudioBuilder.cs`)
- `ResolveClip` helper extracted; `AddListEntry` added for clip-list rows.
- Mapping now covers **all 21 cues**: 17 existing unchanged + `ExamCompletedChime` → `SoundDef_ExamComplete.asset` + `SleepSnore` → `Player_Footstep_01.wav` + `Footstep`/`Eliminated` via `AddListEntry` from their SoundDefs. Regenerated by menu item "OpticalShop/Setup Arch-018 Audio Database and Scene".

### Deviations from 01

1. **Enum count: 21, not 18.** 01 Q2 capped the enum at `+ExamCompletedChime` (→18). But 01 Q6 also mandates clip-list DB rows for `Footstep` (×9) and `Eliminated` (×4), and `SoundCueEntry.cueId` is enum-typed — those rows are inexpressible without enum values. `Footstep`/`Eliminated` are live `RequestAudio` sites (CPlayerController.cs:299 footstep; Eliminated SoundDef) being migrated, not net-new content, so they belong in the enum. The 5 repair/align/slide cues (ScrewTighten, FrameAlignClick, SolderHiss, RepairSuccess, ChartSlideNext) remain OUT per 01 (no assets, no code path — net-new content). `SleepSnore` (19) is required by 01 Q8's sleep-cue DB row and likewise needs an enum value to be callable from 06. **Total: 17 + ExamCompletedChime + SleepSnore + Footstep + Eliminated = 21.** Flagged here per the ticket's instruction; the 01 "18 values" figure did not account for the sleep/clip-list cues it also mandates.
2. **Positional `PlayCue` lives in an Adapters extension, not on `IAudioPort`.** The port assembly cannot name `Vector3`/`Transform` (`noEngineReferences: true`). Functionally equivalent for 06's migration; the port stays pure C# as designed.
3. **`SleepSnore` default clip is a placeholder** (`Player_Footstep_01.wav`) — no sleep/snore clip asset exists in the project. Real clip = content work.

### Out of scope (unchanged)
- The 16 `RequestAudio` call sites are NOT rewired (ticket 06).
- SoundDef assets NOT deleted (quarantine in 18).
- No AudioSource pool (deferred per 01 Q3; single-source + `PlayClipAtPoint` fallback stays for 2D).