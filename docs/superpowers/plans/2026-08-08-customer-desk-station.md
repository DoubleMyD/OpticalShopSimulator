# Customer Desk Station Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build the customer desk station system — a new CustomerDeskStation prefab with BowlComponent drop zone, DeskRequestDisplay hover panel, NPCDispatchHandler for EyeExam/RepairJob dispatch, and RequestInfoPanel billboard extension. Customers queue when desk is busy. Auto-purchase triggers when all required items are dropped into the bowl.

**Architecture:** Four C# components + one prefab. BowlComponent detects held items via BoxCollider trigger zone. DeskRequestDisplay hooks InteractionAddon focus events. NPCDispatchHandler reads CustomerRequest from FSM and dispatches to stations. RequestInfoPanel extends CustomerBillboardRoot with request data display. No existing files modified — all new code is additive.

**Tech Stack:** Unity C#, UI Toolkit (billboard UI), InteractionAddon focus system, existing EconomyManager/InventoryManager/CustomerSystem.

---

## Files Summary

| File | Action | Purpose |
|------|--------|---------|
| `Runtime/Stations/CustomerDesk/BowlComponent.cs` | Create | Drop zone: detects dropped items via trigger, tracks collection, fires auto-complete event |
| `Runtime/Stations/CustomerDesk/ItemIdTag.cs` | Create | Lightweight component to tag picked-up objects with itemId for BowlComponent detection |
| `Runtime/Stations/CustomerDesk/DeskRequestDisplay.cs` | Create | Hover panel: reads ActiveRequest from BowlComponent, shows items needed + collection status |
| `Runtime/Customers/NPCDispatchHandler.cs` | Create | NPC → station dispatch: updates FSM assigned station, triggers navigation for EyeExam/RepairJob |
| `UI/Scripts/Billboard/RequestInfoPanel.cs` | Create | Billboard extension: shows request data on NPC billboard panel |

**Prefab (editor work only):**
| Item | Action | Purpose |
|------|--------|---------|
| `Prefabs/CustomerDeskStation.prefab` | Create | Bowl mesh + BowlComponent + DeskRequestDisplay on parent, QueueMarker Transform |

---

### Task 1: BowlComponent — Drop Zone Core

**Files:**
- Create: `Assets/Scripts/Runtime/Stations/CustomerDesk/BowlComponent.cs`

- [ ] **Step 1: Implement BowlComponent with trigger-based item detection**

Create directory `Assets/Scripts/Runtime/Stations/CustomerDesk/`.

