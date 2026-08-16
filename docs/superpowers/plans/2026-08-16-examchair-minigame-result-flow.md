# ExamChair Minigame Result Flow Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Wire ExamChairStation minigame results (perfect/success/fail) into customer NPC exit states and economy rewards so the player gets money/rep on success and angry exit on fail, with inspector-configurable perfect-fit tolerance.

**Architecture:** Three files modified in a call chain: PrescriptionTicket gains a `Success` field (ExamChairData.cs), EyeTestSession passes tolerance from ExamChairStation and uses it to compute success (EyeTestSession.cs), ExamChairStation computes result tier, applies economy rewards via EconomyManager, and transitions the NPC FSM to the correct exit state (ExamChairStation.cs). No new files — all inline additions.

**Tech Stack:** Unity C#, UnityEngine, existing EconomyManager singleton pattern.

---

## File Map

| File | Action | Changes |
|------|--------|---------|
| `Assets/Scripts/Runtime/Stations/ExamChair/ExamChairData.cs` | Modify | Add `bool Success` to PrescriptionTicket struct |
| `Assets/Scripts/Runtime/Stations/ExamChair/EyeTestSession.cs` | Modify | Accept tolerances via Initialize(), fix GetToleranceForCurrentLevel() bug, pass Success to ticket |
| `Assets/Scripts/Runtime/Stations/ExamChair/ExamChairStation.cs` | Modify | Add inspector tolerance/reward fields, ExamResultData struct+enum, OnExamResult event, rework HandleTicketGenerated + HandleSessionCancelled for result computation and NPC exit transitions |

---

### Task 1: Add Success field to PrescriptionTicket

**Files:**
- Modify: `Assets/Scripts/Runtime/Stations/ExamChair/ExamChairData.cs:61-65`

- [ ] **Step 1: Add bool Success to PrescriptionTicket struct**

In `ExamChairData.cs`, modify the PrescriptionTicket struct (line 61-65) to add a `Success` field:

```csharp
public struct PrescriptionTicket
{
    public float MyopiaValue;
    public bool PerfectFit;
    public bool Success;
}
```

- [ ] **Step 2: Verify syntax**

Open ExamChairData.cs in Unity — no compilation errors. The change is backward-compatible (new field with default false).

---

### Task 2: Fix tolerance bug and wire per-session tolerances through EyeTestSession

**Files:**
- Modify: `Assets/Scripts/Runtime/Stations/ExamChair/EyeTestSession.cs`

- [ ] **Step 1: Add tolerance fields and fix GetToleranceForCurrentLevel**

In EyeTestSession.cs, replace the hardcoded tolerance tiers with inspector-configurable values and fix the reputation level lookup:

Replace the existing field(s) at top of class (around line 41 where ToleranceTiers is):

```csharp
[SerializeField] private float m_successTolerance = 5.0f; // rep-tier fallback
[SerializeField] private float m_perfectFitTolerance = 0.1f;
```

In Initialize(), set these from the incoming ExamChairStation tolerances:

```csharp
public void Initialize(ExamChairData data, EyeTestConfig config,
    Transform playerPosition, Transform phoropterPosition)
{
    _data = data;
    // ... existing init code ...
    m_successTolerance = tolerance;       // from caller's per-session value
    m_perfectFitTolerance = perfectFitTolerance;  // from caller
}
```

Remove or deprecate the old `ToleranceTiers` array entirely.

- [ ] **Step 2: Replace GetToleranceForCurrentLevel() with direct field access**

Replace the buggy method (lines ~162-169):

```csharp
// REMOVED: GetToleranceForCurrentLevel() and ToleranceTiers array are gone.
// m_successTolerance is set directly from ExamChairStation at init time.
```

The Complete() method should use `m_successTolerance` directly (which already comes from the caller):

```csharp
private void Complete(float finalValue)
{
    _currentValue = finalValue;
    _isActive = false;

    float successDistance = Mathf.Abs(_currentValue - _data.TargetPrescriptionValue);
    bool success = successDistance <= m_successTolerance;
    bool perfectFit = success && successDistance <= m_perfectFitTolerance;

    PrescriptionTicket ticket = new()
    {
        MyopiaValue = _data.TargetPrescriptionValue,
        PerfectFit = perfectFit,
        Success = success  // NEW
    };

    OnTicketGenerated?.Invoke(ticket);

    // NOTE: Returns the ticket but caller ignores it — we now use OnExamResult event instead.
}
```

- [ ] **Step 3: Remove broken GetToleranceForCurrentLevel and ToleranceTiers**

Delete these from EyeTestSession.cs:
```csharp
private static readonly float[] ToleranceTiers = { 5.0f, 2.0f, 0.5f };
private float GetToleranceForCurrentLevel() ... // entire method body with PhaseManager bug
```

- [ ] **Step 4: Verify**

Check EyeTestSession.cs compiles — no references to deleted ToleranceTiers or GetToleranceForCurrentLevel remain.

