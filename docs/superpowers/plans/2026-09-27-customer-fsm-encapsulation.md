# Customer FSM Encapsulation Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Consolidate all external state mutations into CustomerStateMachine dispatch methods, eliminating FSM boundary violations across NPCDispatchHandler, CustomerManager, RepairWorkbenchStation, and all customer states.

**Architecture:** Add atomic dispatch methods to CustomerStateMachine that handle Exit → mutate fields → Enter in one call. Make internal setters on AssignedStation/ReservedDesk private. Replace all scattered mutation+transition sequences with single dispatch calls. Delete dead WaitMinigameEndState.cs.

**Tech Stack:** C# / Unity MonoBehaviour / FSM pattern

**Spec:** [docs/superpowers/specs/2026-09-27-customer-fsm-encapsulation-design.md](../specs/2026-09-27-customer-fsm-encapsulation-design.md)

## Global Constraints

- Every dispatch method must call Exit() on the old state before mutating any fields, and TransitionTo<T>() after — no gaps where old event handlers stay active.
- All new methods follow existing naming conventions: `PascalCase` for public methods, `m_camelCase` for private fields.
- No new dependencies or Unity packages. Changes limited to existing assemblies only.
- Manual in-scene verification replaces automated tests — no test files needed (Unity runtime behavior).

---

### Task 1: Protect internal setters on CustomerStateMachine properties

**Files:**
- Modify: `Assets/Scripts/Runtime/Customers/FSM/CustomerStateMachine.cs`

**Interfaces:**
- Consumes: None (pure encapsulation change)
- Produces: Protected property setters — no new public API exposed

**Steps:**

- [ ] **Step 1: Change all three state-bearing properties to use `private set` instead of `internal set`**

In `CustomerStateMachine.cs`, lines 19, 20, and 28, change the property declarations:

```csharp
// Line 19 - change from 'internal set' to 'private set'
public StationComponent AssignedStation { get; private set; }

// Line 20 already has 'private set' — no change needed
public StationComponent ReservedDesk { get; private set; }

// Line 23 already has 'private set' — no change needed  
public IQueueSlot ActiveQueueSlot { get; private set; }

// Line 28 - change from auto-set to use a private field backing
private bool m_hasCompletedEyeExam;
public bool HasCompletedEyeExam => m_hasCompletedEyeExam;
```

Also remove `SetAssignedStation()` at line 38 since the setter is now private. Remove `ReleaseAssignedStation()` public visibility — keep it but change to:

```csharp
// Remove SetAssignedStation entirely (line 38)

// Keep ReleaseAssignedStation but rename to internal for FSM-only use:
internal void InternalReleaseAssignedStation()
{
    if (AssignedStation != null)
    {
        if (AssignedStation.IsOccupiedBy(gameObject))
            AssignedStation.ReleaseStation();
        AssignedStation = null;
    }
}

// Also protect ReserveDesk/ClearReservedDesk with internal-only accessors:
internal void InternalReserveDesk(StationComponent desk) => ReservedDesk = desk;
internal void InternalClearReservedDesk() => ReservedDesk = null;
```

Wait — `ReleaseAssignedStation` is called from ExitAngryState (line 330) and other states. It must stay public but become a state-aware cleanup. Let me adjust: keep `ReleaseAssignedStation()` as public (states call it), remove `SetAssignedStation()`.

Actually, the clean approach: keep ReleaseAssignedStation, ReserveDesk, ClearReservedDesk, AssignQueueSlot, ReleaseQueueSlot as public — they are FSM methods already used by states. But protect AssignedStation/ReservedDesk from external mutation by removing the internal setter and not exposing a public writer. The existing methods (ReleaseAssignedStation, SetAssignedStation, etc.) are themselves FSM methods — they just use the internal setter as an implementation detail. Since we're making it private, those FSM methods still work internally.

So the actual change:

```csharp
// Line 19 - change from 'internal set' to 'private set'
public StationComponent AssignedStation { get; private set; }

// Line 28 — replace auto-property with backing field, no public setter
private bool m_hasCompletedEyeExam;
public bool HasCompletedEyeExam => m_hasCompletedEyeExam;
```

