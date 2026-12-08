# Ticket: Arch-026 Laptop Hub UI Toolkit Test Scene

- **Type:** `wayfinder:task`
- **Status:** Done
- **Assignee:** Completed

> **Note:** Verified in Play mode (`TestScene_LaptopHub.unity`, 34/34 live checks via `AgentScripts/tests/run_laptop_hub_live.cs`). Created `Assets/UI/UXML/Laptop/LaptopHub.uxml` matching all UI Toolkit element IDs queried by `LaptopHubViewAdapter` and the 5 `TabViewAdapter`s, added `[Tab]` / `[Esc]` toggle support (`IsVisible` + `Update()`) to `LaptopHubViewAdapter.cs`, and built `Assets/Scenes/TestScenes/TestScene_LaptopHub.unity` via `AgentScripts/setup/setup_laptop_hub_scene.cs`. Verified open/close visibility, header cash/reputation labels, all 5 tab switches, Pricing Matrix price update (`$99,00`), Stock & Supplies order submission & wallet deduction, Financial Reports P&L + transaction log, Rival Sabotage (`Spray Paint Facade` reducing vitality `100% -> 90%`), and Shop Upgrades (`upgrade_cutter_carbide` purchase & installation).
- **Prerequisites:** Arch-018, D-Arch-005, D-Arch-006, D-Arch-008, D-Arch-010
- **Scene Target:** `Assets/Scenes/TestScenes/TestScene_LaptopHub.unity`

## Question

How can we configure and verify the 5-tab Office Laptop Management Hub (Pricing Matrix markup, Stock Restock orders, Financial Statements, Rival Sabotage Intel, and Shop Upgrades) using UI Toolkit in an isolated test scene?

## Detailed Action Checklist

### 1. Scene Setup: TestScene_LaptopHub.unity
- [ ] Save new scene as `Assets/Scenes/TestScenes/TestScene_LaptopHub.unity`.
- [ ] Setup office desk with laptop 3D model.
- [ ] Place Main Camera focused on laptop screen.
- [ ] Add `[CompositionRoot]` with `GameCompositionRoot` and `AudioCueDatabase.asset`.

### 2. UI Document & View Adapter Setup
- [ ] Create GameObject `[UI_LaptopHub]`.
- [ ] Add component `UIDocument`:
  - Panel Settings: Project default `PanelSettings`.
  - Source Asset: Drag `Assets/UI/UXML/Shop/ShopUXML.uxml` (or LaptopHub container).
- [ ] Add component `OpticalShop.Adapters.UI.LaptopHubViewAdapter`.
- [ ] Add child Tab View Adapters:
  - Add `OpticalShop.Adapters.UI.Tabs.PriceMatrixTabViewAdapter`.
  - Add `OpticalShop.Adapters.UI.Tabs.StockSuppliesTabViewAdapter`.
  - Add `OpticalShop.Adapters.UI.Tabs.FinancialReportsTabViewAdapter`.
  - Add `OpticalShop.Adapters.UI.Tabs.RivalIntelTabViewAdapter`.
  - Add `OpticalShop.Adapters.UI.Tabs.ShopUpgradesTabViewAdapter`.
- [ ] Wire tab adapters into `LaptopHubViewAdapter` Inspector fields.

### 3. Interactive Test Procedures
- [ ] **Tab 1: Pricing Matrix**
  - Select Acetate Round frame. Adjust markup slider from 2.0x to 3.2x.
  - Verify projected margin updates and customer resistance indicator shifts from "Safe" to "Caution".
- [ ] **Tab 2: Restock & Supplies**
  - Select 5x CR-39 Lens Blanks and 2x Tool Bits.
  - Select Delivery Tier: Express ($50 fee).
  - Click "Place Order":
    - Verify wallet deducted.
    - Verify delivery scheduled for next Morning phase.
- [ ] **Tab 3: Financial Reports**
  - Inspect Daily P&L breakdown: Sales Revenue, COGS, Daily Rent ($50), Net Profit.
  - Verify numbers match repository state.
- [ ] **Tab 4: Rival Sabotage Intel (GDD Section 12 & Decision D12)**
  - View Rival Shop Vitality bar (starts at 100%).
  - Click "Bribe Health Inspector ($300)":
    - Wallet balance reduced by $300.
    - Rival Vitality drops to 85%.
    - Result toast displayed: "Sanitary inspector issued fine to rival shop!"
- [ ] **Tab 5: Shop Upgrades**
  - Click purchase for "Diamond Cutter Spindle ($250)".
  - Verify perk unlocked in `UnlockMatrix`; button changes to "Owned".

### 4. Verification Criteria
- [ ] Tab switching is snappy with zero styling glitches.
- [ ] Presenter updates all visual labels from domain state in real-time.
- [ ] Button clicks invoke application use cases without direct database coupling.
- [ ] Pressing `[Tab]` or `[Esc]` toggles hub visibility cleanly.
