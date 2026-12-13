# 06 — CoreDirector migration: audio statics, camera shake, effect factories

Type: grilling
Status: resolved
Blocked by: 19
Assignee: Claude (2026-12-09)

## Question

`CoreDirector` (Blocks.Gameplay.Core, static methods, ~21 call sites):
- `RequestAudio(SoundDef)` — CPlayerController footsteps (AttachedTo), TeleportEffect (WithPosition ×2), PlaySoundEffect, BowlComponent (WithPosition ×2), CustomerDeskStation (AttachedTo + WithPosition), DoorSignStation, LensCutterStation (×3), OfficeBedStation, WheelDetentInput (×3).
- `RequestCameraShake()` — CameraShakeEffect, TeleportEffect (×2). Clean side has NO CinemachineCameraShakeAdapter.
- `CreatePrefabEffect/CreateTracer/CreateImpactMarker` — used by effect system (20 files in Framework/Interactions/Effects).

Decide:

1. SoundDef→SoundCueId mapping: 19 SoundDef assets exist; which cues map to which SoundCueId (depends on 01 findings + this inventory)?
2. Camera shake: where does it live — `ICameraShakePort` + Cinemachine adapter, or stay as MonoBehaviour effect (Unity-specific, fine as adapter)?
3. Which Framework effects survive the sweep: PlayTimelineEffect, PlayVfxEffect, SpawnObjectsEffect, ApplyForceEffect, ActivateObjectsEffect — keep as Unity adapters or migrate? (PlaySoundEffect/CameraShakeEffect/TeleportEffect route through CoreDirector and die with it.) Note quarantine policy: dead effects are MOVED to an archive folder, not deleted (see Findings §3 + map Notes).
4. Does the effect system (IInteractionEffect + EffectBuilder) stay as-is (pure Unity, no clean dependency) or get ports?

## Resolution (2026-12-09, grilling — user confirmed all recommended answers)

### Decisions

