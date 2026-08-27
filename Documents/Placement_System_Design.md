# 📦 Item Placement & Receptacle Framework — System Architecture & Design

**Version:** 1.0  
**Status:** Approved for Implementation  
**Namespace:** `Blocks.Gameplay.Stations.Placement`  

---

## 1. Overview & Purpose

The **Item Placement & Receptacle Framework** is a modular, component-based subsystem designed to standardize how physical and virtual items are placed, contained, previewed, and removed across all stations in *Optical Shop Simulator*.

### Why This Framework Exists
Previously, [`ShelfInteractable.cs`](file:///d:/OpticalShop_Simulator/OpticalShopSimulator/Assets/Scripts/Runtime/Stations/Shelves/ShelfInteractable.cs) and [`BowlComponent.cs`](file:///d:/OpticalShop_Simulator/OpticalShopSimulator/Assets/Scripts/Runtime/Stations/CustomerDesk/BowlComponent.cs) implemented separate, bespoke logic for:
* Detecting held items in [`PickupAddon`](file:///d:/OpticalShop_Simulator/OpticalShopSimulator/Assets/Scripts/Runtime/Framework/Addons/PickupAddon.cs).
* Transferring items (`TransferItem()`) and reparenting transforms.
* Setting physics parameters (`isKinematic`, resetting velocities, managing colliders).
* Checking item IDs via [`ItemDataProxy`](file:///d:/OpticalShop_Simulator/OpticalShopSimulator/Assets/Scripts/Runtime/Stations/CustomerDesk/ItemDataProxy.cs).
* Polling and clearing slots when the player picks up an item from a display.

This framework consolidates those shared responsibilities into clean, single-responsibility components, enabling future stations (such as the Lens Cutter Machine and Repair Workbench) to implement placement mechanics with minimal boilerplate.

---

## 2. Core Architecture

```mermaid
classDiagram
    class ItemSlot {
        +int SlotIndex
        +Transform SlotAnchor
        +GameObject PlacedObject
        +string ItemId
        +bool IsOccupied
        +void SetItem(GameObject item, string id)
        +void Clear()
    }

    class ItemReceptacle {
        +string ReceptacleId
        +IReadOnlyList~ItemSlot~ Slots
        +int OccupiedCount
        +bool IsFull
        +void SetFilter(IPlacementFilter filter)
        +bool TryPlaceItem(GameObject itemObj, int targetSlotIndex)
        +GameObject RemoveItem(int slotIndex)
        +event OnItemPlaced
        +event OnItemRemoved
    }

    class IPlacementFilter {
        <<interface>>
        +bool CanAcceptItem(string itemId, int slotIndex, out string rejectionReason)
    }

    class RaycastSlotTargeter {
        +GameObject PreviewPrefab
        +Collider SurfaceCollider
        +void UpdatePreview(Vector3 hitPoint)
        +void Interact(GameObject interactor)
    }

    class AreaDropTargeter {
        +float DetectionRadius
        +Transform AreaCenter
        +void CheckForDroppedItems()
    }

    class DeliveryBoxUnboxProvider {
        +bool TryUnboxSelectedItem(PickupAddon pickup, int targetSlotIndex)
    }

    ItemReceptacle o-- ItemSlot : manages
    ItemReceptacle --> IPlacementFilter : validates with
    RaycastSlotTargeter --> ItemReceptacle : targets
    AreaDropTargeter --> ItemReceptacle : targets
    DeliveryBoxUnboxProvider --> ItemReceptacle : supplies
```

---

## 3. Component Breakdown & Design Rationale

### A. `ItemSlot` & `IPlacementFilter` (`PlacementData.cs`)
* **`ItemSlot`**: Represents a physical or logical container slot. Tracks the occupying GameObject, item ID, and target anchor transform.
* **`IPlacementFilter`**: Strategy interface that validates whether an incoming item can be placed in a given slot.
  * **`OpenPlacementFilter`**: Accepts any valid object containing an [`ItemDataProxy`](file:///d:/OpticalShop_Simulator/OpticalShopSimulator/Assets/Scripts/Runtime/Stations/CustomerDesk/ItemDataProxy.cs).
  * **`CategoryPlacementFilter`**: Serialized on retail displays to restrict slots to specific categories (e.g. `Frames` vs `Accessories`).
  * **`CustomerRequestFilter`**: Dynamically checks incoming items against an active customer order at the customer desk.
  * **`RecipePlacementFilter`**: For machine stations (e.g., Lens Cutter requiring Ticket + Lens + Frame).

### B. `ItemReceptacle.cs` (The Coordinator)
The central manager component attached to shelves, displays, bowls, and workbenches.
* **Responsibilities:**
  * Initializing slots from fixed `Transform[]` arrays OR dynamically generating radial layout anchors for drop bowls.
  * Managing item parenting, kinematic state (`rb.isKinematic = true`), and zeroing residual velocities to prevent physics glitches.
  * Continuous automatic detection of unparented items (when a player picks up an item with [`PickupAddon`](file:///d:/OpticalShop_Simulator/OpticalShopSimulator/Assets/Scripts/Runtime/Framework/Addons/PickupAddon.cs)) to free occupied slots cleanly.
  * Exposing `OnItemPlaced` and `OnItemRemoved` events for audio, particle, and gameplay station listeners.
  * Providing direct mapping to the GDD save schema (`inventory_shelved`: `display_id`, `slot_index`, `item_id`).

### C. `RaycastSlotTargeter.cs` (Precise Crosshair Targeting)
Implements [`IInteractable`](file:///d:/OpticalShop_Simulator/OpticalShopSimulator/Assets/Scripts/Runtime/Framework/Interactions/IInteractable.cs) for precision aiming on shelves and machine sockets.
* Casts camera ray to detect the nearest vacant slot.
* Activates and moves a holographic ghost preview GameObject to the targeted slot.
* On interaction (`[E]`), transfers the held item or triggers unboxing into the targeted slot.

### D. `AreaDropTargeter.cs` (Spatial Volume / Drop Trigger)
Implements non-allocating sphere checks (`Physics.OverlapSphereNonAlloc`) and direct `[E]` drop interactions.
* Catches items thrown or dropped freely by the player into the receptacle volume.
* Automatically assigns the item to the next available slot or radial position.
* Passes items through the active `IPlacementFilter` and triggers wrong-item feedback events when rejected.

### E. `DeliveryBoxUnboxProvider.cs` (Virtual Retail Unboxing)
An optional addon attached to retail shelves and display cases.
* Inspects [`BoxInterfaceController.Instance.SelectedItemId`](file:///d:/OpticalShop_Simulator/OpticalShopSimulator/Assets/Scripts/Runtime/UI/BoxInterface/BoxInterfaceController.cs).
* Consumes stock from [`InventoryManager`](file:///d:/OpticalShop_Simulator/OpticalShopSimulator/Assets/Scripts/Runtime/Inventory/InventoryManager.cs) and instantiates the catalog preview prefab directly into the target slot.

---

## 4. Integration with Existing Components

| Existing Component | Refactored Role |
| :--- | :--- |
| [`ShelfInteractable.cs`](file:///d:/OpticalShop_Simulator/OpticalShopSimulator/Assets/Scripts/Runtime/Stations/Shelves/ShelfInteractable.cs) | Composes `ItemReceptacle` + `RaycastSlotTargeter` + `DeliveryBoxUnboxProvider`. Custom update loops and physics code are removed. |
| [`BowlComponent.cs`](file:///d:/OpticalShop_Simulator/OpticalShopSimulator/Assets/Scripts/Runtime/Stations/CustomerDesk/BowlComponent.cs) | Composes `ItemReceptacle` + `AreaDropTargeter` + `CustomerRequestFilter`. Focuses strictly on customer desk transaction flow and check-ins. |
| [`CustomerDeskStation.cs`](file:///d:/OpticalShop_Simulator/OpticalShopSimulator/Assets/Scripts/Runtime/Stations/CustomerDesk/CustomerDeskStation.cs) | Unchanged API; continues routing interactions through `BowlComponent`. |
| Machine Workbenches (Future) | Attach `ItemReceptacle` + `RaycastSlotTargeter` + `RecipePlacementFilter`. |

---

## 5. Non-Functional Specifications

* **Zero GC Allocations:** All continuous spatial queries utilize `Physics.OverlapSphereNonAlloc` with preallocated buffer arrays.
* **Physics Stability:** Items placed in receptacles are set to `isKinematic = true` with zeroed angular and linear velocities, preventing clipping and physics engine jitter.
* **Save/Load Compatibility:** Follows the GDD Section 12 JSON specification:
  ```json
  "inventory_shelved": [
    { "display_id": "shelf_unit_01", "slot_index": 0, "item_id": "frame_plastic" },
    { "display_id": "shelf_unit_01", "slot_index": 1, "item_id": "frame_metal" }
  ]
  ```

---

## 6. Complete Decision Log

| ID | Decision Item | Selected Architecture | Rejected Alternatives | Design Rationale |
| :--- | :--- | :--- | :--- | :--- |
| **D8** | Receptacle Architecture | Composite Strategy (Approach 1) | Monolithic base class, per-slot interactables | Decouples target selection, validation, and physical slot tracking for all present and future stations. |
| **D9** | Slot & Filter Interface | `ItemSlot` state object + `IPlacementFilter` | Hardcoded string comparisons in each station | Allows pluggable business rules (customer orders, machine recipes, retail categories). |
| **D10** | Physics & Lifecycle Centralization | `ItemReceptacle` controls kinematic toggles, unparent detection, and event dispatching | Each station writes its own rigidbody/collider code | Eliminates physics glitches (flying objects, disabled colliders) across all placement surfaces. |
| **D11** | Decoupled Input Strategies | `RaycastSlotTargeter` for precise aiming & `AreaDropTargeter` for volume triggers | Combining both into one monster script | Keeps each script under 150 lines, easy to debug, and allows any station to choose one or both input modes. |
| **D12** | Refactoring Strategy | Thin wrapper / composition for `BowlComponent` & `ShelfInteractable` | Complete rewrite breaking existing inspector links | Preserves existing inspector wiring and station integrations while removing code duplication. |
