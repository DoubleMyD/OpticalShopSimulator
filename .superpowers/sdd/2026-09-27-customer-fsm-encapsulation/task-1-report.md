# Task 1 Report: Protect internal setters on CustomerStateMachine properties

## Commits made
`9117adc` — fix: protect FSM state properties from external mutation

## Line numbers changed
- Line 19: `internal set` → `private set` on AssignedStation property
- Line 28: Replaced auto-property `public bool HasCompletedEyeExam { get; set; }` with backing field + read-only property + MarkEyeExamCompleted() method (5 new lines added)

## Files touched
Only CustomerStateMachine.cs was modified. No other file touched.

## Concerns
- None. The change is mechanical and well-scoped. All existing code continues to compile since SetAssignedStation() stays public and states can still access properties via the FSM's methods.
