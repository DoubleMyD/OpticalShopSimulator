# AGENTS.md — Optical Shop Simulator

## Mission

Improve the existing Unity project incrementally, making it understandable, reproducible, testable and reliable while preserving working gameplay and avoiding unnecessary rewrites.

## Read before acting

1. The authoritative Master GDD is `docs/optical_shop_simulator_master_gdd_v5_2_personas_audit.md`. Read ONLY the sections cited by the active IMP-XXX task (never load the full file unless auditing).
2. `docs/engineering/UNITY_DEVELOPMENT_WORKFLOW.md`
3. `docs/project/OPTICAL_SHOP_TEST_PROFILE.md`
4. `docs/wayfinder/WAYFINDER_TRACKER.md`
5. `.agents/skills/wayfinder/SKILL.md` for Wayfinder work.
6. `docs/roadmap/IMPLEMENTATION_ROADMAP.md` and `docs/roadmap/STATUS.md` for active execution tasks.
7. `.agents/skills/unity-cli/SKILL.md` whenever inspecting or modifying Unity scenes, prefabs, ScriptableObjects, ProjectSettings, or running Unity tests.

Do not duplicate the GDD. If multiple GDD candidates exist, identify them and ask which is authoritative.

## Sources of truth

- GDD: intended game behavior and design parameters.
- Code: evidence of current implementation, not proof of GDD compliance.
- Tests: evidence of verified behavior, not authority to silently override the GDD.
- If GDD, code, tests or settings conflict, report the discrepancy; do not silently reconcile it.
- Do not invent missing design decisions. Keep unresolved topics in Wayfinder's `Not yet specified`.

## Safety

- Inspect `git status` before work and preserve unrelated user changes.
- The first session is READ-ONLY for the Unity project.
- Never edit code, tests, assets, scenes, prefabs, ScriptableObjects, packages or ProjectSettings during the first audit.
- Before later edits, state scope and intended files.
- Do not delete assets or perform broad rewrites without explicit approval.
- Do not change GDD values merely to make tests pass.
- Never claim tests/builds passed unless actually executed.
- If Unity/tooling is unavailable, state what could not be verified and give manual steps.
- Do NOT manually edit raw Unity YAML files (`.unity`, `.prefab`, `.asset`, `ProjectSettings/*.asset`). Inspect and modify them through `unity-cli` (live `com.unity.pipeline` instance or Editor API scripts). Direct text edits are restricted to `.cs`, `.asmdef` (JSON), and `.md` files.
- When moving, renaming, or creating Unity files/folders, preserve `.meta` GUIDs (prefer `unity-cli` / `AssetDatabase` operations when available).
- Never force-kill a running Unity Editor process to clear a project lock.

## Planning versus implementation

Wayfinder is for decisions and investigations, not every coding chore. First audit and chart the decision map. Do not implement while charting. Once the route is clear, produce an implementation roadmap with dependencies, acceptance criteria and verification steps. Then implement incrementally. Resolve at most one non-research Wayfinder ticket per session.

## Engineering expectations

Prefer small changes, testable rules and Unity-specific presentation/lifecycle at the edges where practical. Use Unity Test Framework EditMode and PlayMode tests where appropriate. Add regression coverage for reproducible bugs. Make randomness seeded and time controllable in tests where practical. Preserve save compatibility and test recovery. Avoid duplicate sources of tuning parameters.

## Required reporting

Report files inspected/changed, assumptions, unresolved questions, tests run with exact results, tests not run and why, risks and next step.