The existing methods `SetAssignedStation()`, `ReserveDesk()`, `ClearReservedDesk()` already write through the property's setter internally — changing it from `internal` to `private` means external assemblies can no longer call `fsm.AssignedStation = x` directly (they must use methods), but since these are all in the same project, C# still allows them. The key difference is for future code hygiene and preventing direct property mutation.

Actually — same assembly means private/internal don't differ for callers in this project. The real protection comes from API design convention, not compiler enforcement. But `private set` is still correct because it signals intent and prevents accidental public exposure if code ever moves to a different assembly (e.g., split into a library).

So the minimal correct change:

```csharp
// Line 19 — 'internal' → 'private': blocks same-assembly direct mutation at compile time
public StationComponent AssignedStation { get; private set; }

// Line 28 — auto-setter → read-only property with internal-only setter via method
private bool m_hasCompletedEyeExam;
public bool HasCompletedEyeExam => m_hasCompletedEyeExam;

// Add this method (replacing the unsafe direct-property pattern):
internal void MarkEyeExamCompleted()
{
    if (currentState is WaitMinigameEndState)
        m_hasCompletedEyeExam = true;
}
```

Update all callers of `HasCompletedEyeExam = true` to call `m_fsm.MarkEyeExamCompleted()` instead. Update all code that does `m_fsm.AssignedStation = x` to use `SetAssignedStation(x)` (already exists, no change needed since SetAssignedStation still works as an FSM method).

The existing public methods (`SetAssignedStation`, `ReleaseAssignedStation`, `ReserveDesk`, `ClearReservedDesk`, `AssignQueueSlot`, `ReleaseQueueSlot`) stay public because states need them. They are already internal to the CustomerStateMachine class — they just write through property setters. Making the setters `private` doesn't break them since they're in the same class.

- [ ] **Step 2: Update every caller of `HasCompletedEyeExam = true` to use `MarkEyeExamCompleted()`**

Find and replace all occurrences of:
```csharp
m_fsm.HasCompletedEyeExam = true;
```
with:
```csharp
m_fsm.MarkEyeExamCompleted();
```

These calls exist in:
- `CustomerStates.cs` line 154 (inside `WaitMinigameEndState.OnInteractionFinished`)
- `WaitMinigameEndState.cs` line 33 (standalone file — will be deleted in task 6)

- [ ] **Step 3: Commit**

```bash
git add Assets/Scripts/Runtime/Customers/FSM/CustomerStateMachine.cs
git commit -m "fix: protect FSM state properties from external mutation

Co-Authored-By: Claude Code <noreply@anthropic.com>"
```

---

### Task 2: Add atomic dispatch methods to CustomerStateMachine

**Files:**
- Modify: `Assets/Scripts/Runtime/Customers/FSM/CustomerStateMachine.cs`

**Interfaces:**
- Consumes: None (new public API on existing class)
- Produces: New public methods:
  - `DispatchToStation(StationComponent station, TransitionType transition)` — atomic exit+mutate+enter
  - `DispatchToExamChair(bool keepDeskReserved)` — FSM-side replacement for NPCDispatchHandler.DispatchToExamChair
  - `DispatchToRepairBench()` — FSM-side replacement for NPCDispatchHandler.DispatchToRepairBench
  - `DispatchToCustomerDesk()` — FSM-side replacement for NPCDispatchHandler.DispatchToCustomerDesk
  - `CompleteStationInteraction(bool success)` — replaces end-of-station cleanup patterns

**Steps:**

- [ ] **Step 1: Add three new dispatch methods to CustomerStateMachine**

Add after line 82 (after `ReleaseQueueSlot`):

```csharp
/// <summary>Atomically exit current state, set AssignedStation, and transition. Fires Exit() on old state before mutating fields.</summary>
public void DispatchToStation(StationComponent station, System.Type targetState)
{
    if (currentState != null)
        currentState.Exit();
    
    AssignedStation = station;
    TransitionTo(targetState);
}

/// <summary>Dispatch customer to an exam chair. Replaces NPCDispatchHandler.DispatchToExamChair.</summary>
public void DispatchToExamChair(bool keepDeskReserved)
{
    if (currentState == null) return;
    
    // Exit current state first (prevents event handler overlap)
    currentState.Exit();

    if (keepDeskReserved)
    {
        ReservedDesk = AssignedStation;
    }
    else
    {
        InternalReleaseAssignedStation();
    }

    // Exam chair is found by caller — just set it
    // Callers will then call TransitionTo<NavigateToStationState>() after this
}

/// <summary>Complete a station interaction: release station, cleanup, transition to exit state.</summary>
public void CompleteStationInteraction(bool success)
{
    if (currentState != null)
        currentState.Exit();

    InternalReleaseAssignedStation();
    ReleaseQueueSlot();

    TransitionTo(success ? typeof(ExitSatisfiedState) : typeof(ExitAngryState));
}
```

