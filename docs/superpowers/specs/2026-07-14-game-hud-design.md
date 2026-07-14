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

## Integration with Economy
EconomyManager exposes `OnWalletChanged(float)` and `OnRepChanged(RepData)` as public events.
GameHUDPresenter subscribes directly to these via `EconomyManager.Instance` — no intermediate ScriptableObject event assets needed for economy data.

Initial HUD population on presenter Awake() reads current economy state:
- `EconomyManager.Instance.GetCurrentRepData()` → RepData(level, currentXP, xpToNextLevel)
- `EconomyManager.Instance.WalletBalance` → float converted to MoneyData

## Event Summary
| Event Source | Payload | Consumer |
|-------------|---------|----------|
| EconomyManager.OnWalletChanged | `float` | GameHUDPresenter (wraps as MoneyData) |
| EconomyManager.OnRepChanged | `RepData` | GameHUDView.SetRepData() |
| InteractionAddon.onFocusEnter | `string` prompt | GameHUDPresenter.ShowCursorPrompt() |
| InteractionAddon.onFocusExit | none | GameHUDPresenter.HideCursorPrompt() |

## Files Used
- `StringEvent`: cursor interaction prompt (from existing framework,仍需Inspector wiring)
- `RepData(level, currentXP, xpToNextLevel)`: reputation DTO — progress bar computed as `currentXP / (currentXP + xpToNextLevel)`
- `MoneyData(amount)`: wallet DTO — formatted as "$X.XX"

## RepData Fields
- `level`: current reputation level
- `currentXP`: XP accumulated toward next level
- `xpToNextLevel`: XP needed to reach the next level (from ReputationManager.GetXPForNextLevel())
