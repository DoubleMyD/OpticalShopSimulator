# Task 2: Add atomic dispatch methods to CustomerStateMachine + fix Restart()

## Where this fits
This is the second of 7 tasks fixing FSM encapsulation violations. Task 1 protected the property setters; now we add dispatch methods that do Exit → mutate → Enter atomically, and fix Restart() which didn't reset currentState. This task touches ONLY one file.

## Requirements (verbatim from plan)

In `Assets/Scripts/Runtime/Customers/FSM/CustomerStateMachine.cs` (in worktree at D:\OpticalShop_Simulator\OpticalShopSimulator\.claude\worktrees\sdd-fsm-encapsulation\):

### Add dispatch methods after line 82 (after ReleaseQueueSlot)

```csharp
/// <summary>Atomically: exit current state → set station reference → navigate. Fires Exit() on old state before mutating fields.</summary>
public void DispatchToStation(StationComponent target, bool keepCurrentStation)
{
    if (currentState != null) currentState.Exit();

    if (!keepCurrentStation)
        ReleaseAssignedStation();

    AssignedStation = target;
    TransitionTo<NavigateToStationState>();
}

/// <summary>Dispatch customer to an exam chair with optional desk reservation. Replaces NPCDispatchHandler.DispatchToExamChair logic.</summary>
public void DispatchToExamChair(ExamChairStation examChair, bool keepDeskReserved)
{
    if (currentState == null || examChair == null) return;

    if (!examChair.TryReserve())
    {
        currentState?.Exit();
        TransitionTo<ExitAngryState>();
        return;
    }

    DispatchToStation(examChair, keepDeskReserved);
}

/// <summary>Dispatch to repair bench. Replaces NPCDispatchHandler.DispatchToRepairBench.</summary>
public void DispatchToRepairBench(RepairWorkbenchStation bench)
{
    if (currentState == null || bench == null) return;

    if (!bench.TryReserve())
    {
        currentState?.Exit();
        TransitionTo<ExitAngryState>();
        return;
    }

    DispatchToStation(bench, keepCurrentStation: false);
}

/// <summary>Return to reserved desk (FrameSale flow) or fallback desk. Cleans up exam chair.</summary>
public void ReturnToDeskOrFallback(CustomerDeskStation? fallbackDesk, Transform? queuePoint)
{
    if (currentState == null) return;

    currentState.Exit();
    ReleaseAssignedStation();

    if (ReservedDesk != null)
    {
        AssignedStation = ReservedDesk;
        ReservedDesk = null;  // Clear the reservation
        TransitionTo<WaitingForGlassesState>();
    }
    else if (fallbackDesk != null && fallbackDesk.TryReserve())
    {
        AssignedStation = fallbackDesk;
        TransitionTo<QueueAtStationState>();
    }
    else
    {
        TransitionTo<ExitAngryState>();
    }
}

/// <summary>Complete a station interaction: release station, cleanup, transition to exit state.</summary>
public void CompleteStationInteraction(bool success)
{
    if (currentState == null) return;

    currentState.Exit();
    ReleaseAssignedStation();
    ReleaseQueueSlot();

    TransitionTo(success ? typeof(ExitSatisfiedState) : typeof(ExitAngryState));
}
```

### Fix Restart() at line 125 — add currentState cleanup at top

```csharp
public void Restart(StationComponent station, Transform queuePoint)
{
    if (currentState != null)
    {
        currentState.Exit();
        currentState = null;
    }
    // ... rest of existing code follows unchanged
}
```

## Important constraints
- `ReleaseAssignedStation()` is already defined on the class (line 40-49). Keep it as-is.
- `TransitionTo<T>()` at line 156 handles its own Exit() call. But DispatchToStation fires Exit before mutating AssignedStation so there's no gap between old-state cleanup and new-state setup.
- `ExamChairStation`, `RepairWorkbenchStation`, `CustomerDeskStation` are all types already imported or available via the existing `using` directives in the file. Check imports at the top of CustomerStateMachine.cs — if a type needs an import, add it.
- `WaitingForGlassesState` is a nested class reference — verify the type is accessible from this namespace (same assembly, should be fine).

## Report file path
Write your report to: D:\OpticalShop_Simulator\OpticalShopSimulator\.claude\worktrees\sdd-fsm-encapsulation\.superpowers\sdd\2026-09-27-customer-fsm-encapsulation\task-2-report.md

Include in the report:
- Commits made (full hashes)
- Line numbers changed/added
- Confirmation that no other file was touched
- Any concerns about type accessibility or missing using directives