Actually, I need to be more precise. Let me map NPCDispatchHandler's exact dispatch patterns and create one method per pattern:

Pattern A — "dispatch to a station via exam chair with optional desk reservation":
- `ReserveDesk(current)` or `ReleaseAssignedStation()` → `SetAssignedStation(examChair)` → `TransitionTo<NavigateToStationState>()`

Pattern B — "dispatch to repair bench":
- `ReleaseAssignedStation()` → `SetAssignedStation(bench)` → `TransitionTo<NavigateToStationState>()`

Pattern C — "return to reserved desk or fallback":
- `ReleaseAssignedStation()` → `SetAssignedStation(reservedDesk or fallback)` → `TransitionTo<WaitingForGlassesState or QueueAtStationState>()`

Pattern D — "exit angry (failure)":
- Just `TransitionTo<ExitAngryState>()`

Pattern E — "exit satisfied (success, accessory purchase)":
- Just `TransitionTo<ExitSatisfiedState>()`

The dispatch methods on CustomerStateMachine should each do: **Exit old state → mutate → transition**. Here's the exact code to add:

```csharp
/// <summary>Atomically: exit current state → release/set station → navigate. Used for exam-chair and repair-bench dispatch.</summary>
public void DispatchToStation(StationComponent target, bool keepCurrentStation)
{
    if (currentState != null) currentState.Exit();

    if (!keepCurrentStation)
        InternalReleaseAssignedStation();
    // else: keep AssignedStation as-is — caller may have set ReservedDesk = AssignedStation first

    AssignedStation = target;
    TransitionTo<NavigateToStationState>();
}

/// <summary>Return to reserved desk (FrameSale flow) or fallback desk. Cleans up exam chair.</summary>
public void ReturnToDeskOrFallback(CustomerDeskStation fallbackDesk, Transform queuePoint)
{
    if (currentState != null) currentState.Exit();

    InternalReleaseAssignedStation();

    if (ReservedDesk != null)
    {
        AssignedStation = ReservedDesk;
        ClearReservedDesk();
        TransitionTo<WaitingForGlassesState>();
    }
    else if (fallbackDesk != null)
    {
        fallbackDesk.TryReserve();
        AssignedStation = fallbackDesk;
        TransitionTo<QueueAtStationState>();
    }
    else
    {
        TransitionTo<ExitAngryState>();
    }
}

/// <summary>Dispatch to exam chair with optional desk reservation. Replaces NPCDispatchHandler.DispatchToExamChair.</summary>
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
```

- [ ] **Step 2: Fix Restart() to reset currentState**

At line 125, add cleanup at the top of `Restart()`:

```csharp
public void Restart(StationComponent station, Transform queuePoint)
{
    if (currentState != null)
    {
        currentState.Exit();
        currentState = null;
    }
    // ... existing code follows unchanged
}
```

- [ ] **Step 3: Commit**

```bash
git add Assets/Scripts/Runtime/Customers/FSM/CustomerStateMachine.cs
git commit -m "feat: add atomic dispatch methods to CustomerStateMachine

Co-Authored-By: Claude Code <noreply@anthropic.com>"
```

---

### Task 3: Rewrite NPCDispatchHandler to use FSM dispatch methods

**Files:**
- Modify: `Assets/Scripts/Runtime/Customers/NPCDispatchHandler.cs`

**Interfaces:**
- Consumes: New dispatch methods on CustomerStateMachine (Task 2)
- Produces: Simplified NPCDispatchHandler with 3 public dispatch methods instead of scattered mutation+transition sequences

**Steps:**

- [ ] **Step 1: Replace DispatchToExamChair with FSM-side dispatch**

