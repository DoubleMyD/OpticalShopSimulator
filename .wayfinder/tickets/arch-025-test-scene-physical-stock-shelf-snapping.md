# Ticket: Arch-025 Physical Stock & Shelf Slot Grid Snapping Test Scene

- **Type:** `wayfinder:task`
- **Status:** Done
- **Assignee:** Completed

> **Note:** Verified in Play mode (`TestScene_PhysicalStock.unity`, 16/16 live checks via `PhysicalStockTestDriver` / `PhysicalStockLiveTests`). Verified Night → Morning delivery box spawn at `SidewalkDropZone` with physics `Rigidbody`, `PickupAddon` pickup + unbox flow into `DisplayShelf` `ItemReceptacle` (`Slot_1`–`Slot_4`), kinematic snapping of `FrameAcetateRound(Clone)`, `PhysicalStockAdapter.ShelfOccupiedCount` tracking (1 → 4), and 4-slot capacity rejection. Fixed `PhysicalStockAdapter` clone-name counting and per-slot occupancy dictionary, `PhysicalStockTestDriver` Night → Morning phase advancement, `PickableObject` scene lookup, and dynamic slot placement, and added `PickupAddon` to `Player` in `TestScene_PhysicalStock.unity`.
- **Prerequisites:** Arch-018, D-Arch-013
- **Scene Target:** `Assets/Scenes/TestScenes/TestScene_PhysicalStock.unity`

## Question

How can we configure and verify morning delivery box arrivals outside the shop, carrying and unboxing interactions, and magnetic shelf slot grid snapping in an isolated test scene?

## Detailed Action Checklist

### 1. Scene Setup: TestScene_PhysicalStock.unity
- [ ] Save new scene as `Assets/Scenes/TestScenes/TestScene_PhysicalStock.unity`.
- [ ] Setup Sidewalk drop zone, Shop entrance doorway, and Showroom floor.
- [ ] Place Player capsule with FirstPersonController at `(0, 1, 0)`.
- [ ] Add `[CompositionRoot]` with `GameCompositionRoot` and `AudioCueDatabase.asset`.

### 2. Shelf Setup with Snap Slots
- [ ] Instantiate `Assets/Prefabs/Shleves/(Prb)Desk1 Shelf.prefab` in showroom.
- [ ] Create 4 child GameObjects under the shelf: `Slot_1`, `Slot_2`, `Slot_3`, `Slot_4`.
  - Add `BoxCollider` to each slot (Size: `0.3, 0.2, 0.3`, IsTrigger: `true`).
  - Tag slots as `ShelfSlot`.

### 3. Physical Stock Adapter Setup
- [ ] Create GameObject `[PhysicalStockManager]`.
- [ ] Add component `OpticalShop.Adapters.Inventory.PhysicalStockAdapter`.
- [ ] In Inspector:
  - `_deliveryDropZone`: Drag Sidewalk drop transform outside shop.
  - `_deliveryBoxPrefab`: Drag `Assets/Prefabs/Inventory/CCardboard Box (Closed).prefab`.

### 4. Interactive Test Procedures
- [ ] **Step 1: Morning Delivery Arrival**
  - Press Key `[1]` to simulate day advancing to Morning phase.
  - Verify cardboard box spawns outside at `_deliveryDropZone` with physics Rigidbody.
- [ ] **Step 2: Carry & Unbox**
  - Player walks to box, presses `[E]` to pick up. Box attaches to player carry socket.
  - Player carries box inside shop, places on counter, and clicks to unbox.
  - Cardboard box opens, spawning frame item: `Assets/Prefabs/Inventory/CatalogItems/FrameAcetateRound.prefab`.
- [ ] **Step 3: Shelf Slot Hologram Preview & Magnetic Snapping**
  - Player picks up `FrameAcetateRound`.
  - Player carries frame toward `Slot_1` on shelf.
  - When within snap distance (0.5m), instantiate `Assets/Prefabs/Inventory/CSlotPreview.prefab` hologram at `Slot_1` transform.
  - Player releases item / presses `[E]`:
    - Frame snaps into position and rotation of `Slot_1`.
    - Physics Rigidbody set to `isKinematic = true`.
    - Audio: `DetentClick` or snap confirmation sound plays.
    - Slot is marked occupied; catalog registers frame as displayed on sales floor.

### 5. Verification Criteria
- [ ] Delivery boxes reliably spawn at outdoor drop zone on Morning phase.
- [ ] Pickup and unboxing flow operates without physics glitches or floating objects.
- [ ] Hologram preview accurately guides player placement.
- [ ] Snapped items become static and registered to physical store inventory.
