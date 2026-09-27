# Phoropter Confirm/Cancel Flow

## Context
The Snellen Eye Test minigame auto-completes on drag release — user has no chance to review or adjust. Replace with explicit confirm (accept current value) / cancel (abandon test).

## Design Decisions

### Layout: Two rows in panel
- Row 1: toleranceRing (centered)
- Row 2: [Confirm] [Stop] (horizontal row, centered)
- LensValue stays at top as-is

### No auto-complete on drag release
- `PhoropterDial.HandleDragEnded()` no longer calls `CompleteDrag()`
- Session stays alive until user presses Confirm or Stop
- Value remains live-updated via OnValueChanged events

### Confirm = accept current diopter value
- Reads `DiopterHandler.CurrentDiopter` (accumulated from drag)
- Calls `EyeTestSession.Complete(value)` → generates ticket
- Button green (#4CAF50)

### Stop = abandon test
- Calls new `EyeTestSession.Cancel()` method
- No ticket generated, no OnTicketGenerated event
- Session destroyed, input restored
- Button remains dark gray (existing style)

## Files Changed

| File | Changes |
|---|---|
| `Assets/UI/EyeTestUXML.uxml` | Add `bottomRow` flex container wrapping ring + two buttons |
| `Assets/UI/EyeTestUSS.uss` | `.bottom-row` flex-row layout, `.confirm-button` green button style |
| `EyeTestUIOverlay.cs` | Wire confirmButton, add `OnConfirmClicked()` and `OnCancelButtonClicked()` methods |
| `EyeTestSession.cs` | Add `Cancel()` method (destroy session, no ticket) |
| `PhoropterDial.cs` | Remove `CompleteDrag()` call from `HandleDragEnded()` — drag release does nothing now |

## No Changes Needed
- `DiopterHandler.cs` — value accumulation works fine
- `ExamChairStation.cs` — no session-level changes needed
- `DragManager.cs` — diagnostic logging stays (for future debugging)

## Verification
1. Start minigame → UI shows, ring color updates during drag
2. Release drag → panel still visible, value still shows
3. Press Confirm → ticket generated with current diopter value, session ends
4. Press Stop → no ticket, test abandoned, returns to main scene
