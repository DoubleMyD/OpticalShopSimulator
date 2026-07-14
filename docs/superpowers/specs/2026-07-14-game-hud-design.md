# Game HUD Design

## Overview
UI Toolkit-based HUD with MVP pattern. Three UI zones: reputation bar (top-left), money display (top-right), cursor pointer + prompt (center-bottom).

## Architecture
- **Model:** Data classes (`RepData`, `MoneyData`) carrying economy values
- **View:** `GameHUDView` — binds uXML elements to reactive properties, updates visuals
- **Presenter:** `GameHUDPresenter` — subscribes to GameEvents, drives View updates

## Files
| File | Purpose |
|------|---------|
| `Assets/UI/GameHUD.uxml` | Layout (rep left, money right, cursor center) |
| `Assets/UI/GameHUD.uss` | Styles matching existing USS patterns |
| `Assets/Scripts/Runtime/UI/HUD/RepData.cs` | Model data class for reputation |
| `Assets/Scripts/Runtime/UI/HUD/GameHUDView.cs` | UI element bindings + reactive setters |
| `Assets/Scripts/Runtime/UI/HUD/GameHUDPresenter.cs` | MVP glue: subscribes to economy events, updates View |

## Events Used
- `IntPairEvent`: rep level (value1) + current XP (value2)
- `FloatEvent`: wallet/money value
- `StringEvent`: cursor interaction prompt text
