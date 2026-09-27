# Customer Desk Station System Design

> **Date:** 2026-08-08
> **Status:** Approved

**Goal:** Enable customers to queue at a new CustomerDeskStation prefab, display their request on hover via DeskRequestDisplay, submit FrameSale/AccessoryPurchase items via BowlComponent drop zone, and dispatch EyeExam/RepairJob requests via NPCDispatchHandler.

**Architecture:** Four new components + one prefab. Single customer flow — bowl is busy when a request is active, clears automatically on purchase completion or NPC departure. Queue handled by existing FSM QueueState.

---

## Components Overview

```
CustomerDeskStation (new prefab)
    ├── BowlComponent (drop zone, tracks items, auto-completes)
    └── DeskRequestDisplay (hover panel showing request + bowl status)

CustomerBillboardRoot (existing, extend via new component)
    └── RequestInfoPanel (shows request data on NPC billboard)

NPCDispatchHandler (on NPC or DeskStation)
    └→ dispatches to ExamChairStation / RepairBenchStation for EyeExam/RepairJob
```

## Data Flow

```
1. Customer spawned with CustomerRequest (already done in d11dcca)
2. Customer navigates to CustomerDeskStation via StationRegistry assignment
3. BowlComponent busy? → QueueState (existing FSM)
4. Bowl free? → Set ActiveRequest, NPC enters WaitAtStationState at desk

Player hover path:
5. InteractionAddon detects focus on Bowl/DeskStation
6. DeskRequestDisplay reads ActiveRequest from BowlComponent
7. Shows: request type icon, items needed with bowl status (✓/✗), patience bar

Player action path A - FrameSale / AccessoryPurchase:
8. Player drops item near Bowl → Bowl detects held item → TryRegisterItem(itemId)
9. All required items collected → BowlComponent fires CompletePurchase event
10. DeskRequestHandler processes payment via EconomyManager + consumes InventoryManager stock
11. CompleteInteraction(true) → FSM transitions to QueueState → ExitSatisfiedState

Player action path B - EyeExam / RepairJob:
12. Player clicks DeskStation (OnFocusEnter triggers DeskRequestDisplay with dispatch buttons)
13. Player clicks dispatch button → NPCDispatchHandler updates AssignedStation + transitions FSM
```

---

## BowlComponent

**File:** `Runtime/Stations/CustomerDesk/BowlComponent.cs`
**Purpose:** Drop zone that accepts items from player's held object, tracks them against the active CustomerRequest, fires auto-completion event when all needed items are present.

### Key fields and methods

```csharp
namespace Blocks.Gameplay.Stations.CustomerDesk
{
    public class BowlComponent : MonoBehaviour, IInteractable
    {
        // Exposed to DeskRequestHandler via [SerializeField]
        public CustomerRequest ActiveRequest { get; private set; }
        
        // Track collected items for the active request
        private readonly HashSet<string> m_collectedItemIds = new();
        
        // Events
        public event System.Action<string> BowlItemAdded;       // itemId added
        public event System.Action CompletePurchase;            // all items present
        
        // IInteractable
        public bool CanBeFocused(GameObject interactor) { ... }
        public bool CanInteract(GameObject interactor) => ActiveRequest != null;
        public void Interact(GameObject interactor) { /* hand-off to DropHandler */ }
        
        // Accept item from player's held object
        public bool TryRegisterItem(string itemId);
        
        // Check if all required items collected → fires CompletePurchase
        private bool CheckCompletion();
        
        // Clear active request (called when NPC leaves or new customer arrives)
        public void ClearRequest();
    }
}
```

### Item detection logic

When the player is holding an item via PickupAddon and drops it near the BowlComponent:

