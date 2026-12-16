# Wayfinder Tracker — Local Markdown

## Purpose and limitation
This repository uses Markdown files as a lightweight Wayfinder tracker. Markdown does not enforce assignment, dependency integrity, atomic claims or concurrent editing. Coordinate concurrent agents manually.

## Canonical layout
```text
docs/wayfinder/
  MAP.md
  tickets/
    WF-001-descriptive-title.md
  WAYFINDER_TRACKER.md
```
`MAP.md` is canonical. Each ticket is a separate file. Use descriptive titles in prose and map entries, not bare IDs.

## Map sections
`MAP.md` must contain:
- `## Destination`
- `## Notes`
- `## Decisions so far`
- `## Not yet specified`
- `## Out of scope`
- `## Open tickets` (an explicit index required by this local tracker)

The map is an index, not a duplicate of ticket details. A resolved decision lives in its ticket; the map records a one-line gist and link.

## Ticket fields
Each ticket contains title, ID, `wayfinder:<type>` (`research`, `prototype`, `grilling`, `task`), status (`open`, `claimed`, `blocked`, `closed`), assignee, question, context, `Blocked by`, `Blocks`, resolution and evidence.

A ticket resolves one decision or investigation. Do not turn the map into a list of implementation chores. Implementation tasks belong in the implementation roadmap after the decision route is clear, unless a task is genuinely needed to unblock a decision.

## Claim and dependencies
Before work, set status to `claimed` and assignee to the current human/agent session. Do not work on a ticket claimed by another session without explicit coordination.
Use links in `Blocked by` and `Blocks`. A ticket is available when it is open, unclaimed and every blocker is closed. Check blocker files manually. Update both sides when dependencies change.

## Resolve
1. Claim the ticket first.
2. Follow the Wayfinder skill for its type.
3. Record the decision, rationale and evidence under `## Resolution`.
4. Set status to `closed`.
5. Add a linked one-line gist under `Decisions so far` in `MAP.md`.
6. Add newly precise tickets; remove graduated topics from `Not yet specified`.
7. Update `Out of scope` when appropriate.
8. Update dependencies and open-ticket index.
Resolve at most one non-research ticket per session.

## Ticket template
```markdown
# WF-XXX — Descriptive decision title

- Type: `wayfinder:grilling`
- Status: `open`
- Assignee: none
- Blocked by: none
- Blocks: none

## Question
What decision or investigation must this ticket resolve?

## Context
Relevant GDD sections, code locations, prior decisions and constraints.

## Resolution
_To be completed._

## Evidence
Links to files, tests, experiments or research.
```