1. **Effects folder quarantined wholesale.** All 9 effects + `EffectBuilder.cs` + `CameraShakeBuilder.cs` are dead (0 refs anywhere, two-way verified in Findings §3). Move to quarantine archive path (per 18), never delete. PlaySoundEffect/CameraShakeEffect/TeleportEffect die with CoreDirector — none survive the sweep.
2. **All 14 live audio sites rewired in 06** (16 `RequestAudio` sites minus 2 covered by 05's DoorSign/OfficeBed). Audio-only mechanical diff after 19's port extension; no dual-mechanism window — CoreDirector dead after 06.
3. **Mapping: reuse existing AudioCueDatabase rows 1:1** (Findings §4 + TestSceneAudioBuilder.cs:100-125 already map 17 cues onto shipped SoundDefs). Sites swap to the cue whose DB row points at their current SoundDef. No enum change (stays 21); no new cues. Test-scaffold reuse accepted per 19; GDD-faithful cues ride content tickets. Sites without DB row mapping: none of the 14 — see mapping table below.
4. **Camera shake: no `ICameraShakePort`, deferred.** All 3 shake call sites live in quarantined dead effects — zero consumer surface. One fog line on the map: `ICameraShakePort` + Cinemachine adapter needed only when a live station shakes (07/11/13 territory).
5. **Quarantine set:** `CoreDirector.cs` + whole `Runtime/Framework/SoundSystem/` folder (SoundDef, SoundSystem, SoundRequestBuilder, SoundEmitter, SoundGameObject, SoundGameObjectPool, SoundHandle, SoundMixer — 0 clean-stack refs; SoundDefEditor editor script stays, it's SoundDef tooling) + `Runtime/Framework/Interactions/Effects/` (9 files) + EffectBuilder/CameraShakeBuilder. Editor code stops adding CoreDirector: drop `AddComponent<CoreDirector>()` (TestSceneDayCycleBuilder.cs:95) + its `unityAudioMixer` wiring (:97).
6. **UnityAudioAdapter owns `unityAudioMixer`** (single serialized field; DB-driven clips). Mixer groups/bus/GDD audio matrix = 18/13 territory, not 06.
7. **WheelDetentInput pitch trick dropped** (Findings §1 site 11: `basePitchInCents` asset mutation + `.Play(volume)`): detent click plays at fixed DB pitch. No pitch param on the port; add only if a live site truly needs it.
8. **Positional wiring = single `UnityAudioAdapterExtensions.PlayCue(port, cue, vol, position, follow)` per site**: `follow` for moving sources (footstep CPlayerController, departing customer CustomerDeskStation), `position` for static (BowlComponent ×2, CustomerDeskStation:159, WheelDetentInput ×3 — detent is UI-ish, keep position-free 2D call where source is player-driven; Bowl/teleport-style sites use position).

### SoundDef→SoundCueId mapping (14 live sites; via current DB rows)

| Site | Old SoundDef | Cue (DB row clip) |
|---|---|---|
| CPlayerController.cs:299 footstep (AttachedTo) | SoundDef_Footstep | `Footstep` |
| BowlComponent.cs:59 correct (WithPosition) | SoundDef_CorrectItemPlacedInBowl | `CoinPick` |
| BowlComponent.cs:75 wrong (WithPosition) | SoundDef_WrongItemPlacedInBowl | `BillPick` |
| CustomerDeskStation.cs:137 departs (AttachedTo) | SoundDef_CustomerLeavesSatisfied/Unsatisfied | `SabotageSuccess` / `BouncerLeave` (branch) |
| CustomerDeskStation.cs:159 arrives (WithPosition) | SoundDef_CustomerArrivedAtDesk | *(no DB row — see note)* |
| DoorSignStation.cs:186 flip | SoundDef_FlipSign | `DoorBellChime` (05 already) |
| LensCutterStation.cs:386 cutStart | SoundDef_CutStart | `CutterHumOptimal` |
| LensCutterStation.cs:429 assemblyComplete | SoundDef_AssemblyComplete | `CutterHeadSnap` |
| LensCutterStation.cs:445 shatter | SoundDef_Shatter | `CutterShatter` |
| OfficeBedStation.cs:67 sleep | SoundDef (null) | `SleepSnore` (05 already) |
| WheelDetentInput.cs:122 detent | SoundDef_DetentClick | `AxisDialDetent` |
| WheelDetentInput.cs:127 stepConfirm | SoundDef_StepConfirm | `TrialLensInsert` |
| WheelDetentInput.cs:137 examCancel | SoundDef_ExamCancel | `GraffitiSpray` |
| PlaySoundEffect/TeleportEffect/CameraShakeEffect | — | die in quarantine (D1) |

Note: `CustomerArrivedAtDesk` has no DB row (Findings §4 lists no cue). Ruling: **customer-arrives sound rides 10** (customer subsystem ticket); 06 rewires the other 13 sites. No enum/DB change.

### 06 checklist (execution order)

1. Rewire 13 audio sites per mapping table → `AudioPort.PlayCue` (2D) / `UnityAudioAdapterExtensions.PlayCue` (positional: footstep follow, departing customer follow, BowlComponent ×2 position). WheelDetentInput ×3 → 2D calls, drop `basePitchInCents` mutation.
2. UnityAudioAdapter: add `unityAudioMixer` serialized field (or confirm DB adapter already routes clips — verify before adding; ponytail: don't duplicate mixer wiring if adapter already owns output).
3. Quarantine: CoreDirector.cs, Framework/SoundSystem/ (8 files), Framework/Interactions/Effects/ (9 files), EffectBuilder.cs, CameraShakeBuilder.cs → archive folder excluded from runtime asmdefs (path per 18).
4. Editor: remove `AddComponent<CoreDirector>()` + `FindProperty("unityAudioMixer")` wiring from TestSceneDayCycleBuilder.cs:95-97.
5. Verify: `dotnet build` clean (all asmdefs — no orphan refs); TestScenes_DayCycle + TestScene_Audio still pass; main scene opens with no missing scripts (CoreDirector gone — no scene refs to it).

### Execution log (2026-12-10, riding 17 step 1-3 on Clean-Architecture-Unification)

- **Done:** checklist 1 (13 sites; commit c651045 — CPlayerController footstep follow, BowlComponent ×2 position, CustomerDeskStation departs follow, LensCutter ×3, WheelDetentInput ×3 (pitch trick dropped, procedural click removed), DoorSignStation, OfficeBedStation; customer-arrives dropped per ruling, rides 10). Checklist 3 (quarantine → `Assets/_Quarantine/`: CoreDirector.cs, SoundSystem 9 files, Effects 9 files, EffectBuilder, CameraShakeBuilder + metas; commit 116f413). Checklist 4 (TestSceneDayCycleBuilder CoreDirector block removed, same commit).
- **Checklist 2 resolved — no adapter change:** 19's adapter plays DB clips via injected `_audioSource`/PlayClipAtPoint and owns output; adding a mixer field would duplicate wiring. No `unityAudioMixer` added.
- **Checklist 5 verification:** Unity recompile `up_to_date`, 0 compile errors, 0 missing-script warnings after reimport; CoreDirector component + YAML ref stripped from OpticalShop.unity/TestScene_DayCycle/TestScene_Snellen (17 decision 5) — no missing scripts on open; play-mode smoke: GCR initialized, AudioPort non-null; pre-existing NREs (GameHUDView.cs:57 OnEnable + :81 SetMoney, legacy HUD) unchanged, not introduced. TestScenes_DayCycle/TestScene_Audio pass-check deferred to 04/18 (Unity Test Framework adoption).

## Findings

Research done 2026-12-09 against `Clean-Architecture-Unification`. Paths relative to
`D:\OpticalShop_Simulator\OpticalShopSimulator\`.

### 0. Headline corrections to the ticket premise

| Ticket said | Reality |
|---|---|
| "~21 call sites" | **19 active** static call sites: 16 `RequestAudio`, 3 `RequestCameraShake`. Plus 2 commented-out (`WheelDetentInput.cs:86`, `OLDFrameworkReference/CorePlayerManager.cs:309`). |
| "`CreatePrefabEffect`/`CreateTracer`/`CreateImpactMarker` — used by effect system (20 files)" | **Zero call sites.** These three methods exist only as declarations in `CoreDirector.cs:116/124/135`. The Effects folder has **9** files, and none of them touch CoreDirector's factories. |
| "19 SoundDef assets" | Correct — 19 `.asset` files under `Assets/Audio/Sounddefs/`. |

So the migration surface is audio (16 sites) + camera shake (3 sites). The three
visual-effect factories are dead code and can go with CoreDirector without any caller work.

### 1. Every CoreDirector static call site

All 26 grep hits for `CoreDirector.` in `Assets/Scripts` + `Assets/UI` (nothing in `Assets/UI`).

| # | File:line | Method | Arg (field) | Flag / terminal |
|---|---|---|---|---|
| 1 | `Runtime/Components/CPlayerController.cs:299` | RequestAudio | `footstepSoundDef` (SerializeField) | `.AttachedTo(transform).Play()` |
| 2 | `Runtime/Stations/CustomerDesk/BowlComponent.cs:59` | RequestAudio | `correctItemSound` | `.WithPosition(soundSource.position).Play()` |
| 3 | `Runtime/Stations/CustomerDesk/BowlComponent.cs:75` | RequestAudio | `wrongItemSound` | `.WithPosition(soundSource.position).Play()` |
| 4 | `Runtime/Stations/CustomerDesk/CustomerDeskStation.cs:137` | RequestAudio | local `sound` = `m_wasSatisfied ? customerDepartsSatisfiedSound : customerDepartsUnsatisfiedSound` (branch on 2 fields) | `.AttachedTo(departedTransform).Play()` |
| 5 | `Runtime/Stations/CustomerDesk/CustomerDeskStation.cs:159` | RequestAudio | `customerArrivesSound` | `.WithPosition(soundSource.position).Play()` |
| 6 | `Runtime/Stations/DoorSign/DoorSignStation.cs:186` | RequestAudio | `flipSoundDef` | `.Play()` (no volume arg → 1.0) |
| 7 | `Runtime/Stations/LensCutter/LensCutterStation.cs:386` | RequestAudio | `cutStartSoundDef` | `.Play()` |
| 8 | `Runtime/Stations/LensCutter/LensCutterStation.cs:429` | RequestAudio | `assemblyCompleteSoundDef` | `.Play()` |
| 9 | `Runtime/Stations/LensCutter/LensCutterStation.cs:445` | RequestAudio | `shatterSoundDef` | `.Play()` |
| 10 | `Runtime/Stations/OfficeBed/OfficeBedStation.cs:67` | RequestAudio | `sleepSoundDef` | `.Play()` |
| 11 | `Runtime/Stations/SnellenTest/Session/WheelDetentInput.cs:122` | RequestAudio | `_config.soundDef_detentClick` (`SnellenTestConfig`) | `.Play(detentClickVolume)` — mutates `basePitchInCents` on the def at :121 first |
| 12 | `Runtime/Stations/SnellenTest/Session/WheelDetentInput.cs:127` | RequestAudio | `_config.soundDef_stepConfirm` | `.Play(stepConfirmVolume)` |
| 13 | `Runtime/Stations/SnellenTest/Session/WheelDetentInput.cs:137` | RequestAudio | `_config.soundDef_examCancel` | `.Play(examCancelVolume)` |
| 14 | `Framework/Interactions/Effects/PlaySoundEffect.cs:82` | RequestAudio | `soundToPlay` | conditional: `.ForceSolo()`, then `.AttachedTo(transform)` XOR `.WithPosition(pos)`, then `.AsReserved(...)`, `.Play(volume)` |
| 15 | `Framework/Interactions/Effects/TeleportEffect.cs:148` | RequestAudio | `teleportStartSFX` | `.WithPosition(position).Play(sfxVolume)` |
| 16 | `Framework/Interactions/Effects/TeleportEffect.cs:178` | RequestAudio | `teleportEndSFX` | `.WithPosition(position).Play(sfxVolume)` |
| 17 | `Framework/Interactions/Effects/CameraShakeEffect.cs:109` | RequestCameraShake | — | `.WithDuration` → `.WithVelocity(float\|Vector3)` → `.WithImpulseDefinition(shape, type, dur)` → optional `.AtPosition` → `.Execute()` |
| 18 | `Framework/Interactions/Effects/TeleportEffect.cs:76` | RequestCameraShake | — | `.WithImpulseDefinition(Explosion, Dissipating, 0.2f).WithVelocity(0.2f).AtPosition(transform.position).Execute()` |
| 19 | `Framework/Interactions/Effects/TeleportEffect.cs:92` | RequestCameraShake | — | `.WithImpulseDefinition(Explosion, Propagating, 0.2f).WithVelocity(0.2f).AtPosition(endPosition).Execute()` |
| — | `Runtime/Stations/SnellenTest/Session/WheelDetentInput.cs:86` | RequestAudio | `soundDef_detentClick` | **commented out** — replaced by `PlayProceduralDetentClick(direction)` |
| — | `Runtime/OLDFrameworkReference/CorePlayerManager.cs:309` | RequestAudio | `respawnSFX` | **commented out**, whole file is dead reference code |

Also **dead**: `CoreDirector.GetInstance()` and `CoreDirector.SetMute(bool)` have **no callers** anywhere
in `Assets/`. `SetMute` in particular is a feature that nothing wires up.

**Non-obvious shape the port must absorb** (this is the real migration cost, not the count):
- `AttachedTo(Transform)` — spatial sound that *follows* a moving transform (footsteps, departing customer).
  `IAudioPort.PlayCue(SoundCueId, float)` is fire-and-forget, no transform, no position. There is no
  existing clean-stack equivalent for either attachment or world position.
- `WithPosition(Vector3)` — 8 of 16 sites need a world position. `PlayCue` falls back to
  `Camera.main.transform.position` when no AudioSource (`Adapters/Audio/UnityAudioAdapter.cs:60-63`) —
  positional audio is **not implemented** in the clean adapter at all.
- `ForceSolo()` — stop other emitters playing the same SoundDef. No port equivalent.
- `AsReserved(...)` — stateful emitter (sequential / random-not-last clip selection). Only
  `PlaySoundEffect` uses it. No port equivalent.
- `WithOverrides(SoundEmitter.SoundDefOverrideData)` — declared on the builder, **zero call sites**.
- `WheelDetentInput.cs:121` mutates a shared `SoundDef` asset field (`basePitchInCents`) as a pitch
  channel. That's the one site where a per-play pitch tweak is done by writing to a serialized asset.

### 2. `CoreDirector.cs` API surface

`Assets/Scripts/Runtime/Components/CoreDirector.cs` (144 lines), `namespace Blocks.Gameplay.Core`,
`MonoBehaviour` + singleton (`DontDestroyOnLoad`).

| Member | Kind | What it does |
|---|---|---|
| `Awake()` :30 | private | Registers singleton; news up `SoundSystem`; `FindAnyObjectByType<AudioListener>()` → builds `SoundGameObjectPool("SoundSystemSources", maxSoundGameObjects, soundGameObjectPrefab)` and calls `m_SoundSystem.Init(listener.transform, maxSoundEmitters, pool, unityAudioMixer)`. Warns + leaves sound dead if no AudioListener. Falls back to `GetComponent<CinemachineImpulseSource>()` for shake. |
| `Update()` :64 | private | `m_SoundSystem.UpdateSoundSystem(m_SoundMute)` — per-frame emitter/pool maintenance. |
| `GetInstance()` :10 | public static | Singleton accessor. **No callers.** |
| `SetMute(bool)` :75 | public instance | Sets `m_SoundMute`. **No callers.** |
| `RequestAudio(SoundDef)` :85 | public static | Returns `SoundRequestBuilder(m_SoundSystem, soundDef)`, or a **no-op dummy builder with two nulls** on failure + `Debug.LogError`. Callers get no null-check obligation. |
| `RequestCameraShake()` :101 | public static | Returns `CameraShakeBuilder(impulseSource)`, or `CameraShakeBuilder(null)` (silent no-op) + `Debug.LogError`. |
| `CreatePrefabEffect(GameObject)` :116 | public static | `new EffectBuilder(prefab)`. **Zero call sites.** |
| `CreateTracer(v3, v3)` :124 | public static | Cylinder primitive + `.WithTracerPositioning` + name "Tracer" + 0.1s. **Zero call sites.** |
| `CreateImpactMarker(v3)` :135 | public static | Sphere primitive + 0.1 scale + 0.5s. **Zero call sites.** |

Serialized config on the prefab/scene object: `unityAudioMixer` (AudioMixer), `soundGameObjectPrefab`,
`maxSoundGameObjects` (100), `maxSoundEmitters` (20), `impulseSource` (CinemachineImpulseSource).
All five are scene-authoring data with no clean-stack counterpart — a migration has to say who owns them.

`CoreDirector` is added in editor code at `Assets/Scripts/Editor/TestSceneDayCycleBuilder.cs:95`
(`compRootGo.AddComponent<CoreDirector>()`, right next to the clean `GameCompositionRoot`), and that
same builder adds `CinemachineBrain` (:49). So the test scene's audio + shake + clean composition root
are built side by side.

### 3. Effect system dependency map

9 files in `Assets/Scripts/Runtime/Framework/Interactions/Effects/` (ticket said 20 — wrong).

| Effect | Namespace | CoreDirector methods called | Other Unity deps |
|---|---|---|---|
| `PlaySoundEffect.cs` | `Blocks.Gameplay.Core` | `RequestAudio` (:82) | none |
| `CameraShakeEffect.cs` | `Blocks.Gameplay.Core` | `RequestCameraShake` (:109) | `CinemachineImpulseDefinition.ImpulseShapes/ImpulseTypes` as **serialized fields** (:38, :41) — Cinemachine types in the inspector signature, not just the call |
| `TeleportEffect.cs` | `Blocks.Gameplay.Platformer` | `RequestAudio` ×2, `RequestCameraShake` ×2 | `Unity.Cinemachine` enums (:77-78, :93-94), `UnityEngine.VFX.VisualEffect` (:134), `IPlayerInputLocking`, `ITeleport` |
| `PlayVfxEffect.cs` | `Blocks.Gameplay.Platformer` | **none** | `UnityEngine.VFX.VisualEffect`, `ParticleSystem`, `Instantiate` |
| `PlayTimelineEffect.cs` | `Blocks.Gameplay.Platformer` | **none** | `UnityEngine.Playables.PlayableDirector`, `PlayState` |
| `SpawnObjectsEffect.cs` | *(global)* | **none** | `Instantiate` only |
| `ActivateObjectsEffect.cs` | *(global)* | **none** | `GameObject.SetActive` only |
| `ApplyForceEffect.cs` | `Blocks.Gameplay.Platformer` | **none** | `Rigidbody`, `IVerticalVelocityControl`, `IExternalForce` |
| `ApplyRepulsionForceEffect.cs` | `Blocks.Gameplay.Platformer` | **none** | `Rigidbody`, `IBodyDirection`, `IExternalForce` |

**Zero-usage confirmed two ways:**
1. Grep of each effect class name across all of `Assets/**/*.cs`, excluding its own file → **0 hits**
   for all 9. Nothing constructs or references them from code.
2. GUID grep across every non-`.cs.meta` file in `Assets/` (scenes, prefabs, assets, playables,
   controllers) using all 9 effect script GUIDs → **0 hits outside the `.meta` files themselves.**
   No scene, no prefab, no asset instantiates any of them.

So: the entire `Framework/Interactions/Effects/` folder — 9 MonoBehaviour effects, ~1,100 lines — is
**uninstantiated dead code**. Not "0 refs in the main scene" but 0 refs anywhere in the project.
Per the quarantine policy (map Notes, user 2026-12-09): the choice is not "delete or migrate" — dead
subsystems are MOVED to a dedicated archive folder, never deleted. Same applies to `EffectBuilder.cs`
and `CameraShakeBuilder.cs`, whose only consumers are `CoreDirector`'s dead factories + these dead
effects. (`EffectBuilder` is also referenced by nothing else; `CameraShakeBuilder` only by
`CoreDirector.RequestCameraShake` and the 3 shake call sites.)

Note the folder also carries 6 pure interfaces that are **live** and are not part of the sweep:
`IInteractionEffect`, `IInteractable`, `ITeleport`, `IBodyDirection`, `IExternalForce`,
`IMovementController`, `IPlayerInputLocking`, `IVerticalVelocityControl`, `InteractableProxy`.
Only the `Effects/` subfolder + the two builders are dead.

### 4. SoundDef assets

19 assets, none referenced by any effect factory (`CreatePrefabEffect` takes a `GameObject`, not a
`SoundDef`; `CreateTracer`/`CreateImpactMarker` take primitives — no assets at all). The effect system
references SoundDefs only as **unassigned serialized fields**:

| Asset | Referenced by (code) | Maps naturally to |
|---|---|---|
| `Sounddefs/Default/SoundDef_Footstep.asset` | `CPlayerController.footstepSoundDef` | *(no cue — clean `SoundCueId` has nothing like this)* |
| `Sounddefs/Default/SoundDef_PlayerSpawn.asset` | dead (`CorePlayerManager` commented) | — |
| `Sounddefs/Default/SoundDef_PlayerHit.asset` | none | — |
| `Sounddefs/Default/SoundDef_CountdownBeep.asset` | none | `POSBeep`? |
| `Sounddefs/Default/SoundDef_Eliminated.asset` | none | — |
| `Sounddefs/Utility/SoundDef_FlipSign.asset` | `DoorSignStation.flipSoundDef` | `DoorBellChime`? |
| `Sounddefs/Stations/DeskStation/SoundDef_CorrectItemPlacedInBowl.asset` | `BowlComponent.correctItemSound` | `CashDrawerKaChing`? |
| `Sounddefs/Stations/DeskStation/SoundDef_WrongItemPlacedInBowl.asset` | `BowlComponent.wrongItemSound` | *(no cue)* |
| `Sounddefs/Stations/DeskStation/SoundDef_CustomerArrivedAtDesk.asset` | `CustomerDeskStation.customerArrivesSound` | *(no cue)* |
| `Sounddefs/Stations/DeskStation/SoundDef_CustomerLeavesSatisfied.asset` | `CustomerDeskStation.customerDepartsSatisfiedSound` | *(no cue)* |
| `Sounddefs/Stations/DeskStation/SoundDef_CustomerLeavesUnsatisfied.asset` | `CustomerDeskStation.customerDepartsUnsatisfiedSound` | *(no cue)* |
| `Sounddefs/Stations/LensCutter/SoundDef_CutStart.asset` | `LensCutterStation.cutStartSoundDef` | `CutterHumOptimal`? |
| `Sounddefs/Stations/LensCutter/SoundDef_AssemblyComplete.asset` | `LensCutterStation.assemblyCompleteSoundDef` | *(no cue)* |
| `Sounddefs/Stations/LensCutter/SoundDef_Shatter.asset` | `LensCutterStation.shatterSoundDef` | `CutterShatter` |
| `Sounddefs/Stations/SnellenTest/SoundDef_DetentClick.asset` | `WheelDetentInput` (via `_config`) | `AxisDialDetent` |
| `Sounddefs/Stations/SnellenTest/SoundDef_StepConfirm.asset` | `WheelDetentInput` | *(no cue)* |
| `Sounddefs/Stations/SnellenTest/SoundDef_ExamCancel.asset` | `WheelDetentInput` | *(no cue)* |
| `Sounddefs/Stations/SnellenTest/SoundDef_ExamComplete.asset` | declared in `SnellenTestConfig`, **no CoreDirector call** | *(no cue)* |
| `Sounddefs/Stations/SnellenTest/SoundDef_PatientAngry.asset` | declared in `SnellenTestConfig`, **no CoreDirector call** | *(no cue)* |

(`SoundDef_CorrectItemPlacedInBowl` etc. names are the asset filenames; the actual serialized field →
asset wiring lives in scene/prefab data, which the GUID grep above did not surface because the *effects*
are unreferenced — station prefabs are not in this repo's asset scan for this ticket. Treat the "referenced
by (code)" column as field names, not confirmed scene wiring.)

**Coverage gap the mapping decision has to face.** `IAudioPort`'s `SoundCueId` enum has 17 members
(`Application/Ports/IAudioPort.cs:3-22`). Of the 16 live audio call sites:
- ~4 have a plausible cue (`CutterShatter`, `AxisDialDetent`, maybe `DoorBellChime`,
  `CutterHumOptimal`).
- **~12 have no cue at all** — footsteps, wrong-item, customer-arrives, customer-leaves-satisfied,
  customer-leaves-unsatisfied, assembly-complete, step-confirm, exam-cancel, sleep.
- Several cues (`TrialLensInsert`, `FocusPerfectTone`, `CoinPick`, `BillPick`, `ReceiptPrint`,
  `SabotageSuccess`, `PatrolWhistle`, `GraffitiSpray`, `BouncerLeave`) have **no SoundDef asset**
  behind them.

The enum was authored from the GDD, not from the shipped audio. Extending it to cover the 12 orphan
SoundDefs is a domain-layer decision — that's the grilling, not a research answer.

### 5. Cinemachine in the clean stack

**Zero.** `grep Cinemachine` over `Runtime/Domain`, `Runtime/Application`, `Runtime/Adapters` → no hits.

All Cinemachine usage in `Assets/Scripts` is outside the clean stack:

| File | What |
|---|---|
| `Runtime/Components/CoreDirector.cs` | `using Unity.Cinemachine`, `CinemachineImpulseSource` field + GetComponent |
| `Runtime/Framework/Interactions/CameraShakeBuilder.cs` | whole builder is Cinemachine (`ImpulseDefinition`, `GenerateImpulse`) |
| `Runtime/Framework/Interactions/Effects/CameraShakeEffect.cs` | Cinemachine enums as serialized fields |
| `Runtime/Framework/Interactions/Effects/TeleportEffect.cs` | Cinemachine enums in shake calls |
| `Runtime/Components/CPlayerController.cs:69-70` | `public GameObject CinemachineCameraTarget` — a GameObject reference only, no Cinemachine type; passed to `_cameraController.Configure` |
| `Editor/TestSceneDayCycleBuilder.cs` | `CinemachineBrain`, `CinemachineCamera` |

So the clean stack is Cinemachine-free today, and there is **no `ICameraShakePort`** in
`Application/Ports/` (11 ports exist; audio, persistence, repositories, random, serializer, day-cycle,
rival, economy, workbench-safety — no camera). Ticket question 2 is building a port from zero, and
since every shake caller is in dead code (§3), there is currently **nothing that would drive it**.