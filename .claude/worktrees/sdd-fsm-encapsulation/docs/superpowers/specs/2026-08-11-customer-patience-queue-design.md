# Customer Patience & Queue Shift Design

**Date:** 2026-08-11  
**Status:** Approved by user

## Problem

1. **Patience decays from spawn**: `CustomerPatience.ResetPatience()` sets `isPaused = false` in `Awake()`, so NPCs start losing patience the moment they appear — even while walking to an empty desk.
2. **Queue shift reliability unclear**: When NPC leaves desk, remaining queue members must reposition. Existing event system works but depends on fragile anchor chain (Bowl → departed transform). User wants it explicit and guaranteed.

## Design Decisions

### Decision 1: Pause patience from spawn, resume at appropriate point
- **SpawnState.Enter()**: call `patience.PauseDecay()` to freeze timer immediately
- **WaitAtStationState.Enter()** (direct-desk path): call `patience.ResumeDecay()` to start when customer reaches station
- **QueueAtDeskState.Enter()**: already calls `ResumeDecay()` — no change needed

### Decision 2: Explicit queue shift in ReleaseStation
- Add explicit `ShiftQueue()` call before/after dispatching next NPC
- Anchor chain verified: `m_lastDepartedNPCTransform` is cached BEFORE `ClearRequest()`, providing stable anchor for remaining NPCs
- No behavioral change to repositioning — keep instant jump (user chose "make current work reliably")

### Decision 3: Add StartDecay() convenience method
- Public opposite of PauseDecay(), used by WaitAtStationState when no prior pause exists
- Sets `isPaused = false` without affecting `currentMultiplier`

## Files Modified

| File | Change |
|------|--------|
| `CustomerPatience.cs` | Add `StartDecay()` method |
| `CustomerStates.cs` (SpawnState) | Call `patience.PauseDecay()` in Enter() |
| `CustomerStates.cs` (WaitAtStationState) | Call `patience.StartDecay()` in Enter() |
| `CustomerDeskStation.cs` (ReleaseStation) | Ensure explicit `ShiftQueue()` fires before dispatch event |

## Verification

- Spawn customer → patience bar stays at 100% while walking to empty desk
- Queue path: patience bar starts draining only when NPC is standing in queue line
- NPC leaves desk → remaining NPCs visually slide/teleport to new positions immediately
- Direct-desk customer arrives → patience timer starts (customer can now get impatient)
