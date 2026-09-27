# SDD ledger — plan: docs/superpowers/plans/2026-09-27-customer-fsm-encapsulation.md

## Pre-flight conflict scan

| Tasks sharing file/interface | What one produces | What other consumes | Ruling |
|------------------------------|-------------------|---------------------|--------|
| T1 + T2: CustomerStateMachine.cs | T1 protects setters, removes public HasCompletedEyeExam setter | T2 adds dispatch methods to same class, calls new MarkEyeExamCompleted() | No conflict — T1 changes properties, T2 adds methods. Add markeyeexamcompleted in T1 so T2 can use it. |
| T2 + T3: FSM API contract | T2 produces DispatchToExamChair, DispatchToRepairBench, ReturnToDeskOrFallback, CompleteStationInteraction, MarkEyeExamCompleted | T3 calls all these new methods from NPCDispatchHandler | T2 must define exact signatures. T3 uses them verbatim. No conflict if T2 signatures match T3 calls. |
| T2 + T4: MarkEyeExamCompleted usage | T2 produces internal markeyeexamcompleted() with WaitMinigameEndState guard | T4 calls it from WaitMinigameEndState.OnInteractionFinished — guard passes since caller IS the right state type | Valid. No conflict. |
| T3 + T4: ReturnToDeskOrFallback signature | T2 produces ReturnToDeskOrFallback(CustomerDeskStation, Transform) | T4 uses it from WaitMinigameEndState to replace setassignedstation(null)+reserveddesk access pattern | T4 must pass (null, null) as fallback since reserved desk is checked inside the method. |
| T2 + T5: CompleteStationInteraction | T2 produces CompleteStationInteraction(bool success) | T5 calls it from both TransitionCustomerToSatisfied(true) and TransitionCustomerToAngry(false) | Straightforward match. No conflict. |
| T1 + others: SetAssignedStation removal? | Plan says "remove SetAssignedStation" at T1 step 1, but states (QueueState, ExitSatisfied, WaitMinigameEndState) call it | If removed, multiple state files break | **Ruling: keep SetAssignedStation as public FSM method** — states need it. Only protect the underlying setter to private. The method is an FSM lifecycle operation, not external mutation. |
| T4 + T1: HasCompletedEyeExam usage in states | T1 makes it read-only via backing field | QueueState line 205 reads ReservedDesk (not HasCompletedEyeExam) — no other state reads HasCompletedEyeExam | Only WaitMinigameEndState writes it. No conflict. |
| T6: delete WaitMinigameEndState.cs | Dead code removal | Does not affect any running code — inline CustomerStates.cs has the active version | Clean deletion, no dependency chain breakage. |

**Scan verdict:** clean with one ruling (keep SetAssignedStation as public FSM method). Proceeding to dispatch Task 1.

## Task completions

Task 1: complete (commits 9117adc, review clean)
Task 2: complete (commits ef0bf1a, review clean)
Task 3: complete (commits c822a6b, review clean)

**Spec compliance:** DispatchToExamChair delegates to FSM ✓, DispatchToRepairBench delegates to FSM ✓, DispatchToCustomerDesk uses ReturnToDeskOrFallback(null, null) ✓. No double-reserve bug after fix (removed TryReserve from NPCDispatchHandler, FSM handles it).
**Quality:** Net -39 lines. NPCDispatchHandler shrunk because station management moved to FSM. Clear separation of concerns: NPCDispatchHandler = find + dispatch, FSM = reserve + sequence states.

**Spec compliance:** DispatchToStation ✓, DispatchToExamChair ✓, DispatchToRepairBench ✓, ReturnToDeskOrFallback ✓, CompleteStationInteraction ✓, Restart currentState cleanup ✓. No other files touched ✓.
**Quality:** Types accessible via existing using directives (Blocks.Gameplay.Stations.CustomerDesk, RepairWorkbench). Nullable CustomerDeskStation? uses `?` which requires C# 8+ — standard in Unity 2021+. All dispatch methods follow Exit→mutate→TransitionTo pattern consistently. No issues.

---