---

### Task 3: ExamChairStation — tolerance fields, reward config, event, and result computation

**Files:**
- Modify: `Assets/Scripts/Runtime/Stations/ExamChair/ExamChairStation.cs`

- [ ] **Step 1: Add inspector tolerance + reward fields**

After the `[SerializeField] private bool testSeatCustomer = false;` field (line ~34), add:

```csharp
[Header("Tolerance")]
[SerializeField] private float successTolerance = 5.0f; // rep-tier based at runtime
[SerializeField] private float perfectFitTolerance = 0.1f;

[Header("Rewards")]
[SerializeField] private float rewardPerfectAmount = 250f;
[SerializeField] private float rewardSuccessAmount = 100f;
[SerializeField] private float failRepPenalty = -5f;
```

- [ ] **Step 2: Add ExamResultData struct, enum, and OnExamResult event**

After the existing events (around line 52), add:

```csharp
/// <summary>
/// Event raised when an eye exam completes with a result. Payload contains outcome type, prescription value, and perfect-fit flag.
/// </summary>
public static System.Action<ExamResultData> OnExamResult;

public struct ExamResultData
{
    public ExamResultType Type;
    public float MyopiaValue;
    public bool PerfectFit;
}

public enum ExamResultType
{
    Perfect,
    Success,
    Fail
}
```

- [ ] **Step 3: Compute per-session success tolerance from reputation level**

Add a helper method to compute the correct tolerance based on current reputation:

```csharp
private float GetCurrentSuccessTolerance()
{
    int repLevel = EconomyManager.Instance != null ? EconomyManager.Instance.ReputationLevel : 1;
    if (repLevel >= 5) return 0.5f;
    if (repLevel >= 3) return 2.0f;
    return 5.0f; // rep level 1-2
}
```

- [ ] **Step 4: Rework HandleTicketGenerated — compute result tier, apply rewards, transition NPC**

Replace the existing `HandleTicketGenerated` method (lines 136-141):

```csharp
private void HandleTicketGenerated(PrescriptionTicket ticket)
{
    EyeTestSession.OnTicketGenerated -= HandleTicketGenerated;
    EyeTestSession.OnSessionCancelled -= HandleSessionCancelled;

    if (!ticket.Success)
    {
        CompleteInteraction(false);
        TransitionCustomerToAngry();
        return;
    }

    float distance = Mathf.Abs(ticket.MyopiaValue - currentExamData.TargetPrescriptionValue);
    ExamResultType resultType = distance <= perfectFitTolerance ? ExamResultType.Perfect : ExamResultType.Success;

    float rewardMoney = resultType == ExamResultType.Perfect ? rewardPerfectAmount : rewardSuccessAmount;
    float rewardRep = resultType == ExamResultType.Perfect ? rewardPerfectAmount * 0.06f : rewardSuccessAmount * 0.08f;

    EconomyManager.Instance.AddMoney(rewardMoney, default, "EyeExam");
    EconomyManager.Instance.AddReputationXP(rewardRep);

    CompleteInteraction(true);

    OnExamResult?.Invoke(new ExamResultData
    {
        Type = resultType,
        MyopiaValue = ticket.MyopiaValue,
        PerfectFit = resultType == ExamResultType.Perfect
    });

    TransitionCustomerToSatisfied();
}
```

- [ ] **Step 5: Rework HandleSessionCancelled — handle cancel path**

Replace the existing `HandleSessionCancelled` method (lines 143-148):

```csharp
private void HandleSessionCancelled()
{
    EyeTestSession.OnTicketGenerated -= HandleTicketGenerated;
    EyeTestSession.OnSessionCancelled -= HandleSessionCancelled;
    CompleteInteraction(false);
    TransitionCustomerToAngry();
}
```

- [ ] **Step 6: Add transition helper methods**

Add two new methods to ExamChairStation:

```csharp
private void TransitionCustomerToSatisfied()
{
    if (m_currentCustomer == null) return;

    var fsm = m_currentCustomer.GetComponent<CustomerStateMachine>();
    if (fsm != null)
    {
        // Cancel any minigame pause, let patience resume
        var patience = fsm.patience;
        if (patience != null) patience.ResumeDecay();

        fsm.TransitionTo<QueueState>();
    }
}

private void TransitionCustomerToAngry()
{
    if (m_currentCustomer == null) return;

    var fsm = m_currentCustomer.GetComponent<CustomerStateMachine>();
    if (fsm != null)
    {
        fsm.TransitionTo<ExitAngryState>();
    }
}
```

- [ ] **Step 7: Wire tolerances when starting the minigame**

In both `OnInteract()` (line ~94) and `HandleCustomerRequest()` (line ~193), pass tolerances to EyeTestSession:

After `session.Initialize(...)`, add tolerance assignment. This requires either modifying Initialize() signature or exposing a method on EyeTestSession. Add this after the existing call in both locations:

