# 18 — Clean sweep: verify legacy fully removed, quarantine dead code

Type: task
Status: open
Blocked by: 17
Assignee: Claude (2026-12-10)

## Question

After 17 (main scene cutover), verify and complete removal:
1. Zero `namespace Blocks.*` files remain (grep count = 0).
2. Zero GameEvent ScriptableObject assets remain (36 assets deleted or converted).
3. Zero `.Instance` singletons except GameCompositionRoot (grep). Note: DragManager is a scene component, not a singleton (15 decision 4) — it survives 17's cutover; its GameEvent SO subscriptions die in 18's SO sweep.
4. `OpticalShop.Domain.asmdef` has no UnityEngine references — verify `noEngineReferences: true` is actually enforced (currently NOT set; grep shows no `using UnityEngine` in Domain, but the flag is the guarantee).
5. Quarantine dead code (archive folder, NOT deleted — quarantine policy, map Notes): `OLDFrameworkReference/`, `Assets/_Recovery/`, IntPairEvent/FloatPairEvent, test drivers from runtime assemblies (per 03: relocate to Editor/Tests asmdef), legacy editor tools per 16.
6. Record final counts (files, lines, singletons, event assets) as the map's closing evidence.

## Answer

<!-- resolution recorded here -->