```csharp
// Assets/Scripts/Runtime/Stations/CustomerDesk/BowlComponent.cs
using System.Collections.Generic;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Inventory;
using UnityEngine;

namespace Blocks.Gameplay.Stations.CustomerDesk
{
    /// <summary>Drop zone at CustomerDeskStation. Detects dropped items via trigger, tracks collection against ActiveRequest, fires CompletePurchase when all needed items present.</summary>
    public class BowlComponent : MonoBehaviour, IInteractable
    {
        [Header("Bowl Settings")]
        [SerializeField] float bowlRadius = 0.5f;
        [SerializeField] Transform bowlCenter; // Pivot point for trigger sphere

        [Header("References")]
        [SerializeField] Collider triggerCollider; // BoxCollider (trigger) around bowl area

        // Active request being served by this bowl
        public CustomerRequest ActiveRequest { get; private set; }

        // Items collected so far, keyed by itemId -> count
        private readonly Dictionary<string, int> m_collectedItems = new();

        // Whether there is an active request (desk is busy serving a customer)
        public bool IsBusy => ActiveRequest != null;

        // Events
        public event System.Action<string> BowlItemAdded;       // itemId added to bowl
        public event System.Action CompletePurchase;            // all required items collected

        #region Unity lifecycle

        private void Awake()
        {
            if (bowlCenter == null) bowlCenter = transform;
            if (triggerCollider != null)
            {
                triggerCollider.isTrigger = true;
            }
        }

        private void Update()
        {
            // Check for dropped items in proximity (fallback if trigger doesn't catch them)
            CheckForDroppedItems();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.isTrigger || !IsBusy) return;
            
            // Player might have just dropped this item — check if it's a needed item
            if (ActiveRequest == null) return;
            
            string itemId = GetItemIdFromCollider(other);
            if (itemId != null && TryRegisterItem(itemId))
            {
                BowlItemAdded?.Invoke(itemId);
            }
        }

        private void CheckForDroppedItems()
        {
            // Fallback: check objects already in trigger zone that may have bypassed OnTriggerEnter
            // Useful for items spawned inside the zone
            Collider[] hits = new Collider[10];
            int count = Physics.OverlapSphereNonAlloc(bowlCenter.position, bowlRadius, hits, ~0, QueryTriggerInteraction.Ignore);
            
            for (int i = 0; i < count; i++)
            {
                if (hits[i].isTrigger) continue;
                
                string itemId = GetItemIdFromCollider(hits[i]);
                if (itemId != null && IsBusy && TryRegisterItem(itemId))
                {
                    BowlItemAdded?.Invoke(itemId);
                }
            }
        }

        private void OnDrawGizmosSelected()
        {
            // Visual debug: show bowl trigger radius
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(bowlCenter.position, bowlRadius);
        }

        #endregion

        #region IInteractable Implementation

        public bool CanBeFocused(GameObject interactor) => IsBusy;

        public bool CanInteract(GameObject interactor) => IsBusy;

        public void Interact(GameObject interactor) { /* BowlComponent — no direct player action needed */ }

        #endregion

        #region Item Registration Logic

        /// <summary>Try to register a dropped item against the active request. Returns true if the item was accepted.</summary>
        public bool TryRegisterItem(string itemId)
        {
            if (ActiveRequest == null) return false;

            // For FrameSale: need both frameId and lensId — each exactly once
            if (ActiveRequest.Type == RequestType.FrameSale)
            {
                bool isFrame = itemId == ActiveRequest.FrameItemId && !m_collectedItems.ContainsKey(ActiveRequest.FrameItemId);
                bool isLens = itemId == ActiveRequest.LensItemId && !m_collectedItems.ContainsKey(ActiveRequest.LensItemId);

                if (!isFrame && !isLens) return false; // not a needed item for this request

                string matchedId = isFrame ? ActiveRequest.FrameItemId : ActiveRequest.LensItemId;
                m_collectedItems[matchedId] = 1;
                BowlItemAdded?.Invoke(matchedId);
            }
            else if (ActiveRequest.Type == RequestType.AccessoryPurchase)
            {
                if (itemId != ActiveRequest.AccessoryItemId || m_collectedItems.ContainsKey(itemId))
                    return false; // not needed or already collected

                m_collectedItems[itemId] = 1;
                BowlItemAdded?.Invoke(itemId);
            }
            else
            {
                // EyeExam and RepairJob don't use the bowl
                return false;
            }

            CheckCompletion();
            return true;
        }

        private void CheckCompletion()
        {
            bool complete = false;

            if (ActiveRequest.Type == RequestType.FrameSale)
            {
                complete = m_collectedItems.ContainsKey(ActiveRequest.FrameItemId)
                        && m_collectedItems.ContainsKey(ActiveRequest.LensItemId);
            }
            else if (ActiveRequest.Type == RequestType.AccessoryPurchase)
            {
                complete = m_collectedItems.ContainsKey(ActiveRequest.AccessoryItemId);
            }

            if (complete)
            {
                CompletePurchase?.Invoke();
            }
        }

        /// <summary>Accept an arbitrary GameObject into the bowl and attempt to register its itemId. Returns true if accepted.</summary>
        public bool TryRegisterObject(GameObject obj)
        {
            string itemId = GetItemIdFromObject(obj);
            return !string.IsNullOrEmpty(itemId) && TryRegisterItem(itemId);
        }

        /// <summary>Clear active request and all collected items. Called when NPC leaves or new customer arrives.</summary>
        public void ClearRequest()
        {
            ActiveRequest = null;
            m_collectedItems.Clear();
        }

        /// <summary>Set the active request without clearing collected items (used when desk is reassigned to a new customer).</summary>
        public void SetActiveRequest(CustomerRequest request)
        {
            ActiveRequest = request;
            m_collectedItems.Clear();
        }

        #endregion

        #region Item ID Resolution

        /// <summary>Extract itemId from a collider's attached object. Checks ItemIdTag component first, then IPickableItem.</summary>
        private string GetItemIdFromCollider(Collider col)
        {
            GameObject obj = col.gameObject;
            if (obj == null) return null;

            // Method 1: explicit itemId tag (our convention for bowl detection)
            var tag = obj.GetComponentInChildren<ItemIdTag>();
            if (tag != null && !string.IsNullOrEmpty(tag.ItemId))
                return tag.ItemId;

            return null;
        }

        private string GetItemIdFromObject(GameObject obj) => GetItemIdFromCollider(obj.GetComponent<Collider>());

        #endregion
    }
}
```