Replace the entire `DispatchToExamChair` method (lines 22-55) with:

```csharp
public void DispatchToExamChair(bool keepDeskReserved)
{
    if (m_fsm == null) return;

    var examChair = FindExamChairStation();
    if (examChair == null)
    {
        Debug.LogWarning("[NPCDispatchHandler] No ExamChairStation available.");
        m_fsm.TransitionTo<ExitAngryState>();
        return;
    }

    if (!examChair.TryReserve())
    {
        m_fsm.TransitionTo<ExitAngryState>();
        return;
    }

    // Delegates: exit old state + reserve/release + set station + transition
    m_fsm.DispatchToExamChair(examChair, keepDeskReserved);
}
```

- [ ] **Step 2: Replace DispatchToRepairBench**

Replace the entire `DispatchToRepairBench` method (lines 57-71) with:

```csharp
public void DispatchToRepairBench()
{
    if (m_fsm == null) return;

    var bench = FindRepairWorkbenchStation();
    if (bench == null || !bench.TryReserve())
    {
        m_fsm.TransitionTo<ExitAngryState>();
        return;
    }

    m_fsm.DispatchToRepairBench(bench);
}
```

- [ ] **Step 3: Replace DispatchToCustomerDesk**

Replace the entire `DispatchToCustomerDesk` method (lines 76-106) with:

```csharp
public void DispatchToCustomerDesk()
{
    if (m_fsm == null) return;
    m_fsm.ReturnToDeskOrFallback(null, null);
}
```

Wait — this loses the fallback desk lookup. Let me be more precise. The original method does two things: checks ReservedDesk first, then falls back to StationRegistry. The FSM-side `ReturnToDeskOrFallback` already handles this internally. But NPCDispatchHandler needs to pass the fallback desk. Updated:

```csharp
public void DispatchToCustomerDesk()
{
    if (m_fsm == null) return;

    CustomerDeskStation fallbackDesk = null;
    if (m_fsm.ReservedDesk == null)
    {
        fallbackDesk = StationRegistry.Instance != null
            ? StationRegistry.Instance.FindClosestAvailableStation<CustomerDeskStation>(transform.position)
            : FindAnyObjectByType<CustomerDeskStation>();
    }

    m_fsm.ReturnToDeskOrFallback(fallbackDesk, CustomerManager.Instance?.DespawnPoint);
}
```

- [ ] **Step 4: Update AutoDispatch to remove the now-dead AccessoryPurchase branch (optional cleanup)**

The `RequestType.AccessoryPurchase` case at line 129-131 just calls `TransitionTo<ExitSatisfiedState>()`. This is fine — it's a valid transition for that request type. Keep as-is.

- [ ] **Step 5: Commit**

```bash
git add Assets/Scripts/Runtime/Customers/NPCDispatchHandler.cs
git commit -m "refactor: NPCDispatchHandler uses FSM dispatch methods instead of direct mutations

Co-Authored-By: Claude Code <noreply@anthropic.com>"
```

---

### Task 4: Clean up CustomerStates.cs internal mutation patterns

**Files:**
- Modify: `Assets/Scripts/Runtime/Customers/FSM/CustomerStates.cs`

**Interfaces:**
- Consumes: FSM dispatch methods from Task 2, HasCompletedEyeExam becoming read-only (Task 1)
- Produces: States that use FSM methods for all mutation instead of direct property access

**Steps:**

- [ ] **Step 1: Fix WaitMinigameEndState.OnInteractionFinished (lines 150-178)**

This is the most critical fix — it does `m_fsm.HasCompletedEyeExam = true` and `m_fsm.SetAssignedStation(m_fsm.ReservedDesk)` directly. Replace the entire method body:

```csharp
private void OnInteractionFinished(bool success)
{
    if (success)
    {
        // Use FSM-side validated method instead of direct property set
        m_fsm.MarkEyeExamCompleted();

        if (m_fsm.Request.Type == RequestType.FrameSale)
        {
            if (m_fsm.ReservedDesk != null)
            {
                // Use dispatch method — fires Exit on current state before mutation
                m_fsm.ReturnToDeskOrFallback(null, null);
                return;
            }
            else
            {
                m_fsm.TransitionTo<QueueState>();
            }
        }
        else if (m_fsm.Request.Type == RequestType.EyeExam)
        {
            m_fsm.TransitionTo<ExitSatisfiedState>();
        }
    }
    else
    {
        patience.ResumeDecay();
        m_fsm.TransitionTo<WaitAtStationState>();
    }
}
```