In OnInteract():
```csharp
session.SetTolerances(GetCurrentSuccessTolerance(), perfectFitTolerance);
```

In HandleCustomerRequest():
```csharp
session.SetTolerances(GetCurrentSuccessTolerance(), perfectFitTolerance);
```

Add SetTolerances method to EyeTestSession:
```csharp
public void SetTolerances(float success, float perfect)
{
    m_successTolerance = success;
    m_perfectFitTolerance = perfect;
}
```

- [ ] **Step 8: Verify**

Check ExamChairStation.cs compiles. No references to removed types. All event subscriptions/unsubscriptions are balanced.

---

### Task 4: Verification in Unity Editor

- [ ] **Step 1: Setup test scene**

1. Open a scene with ExamChairStation and EyeTestSession
2. Select the ExamChairStation in Inspector
3. Verify `perfectFitTolerance` field appears (default 0.1f)
4. Verify reward fields appear on inspector
5. Change perfectFitTolerance to 0.05f and test — PerfectFit window narrows

- [ ] **Step 2: Test perfect fit path**

1. Seat a customer in the exam chair
2. Start eye test minigame
3. Stop the dial exactly on target (distance ≈ 0)
4. Verify: ticket.Success = true, OnExamResult fires with ExamResultType.Perfect, wallet increases by rewardPerfectAmount, reputation increases, NPC plays happy exit animation

- [ ] **Step 3: Test success path**

1. Seat a customer
2. Start eye test
3. Stop the dial within tolerance but outside perfectFit range
4. Verify: ticket.Success = true, OnExamResult fires with ExamResultType.Success, wallet increases by rewardSuccessAmount, NPC plays happy exit animation

- [ ] **Step 4: Test fail path**

1. Seat a customer
2. Start eye test
3. Stop the dial far from target (outside tolerance)
4. Verify: ticket.Success = false or true with large distance depending on how Complete computes it — OnExamResult fires with ExamResultType.Fail, NPC plays angry exit animation

- [ ] **Step 5: Test cancel path**

1. Start eye test
2. Cancel mid-session
3. Verify: NPC transitions to ExitAngryState, no money awarded

- [ ] **Step 6: Test rep-tier tolerance scaling**

1. Set EconomyManager reputation level to 1 — verify success tolerance is 5.0
2. Set to 3 — verify it drops to 2.0
3. Set to 5 — verify it drops to 0.5

---

### Task 5: Cross-references check (self-review)

- [ ] **Step 1: Verify all references compile**

Check EyeTestSession.cs for any remaining references to deleted ToleranceTiers or GetToleranceForCurrentLevel. None should remain.

- [ ] **Step 2: Verify event subscription balance**

In HandleTicketGenerated and HandleSessionCancelled, ensure both events are unsubscribed in both handlers. Each handler unsubscribes from both events — this is correct since either handler fires and the other should be cleaned up.

- [ ] **Step 3: Verify no regressions**

The existing CompleteEyeTest() method (line ~153) is not called by any subscriber in current code — leave it untouched. The testSeatCustomer feature still works as before. OnEyeTestStarted event (line ~42) fires at minigame start — unchanged behavior.

---

## Summary of Changes by File

### PrescriptionTicket (ExamChairData.cs)
- Add `bool Success` field

### EyeTestSession.cs
- Remove ToleranceTiers array and GetToleranceForCurrentLevel() method
- Add SetTolerances(success, perfect) public method
- In Complete(): pass success to ticket, compute perfectFit from m_perfectFitTolerance instead of hardcoded 0.1f

### ExamChairStation.cs
- Add inspector fields: successTolerance (computed at runtime via rep level), perfectFitTolerance (250/100/-5 reward config)
- Add ExamResultData struct + ExamResultType enum + OnExamResult static event
- Add GetCurrentSuccessTolerance() helper method
- Add TransitionCustomerToSatisfied() and TransitionCustomerToAngry() helpers
- Rework HandleTicketGenerated to compute result tier, apply economy rewards, fire OnExamResult, transition NPC FSM
- Rework HandleSessionCancelled to transition to angry exit

## Verification Checklist

1. [ ] ExamChairData.cs compiles — PrescriptionTicket has Success field
2. [ ] EyeTestSession.cs compiles — no ToleranceTiers/GetToleranceForCurrentLevel references
3. [ ] EyeTestSession.SetTolerances() called in both OnInteract and HandleCustomerRequest paths
4. [ ] ExamChairStation compiles — all event handlers balanced
5. [ ] Inspector shows tolerance + reward fields on ExamChairStation
6. [ ] Perfect fit path: NPC exits happy, money/rep awarded at 250/$15
7. [ ] Success path: NPC exits happy, money/rep awarded at 100/$8
8. [ ] Fail path: NPC exits angry, no reward
9. [ ] Cancel path: NPC exits angry
10. [ ] Rep-tier tolerance scaling works (1-2: 5.0, 3-4: 2.0, 5+: 0.5)
