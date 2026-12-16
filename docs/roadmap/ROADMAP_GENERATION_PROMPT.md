# Prompt — Read-only audit and Wayfinder charting

## Destination
Bring the existing Optical Shop Simulator codebase to a state that is architecturally understandable, reproducible, automatically testable and reliable, while preserving working systems and avoiding unnecessary rewrites.

## Read first
Read `AGENTS.md`, the existing authoritative Master GDD, `docs/engineering/UNITY_DEVELOPMENT_WORKFLOW.md`, `docs/project/OPTICAL_SHOP_TEST_PROFILE.md`, `docs/wayfinder/WAYFINDER_TRACKER.md` and `.agents/skills/wayfinder/SKILL.md`.

## Phase A — Read-only audit
Do not modify game code, tests, assets, scenes, prefabs, ScriptableObjects, packages or ProjectSettings.
1. Inspect repository structure, Git status and branch.
2. Identify Unity version, packages, assembly definitions, test assemblies and automation.
3. Inventory the systems in the test profile.
4. Trace important dependencies and coupling.
5. Compare observed implementation with relevant GDD requirements.
6. Inventory existing tests and what they actually verify.
7. Identify risks: nondeterministic randomness, hidden time dependencies, persistence boundaries, static state, duplicate events, lifecycle and serialization.
8. Record exact paths, types, GDD sections and test names. Distinguish facts from hypotheses.
9. Do not assume a system is missing because its name differs from GDD terminology; trace behavior.
10. Do not silently resolve conflicts between GDD, code and tests.

## Phase B — Chart Wayfinder
Use the installed Wayfinder skill and local tracker instructions. Planning only.
Create `docs/wayfinder/MAP.md` and specified decision tickets under `docs/wayfinder/tickets/`.
Use the destination above unless a material ambiguity requires asking the user first. Map breadth-first. Ticket only questions that can be stated precisely now; put vague future topics under `Not yet specified`. Explicitly record out-of-scope work. Create ticket files before adding dependency links. Use research only when external knowledge is genuinely required and grilling for decisions requiring human preferences or approval. Do not answer preference questions for the human.

## Phase C — Initial documents
After the audit, create/update:
- `docs/roadmap/BASELINE_AUDIT.md` — findings with evidence and confidence;
- `docs/roadmap/STATUS.md` — current state and next recommended ticket;
- `docs/roadmap/TEST_MATRIX.md` — requirement, implementation location, test layer, status and evidence;
- `docs/roadmap/DECISIONS.md` — only approved/verified decisions, linked to tickets.

Do not create an implementation task list unless the decision map has made the route clear. Do not implement changes.

## Final report
Summarize project baseline, system status, confirmed GDD/code discrepancies, tests found and actually run, major risks, Wayfinder map/first available ticket, files created/changed, and anything not inspected or verified.

Stop after charting the map. Wait for the user before resolving the first decision ticket or changing implementation.
