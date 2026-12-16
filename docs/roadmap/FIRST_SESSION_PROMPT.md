# First Antigravity session — paste this prompt

Read `AGENTS.md` and all documents it references. Also read the existing Master GDD and `.agents/skills/wayfinder/SKILL.md`.

Perform a READ-ONLY audit of this existing Unity project and chart a local Markdown Wayfinder decision map. The destination is to make the current Optical Shop Simulator codebase architecturally understandable, reproducible, automatically testable and reliable, preserving working systems and avoiding unnecessary rewrites.

Follow `docs/roadmap/ROADMAP_GENERATION_PROMPT.md` exactly.

Restrictions:
- Do not edit game code or tests.
- Do not edit assets, scenes, prefabs, ScriptableObjects, packages or ProjectSettings.
- Do not refactor, migrate, format-sweep or clean up.
- You may create only the planning/audit Markdown files specified by the prompt.
- Inspect Git status first and preserve all user changes.
- Distinguish facts from assumptions and cite exact paths, types, GDD sections and test names.
- Do not invent design decisions or silently resolve GDD/code conflicts.

At the end, report findings and stop. Do not implement or resolve a Wayfinder decision ticket until I explicitly authorize the next step.
