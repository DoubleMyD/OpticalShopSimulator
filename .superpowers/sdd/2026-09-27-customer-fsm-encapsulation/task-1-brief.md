# Task 1: Protect internal setters on CustomerStateMachine properties

## Where this fits
This is the first of 7 tasks fixing FSM encapsulation violations. Before adding dispatch methods (Task 2), we must protect the property setters that allow external mutation. This task touches ONLY one file.

## Requirements (verbatim from plan)

In `Assets/Scripts/Runtime/Customers/FSM/CustomerStateMachine.cs`:

### Change 1: Line 19 — change AssignedStation setter from `internal` to `private`
```csharp
// Before:
public StationComponent AssignedStation { get; internal set; }
// After:
public StationComponent AssignedStation { get; private set; }
```

### Change 2: Line 28 — replace HasCompletedEyeExam auto-property with backing field + method
```csharp
// Before:
public bool HasCompletedEyeExam { get; set; }

// After:
private bool m_hasCompletedEyeExam;
public bool HasCompletedEyeExam => m_hasCompletedEyeExam;

internal void MarkEyeExamCompleted()
{
    if (currentState is WaitMinigameEndState)
        m_hasCompletedEyeExam = true;
}
```

### Change 3: Keep SetAssignedStation as a public FSM method
Do NOT remove `SetAssignedStation()`. States call it. Only protect the underlying setter.

```csharp
// Leave this exactly as-is (line 38):
public void SetAssignedStation(StationComponent station) => AssignedStation = station;
```

## Important constraints
- Do NOT modify any other file.
- `currentState` is a private field in CustomerStateMachine — the guard in MarkEyeExamCompleted works because it's inside the same class.
- MarkEyeExamCompleted uses `internal` visibility so it can be called from NPCDispatchHandler and states in the same assembly. The `currentState` type guard prevents external misuse even though the method is internal (it only accepts when FSM is currently in WaitMinigameEndState).

## Report file path
Write your report to: `D:\OpticalShop_Simulator\OpticalShopSimulator\.claude\worktrees\sdd-fsm-encapsulation\.superpowers\sdd\2026-09-27-customer-fsm-encapsulation\task-1-report.md`

Include in the report:
1. Commits made (full hashes)
2. Line numbers changed
3. Confirmation that no other file was touched
4. Any concerns
