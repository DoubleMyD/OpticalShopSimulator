# Phoropter Confirm/Cancel Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace auto-complete on drag release with explicit Confirm/Cancel buttons in the Eye Test UI panel.

**Architecture:** Add a second row to the UXML panel with two buttons (Confirm + Stop). Disable auto-complete in PhorporterDial.HandleDragEnded(). Add EyeTestSession.Cancel() for abort path. Keep existing Complete() unchanged for confirm path.

**Tech Stack:** Unity, UI Toolkit (UXML/USS), C# event pub-sub pattern.

---

### Task 1: Update UXML — add bottom-row container with Confirm + Stop buttons

**Files:**
- Modify: `Assets/UI/EyeTestUXML.uxml`

Replace the current panel structure to use two rows. Ring goes in top row, buttons in bottom row.

```xml
<ui:UXML xmlns:ui="UnityEngine.UIElements" xmlns:uie="UnityEditor.UIElements" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" schemaLocation="UnityEngine.UIElements ../../UIElementsSchema/UnityEngine.UIElements.xsd UnityEditor.UIElements ../../UIElementsSchema/UnityEditor.UIElements.xsd" editor-extension-mode="False">
    <Style src="project://database/Assets/UI/EyeTestUSS.uss?fileID=7433441132597879392&amp;guid=92d8681c443d10b45ac266d83145d5d4&amp;type=3#EyeTestUSS"/>
    <ui:VisualElement name="eyeTestPanel" class="panel">
        <ui:Label name="lensValue" text="-5.0 D" class="value-label" style="-unity-font-definition: url(&quot;project://database/Library/unity%20default%20resources?fileID=10102&amp;guid=0000000000000000e000000000000000&amp;type=0#LegacyRuntime&quot;);"/>
        <ui:VisualElement name="toleranceRing" class="ring"/>
        <ui:VisualElement name="bottomRow" class="bottom-row">
            <ui:Button name="confirmButton" text="Confirm" class="confirm-button" style="-unity-font-definition: resource(&quot;FlatSkin/Font/Roboto-Black&quot;);"/>
            <ui:Button name="stopButton" text="Stop" class="stop-button" style="-unity-font-definition: resource(&quot;FlatSkin/Font/Roboto-Black&quot;);"/>
        </ui:VisualElement>
    </ui:VisualElement>
</ui:UXML>
```

**Changes from existing:**
- `toleranceRing` moved to top level (above bottomRow)
- New `bottomRow` VisualElement wrapping two buttons horizontally
- New `confirmButton` with text "Confirm" and class `confirm-button`
- Existing `stopButton` kept with text "Stop"

---

### Task 2: Add USS styles for bottom-row and confirm button

**Files:**
- Modify: `Assets/UI/EyeTestUSS.uss`

Append these new rule blocks after the existing `.stop-button` rules:

```css
.bottom-row {
    flex-direction: row;
    align-items: center;
    justify-content: center;
    margin-top: 20px;
}

.confirm-button {
    margin-right: 10px;
    height: 40px;
    width: 100px;

    background-color: #4CAF50;
    border-width: 2px;
    border-color: white;
    border-radius: 5px;

    -unity-text-align: middle-center;
    color: white;
}
```

---

### Task 3: Wire confirm button in EyeTestUIOverlay.cs

**Files:**
- Modify: `Assets/Scripts/Runtime/Stations/SnellenTest/EyeTestUIOverlay.cs`

**Step 3a: Add confirmButton field**

Add this field after `_stopButton`:

```csharp
private Button _confirmButton;
```

**Step 3b: Wire confirmButton in Awake()**

After the `OnStopButtonClicked` registration block (around line 65), add:

```csharp
            _confirmButton = _root.Q<Button>("confirmButton");
            if (_confirmButton != null)
            {
                _confirmButton.clicked += OnConfirmButtonClicked;
            }
```

**Step 3c: Add OnConfirmButtonClicked handler**

Add this method to EyeTestUIOverlay, replacing the existing `OnStopButtonClicked` logic and adding a new cancel handler. Replace the entire current `OnStopButtonClicked` method with both methods:

```csharp
        // Confirm button: accept current dial value and complete the test
        private void OnConfirmButtonClicked()
        {
            var active = EyeTestSession.Active;
            if (active == null) return;

            var dial = FindAnyObjectByType<PhoropterDial>();
            if (dial == null || dial.gameObject.GetComponent<DiopterHandler>() == null)
            {
                Debug.LogWarning("[EyeTestUIOverlay] No DiopterHandler found to read value from.", this);
                return;
            }

            var currentDiopter = dial.gameObject.GetComponent<DiopterHandler>().CurrentDiopter;
            var ticket = active.Complete(currentDiopter);
            active.End();

            HidePanel();
        }

        // Cancel button: abandon test without saving any value
        private void OnCancelButtonClicked()
        {
            if (EyeTestSession.Active != null)
            {
                EyeTestSession.Active.Cancel();
                HidePanel();
            }
        }
```

