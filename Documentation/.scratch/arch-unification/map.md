# Map: Architecture Unification (Legacy Blocks.* → Clean OpticalShop.*)

Label: wayfinder:map
Status: open

## Destination

Legacy `Blocks.*` layer fully removed from the codebase; every game system runs on the clean `OpticalShop.*` stack (composition root + UnityDomainEventBus + repositories), verified by the TestScene_* harness and the pure-C# test suite. No `Blocks.*` files remain, no GameEvent ScriptableObject assets remain, no singleton `.Instance` except GameCompositionRoot.

## Notes

- Unity 6000.4.3f1. Incremental migration: legacy + clean coexist; each subsystem migrated one at a time; legacy files deleted when its last caller moves. Main scene `OpticalShop.unity` rewired progressively (see 17-main-scene-cutover).
- TestScene_* scenes (9) are the verification harness — they already run the clean stack (GameCompositionRoot wired); extend them as migration progresses. Do not retire.
- Previous rough plan `Documentation/Unificazione_Clean_Architecture.md` was DELETED (stale, partly wrong). This map is the single planning artifact.
- Stale-claims corrections vs old doc (verified against code):
  - CoreDirector uses static methods (`RequestAudio`, `RequestCameraShake`, `CreatePrefabEffect`), NOT `.Instance` — 21 call sites.
  - `IStationRepository` / `InMemoryStationRepository` do NOT exist (yet).
  - `ExecuteLensCutUseCase` does NOT exist; nearest is `ProcessLensCutProgressUseCase` (AudioPort only, no LensCutCompletedDomainEvent).
  - `SoundCueId` lives in `Application/Ports/IAudioPort.cs` (not Adapters), and lacks repair/Snellen cues the old doc listed.
  - `UnityAudioAdapter` has NO AudioSource pooling (single source + PlayClipAtPoint fallback).
  - `GameCompositionRoot` has NO `[DefaultExecutionOrder(-1000)]` and hard-codes `targetFrameRate = 10`.
  - `PhysicalStockAdapter` is NOT legacy — it is a clean-side adapter (Adapters/Inventory).
  - Legacy EconomyManager has NO namespace (global) — hidden coupling channel.
  - Legacy customer dialogue: `CustomerDialogueController` (Blocks.Gameplay.Customers.Dialogue) + `CustomerDialoguePresenter` (Assets/UI) — doc's `CustomerDialoguePresenter` name is real but doc's design (listens to CustomerStateChangedDomainEvent) is not implemented.
- Consult skills: `domain-modeling` for aggregate boundaries, `prototype` for adapter shapes.
- Standing preference: decisions, not deliverables — map done when route is clear, execution separate.
- **Quarantine policy (user, 2026-12-09):** unused/dead subsystems are NEVER permanently deleted — move them to a dedicated archive folder (location decided per-ticket; mechanics: exclude from runtime assemblies so they add no complexity, keep source recoverable). Applies to everything, not just the effects framework. Tickets that said "delete" must be re-read as "quarantine".

## Decisions so far

<!-- one line per closed ticket, enough to judge relevance, then zoom the link for the detail the ticket holds -->

- [01 — Audio migration strategy](issues/01-audio-migration-strategy.md): IAudioPort gains `position`/`follow` params + `StopCue`; SoundCueId +ExamCompletedChime (→18); multi-clip rows random-not-last; no pool (defer); AudioCueDatabase = single source of truth, SoundDef assets quarantine in 18; 5 repair/align/slide cues = net-new content, out of map. Port work split into new ticket 19 (prerequisite for 06, unblocks 05/08/09/12 audio cues).
- [04 — Test harness upgrade](issues/04-test-harness-upgrade.md): console harness compiles but can't run (Library csproj, Main dead); 18/19 use cases untested, zero event/adapter coverage; Unity Test Framework already in manifest — adopt it, mechanical conversion of 24 methods.
- [03 — Legacy cleanup targets](issues/03-legacy-cleanup-targets.md): IntPairEvent/FloatPairEvent + OLDFrameworkReference confirmed DEAD (delete); _Recovery = 23 scenes not 46 (inert backups); 7 test drivers alive via TestScenes — relocate to Editor/Tests asmdef, don't delete; Input events all ALIVE (3 consumers incl. SnellenTestSession.prefab) — keep.
- [02 — Event bus migration strategy](issues/02-event-bus-migration-strategy.md): UnityDomainEventBus sole surviving mechanism; static C# events → IDomainEvent on bus; input/UI stay adapter-side (CInputHandler raises typed domain events, SO layer dies); no bridge, incremental per-subsystem; migration order Phase→Economy→rest→GameEvents last; PhaseManager retires; event work rides inside subsystem tickets; quarantine all GameEvent assets+classes; static events retire at zero consumers. All 23 clean-side domain events already exist.
- [19 — Audio port extension](issues/19-audio-port-extension.md): BUILT — SoundCueId 21 values (+ExamCompletedChime, SleepSnore, Footstep, Eliminated; deviation from 01's 18), DB 21 rows (Footstep×9, Eliminated×4 clip-lists), StopCue, positional PlayCue as Adapters extension (Application asmdef noEngineReferences — port stays pure), UnityAudioAdapter follow-source + random-not-last. Verified: dotnet build 0 errors, batchmode import clean. 16 RequestAudio sites untouched (06).

## Not yet specified

- Save/load split-brain: legacy EconomyManager.SavePricing/LoadWalletBalance vs clean SaveGameUseCase — which owns persistence (likely 09, but unsharpened until inventory/economy shape is known).
- ~~Audio cue coverage gap~~ — resolved by 01: enum +ExamCompletedChime; 5 repair/align/slide cues ruled net-new content, out of this map.
- Editor tools disposition (16) may surface more fog once legacy UI presenters (13) settle.
- Audio cue→SoundDef mapping table for 06: 06 findings say ~12 of 16 live sites have no cue; 01 decided enum surface (18) but not which cue each of the 16 sites maps to. Likely resolves inside 06 (grilling) or becomes a small follow-up ticket.
- Test-harness upgrade path (04) may spawn follow-up tickets for use-case-level tests.

## Out of scope

- `Assets/_Recovery/` — 23 recovered scene copies (03 corrected the count from 46), repo hygiene, unrelated to unification.
- `OLDFrameworkReference/CorePlayerManager.cs` — fully commented-out dead file; quarantine in clean sweep (18), not a migration decision.
- `IntPairEvent` / `FloatPairEvent` — defined but zero references; quarantine in clean sweep (18).