1. PickupAddon fires `OnObjectDropped(Vector3 dropPosition, IPickableItem item)` event (or we check proximity in BowlComponent's Update)
2. BowlComponent checks: is drop position within bowl trigger zone? If yes → get item's itemId
3. Compare itemId against ActiveRequest required items
4. If match found → add to m_collectedItemIds, fire BowlItemAdded
5. If all required items present → fire CompletePurchase

Implementation: BowlComponent has a BoxCollider (isTrigger=true) around the bowl area. When an item enters this zone while the player is holding it and then dropped, OnCollisionEnter or OnTriggerEnter fires with the held object's collider. Alternatively, use PickupAddon's OnObjectDropped event + Vector3.Distance dropPosition → bowl center < bowlRadius.

### Item matching logic for each request type

```csharp
public bool TryRegisterItem(string itemId)
{
    if (ActiveRequest == null) return false;
    
    // For FrameSale: need both frameId and lensId
    if (ActiveRequest.Type == RequestType.FrameSale)
    {
        bool isFrame = itemId == ActiveRequest.FrameItemId && !m_collectedItemIds.Contains(ActiveRequest.FrameItemId);
        bool isLens = itemId == ActiveRequest.LensItemId && !m_collectedItemIds.Contains(ActiveRequest.LensItemId);
        
        if (!isFrame && !isLens) return false; // not a needed item
        
        string matchedId = isFrame ? ActiveRequest.FrameItemId : ActiveRequest.LensItemId;
        m_collectedItemIds.Add(matchedId);
        BowlItemAdded?.Invoke(matchedId);
    }
    else if (ActiveRequest.Type == RequestType.AccessoryPurchase)
    {
        if (itemId != ActiveRequest.AccessoryItemId || m_collectedItemIds.Contains(itemId))
            return false;
        m_collectedItemIds.Add(itemId);
        BowlItemAdded?.Invoke(itemId);
    }
    
    CheckCompletion();
    return true;
}

private void CheckCompletion()
{
    if (ActiveRequest.Type == RequestType.FrameSale)
    {
        bool complete = m_collectedItemIds.Contains(ActiveRequest.FrameItemId) 
                     && m_collectedItemIds.Contains(ActiveRequest.LensItemId);
        if (complete) CompletePurchase?.Invoke();
    }
    else if (ActiveRequest.Type == RequestType.AccessoryPurchase)
    {
        if (m_collectedItemIds.Contains(ActiveRequest.AccessoryItemId))
            CompletePurchase?.Invoke();
    }
}

public void ClearRequest()
{
    ActiveRequest = null;
    m_collectedItemIds.Clear();
}
```

### Trigger zone

BoxCollider with `isTrigger = true`, size approximately `(1.0f, 0.1f, 0.6f)`, positioned at the bowl's physical location on the desk surface. Y position slightly below desk top to allow items to "enter" from above.

---

## DeskRequestDisplay

**File:** `Runtime/Stations/CustomerDesk/DeskRequestDisplay.cs`
**Purpose:** World-space UI panel that appears when player hovers (focuses) the CustomerDeskStation. Reads data from BowlComponent's ActiveRequest and displays items needed + collection status.

### Key fields and methods

```csharp
namespace Blocks.Gameplay.Stations.CustomerDesk
{
    [RequireComponent(typeof(CustomerDeskStation))]
    public class DeskRequestDisplay : MonoBehaviour
    {
        [SerializeField] GameObject panelPrefab;          // UIDocument prefab for the hover panel
        CustomerDeskStation m_desk;
        VisualElement m_root;
        bool m_isVisible = false;
        
        void Start()
        {
            m_desk = GetComponent<CustomerDeskStation>();
            InteractionAddon.OnFocusEnter += OnFocusEnter;
            InteractionAddon.OnFocusExit += OnFocusExit;
        }
        
        void OnDestroy()
        {
            InteractionAddon.OnFocusEnter -= OnFocusEnter;
            InteractionAddon.OnFocusExit -= OnFocusExit;
        }
        
        void OnFocusEnter(string promptText)
        {
            // Only show if bowl has active request (there is a customer being served)
            if (m_desk.BowlComponent?.ActiveRequest == null) return;
            
            ShowPanel(m_desk.BowlComponent.ActiveRequest, m_desk.BowlComponent);
        }
        
        void OnFocusExit() => HidePanel();
        
        void ShowPanel(CustomerRequest request, BowlComponent bowl)
        {
            // Instantiate panel prefab at desk position
            // Populate: request type icon, items list with ✓/✗ status per item
            if (request.Type == RequestType.FrameSale)
            {
                AddRow($"{request.FrameItemId} → {(bowl.m_collectedItemIds.Contains(request.FrameItemId) ? "✓" : "✗")}");
                AddRow($"{request.LensItemId}   → {(bowl.m_collectedItemIds.Contains(request.LensItemId) ? "✓" : "✗")}");
            }
            else if (request.Type == RequestType.AccessoryPurchase)
            {
                AddRow($"{request.AccessoryItemId} → {(bowl.m_collectedItemIds.Contains(request.AccessoryItemId) ? "✓" : "✗")}");
            }
            else if (request.Type == RequestType.EyeExam)
            {
                AddRow($"Eye Exam → Target: {-request.TargetPrescriptionValue:F1}D");
                // Add dispatch button: "Go to Exam Chair"
            }
            else if (request.Type == RequestType.RepairJob)
            {
                AddRow("Repair Job");
                // Add dispatch button: "Go to Repair Bench"
            }
            
            m_isVisible = true;
        }
        
        void HidePanel() => /* destroy/hide panel GameObject */;
    }
}
```

### UI Panel structure (data only, user handles rendering)

| Field | Value |
|-------|-------|
| Request type label | "Frame + Lenses" / "Accessory" / "Eye Exam" / "Repair Job" |
| Required items | Item name + status per item (✓ collected / ✗ not yet) |
| Bowl count | N/M where N = items collected, M = total needed |
| Dispatch buttons | Only for EyeExam ("Go to Exam Chair") and RepairJob ("Go to Repair Bench") |

---

## NPCDispatchHandler

**File:** `Runtime/Customers/NPCDispatchHandler.cs`
**Purpose:** When the player clicks a dispatch button (EyeExam → ExamChairStation, RepairJob → RepairBenchStation), this component updates the NPC's FSM with the new assigned station and transitions it to navigate there.

### Key fields and methods

```csharp
namespace Blocks.Gameplay.Customers
{
    public class NPCDispatchHandler : MonoBehaviour
    {
        CustomerStateMachine m_fsm;
        
        void Awake() => m_fsm = GetComponent<CustomerStateMachine>();
        
        // Called by DeskRequestDisplay dispatch button click
        public void DispatchToExamChair()
        {
            var examChair = StationRegistry.Instance?.FindClosestValidStation<GameObject>(transform.position, 50f)
                            as ExamChairStation;
            if (examChair == null) return;
            
            m_fsm.AssignedStation = examChair;
            examChair.TryReserve();
            m_fsm.TransitionTo<NavigateToStationState>();
        }
        
        public void DispatchToRepairBench()
        {
            // Same pattern — find nearest RepairBenchStation via StationRegistry
        }
    }
}
```

---

## RequestInfoPanel (NPC Billboard Extension)

**File:** `UI/Scripts/Billboard/RequestInfoPanel.cs`
**Purpose:** Extends CustomerBillboardRoot. Shows request data directly on the NPC's billboard panel (above NPC head). Works alongside existing PatienceBarController.

### Key fields and methods

```csharp
namespace Blocks.Gameplay.Customers.UI
{
    [RequireComponent(typeof(CustomerBillboardRoot))]
    public class RequestInfoPanel : MonoBehaviour
    {
        CustomerStateMachine m_fsm;
        VisualElement m_root;
        
        void Start()
        {
            var billboard = GetComponent<CustomerBillboardRoot>();
            billboard.Initialize();
            m_root = billboard.RootElement;
            
            // Subscribe to FSM update — refresh panel whenever request changes
            m_fsm = GetComponentInParent<CustomerStateMachine>();
        }
        
        public void UpdateDisplay()
        {
            if (m_fsm?.Request == null) return;
            var req = m_fsm.Request;
            
            // Update text elements in the root VisualElement
            switch (req.Type)
            {
                case RequestType.EyeExam:
                    SetLabel($"👁️ Eye Exam — Target: {-req.TargetPrescriptionValue:F1}D");
                    break;
                case RequestType.FrameSale:
                    SetLabel($"🕶️ Frame + Lens — Stock: {(req.HasAllStock ? "Yes" : "Check shelves")}");
                    break;
                case RequestType.RepairJob:
                    SetLabel("🔧 Repair Job");
                    break;
                case RequestType.AccessoryPurchase:
                    SetLabel($"🎒 Accessory — Stock: {(req.HasAllStock ? "Yes" : "Check shelves")}");
                    break;
            }
        }
    }
}
```

### Panel data per request type

| Request Type | Displayed Data |
|-------------|---------------|
| EyeExam | Service label, target prescription value ("Target: -2.5D") |
| FrameSale | Service label, frame name + lens name, HasAllStock indicator |
| AccessoryPurchase | Service label, accessory name, HasAllStock indicator |
| RepairJob | Service label, revenue hint ("+money") |

The player reads this from above the NPC's head. For detailed item status (✓/✗ per bowl item), they must hover the DeskStation instead — that shows the BowlComponent's collection progress.

---

## CustomerDeskStation Prefab

**File:** `Prefabs/CustomerDeskStation.prefab` (new prefab)
**Composition:**

```
CustomerDeskStation (GameObject)
├── BowlMesh (3D model mesh, BoxCollider [trigger])
│   └── BowlComponent (component)
├── DeskRequestDisplay (component on parent)
├── NPCDispatchHandler (optional, on parent or NPC)
└── QueueMarker (Transform for queue point placement)
```

### Queue handling (no new code needed)

Queue logic uses existing FSM infrastructure:

1. When a customer is assigned to CustomerDeskStation via StationRegistry.FindClosestValidStation<>()
2. Before calling `station.TryReserve()`, BowlComponent exposes a `IsBusy` property (`ActiveRequest != null`)
3. If busy: CustomerManager places the NPC at QueueMarker position instead of the desk — they stand/wait there
4. The next time DeskRequestDisplay updates and detects bowl freed, the waiting customer can move in

This is handled in `CustomerManager.SpawnCustomer()` when selecting a station — check if BowlComponent.IsBusy before assigning.

---

## Auto-Purchase Flow (FrameSale/AccessoryPurchase)

When BowlComponent fires `CompletePurchase`, the DeskRequestHandler (part of CustomerDeskStation) processes it:

```csharp
private void OnBowlCompletePurchase()
{
    var req = bowl.ActiveRequest;
    
    // Consume stock from InventoryManager
    if (req.Type == RequestType.FrameSale)
    {
        InventoryManager.Instance.TryStockShelf(req.FrameItemId);
        InventoryManager.Instance.TryStockShelf(req.LensItemId);
        
        float total = EconomyManager.Instance.GetSalePrice(req.FrameItemId) +
                      EconomyManager.Instance.GetSalePrice(req.LensItemId);
        EconomyManager.Instance.AddMoney(total, 
            EconomyManager.Instance.GetCatalogEntry(req.FrameItemId).category, req.FrameItemId);
    }
    else if (req.Type == RequestType.AccessoryPurchase)
    {
        InventoryManager.Instance.TryStockShelf(req.AccessoryItemId);
        
        float price = EconomyManager.Instance.GetSalePrice(req.AccessoryItemId);
        ItemCategory cat = EconomyManager.Instance.GetCatalogEntry(req.AccessoryItemId).category;
        EconomyManager.Instance.AddMoney(price, cat, req.AccessoryItemId);
    }
    
    // Clear bowl and notify NPC
    bowl.ClearRequest();
    CompleteInteraction(true);  // fires OnInteractionFinished → FSM transition
    
    // NPC will transition to QueueState → ExitSatisfiedState
}
```

---

## Edge Cases & Error Handling

| Scenario | Behavior |
|----------|----------|
| Player drops wrong item in bowl | Bowl ignores it (not in ActiveRequest required list) |
| NPC patience runs out before items collected | NPC leaves angry, items remain in bowl. When new customer arrives, ClearRequest() clears old items. |
| Bowl has active request but no customer yet | DeskRequestDisplay shows "Waiting for customer..." or nothing until customer arrives |
| Multiple items of same type dropped | m_collectedItemIds is a HashSet — prevents duplicates per-item-type (one frame + one lens) |
| StationRegistry has no ExamChairStation available | Dispatch fails silently, show "No station available" message |

---

## Files to Create / Modify

| File | Action | Purpose |
|------|--------|---------|
| `Runtime/Stations/CustomerDesk/BowlComponent.cs` | Create | Drop zone, tracks items, auto-completes purchase |
| `Runtime/Stations/CustomerDesk/DeskRequestDisplay.cs` | Create | Hover panel showing request + bowl status |
| `Runtime/Customers/NPCDispatchHandler.cs` | Create | NPC → station dispatch for EyeExam/RepairJob |
| `UI/Scripts/Billboard/RequestInfoPanel.cs` | Create | Extend CustomerBillboardRoot with request data |
| `Prefabs/CustomerDeskStation.prefab` | Create | New prefab: bowl + components |

No existing files need modification — all new components integrate via events and interfaces already in place. Queue logic uses existing FSM QueueState.

---

## Panel Data Summary (for user's UI implementation)

The player sees on hover:

```
┌─────────────────────────────┐
│ 🕶️ Frame + Lenses          │  ← Request type label
│ Metal/Aviator   ✗           │  ← Frame needed, not in bowl
│ Blue-Cut        ✓           │  ← Lens needed, collected
│ Bowl: 1/2 items             │  ← Progress indicator
└─────────────────────────────┘
```

Or for EyeExam dispatch:

```
┌─────────────────────────────┐
│ 👁️ Eye Exam               │
│ Target: -2.5D              │
│ [Go to Exam Chair]         │  ← Dispatch button
└─────────────────────────────┘
```

Data source for panels: `CustomerRequest` struct (from d11dcca) + `BowlComponent.ActiveRequest` + `m_collectedItemIds`.
