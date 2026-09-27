# Customer FSM Encapsulation Design

## Problem

CustomerStateMachine exposes too many public methods that mutate internal state without going through its `TransitionTo<T>` lifecycle (Exit/Enter). This violates FSM encapsulation and creates race conditions between old-state event handlers and new-state logic.

### Current violations:

| Finding | File | Severity |
|---------|------|----------|
| Unprotected `HasCompletedEyeExam` auto-property | CustomerStateMachine.cs:28 | HIGH |
| Duplicate `WaitMinigameEndState` class (dead code) | CustomerStates.cs + standalone .cs | HIGH |
| `AssignedStation` internal-set bypasses lifecycle | NPCDispatchHandler.cs (5 sites) | MEDIUM |
| `ReservedDesk` set outside transition flow | CustomerStateMachine.cs, NPCDispatchHandler.cs | MEDIUM |
| External code calls `TransitionTo<T>` without preconditions | NPCDispatchHandler, CustomerManager, RepairWorkbenchStation | MEDIUM |
| NPCDispatchHandler mutation+transition not atomic | NPCDispatchHandler.cs (passim) | MEDIUM |
| `Restart()` doesn't reset `currentState` | CustomerStateMachine.cs:125 | LOW |

## Solution: FSM-owned dispatch methods

All external state mutations and transitions are consolidated into the FSM as atomic operations. External code (NPCDispatchHandler, CustomerManager, RepairWorkbenchStation) calls these dispatch methods instead of mutating properties directly.

### Design changes

#### 1. Protect internal setters on state-bearing properties

```csharp
// Before:
public StationComponent AssignedStation { get; internal set; }
public bool HasCompletedEyeExam { get; set; }

// After:
internal StationComponent AssignedStation { get; private set; }  // no external setter
internal void SetAssignedStation(StationComponent station) => AssignedStation = station;  // FSM-only
internal bool HasCompletedEyeExam { get; private set; }
internal void MarkEyeExamCompleted()
{
    if (currentState is WaitMinigameEndState)  // validate caller context
        HasCompletedEyeExam = true;
}
```

All three properties (`AssignedStation`, `ReservedDesk`, `ActiveQueueSlot`) get internal-only setters. External code must use FSM methods.

#### 2. Add atomic dispatch methods to CustomerStateMachine

Each NPCDispatchHandler pattern "mutate + transition" becomes a single method:

| Dispatch Method | What it does | Replaces |
|-----------------|-------------|----------|
| `DispatchToStation(station, targetState)` | Exit current → SetAssignedStation → TransitionTo | NPCDispatchHandler's release + set + transition sequence |
| `LeaveForDesk()` | Reserve desk → release station → navigate to desk | Pattern used before exam chair dispatch |
| `ReturnToReservedDesk()` | Restore reserved desk → navigate there | NPCDispatchHandler return pattern |
| `HandleDispatchFailure(reason)` | Transition to ExitAngryState, cleanup all state | Multiple fail paths in NPCDispatchHandler |
| `CompleteInteraction(success)` | Set AssignedStation(null), release slot, transition to ExitSatisfied/ExitAngry | End-of-station cleanup |

Each dispatch method follows this order:
1. If currentState != null, call `currentState.Exit()`
2. Mutate fields (AssignedStation, ReservedDesk, queue slot)
3. Call `TransitionTo<T>()` (which calls Enter on the new state)

This ensures no event handler overlap between old and new states.

#### 3. Fix Restart() to reset currentState

```csharp
public void Restart(...)
{
    if (currentState != null)
    {
        currentState.Exit();
        currentState = null;
    }
    // ... rest of existing logic
}
```

#### 4. Guard external TransitionTo calls

External callers (NPCDispatchHandler, CustomerManager, RepairWorkbenchStation) continue to use `TransitionTo<T>()` — it is NOT removed because states also need it. Instead:

- Add a private boolean flag `canTransition` that dispatch methods set to false before Exit() and true after transition completes
- TransitionTo checks this flag; if false, logs a warning and becomes a no-op
- This prevents external code from calling TransitionTo mid-dispatch

Alternatively (simpler): make `TransitionTo<T>` internal. States call it via the friend pattern (same namespace + `[InternalsVisibleTo]` or just keep it public but document that only states should use it). Given this is a game project where everyone shares one assembly, making it `internal` with an XML comment is sufficient. **Revised approach**: Keep `TransitionTo<T>` public but add a runtime guard: if the FSM has an active dispatch in progress (tracked via a simple enum `DispatchPhase`), external callers must use dispatch methods instead of calling TransitionTo directly.

**Decision**: Keep `TransitionTo<T>` public for simplicity. The real fix is making NPCDispatchHandler/other callers use dispatch methods — this is enforced by convention (internal setters prevent direct mutation, external callers only call public dispatch methods).

#### 5. Simplify NPCDispatchHandler

NPCDispatchHandler becomes a pure dispatcher that calls FSM methods:

```csharp
// Before (9+ lines per dispatch):
m_fsm.ReleaseQueueSlot();
m_fsm.SetAssignedStation(null);
m_fsm.ReserveDesk(m_fsm.AssignedStation);
m_fsm.SetAssignedStation(examChair);
m_fsm.TransitionTo<NavigateToStationState>();

// After (1 line):
m_fsm.DispatchToExamChair();  // or similar dispatch method
```

#### 6. Delete dead WaitMinigameEndState.cs

Remove the standalone `WaitMinigameEndState.cs` file (never instantiated, duplicate of the inline class in CustomerStates.cs).

## Files affected

| File | Change |
|------|--------|
| CustomerStateMachine.cs | Add internal setters, dispatch methods, fix Restart(), protect HasCompletedEyeExam |
| NPCDispatchHandler.cs | Replace direct FSM mutations with dispatch method calls |
| CustomerManager.cs | Update any direct property access to use FSM methods (minor) |
| RepairWorkbenchStation.cs | Replace TransitionTo calls with FSM.CompleteInteraction() (1-2 lines each) |
| WaitMinigameEndState.cs | Delete |

## Data flow after fix

```
NPCDispatchHandler/CustomerManager/RepairWorkbenchStation
  → CustomerStateMachine.DispatchXxx()          (atomic: exit + mutate + transition)
    → currentState.Exit()                        (cleanup old state)
    → SetAssignedStation/ReservedDesk/etc        (mutate internal fields)
    → TransitionTo<T>()                          (Enter new state)
      → newState.Enter()                         (start new behavior)

WaitMinigameEndState                           (state-to-state within FSM)
  → m_fsm.MarkEyeExamCompleted()                (validated state check)
  → m_fsm.TransitionTo<ExitSatisfiedState>()    (or ExitAngryState)
```

## Error handling

- Dispatch methods are idempotent: calling them when already in the target state is a no-op, not an error.
- `MarkEyeExamCompleted()` from invalid states silently ignores instead of throwing.
- `Restart()` safely handles null currentState.
- All dispatch methods check for null station references and log warnings if passed invalid targets.

## Testing approach

Manual verification in Unity:
1. Spawn customer → verify correct initial state sequence (SpawnState → NavigateState)
2. Dispatch to station → verify no double-event-fire from old state handlers
3. Customer completes interaction → verify clean transition, no stale subscriptions
4. Dispatch failure path → verify ExitAngryState fires with full cleanup
5. Restart while customer active → verify no desync
6. Eye exam flow: mark completion mid-exam → verify flag only accepted during valid state

No automated tests needed — this is a runtime Unity behavior change best verified in-scene. A code review pass can confirm all mutation paths are covered.
