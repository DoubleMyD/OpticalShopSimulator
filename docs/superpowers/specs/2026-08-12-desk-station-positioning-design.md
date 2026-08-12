# Desk Station NPC Positioning Fix

**Date:** 2026-08-12  
**Status:** Approved by user

## Problem

When NPC arrives at desk via `NavigateToStationState`, they walk to QueueMarker (desk position). Then `WaitAtStationState.Enter()` calls `NotifyCustomerArrived` which jumps them to `Bowl.transform.position`. Same for dispatched queue NPCs who enter WaitAtStationState and get teleported from queue slot to bowl.

**Root cause:** CustomerDeskStation.NotifyCustomerArrived handles both setup (m_currentCustomer) AND explicit movement to Bowl.transform. For direct-desk customers already at QueueMarker, this jump is unnecessary and incorrect. Movement for dispatched NPCs should be explicit, not implicit in a notification callback.

## Design Decisions

### Decision 1: Remove movement from NotifyCustomerArrived
Keep only m_currentCustomer assignment (like ExamChairStation pattern). No position jumps inside callbacks.

### Decision 2: Dedicated desk wait point transform
Add `deskWaitPoint` field to CustomerDeskStation. This is the precise standing position for NPCs interacting at the desk — separate from both Bowl.transform and QueueMarker.

### Decision 3: Explicit navigation in ReleaseStation
Dispatched NPC movement handled in ReleaseStation (or WaitAtStationState.Enter) with explicit Navigator.MoveTo(), not through callback chain.

## Files Modified

| File | Change |
|------|--------|
| `CustomerDeskStation.cs` | Add `deskWaitPoint` field, simplify NotifyCustomerArrived |
| `CustomerStates.cs` (ReleaseStation path) | Explicit NavigateTo deskWaitPoint for dispatched NPC |

## Verification
- Direct-desk NPC stays at QueueMarker position on arrival → no jump
- Dispatched queue NPC walks from queue slot to deskWaitPoint smoothly
- New customer in inspector: assign the exact standing spot at desk surface