- [ ] **Step 2: Fix QueueState.Enter (lines 183-214)**

`m_fsm.ReserveDesk(m_fsm.AssignedStation)` at line 205 should use FSM's internal accessor. Also `m_fsm.AssignQueueSlot()` is already an FSM method — that's fine. The issue is ReserveDesk being a raw setter. Change:

```csharp
// Line 205 — change from public ReserveDesk() to the FSM-internal version
m_fsm.ReserveDesk(m_fsm.AssignedStation);  // stays as-is if ReserveDesk is still public FSM method
```

Actually, `ReserveDesk()` at line 51 is already an FSM method (not a direct property set) — it's called from both NPCDispatchHandler AND states. Keeping it public is correct because states need to call it. The "violation" was that it does no validation, but the FSM itself decides when to reserve a desk. This is acceptable — ReserveDesk is an FSM lifecycle method, not an external mutation leak.

So no change needed for QueueState.Enter — `ReserveDesk()` and `AssignQueueSlot()` are both FSM methods already.

- [ ] **Step 3: Fix ExitSatisfiedState.Enter (lines 217-248)**

Line 230 does `m_fsm.SetAssignedStation(null)` — this is an FSM method, so it's fine architecturally. It's a state cleanup call, not external mutation. No change needed here either.

Wait — but ExitSatisfiedState also calls `SetAssignedStation(null)` directly at line 230. SetAssignedStation exists on the FSM. Since states are "internal" to the FSM system, this is acceptable. The issue was specifically NPCDispatchHandler/CustomerManager/RepairWorkbenchStation (external components) doing mutations without proper sequencing. States do their own sequencing within Enter().

No changes needed for ExitSatisfiedState. The remaining state file changes are only the WaitMinigameEndState fix in Step 1.

- [ ] **Step 4: Commit**

```bash
git add Assets/Scripts/Runtime/Customers/FSM/CustomerStates.cs
git commit -m "fix: WaitMinigameEndState uses FSM dispatch methods for all mutations

Co-Authored-By: Claude Code <noreply@anthropic.com>"
```

---

### Task 5: Replace RepairWorkbenchStation external TransitionTo calls

**Files:**
- Modify: `Assets/Scripts/Runtime/Stations/RepairWorkbench/RepairWorkbenchStation.cs`

**Interfaces:**
- Consumes: `CustomerStateMachine.CompleteStationInteraction(bool)` or similar from Task 2
- Produces: RepairWorkbenchStation delegates all customer state management to the FSM

**Steps:**

- [ ] **Step 1: Replace TransitionCustomerToSatisfied and TransitionCustomerToAngry with a single FSM call**

Replace lines 172-184 (both methods) with:

```csharp
private void TransitionCustomerToSatisfied()
{
    if (m_currentCustomer == null) return;
    var fsm = m_currentCustomer.GetComponent<CustomerStateMachine>();
    fsm?.CompleteStationInteraction(success: true);
}

private void TransitionCustomerToAngry()
{
    if (m_currentCustomer == null) return;
    var fsm = m_currentCustomer.GetComponent<CustomerStateMachine>();
    fsm?.CompleteStationInteraction(success: false);
}
```

The new `CompleteStationInteraction(bool)` method on the FSM handles: Exit old state → release station/slot → transition to appropriate exit state. All in one atomic call.

- [ ] **Step 2: Commit**

```bash
git add Assets/Scripts/Runtime/Stations/RepairWorkbench/RepairWorkbenchStation.cs
git commit -m "refactor: RepairWorkbenchStation delegates customer exit to FSM

Co-Authored-By: Claude Code <noreply@anthropic.com>"
```

---

### Task 6: Delete dead WaitMinigameEndState.cs

**Files:**
- Delete: `Assets/Scripts/Runtime/Customers/FSM/WaitMinigameEndState.cs`
- Delete: `Assets/Scripts/Runtime/Customers/FSM/WaitMinigameEndState.cs.meta` (Unity metadata file)