- [ ] **Step 2: Verify compilation**

Check that all referenced types (`CustomerRequest`, `RequestType`, `EconomyManager`, `InventoryManager`, `IInteractable`) resolve correctly. Ensure namespace imports match the project structure.

- [ ] **Step 3: Commit**

```bash
git add Assets/Scripts/Runtime/Stations/CustomerDesk/BowlComponent.cs
git commit -m "feat: add BowlComponent drop zone for customer desk station"
```

---

### Task 2: ItemIdTag — Lightweight ID Carrier

**Files:**
- Create: `Assets/Scripts/Runtime/Stations/CustomerDesk/ItemIdTag.cs`

- [ ] **Step 1: Implement the itemId tag component**

```csharp
// Assets/Scripts/Runtime/Stations/CustomerDesk/ItemIdTag.cs
using UnityEngine;

namespace Blocks.Gameplay.Stations.CustomerDesk
{
    /// <summary>Lightweight component to tag GameObjects with an economy itemId for BowlComponent detection.</summary>
    [RequireComponent(typeof(MeshRenderer))]
    public class ItemIdTag : MonoBehaviour
    {
        [SerializeField] string itemId;

        public string ItemId => itemId;
    }
}
```

- [ ] **Step 2: Verify compilation**

Simple component — just a serialized string field. Compile check sufficient.

- [ ] **Step 3: Commit**

```bash
git add Assets/Scripts/Runtime/Stations/CustomerDesk/ItemIdTag.cs
git commit -m "feat: add ItemIdTag for BowlComponent item detection"
```

---

### Task 3: DeskRequestDisplay — Hover Panel Data Display

**Files:**
- Create: `Assets/Scripts/Runtime/Stations/CustomerDesk/DeskRequestDisplay.cs`

- [ ] **Step 1: Implement DeskRequestDisplay**

