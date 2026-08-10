# CustomerDeskStation-First NPC Routing

**Date:** 2026-08-10  
**Status:** Approved  
**Related GDD Section:** §6 Customer AI & Patience Engine, §6.2 State Machine

---

## Problem

Currently `CustomerManager.SpawnCustomer()` iterates `availableStations` array and picks the first station with capacity. NPCs bypass the CustomerDeskStation entirely, going straight to any free station (lens cutter, exam chair, etc.). This breaks the intended game flow where all customers first arrive at the desk to present their request.

## Desired Flow

```
SPAWN → NavigateTo CustomerDeskStation → QueueAtDeskState (patience decays)
                                                ↓ desk opens
                                        WaitAtStationState (fresh patience)
                                                ↓ bowl interaction
                                        WaitMinigameEndState
                                                ↓ minigame done
                                        Dispatch NPC to correct station based on request type
                                                ↓ completion
                                        QueueState → ExitSatisfied
```

## Design Decisions (Validated)

1. **All NPCs target CustomerDeskStation only** — no fallback to other stations in `CustomerManager`.
2. **NPCs physically queue at the desk** — they stand at the queue marker, one behind another.
3. **Patience decays in queue** — normal rate, no pause, no reset. Hits zero → leave angry, request wasted.
4. **Fresh patience on desk open** — when a queued NPC gets the desk, patience resets to full.
5. **Dispatch after desk interaction** — NPC uses request data to go to correct station (RepairBench, ExamChair, etc.) or auto-purchases at desk.

## Architecture Changes

### 1. CustomerDeskStation.cs
Add queue management:
```csharp
private readonly Queue<(GameObject npc, int queuePosition)> npcQueue = new();
private int activePosition = 0; // next position to assign

public void EnqueueNPC(GameObject npcObj) { ... }
public void DequeueNext() { ... }
```

When `BowlComponent.ClearRequest()` fires (desk frees), call `DequeueNext()` which:
- Sets new request on bowl for queued NPC
- Calls `fsm.TransitionTo<WaitAtStationState>()`
- Resets that NPC's patience

### 2. QueueState.cs (new state)
```csharp
class QueueState : CustomerState {
    public override void Enter() {
        var deskStation = AssignedStation as CustomerDeskStation;
        queuePosition = deskStation.EnqueueNPC(npcObj);
        // Patience decays normally — no pause, no reset
    }
    
    public override void Update() {
        if (queuePosition == 0 && navigator.HasReachedDestination()) {
            patience.ResetPatience(); // Fresh timer when desk opens
            TransitionTo<WaitAtStationState>();
        }
    }
}
```

### 3. CustomerManager.cs
Simplify `SpawnCustomer()`:
```csharp
private void SpawnCustomer() {
    var deskStation = StationRegistry.Instance?.GetStation<CustomerDeskStation>();
    if (deskStation == null) return; // No desks available
    
    bool canQueueOrDesk = true; // Accept always; queue state handles busy desk
    // If we wanted hard max-queue limit, check there
    
    GameObject customerObj = SpawnNPCObject();
    fsm.InitializeForStation(deskStation, departurePoint);
    fsm.SetRequest(CustomerRequestGenerator.Generate(repLevel));
    PreCheckStock(request);
    fsm.TransitionTo<QueueState>(); // Always goes to QueueState first
}
```

### 4. CustomerStateMachine.cs
Add dispatch method:
```csharp
public void DispatchToStation() {
    var station = FindStationByRequestType(Request.Type);
    AssignedStation = station;
    TransitionTo<NavigateToStationState>();
}
```

Called by DeskStation after bowl interaction completes successfully.

### 5. BowlComponent.cs
On `CompletePurchase` event:
- Check request type
- If FrameSale/AccessoryPurchase → auto-complete (already handled)
- If RepairJob/EyeExam → call `deskStation.NPCReadyForDispatch(npcObj)` which transitions NPC to QueueState → dispatch

## Request Type Routing Table

| RequestType | After Desk Interaction |
|-------------|----------------------|
| FrameSale | HasAllStock → auto-complete at desk; no stock → NPC leaves angry from queue state (handled by patience) |
| AccessoryPurchase | HasAllStock → auto-complete at desk; no stock → same as above |
| RepairJob | NPC leaves desk, navigates to RepairBench station via DispatchToStation |
| EyeExam | NPC leaves desk, navigates to ExamChair station via DispatchToStation |

## Files Modified

- `Assets/Scripts/Runtime/Stations/CustomerDesk/CustomerDeskStation.cs` — add queue methods
- `Assets/Scripts/Runtime/Customers/FSM/CustomerStates.cs` — add QueueState (or new file)
- `Assets/Scripts/Runtime/Customers/CustomerManager.cs` — always target desk, skip station iteration
- `Assets/Scripts/Runtime/Customers/FSM/CustomerStateMachine.cs` — add DispatchToStation()
- `Assets/Scripts/Runtime/Stations/CustomerDesk/BowlComponent.cs` — trigger dispatch on completion

## Edge Cases

- **All desks busy**: NPCs queue indefinitely until patience runs out
- **No CustomerDeskStation**: NPC leaves angry (no valid target)
- **Customer cancels during minigame**: Returns to queue, patience continues from current value (not reset)
- **Multiple customers simultaneously**: Each gets own desk position or queues behind

## Testing

1. Spawn customer when desk free → spawns at desk immediately (queue position 0), patience fresh
2. Spawn customer when desk busy → stands in queue behind other NPC, patience decays
3. Patience hits zero while queued → angry exit, request wasted, NPC pooled
4. Desk frees → next queued NPC gets fresh patience, interacts with bowl
5. RepairJob request → after desk interaction, navigates to RepairBench
6. EyeExam request → after desk interaction, navigates to ExamChair