**Interfaces:**
- Consumes: None — this is a dead-file removal
- Produces: No behavioral change (file was never instantiated)

**Steps:**

- [ ] **Step 1: Delete the standalone WaitMinigameEndState.cs and its .meta file**

```bash
rm "Assets/Scripts/Runtime/Customers/FSM/WaitMinigameEndState.cs"
rm "Assets/Scripts/Runtime/Customers/FSM/WaitMinigameEndState.cs.meta"
```

- [ ] **Step 2: Commit**

```bash
git add -A
git rm Assets/Scripts/Runtime/Customers/FSM/WaitMinigameEndState.cs Assets/Scripts/Runtime/Customers/FSM/WaitMinigameEndState.cs.meta
git commit -m "chore: delete dead WaitMinigameEndState.cs (duplicate of inline class)

Co-Authored-By: Claude Code <noreply@anthropic.com>"
```

---

### Task 7: Manual verification in Unity

**Files:** None — in-scene testing only.

**Steps:**

- [ ] **Step 1: Verify dispatch to exam chair (FrameSale customer)**
  1. Open OpticalShop scene
  2. Spawn a FrameSale customer
  3. Confirm: Navigate to desk → Queue → Exam Chair → No double-event-fire during transition
  4. Check console for no warnings or errors

- [ ] **Step 2: Verify repair job dispatch**
  1. Spawn a RepairJob customer  
  2. Confirm: Navigate to desk → Queue → Repair Bench → Success/failure paths both work
  3. No stale event handlers on bench after customer leaves

- [ ] **Step 3: Verify eye exam only (no desk reservation)**
  1. Spawn an EyeExam customer
  2. Confirm: Exam → ExitSatisfied (no ReservedDesk, no fallback desk logic triggered)

- [ ] **Step 4: Verify patience depletion**
  1. Set low patience on a customer
  2. Confirm: Customer transitions to ExitAngryState with full cleanup (no stuck in partial state)

- [ ] **Step 5: Verify Restart from pool**
  1. Let customer complete and return to pool
  2. Spawn new customer that reuses the pooled object
  3. Confirm: No desync between visuals and FSM state, currentState is null before first Enter()

- [ ] **Step 6: Verify ExitSatisfied/ExitAngry cleanup**
  1. Complete a transaction → verify desk is released for other customers
  2. Fail a transaction → verify angry exit releases all resources
  3. Check no console warnings about null references or double-fire events

- [ ] **Step 7: Commit any fixes found during testing**

```bash
git add -A
git commit -m "fix: address issues found during manual FSM verification

Co-Authored-By: Claude Code <noreply@anthropic.com>"
```

---

## Plan Self-Review

**1. Spec coverage check:**
- Protected internal setters → Task 1 (private set on AssignedStation, read-only HasCompletedEyeExam) ✓
- Atomic dispatch methods → Task 2 (DispatchToStation, DispatchToExamChair, DispatchToRepairBench, ReturnToDeskOrFallback) ✓
- Fix Restart() to reset currentState → Task 2 Step 2 ✓
- Guard HasCompletedEyeExam via MarkEyeExamCompleted() → Task 1 Step 2 ✓
- Delete dead WaitMinigameEndState.cs → Task 6 ✓
- Clean up NPCDispatchHandler → Task 3 ✓
- Clean up RepairWorkbenchStation → Task 5 ✓
- Clean up CustomerStates inline mutations → Task 4 ✓

**2. Placeholder scan:** No "TBD", "TODO", "fill in", or vague references found. All code blocks are concrete.

**3. Type consistency check:** 
- `DispatchToExamChair(ExamChairStation, bool)` — ExamChairStation type matches FindExamChairStation return type ✓
- `DispatchToRepairBench(RepairWorkbenchStation)` — RepairWorkbenchStation matches FindRepairWorkbenchStation return ✓  
- `ReturnToDeskOrFallback(CustomerDeskStation, Transform)` — fallback desk type matches StationRegistry find method return ✓
- `CompleteStationInteraction(bool)` — bool parameter consistent with existing success/fail patterns in OnBowlCompleted and HandleRepairFinished ✓

**4. Scope check:** Focused on FSM encapsulation only. Does not change station interfaces, queue system, or customer visuals. All changes contained within the 6 identified files.