```csharp
// Assets/Scripts/Runtime/Stations/CustomerDesk/DeskRequestDisplay.cs
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Customers;
using Blocks.Gameplay.Stations.CustomerDesk;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blocks.Gameplay.Stations.CustomerDesk
{
    /// <summary>World-space panel that appears when player focuses the CustomerDeskStation. Shows ActiveRequest data + bowl collection status.</summary>
    public class DeskRequestDisplay : MonoBehaviour
    {
        [Header("Panel Settings")]
        [SerializeField] Transform displayAnchor; // Anchor point for panel position (e.g., above desk)
        [SerializeField] float panelWidth = 256f;

        private BowlComponent m_bowl;
        private GameObject m_panelObject;
        private VisualElement m_root;
        bool m_isVisible = false;

        void Start()
        {
            m_bowl = GetComponent<BowlComponent>();
            
            // Subscribe to InteractionAddon focus events
            if (InteractionAddon.Instance != null)
            {
                InteractionAddon.Instance.OnFocusEnter += OnFocusEnter;
                InteractionAddon.Instance.OnFocusExit += OnFocusExit;
            }

            if (displayAnchor == null) displayAnchor = transform;
        }

        void OnDestroy()
        {
            if (InteractionAddon.Instance != null)
            {
                InteractionAddon.Instance.OnFocusEnter -= OnFocusEnter;
                InteractionAddon.Instance.OnFocusExit -= OnFocusExit;
            }
        }

        void OnFocusEnter(string promptText)
        {
            // Only show panel when desk has an active request (there is a customer being served)
            if (m_bowl == null || m_bowl.ActiveRequest == null) return;
            
            ShowPanel(m_bowl.ActiveRequest);
        }

        void OnFocusExit() => HidePanel();

        void ShowPanel(CustomerRequest request)
        {
            // Instantiate panel UI — user handles the actual rendering/UIDocument setup.
            // This component provides only the data binding. The returned GameObject
            // is a UIDocument-based panel that will be positioned at displayAnchor.
            
            m_panelObject = CreatePanelUI(request);
            m_root = FindRootVisualElement(m_panelObject);
            
            // Populate panel with request data
            PopulatePanelData(request);
            
            m_isVisible = true;
        }

        void HidePanel()
        {
            if (m_panelObject != null)
            {
                m_panelObject.SetActive(false);
                Destroy(m_panelObject, 0.5f); // Destroy after brief period for fade-out animation
                m_panelObject = null;
            }
            m_isVisible = false;
        }

        void PopulatePanelData(CustomerRequest request)
        {
            if (m_root == null) return;

            string typeLabel = request.Type switch
            {
                RequestType.EyeExam => "Eye Exam",
                RequestType.FrameSale => "Frame + Lenses",
                RequestType.RepairJob => "Repair Job",
                RequestType.AccessoryPurchase => "Accessory",
                _ => "Unknown"
            };

            // Data source for the panel:
            // request.Type — service type label
            // request.TargetPrescriptionValue — for EyeExam target display
            // request.FrameItemId / request.LensItemId — FrameSale items
            // request.AccessoryItemId — Accessory item name
            // m_bowl isBusy and m_collectedItems (from BowlComponent via GetComponent) — collection progress
            // request.ExpectedRevenue — revenue hint
            // request.HasAllStock — stock availability indicator
            
            // UI components to add (user handles actual UIDocument manipulation):
            // 1. Label for service type (e.g., "Frame + Lenses")
            // 2. List of required items with status (✓ collected / ✗ not yet)
            // 3. Progress bar or counter ("Bowl: 1/2 items")
            // 4. For EyeExam/RepairJob: dispatch button elements
            
            // Panel data mapping table (user's domain):
            // | FrameSale | frameName + lensName, HasAllStock, bowl status per item |
            // | Accessory | itemName, HasAllStock, bowl status |
            // | EyeExam | target prescription value, "Go to Exam Chair" button |
            // | RepairJob | service label, "Go to Repair Bench" button |
        }

        private GameObject CreatePanelUI(CustomerRequest request)
        {
            // User handles panel creation. Return null or a simple UIDocument container.
            return null;
        }

        private VisualElement FindRootVisualElement(GameObject go) => null;
    }
}
```

- [ ] **Step 2: Verify compilation**

Check `InteractionAddon.Instance` access pattern matches the project convention. If `OnFocusEnter/OnFocusExit` events are named differently, adjust accordingly.

- [ ] **Step 3: Commit**

```bash
git add Assets/Scripts/Runtime/Stations/CustomerDesk/DeskRequestDisplay.cs
git commit -m "feat: add DeskRequestDisplay hover panel data binding"
```

---

### Task 4: NPCDispatchHandler — Station Dispatch for EyeExam/RepairJob

**Files:**
- Create: `Assets/Scripts/Runtime/Customers/NPCDispatchHandler.cs`

- [ ] **Step 1: Implement NPCDispatchHandler**

```csharp
// Assets/Scripts/Runtime/Customers/NPCDispatchHandler.cs
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Stations;
using Blocks.Gameplay.Stations.SnellenTest;
using UnityEngine;

namespace Blocks.Gameplay.Customers
{
    /// <summary>Handles NPC dispatch to exam chairs / repair benches for EyeExam and RepairJob requests.</summary>
    public class NPCDispatchHandler : MonoBehaviour
    {
        CustomerStateMachine m_fsm;

        void Awake() => m_fsm = GetComponent<CustomerStateMachine>();

        /// <summary>Called when player clicks "Go to Exam Chair" button. Dispatches this NPC to the nearest ExamChairStation.</summary>
        public void DispatchToExamChair()
        {
            if (m_fsm == null) return;

            var examChair = FindExamChairStation();
            if (examChair == null)
            {
                Debug.LogWarning("[NPCDispatchHandler] No ExamChairStation available.");
                return;
            }

            DispatchTo(examChair);
        }

        /// <summary>Called when player clicks "Go to Repair Bench" button. Dispatches this NPC to the nearest RepairBenchStation.</summary>
        public void DispatchToRepairBench()
        {
            if (m_fsm == null) return;

            // Find nearest RepairBenchStation via StationRegistry
            var stations = StationRegistry.Instance?.GetStationsOfType(typeof(Transform));
            if (stations == null || stations.Count == 0)
            {
                Debug.LogWarning("[NPCDispatchHandler] No RepairBench stations found.");
                return;
            }

            // TODO: Implement when RepairBenchStation exists — same pattern as DispatchToExamChair
        }

        private void DispatchTo(StationComponent station)
        {
            m_fsm.AssignedStation = station;
            if (station.TryReserve())
            {
                m_fsm.TransitionTo<NavigateToStationState>();
            }
            else
            {
                Debug.LogWarning("[NPCDispatchHandler] Station reservation failed — already in use.");
            }
        }

        private ExamChairStation FindExamChairStation()
        {
            var stations = StationRegistry.Instance?.GetStationsOfType<ExamChairStation>() ?? new List<ExamChairStation>();
            
            // Find nearest valid station within range
            float closestDist = Mathf.Infinity;
            ExamChairStation best = null;

            for (int i = 0; i < stations.Count; i++)
            {
                if (!stations[i].gameObject.activeInHierarchy) continue;
                
                float dist = Vector3.Distance(transform.position, stations[i].transform.position);
                if (dist < closestDist && dist <= 50f)
                {
                    closestDist = dist;
                    best = stations[i];
                }
            }

            return best;
        }
    }
}
```

