# Ticket: Arch-032 Master Scene UI Toolkit HUD & Laptop Hub Integration

- **Type:** `wayfinder:task`
- **Status:** Open
- **Assignee:** Unassigned
- **Prerequisites:** Arch-028, D-Arch-019, D-Arch-026
- **Scene Target:** `Assets/Scenes/OpticalShop.unity`

## Question

How do we replace or bind the legacy `GameHudUIDocument` and `LaptopShopUIDocument` in `OpticalShop.unity` with `FpsHudViewAdapter` (`GameHUD.uxml`) and `LaptopHubViewAdapter` (`LaptopHub.uxml`), and coordinate cursor/input locking and locale-safe numeric parsing?

## Scope & Findings from Arch-026
- `OpticalShop.unity` currently uses legacy `LaptopShopUIDocument` (`ShopUXML.uxml`) instead of `Assets/UI/UXML/Laptop/LaptopHub.uxml` + `LaptopHubViewAdapter`.
- `PriceMatrixTabViewAdapter` uses `decimal.TryParse(evt.newValue)` which is locale-sensitive (e.g. `"99.00"` parses as `9900` under `it-IT`); normalize with `CultureInfo.InvariantCulture` or accept both `.` and `,`.
- Opening/closing `LaptopHubViewAdapter` (`[Tab]` / `[Esc]` or interacting with `PcDesk`) must unlock/lock FPS cursor and pause player look/movement cleanly.
