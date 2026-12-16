# Unity Development Workflow — Optical Shop Simulator

## Purpose

Defines how changes are investigated, designed, implemented and verified. It does not replace the GDD.

## Principles

- Inspect before changing; prefer the smallest coherent change.
- Preserve working systems; avoid speculative architecture migrations.
- Make gameplay rules testable without loading a full scene where practical.
- Make randomness, time and persistence controllable in tests.
- A reproducible bug fix should include a regression test, or document why one is impractical.
- Never claim verification that was not performed.

## Repository baseline

Before implementation:

1. Inspect `git status` and current branch.
2. Read Unity version from `ProjectSettings/ProjectVersion.txt`.
3. Inspect `Packages/manifest.json` and `Packages/packages-lock.json`.
4. Inventory `.asmdef` files, test assemblies and existing tests.
5. Inspect `.gitignore`, `.gitattributes` and editor conventions.
6. Record baseline and existing uncommitted changes.

Do not change package versions, serialization settings, Git LFS configuration or CI as an unreviewed side effect. Recommend changes only after the audit.

## Architecture approach

First map existing dependencies and concrete pain points. Where useful, separate:

- Domain: rules and state transitions independent of Unity scene objects.
- Application: use cases and orchestration.
- Infrastructure: persistence, file access and platform services.
- Presentation: MonoBehaviours, UI, animation, audio and scene wiring.

These are conceptual boundaries, not a requirement to create four folders or assemblies immediately. Introduce abstractions only when they improve testability or reduce coupling.

## Unity CLI & Asset Editing Protocol

Use `unity-cli` as the default interface for Unity Editor state, compilation checks, asset mutations, and test execution:

- **Text-editable files:** `.cs`, `.asmdef` (JSON), `.md`, `.json`.
- **Unity-CLI / Editor API only (no raw YAML edits):** `.unity` scenes, `.prefab` files, `.asset` ScriptableObjects/databases (e.g., `SItemCatalog`, `AudioCueDatabase`), and `ProjectSettings/EditorBuildSettings.asset`.
- **Pre-flight check:** Always run `unity status` before executing Unity commands or tests.
  - **Live instance connected (`com.unity.pipeline`):** Run inspection, scene/asset updates, compile checks, and EditMode/PlayMode tests directly against the connected Editor instance.
  - **Editor closed (no lock):** Run `unity test . --mode EditMode` / `PlayMode` in batch mode.
  - **Lock conflict (`STATUS_NO_INSTANCES` + exit code `6` while Editor is open):** Stop immediately—do not retry batch commands in a loop or kill the Editor process. Report the exact blocker and ask the user either to connect/refresh the Pipeline instance in the open Editor or to close the Editor for batch execution.

## Test strategy

Use Unity Test Framework/NUnit where available.

### EditMode

Fast tests for pure rules/data: economy, revenue/costs, XP and levels, pricing/discounts, inventory, customer state transitions/patience, minigame scoring/tool wear, rival calculations, save validation/migration.

### PlayMode

Tests requiring Unity runtime objects: scene composition, dependency wiring, interaction/station lifecycle, queue integration, UI/gameplay integration, save/load and day-phase transitions.

### Scenario and simulation tests

Use deterministic scenarios for multi-system behavior and balance. Record code revision, configuration, seed(s), run count, assumptions, metrics and acceptance thresholds. Avoid relying on one lucky run.

### Test quality

Assert observable outcomes; avoid arbitrary waits and order dependence; isolate static state; use descriptive names such as `Given_Condition_When_Action_Then_ExpectedResult`; separate product failures from environment/setup failures.

## Determinism

Where randomness affects gameplay, use an injectable/controlled random source and explicit seeds in tests. Avoid hidden global random state in domain rules. Separate random streams only where justified by the design.
Where time affects gameplay, isolate time reads behind a controllable clock where practical. Test exact expiry, grace-period and phase boundaries.
Do not refactor all random/time access at once; audit and migrate incrementally.

## Persistence

Derive exact semantics from the GDD and approved decisions. Verify intended save boundary, temporary-file/atomic-replacement behavior on supported platforms, recovery of the last committed save, crash behavior before commit, schema/version handling and malformed/missing save recovery. If code and GDD differ, raise a decision rather than changing the design silently.

## Change workflow

1. Orient: read `AGENTS.md`, relevant GDD sections, roadmap and status.
2. Inspect Git state and relevant code/assets/tests.
3. Specify scope, intended behavior, acceptance criteria and risks.
4. Add/update tests first where practical.
5. Implement the smallest coherent change.
6. Run relevant EditMode, then PlayMode/scenario tests as needed.
7. Review diff for unrelated edits, serialization changes and asset churn.
8. Update status, decisions and test matrix.
9. Commit a focused change only when authorized and the working tree is understood.

## Definition of done

Acceptance criteria met; relevant tests pass or blockers are explicit; regression coverage exists for bug fixes; no unrelated edits; docs/status updated; residual risks recorded.

## CI and builds

Recommend CI only after checking Unity version, license constraints, target platforms and available runners. A suitable pipeline may include repository checks, EditMode tests, feasible PlayMode tests, target build and smoke test. Document local reproduction steps too.
