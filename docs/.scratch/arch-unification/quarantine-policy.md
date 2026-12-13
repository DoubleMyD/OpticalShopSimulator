# Quarantine policy

Unused or dead subsystems are **never permanently deleted**. Move them to a dedicated archive folder instead.

- Applies to everything: effects frameworks (e.g. Cinemachine effect scaffolding), dead event classes, test drivers, editor tools, backup data.
- Quarantined code adds no complexity to the project but stays available if a future feature needs it.
- Mechanics (archive folder location, asmdef exclusion so it doesn't compile into runtime assemblies, whether it must still build) are decided per-ticket/per-migration — the rule is "move, don't delete", not "how".

Origin: architecture-unification effort, 2026-12-09 (wayfinder map at `Documentation/.scratch/arch-unification/`).