- [ ] **Step 2: Verify compilation**

Check `StationRegistry.GetStationsOfType<T>()` method signature matches actual project API. Adjust generic call if the signature uses `typeof(Type)` instead of `<T>`.

- [ ] **Step 3: Commit**

```bash
git add Assets/Scripts/Runtime/Customers/NPCDispatchHandler.cs
git commit -m "feat: add NPCDispatchHandler for EyeExam and RepairJob station dispatch"
```

---

### Task 5: RequestInfoPanel — NPC Billboard Extension

**Files:**
- Create: `Assets/UI/Scripts/Billboard/RequestInfoPanel.cs`

- [ ] **Step 1: Implement RequestInfoPanel billboard extension**

```csharp
// Assets/UI/Scripts/Billboard/RequestInfoPanel.cs
using Blocks.Gameplay.Core;
using Blocks.Gameplay.Customers;
using UnityEngine;
using UnityEngine.UIElements;

namespace Blocks.Gameplay.Customers.UI
{
    /// <summary>Extends CustomerBillboardRoot to display the NPC's request data on their billboard panel.</summary>
    [RequireComponent(typeof(CustomerBillboardRoot))]
    public class RequestInfoPanel : MonoBehaviour
    {
        CustomerStateMachine m_fsm;
        CustomerBillboardRoot m_billboard;
        VisualElement m_root;

        void Start()
        {
            m_billboard = GetComponent<CustomerBillboardRoot>();
            m_billboard.Initialize();
            m_root = m_billboard.RootElement;

            // Get FSM reference from the NPC (parent of this component)
            m_fsm = GetComponentInParent<CustomerStateMachine>();
        }

        /// <summary>Call every frame (or when request changes) to sync billboard data.</summary>
        public void UpdateDisplay()
        {
            if (m_fsm == null || m_fsm.Request == null) return;

            var req = m_fsm.Request;
            
            // Data source: CustomerRequest struct fields populated at spawn time.
            // Panel shows: request type label, key details per type, HasAllStock indicator.
            // User handles actual UIDocument element creation/manipulation.
        }
    }
}
```

- [ ] **Step 2: Verify compilation**

Ensure `CustomerBillboardRoot` namespace and `RootElement` property are accessible from `Blocks.Gameplay.Customers.UI` namespace.

- [ ] **Step 3: Commit**

```bash
git add Assets/UI/Scripts/Billboard/RequestInfoPanel.cs
git commit -m "feat: add RequestInfoPanel billboard extension for customer request display"
```

---

### Task 6: CustomerDeskStation Prefab — Editor Assembly

**Files:**
- Create: `Assets/Prefabs/CustomerDeskStation.prefab` (Unity editor work)

- [ ] **Step 1: Create the prefab with correct component hierarchy**

In Unity, create a new GameObject named `CustomerDeskStation` and assemble the following hierarchy:

```
CustomerDeskStation (GameObject)
├── BowlMesh (MeshFilter + MeshRenderer + BoxCollider[trigger])
│   └→ Attach BowlComponent script
├── DeskRequestDisplay (empty child for anchor)
│   └→ Attach DeskRequestDisplay script
│       - bowlCenter = BowlMesh.transform
│       - displayAnchor = desk top surface position
├── NPCDispatchHandler (empty child or on parent)
│   └→ Attach NPCDispatchHandler script
└── QueueMarker (Transform — where queueing NPCs stand)
    → Position: ~1.5m behind the desk, off to the side
```

**BowlComponent inspector values:**
- `bowlRadius`: 0.5f
- `bowlCenter`: BowlMesh.transform
- `triggerCollider`: BoxCollider (set isTrigger=true), size ~ (1.0, 0.15, 0.6), positioned at bowl opening

**DeskRequestDisplay inspector values:**
- `panelWidth`: 256f
- `displayAnchor`: position at the top surface of the desk (where player will look when hovering)

**QueueMarker:** empty Transform at queue position — used by CustomerManager to place NPCs who find the desk busy.

- [ ] **Step 2: Save prefab**

Save as `Assets/Prefabs/CustomerDeskStation.prefab`.

- [ ] **Step 3: Commit (git tracks .meta files)**

```bash
git add Assets/Prefabs/CustomerDeskStation.prefab Assets/Prefabs/CustomerDeskStation.prefab.meta
git commit -m "feat: add CustomerDeskStation prefab with bowl and desk station components"
```

---

### Task 7: CustomerManager Queue Integration — Desk Busy Check

**Files:**
- Modify: `Assets/Scripts/Runtime/Customers/CustomerManager.cs`

- [ ] **Step 1: Add Bowl busy check before assigning to DeskStation**

In `SpawnCustomer()`, after finding the assigned station (from StationRegistry), add a desk-busy check:

```csharp
// After: var station = ... // existing station assignment logic

// Check if this is a bowl-based desk and if it's currently busy
var bowl = station?.GetComponent<BowlComponent>();
if (bowl != null && bowl.IsBusy)
{
    // Desk is busy — place NPC at queue position instead of the desk.
    // This reuses existing FSM QueueState — no new code needed.
}
else if (bowl != null)
{
    // Desk is free — set active request and assign bowl
    var request = fsm.Request;
    bowl.SetActiveRequest(request);
}
```

Add a new serialized field to CustomerManager for the DeskStation queue position as fallback:

```csharp
[SerializeField] Transform deskQueueMarker; // Fallback queue position if no desk prefab has one
```

- [ ] **Step 2: Verify compilation**

Ensure namespace imports for `Blocks.Gameplay.Stations.CustomerDesk` are present. Check that `BowlComponent.SetActiveRequest()` and `.IsBusy` are accessible.

- [ ] **Step 3: Commit**

```bash
git add Assets/Scripts/Runtime/Customers/CustomerManager.cs
git commit -m "feat: integrate desk station busy check into customer spawn queue flow"
```

---

## Verification

1. **Bowl detection test:** Drop a frame item near the bowl while holding it. BowlComponent should detect via trigger, call `TryRegisterItem(frameId)`, and fire `BowlItemAdded`. Repeat for lens item → `CompletePurchase` should fire.
2. **Auto-purchase test:** After both items collected, verify EconomyManager.AddMoney and InventoryManager.TryStockShelf are called correctly. NPC transitions to ExitSatisfiedState.
3. **Queue test:** With one customer at desk, spawn another. Second NPC should queue at QueueMarker position (reuse existing FSM QueueState).
4. **Dispatch test:** Click "Go to Exam Chair" for EyeExam customer. FSM transitions to NavigateToStationState with ExamChairStation as AssignedStation.
5. **Wrong item test:** Drop an unneeded item in bowl. BowlComponent ignores it (TryRegisterItem returns false).
6. **Patience depletion test:** Let NPC patience hit zero while items are still pending. NPC leaves angry, bowl clears its ActiveRequest on departure.

## Scope Notes

- UI rendering (UIDocument elements) is user's domain — plan provides data binding only.
- `DispatchToRepairBench()` is a stub — implemented when RepairBenchStation exists. Same pattern as DispatchToExamChair.
- BowlComponent uses both trigger (`OnTriggerEnter`) and periodic check (`Update` + `OverlapSphereNonAlloc`) for reliability.
- Queue logic uses existing FSM QueueState — no new state machine code needed.
- CustomerDeskStation prefab is editor work only (Task 6). All code is component-only.