**Step 3d: Remove the old single-row layout code from Awake()**

The current `OnStopButtonClicked` method also handles Cancel logic. That logic is now in `OnCancelButtonClicked`. Remove the entire old `OnStopButtonClicked` method (lines ~148-160). It should no longer exist.

---

### Task 4: Add EyeTestSession.Cancel() method

**Files:**
- Modify: `Assets/Scripts/Runtime/Stations/SnellenTest/EyeTestSession.cs`

Add this method after the existing `End()` method (after line 142):

```csharp
        /// <summary>
        /// Cancels the eye test without saving any value. No ticket generated.
        /// Cleans up session state and returns player to normal input.
        /// </summary>
        public void Cancel()
        {
            _isActive = false;
            _config.onSwitchToPlayerInputMap.Raise();

            _dialParent.SetPositionAndRotation(_dialOriginalPosition, _dialOriginalRotation);

            if (Active == this) Active = null;
            Destroy(gameObject);
        }
```

**Note:** `Cancel()` does NOT call `OnTicketGenerated`. It mirrors `End()` but skips ticket generation.

---

### Task 5: Disable auto-complete on drag release in PhoropterDial

**Files:**
- Modify: `Assets/Scripts/Runtime/Stations/SnellenTest/PhoropterDial.cs`

Replace the current `HandleDragEnded()` method to remove the auto-complete call. Change it from:

```csharp
        private void HandleDragEnded()
        {
            CompleteDrag();
        }
```

To:

```csharp
        private void HandleDragEnded()
        {
            // Why no auto-complete: user must explicitly confirm or cancel the dial value.
            // The session stays alive until the user presses Confirm or Stop.
            Debug.Log("[PhoropterDial] Drag ended — waiting for explicit confirm/cancel.");
        }
```

Also remove the `CompleteDrag()` method entirely since it's no longer needed:

Delete these lines (65-83):
```csharp
        private void CompleteDrag()
        {
            // Why null guard: session could be destroyed externally mid-drag.
            var active = EyeTestSession.Active;
            if (active == null) return;

            // Why read from handler: _diopterHandler owns the accumulated state after drag ends,
            // PhoropterDial no longer tracks a local _currentDiopter field.
            var ticket = active.Complete(_diopterHandler.CurrentDiopter);
            active.End();

            //TODO: may be not necessary since we change input map when eyeTestSession Start
            var fps = FindAnyObjectByType<CPlayerController>();
            if (fps != null) fps.SetInputEnabled(true);

            OnDialReleased?.Invoke(ticket);

            Debug.Log($"[PhoropterDial] Eye test complete: Myopia={ticket.MyopiaValue:F1}, Perfect={ticket.PerfectFit}");
        }
```

---

### Task 6: Clean up diagnostic logging (remove debug logs)

**Files:**
- Modify: `Assets/Scripts/Runtime/Stations/SnellenTest/DiopterHandler.cs` — remove the debug logs added in Step 1 task
- Modify: `Assets/Scripts/Runtime/Stations/SnellenTest/EyeTestSession.cs` — remove debug log from UpdateCurrentValue
- Modify: `Assets/Scripts/Runtime/Stations/SnellenTest/PhoropterDial.cs` — remove debug log from OnDiopterUpdated
- Modify: `Assets/Scripts/Runtime/Framework/Drag/DragManager.cs` — remove debug logs added in drag diagnostics task

For each file, revert the `Debug.Log` lines to the original clean version. For DiopterHandler.cs specifically, revert `OnDragStart` and `OnDrag` to their original forms (without the logging). For EyeTestSession.cs, revert `UpdateCurrentValue`. For PhoropterDial.cs, revert `OnDiopterUpdated`. For DragManager.cs, remove the added logs from `HandleDragStart` and `StartDrag`.

---

## Verification

1. Start Unity scene → sit in exam chair → start eye test
2. UI panel appears with: lensValue label (top), toleranceRing (middle), [Confirm] [Stop] (bottom)
3. Drag horizontally → ring color updates live, value label updates live
4. Release drag → panel STAYS visible, value holds at last dragged position (no auto-complete)
5. Press Confirm → test completes with current diopter value, ticket generated, session destroyed, panel hidden
6. Press Stop → test abandoned, no ticket, session destroyed, panel hidden

## Files Summary

| File | Change type |
|---|---|
| `Assets/UI/EyeTestUXML.uxml` | Modify: add bottom-row with two buttons |
| `Assets/UI/EyeTestUSS.uss` | Modify: add .bottom-row and .confirm-button styles |
| `EyeTestUIOverlay.cs` | Modify: wire confirmButton, add two click handlers, remove old OnStopButtonClicked |
| `EyeTestSession.cs` | Modify: add Cancel() method |
| `PhoropterDial.cs` | Modify: disable auto-complete, remove CompleteDrag() |
