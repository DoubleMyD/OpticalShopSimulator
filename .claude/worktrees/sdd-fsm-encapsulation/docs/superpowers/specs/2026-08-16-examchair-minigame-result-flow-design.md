# ExamChair Minigame Result Flow Design

## Context

Currently when a customer leaves the ExamChairStation after an eye exam, the result is ignored:
- `HandleTicketGenerated` always calls `CompleteInteraction(true)` regardless of outcome
- `PrescriptionTicket` has no success field — only `MyopiaValue` + `PerfectFit`
- Tolerance tier logic in `EyeTestSession.GetToleranceForCurrentLevel()` is broken (reads PhaseManager instead of ReputationManager)
- `ExitSatisfiedState` and `ExitAngryState` have TODO stubs for reward application
- No money or reputation is awarded when a customer exits the exam chair

## Design Decisions

### 1. Tolerance System
- **Success tolerance**: Rep-tier based only (fixed from PhaseManager→ReputationManager bug)
  - Rep 1-2: 5.0 | Rep 3-4: 2.0 | Rep 5+: 0.5
- **PerfectFit tolerance**: Single inspector field on ExamChairStation (default 0.1f)

### 2. Data Layer
- `PrescriptionTicket` gets `bool Success` (computed in EyeTestSession.Complete())
- New `ExamResultData` struct + `ExamResultType` enum (Perfect/Success/Fail) for game-state effects
- Separate from ticket to keep economy payload clean

### 3. NPC Flow
- ExamChairStation handles result directly: computes tier, applies EconomyManager, transitions FSM
- Consistent with existing patterns (NPCDispatchHandler also directly manipulates customer FSMs)

## Implementation

### Files Modified

| File | Changes |
|------|---------|
| `Assets/Scripts/Runtime/Stations/ExamChair/ExamChairData.cs` | Add `Success` to PrescriptionTicket struct |
| `Assets/Scripts/Runtime/Stations/ExamChair/EyeTestSession.cs` | Fix tolerance bug, pass tolerances from ExamChairStation, add Success to ticket |
| `Assets/Scripts/Runtime/Stations/ExamChair/ExamChairStation.cs` | Inspector fields (tolerance + rewards), OnExamResult event, HandleTicketGenerated result computation, reward application, NPC FSM transition |

### Key Code: ExamChairStation Changes

```csharp
// New fields
[SerializeField] private float perfectFitTolerance = 0.1f;
[SerializeField] private float rewardPerfectAmount = 250f;
[SerializeField] private float rewardSuccessAmount = 100f;
[SerializeField] private float failRepPenalty = -5f;

// New event + data types
public static System.Action<ExamResultData> OnExamResult;
public struct ExamResultData { public ExamResultType Type; public float MyopiaValue; public bool PerfectFit; }
public enum ExamResultType { Perfect, Success, Fail }

// Modified HandleTicketGenerated (replaces current stub)
private void HandleTicketGenerated(PrescriptionTicket ticket) {
    EyeTestSession.OnTicketGenerated -= HandleTicketGenerated;
    EyeTestSession.OnSessionCancelled -= HandleSessionCancelled;

    if (!ticket.Success) { CompleteInteraction(false); return; }

    float distance = Mathf.Abs(ticket.MyopiaValue - currentExamData.TargetPrescriptionValue);
    ExamResultType type = distance <= perfectFitTolerance ? ExamResultType.Perfect : ExamResultType.Success;

    float money = type == ExamResultType.Perfect ? rewardPerfectAmount : rewardSuccessAmount;
    float rep = type == ExamResultType.Perfect ? rewardPerfectAmount * 0.06f : rewardSuccessAmount * 0.08f;

    EconomyManager.Instance.AddMoney(money, ItemCategory.Other, "EyeExam");
    EconomyManager.Instance.AddReputationXP(rep);
    OnExamResult?.Invoke(new ExamResultData { Type = type, MyopiaValue = ticket.MyopiaValue, PerfectFit = type == ExamResultType.Perfect });

    if (stateMachine.QueuePoint != null) {
        stateMachine.TransitionTo<QueueState>();
    } else {
        stateMachine.TransitionTo<ExitSatisfiedState>();
    }
}
```

### Reward Logic Summary

| Result | Condition | Money | Rep XP (auto from economy) | NPC State |
|--------|-----------|-------|---------------------------|-----------|
| PerfectFit | distance <= perfectFitTolerance * 0.1 | 250 | ~15 (money * 0.5 base) | ExitSatisfied |
| Success | distance <= success tolerance (rep tier) | 100 | ~8 | ExitSatisfied |
| Fail | distance > tolerance OR ticket.Success = false | 0 | none | ExitAngry |

## Verification

1. Seat a customer, start eye test minigame
2. Stop dial within perfect fit range → see Perfect result in OnExamResult event
3. Stop dial within success tolerance but outside perfect fit → see Success result
4. Stop dial far from target → should trigger Fail path (or ExitAngry)
5. Verify money added to wallet, reputation increased in economy manager
6. Verify customer exits via correct animation state (happy vs angry)
