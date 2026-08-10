# Customer Request System Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add customer request data model, generation, FSM integration, and station handling so NPCs carry request-specific data (eye exam target, frame/lens combo, accessory, repair) and stations process those requests.

**Architecture:** New `CustomerRequest` struct carries type-specific fields. `CustomerRequestGenerator` creates weighted random requests at spawn (Gating by reputation level via existing `EconomyManager.ReputationLevel`). `CustomerStateMachine.Request` field exposes the request. `WaitAtStationState.OnMinigameStarted` calls `station.HandleCustomerRequest(request)`. Station subclasses override to process their type.

**Tech Stack:** Unity C#, UI Toolkit (billboard — user handles), existing Economy/Inventory/Customer systems.

---

## Files Summary

| File | Action | Purpose |
|------|--------|---------|
| `Runtime/Customers/Data/CustomerRequest.cs` | Create | Request data model + enum |
| `Runtime/Customers/Data/CustomerRequestGenerator.cs` | Create | Weighted random generation at spawn |
| `Runtime/Customers/FSM/CustomerStateMachine.cs` | Modify | Add `Request` property |
| `Runtime/Customers/FSM/CustomerStates.cs` | Modify | Pass request to station in WaitAtStationState |
| `Runtime/Stations/StationComponent.cs` | Modify | Add virtual `HandleCustomerRequest()` method |
| `Runtime/Stations/SnellenTest/ExamChairStation.cs` | Modify | Override for EyeExam |
| `Runtime/Stations/ShopApp/ShopPCStation.cs` | Modify | Override for FrameSale + AccessoryPurchase |
| `Customers/CustomerManager.cs` | Modify | Call generator at spawn, pass to FSM |

---

### Task 1: CustomerRequest Data Model

**Files:**
- Create: `Assets/Scripts/Runtime/Customers/Data/CustomerRequest.cs`

- [ ] **Step 1: Create the data model**

Create directory `Assets/Scripts/Runtime/Customers/Data/` if it doesn't exist.

```csharp
// Assets/Scripts/Runtime/Customers/Data/CustomerRequest.cs
using UnityEngine;

namespace Blocks.Gameplay.Customers
{
    public enum RequestType
    {
        EyeExam,
        FrameSale,
        RepairJob,
        AccessoryPurchase
    }

    [System.Serializable]
    public struct CustomerRequest
    {
        public RequestType Type;

        // For FrameSale:
        public string FrameItemId;
        public string LensItemId;

        // For EyeExam:
        public float TargetPrescriptionValue;

        // For AccessoryPurchase:
        public string AccessoryItemId;

        // Derived fields (computed at generation):
        public float ExpectedRevenue;
        public bool HasAllStock;

        public static CustomerRequest CreateEyeExam(float targetPrescription)
        {
            return new CustomerRequest
            {
                Type = RequestType.EyeExam,
                TargetPrescriptionValue = targetPrescription,
                ExpectedRevenue = 0f, // computed later when items are known
                HasAllStock = true     // eye exam doesn't consume stock
            };
        }

        public static CustomerRequest CreateFrameSale(string frameId, string lensId)
        {
            return new CustomerRequest
            {
                Type = RequestType.FrameSale,
                FrameItemId = frameId,
                LensItemId = lensId,
                ExpectedRevenue = 0f, // computed later by PricingManager
                HasAllStock = true     // checked later
            };
        }

        public static CustomerRequest CreateAccessoryPurchase(string accessoryId)
        {
            return new CustomerRequest
            {
                Type = RequestType.AccessoryPurchase,
                AccessoryItemId = accessoryId,
                ExpectedRevenue = 0f,
                HasAllStock = true
            };
        }

        public static CustomerRequest CreateRepairJob()
        {
            return new CustomerRequest
            {
                Type = RequestType.RepairJob,
                ExpectedRevenue = 25f, // placeholder — GDD says "medium"
                HasAllStock = true      // repair costs nothing to player
            };
        }
    }
}
```

- [ ] **Step 2: Verify compilation**

No runtime test needed for data model. Just confirm `CustomerRequest` compiles and is accessible from the namespace.

- [ ] **Step 3: Commit**

```bash
git add Assets/Scripts/Runtime/Customers/Data/CustomerRequest.cs
git commit -m "feat: add CustomerRequest data model with enum and helper constructors"
```

---

### Task 2: CustomerRequestGenerator

**Files:**
- Create: `Assets/Scripts/Runtime/Customers/Data/CustomerRequestGenerator.cs`

- [ ] **Step 1: Implement weighted random generation**

```csharp
// Assets/Scripts/Runtime/Customers/Data/CustomerRequestGenerator.cs
using System;
using UnityEngine;

namespace Blocks.Gameplay.Customers
{
    public static class CustomerRequestGenerator
    {
        // Weight distributions by reputation level. Each row sums to 1.0f.
        private readonly float[,] weights = {
            // EyeExam, FrameSale, RepairJob, AccessoryPurchase
            {   0.40f,  0.35f,   0.15f,     0.10f    }, // Rep 1
            {   0.30f,  0.35f,   0.20f,     0.15f    }, // Rep 2+
        };

        private readonly string[] frameIds = {
            "frame_plastic_square",
            "frame_plastic_round",
            "frame_metal_square",
            "frame_metal_aviator",
            "frame_acetate_square"
        };

        private readonly string[] lensIds = {
            "lens_clear",
            "lens_bluecut",
            "lens_photochromic"
        };

        private readonly string[] accessoryIds = {
            "acc_microfiber_cloth",
            "acc_cleaning_spray",
            "acc_case"
        };

        public static CustomerRequest Generate(int reputationLevel)
        {
            int weightRow = (reputationLevel >= 2) ? 1 : 0;
            float roll = UnityEngine.Random.value;

            for (int i = 0; i < weights.GetLength(1); i++)
            {
                roll -= weights[weightRow, i];
                if (roll <= 0f)
                {
                    switch ((RequestType)i)
                    {
                        case RequestType.EyeExam:
                            return GenerateEyeExam();
                        case RequestType.FrameSale:
                            return GenerateFrameSale(reputationLevel);
                        case RequestType.RepairJob:
                            return CustomerRequest.CreateRepairJob();
                        case RequestType.AccessoryPurchase:
                            return GenerateAccessoryPurchase();
                    }
                }
            }

            // Fallback — should never reach here
            return GenerateEyeExam();
        }

        private static CustomerRequest GenerateEyeExam()
        {
            float target = UnityEngine.Random.Range(-5f, 5f);
            var request = CustomerRequest.CreateEyeExam(target);
            // Eye exam includes lens + frame, so estimate revenue from fair price ranges
            request.ExpectedRevenue = EstimateFrameSaleRevenue(1);
            return request;
        }

        private static CustomerRequest GenerateFrameSale(int reputationLevel)
        {
            string frameId = PickFrameForRep(reputationLevel);
            string lensId = PickLensForRep(reputationLevel);
            var request = CustomerRequest.CreateFrameSale(frameId, lensId);
            request.ExpectedRevenue = EstimateSalePrice(frameId) + EstimateSalePrice(lensId);
            return request;
        }

        private static CustomerRequest GenerateAccessoryPurchase()
        {
            // Weighted toward higher-margin items
            float[] weights = { 0.3f, 0.45f, 0.25f }; // cloth, spray, case
            float roll = UnityEngine.Random.value;
            int idx = 0;
            for (int i = 0; i < weights.Length; i++)
            {
                roll -= weights[i];
                if (roll <= 0f) { idx = i; break; }
            }
            var request = CustomerRequest.CreateAccessoryPurchase(accessoryIds[idx]);
            request.ExpectedRevenue = EconomyManager.Instance?.GetSalePrice(accessoryIds[idx]) ?? 0f;
            return request;
        }

        private static string PickFrameForRep(int rep)
        {
            // GDD unlock matrix: Plastic at Rep 1, Metal at Rep 2, Acetate at Rep 4
            if (rep >= 4)
                return frameIds[UnityEngine.Random.Range(0, frameIds.Length)];
            if (rep >= 2)
                return frameIds[UnityEngine.Random.Range(1, 4)]; // metal + acetate
            return frameIds[UnityEngine.Random.Range(0, 2)];     // plastic only
        }

        private static string PickLensForRep(int rep)
        {
            // Clear at Rep 1, BlueCut at Rep 3, Photochromic at Rep 5
            if (rep >= 5)
                return lensIds[UnityEngine.Random.Range(0, lensIds.Length)];
            if (rep >= 3)
                return lensIds[UnityEngine.Random.Range(0, 2)]; // clear + bluecut
            return "lens_clear";
        }

        private static float EstimateSalePrice(string itemId)
        {
            return EconomyManager.Instance?.GetSalePrice(itemId) ?? 0f;
        }

        private static float EstimateFrameSaleRevenue(int rep)
        {
            string frameId = PickFrameForRep(rep);
            string lensId = PickLensForRep(rep);
            return EstimateSalePrice(frameId) + EstimateSalePrice(lensId);
        }
    }
}
```

- [ ] **Step 2: Verify compilation**

Confirm the static class compiles. `EconomyManager.Instance` is accessed at generation time (not Awake), so no circular dependency issue.

- [ ] **Step 3: Commit**

```bash
git add Assets/Scripts/Runtime/Customers/Data/CustomerRequestGenerator.cs
git commit -m "feat: add CustomerRequestGenerator with weighted random by reputation level"
```

---

### Task 3: CustomerStateMachine — Add Request Field

**Files:**
- Modify: `Assets/Scripts/Runtime/Customers/FSM/CustomerStateMachine.cs`

- [ ] **Step 1: Add Request property and pass-through constructor support**

In `CustomerStateMachine.cs`, add the public property after line 17 (after `QueuePoint`):

```csharp
public CustomerRequest Request { get; private set; }

public void SetRequest(CustomerRequest request)
{
    Request = request;
}
```

Full modified class section (lines 10-25 area):

```csharp
    [RequireComponent(typeof(CustomerNavigator))]
    [RequireComponent(typeof(CustomerPatience))]
    public class CustomerStateMachine : MonoBehaviour
    {
        public CustomerNavigator Navigator { get; private set; }
        public CustomerPatience Patience { get; private set; }
        public CustomerVisuals Visuals { get; private set; }

        public StationComponent AssignedStation { get; private set; }
        public Transform QueuePoint { get; private set; }
        public CustomerRequest Request { get; private set; }
```

Add method after `InitializeForStation`:

```csharp
        public void SetRequest(CustomerRequest request)
        {
            Request = request;
        }
```

- [ ] **Step 2: Verify the change compiles**

No behavioral impact — just adding a getter/setter. Compile check sufficient.

- [ ] **Step 3: Commit**

```bash
git add Assets/Scripts/Runtime/Customers/FSM/CustomerStateMachine.cs
git commit -m "feat: add CustomerRequest property to CustomerStateMachine"
```

---

### Task 4: StationComponent — Add HandleCustomerRequest

**Files:**
- Modify: `Assets/Scripts/Runtime/Stations/StationComponent.cs`

- [ ] **Step 1: Add virtual method between NotifyCustomerArrived and events section**

After line 68 (after `NotifyCustomerArrived`), add the new method inside the `#region Customer API`:

```csharp
        public virtual void HandleCustomerRequest(CustomerRequest request) { }
```

The updated Customer API region:

```csharp
        #region Customer API

        public bool IsReserved { get; protected set; }

        public virtual bool TryReserve()
        {
            if (IsReserved) return false;
            IsReserved = true;
            return true;
        }

        public virtual void ReleaseStation()
        {
            IsReserved = false;
        }

        public virtual Transform GetApproachPoint() => transform;
        public virtual StationPose WaitPose => StationPose.Standing;
        public virtual Transform GetWaitMinigamePoint() => transform;
        public virtual StationPose WaitMinigamePose => StationPose.Sitting;
        public virtual void NotifyCustomerArrived(GameObject customer) { }
        public virtual void HandleCustomerRequest(CustomerRequest request) { }

        public event System.Action<bool> OnInteractionFinished;
```

- [ ] **Step 2: Verify compilation**

New virtual method is a no-op by default — derived classes unaffected unless overridden. Compile check sufficient.

- [ ] **Step 3: Commit**

```bash
git add Assets/Scripts/Runtime/Stations/StationComponent.cs
git commit -m "feat: add virtual HandleCustomerRequest to StationComponent"
```

---

### Task 5: WaitAtStationState — Pass Request to Station

**Files:**
- Modify: `Assets/Scripts/Runtime/Customers/FSM/CustomerStates.cs`

- [ ] **Step 1: Add request dispatch in OnMinigameStarted callback**

In `WaitAtStationState.OnMinigameStarted()` (around line 88-92), add a call to the station's new method before transitioning:

Replace the existing `OnMinigameStarted` method (lines 87-92):

```csharp
        /// <summary>Why: player triggered interaction — transition to the state that owns minigame-wait (patience paused). Hands off request data to the station.</summary>
        private void OnMinigameStarted()
        {
            // Pass request data to the station so it can prepare its session
            subscribedStation.HandleCustomerRequest(stateMachine.Request);

            patience.PauseDecay();
            stateMachine.TransitionTo<WaitMinigameEndState>();
        }
```

- [ ] **Step 2: Verify the change compiles**

This is a single-method change. Compile check sufficient.

- [ ] **Step 3: Commit**

```bash
git add Assets/Scripts/Runtime/Customers/FSM/CustomerStates.cs
git commit -m "feat: pass CustomerRequest from FSM to station during minigame start"
```

---

### Task 6: ExamChairStation — Override for EyeExam

**Files:**
- Modify: `Assets/Scripts/Runtime/Stations/SnellenTest/ExamChairStation.cs`

- [ ] **Step 1: Read the full file first, then override HandleCustomerRequest**

Read the full contents of `ExamChairStation.cs`. Then add an override method that:
1. Checks if `request.Type == RequestType.EyeExam`
2. Extracts `request.TargetPrescriptionValue` to initialize the Snellen session
3. Fires `OnMinigameStarted` (if not already fired by the FSM)
4. Returns without action for non-EyeExam requests

The override should match ExamChairStation's existing style — check the full file before writing code.

- [ ] **Step 2: Verify the change compiles**

Compile check sufficient.

- [ ] **Step 3: Commit**

```bash
git add Assets/Scripts/Runtime/Stations/SnellenTest/ExamChairStation.cs
git commit -m "feat: ExamChairStation handles EyeExam requests from customers"
```

---

### Task 7: ShopPCStation — Override for FrameSale + AccessoryPurchase

**Files:**
- Modify: `Assets/Scripts/Runtime/Stations/ShopApp/ShopPCStation.cs`

- [ ] **Step 1: Read the full file first, then override HandleCustomerRequest**

Read the full contents of `ShopPCStation.cs`. Then add an override method that:

```csharp
public override void HandleCustomerRequest(CustomerRequest request)
{
    switch (request.Type)
    {
        case RequestType.FrameSale:
            ProcessFrameSale(request);
            break;
        case RequestType.AccessoryPurchase:
            ProcessAccessoryPurchase(request);
            break;
        // Other request types pass through — no action needed
    }
}

private void ProcessFrameSale(CustomerRequest request)
{
    bool hasFrameStock = InventoryManager.Instance?.HasStockOnShelf(request.FrameItemId) == true;
    bool hasLensStock = InventoryManager.Instance?.HasStockOnShelf(request.LensItemId) == true;

    if (!hasFrameStock || !hasLensStock)
    {
        CompleteInteraction(false);
        return;
    }

    // Consume stock
    InventoryManager.Instance.TryStockShelf(request.FrameItemId);
    InventoryManager.Instance.TryStockShelf(request.LensItemId);

    // Process payment via EconomyManager
    float total = EconomyManager.Instance.GetSalePrice(request.FrameItemId) +
                  EconomyManager.Instance.GetSalePrice(request.LensItemId);
    EconomyManager.Instance.AddMoney(total, GetCategoryForItem(request.FrameItemId), request.FrameItemId);

    CompleteInteraction(true);
}

private void ProcessAccessoryPurchase(CustomerRequest request)
{
    bool hasStock = InventoryManager.Instance?.HasStockOnShelf(request.AccessoryItemId) == true;

    if (!hasStock)
    {
        CompleteInteraction(false);
        return;
    }

    InventoryManager.Instance.TryStockShelf(request.AccessoryItemId);

    float price = EconomyManager.Instance.GetSalePrice(request.AccessoryItemId);
    EconomyManager.Instance.AddMoney(price, GetCategoryForItem(request.AccessoryItemId), request.AccessoryItemId);

    CompleteInteraction(true);
}

private ItemCategory GetCategoryForItem(string itemId)
{
    var entry = EconomyManager.Instance?.GetCatalogEntry(itemId);
    return entry?.category ?? ItemCategory.Other;
}
```

- [ ] **Step 2: Verify the change compiles**

Ensure `InventoryManager.Instance` and `EconomyManager.Instance` access patterns match the existing codebase style.

- [ ] **Step 3: Commit**

```bash
git add Assets/Scripts/Runtime/Stations/ShopApp/ShopPCStation.cs
git commit -m "feat: ShopPCStation handles FrameSale and AccessoryPurchase requests"
```

---

### Task 8: CustomerManager — Wire Generator at Spawn

**Files:**
- Modify: `Assets/Scripts/Runtime/Customers/CustomerManager.cs`

- [ ] **Step 1: Call generator in SpawnCustomer, pass to FSM**

In `SpawnCustomer()` method (around line 98-163), after getting the object from pool or instantiating it (after `GameObject.Instantiate` call around line 107-125):

Find the block where FSM initialization happens (after the comment `// TODO: initialize FSM with station data`). Add request generation right before `TransitionTo<SpawnState>()`:

```csharp
// Generate customer request based on current reputation level
CustomerRequest request = CustomerRequestGenerator.Generate(EconomyManager.Instance?.ReputationLevel ?? 1);
fsm.SetRequest(request);
```

Then after the FSM is set up and before transitioning, also check stock availability:

```csharp
// Pre-check stock for requests that need inventory
if (request.Type == RequestType.FrameSale)
{
    bool hasFrameStock = InventoryManager.Instance?.HasStockOnShelf(request.FrameItemId) == true;
    bool hasLensStock = InventoryManager.Instance?.HasStockOnShelf(request.LensItemId) == true;
    request.HasAllStock = hasFrameStock && hasLensStock;
}
else if (request.Type == RequestType.AccessoryPurchase)
{
    request.HasAllStock = InventoryManager.Instance?.HasStockOnShelf(request.AccessoryItemId) == true;
}
```

Note: `CustomerRequest` is a value type (struct), so the stock assignment needs to be written back to FSM if it was generated before:

```csharp
// Full block to insert after fsm initialization, before TransitionTo<SpawnState>:
CustomerRequest request = CustomerRequestGenerator.Generate(EconomyManager.Instance?.ReputationLevel ?? 1);

if (request.Type == RequestType.FrameSale)
{
    bool hasFrameStock = InventoryManager.Instance?.HasStockOnShelf(request.FrameItemId) == true;
    bool hasLensStock = InventoryManager.Instance?.HasStockOnShelf(request.LensItemId) == true;
    request.HasAllStock = hasFrameStock && hasLensStock;

    float framePrice = EconomyManager.Instance.GetSalePrice(request.FrameItemId);
    float lensPrice = EconomyManager.Instance.GetSalePrice(request.LensItemId);
    request.ExpectedRevenue = framePrice + lensPrice;
}
else if (request.Type == RequestType.AccessoryPurchase)
{
    request.HasAllStock = InventoryManager.Instance?.HasStockOnShelf(request.AccessoryItemId) == true;
    request.ExpectedRevenue = EconomyManager.Instance.GetSalePrice(request.AccessoryItemId);
}
else if (request.Type == RequestType.RepairJob)
{
    request.ExpectedRevenue = 25f;
}

fsm.SetRequest(request);
```

- [ ] **Step 2: Verify the change compiles**

Ensure `CustomerRequestGenerator` namespace is accessible (`using Blocks.Gameplay.Customers` should already be present).

- [ ] **Step 3: Commit**

```bash
git add Assets/Scripts/Runtime/Customers/CustomerManager.cs
git commit -m "feat: generate weighted customer requests at spawn and pass to FSM"
```

---

## Verification

1. **Compile check:** Build the project — no compilation errors in any modified file.
2. **Spawn test:** Enter Open phase with a customer NPC, check that `CustomerStateMachine.Request` is populated with valid data matching the current reputation level.
3. **Station dispatch test:** Verify that `WaitAtStationState.OnMinigameStarted` fires `HandleCustomerRequest` on the station before transitioning to `WaitMinigameEndState`.
4. **EyeExam flow:** Customer assigned to ExamChairStation has a valid EyeExam request with target prescription value in [-5, 5].
5. **FrameSale flow:** Customer assigned to ShopPCStation triggers stock check + payment via EconomyManager on HandleCustomerRequest.
6. **Accessory flow:** Same as FrameSale but for single accessory item.
7. **RepairJob flow:** No stock consumed, revenue set to placeholder value.

## Scope Notes

- UI billboard panel rendering is handled separately by the user (their domain).
- `ExpectedRevenue` and `HasAllStock` are set at spawn time in CustomerManager where both PricingManager and InventoryManager are accessible — the struct helpers just create empty templates.
- The `25f` repair revenue placeholder should be tuned later via playtesting per GDD §11.1.
- No changes to existing FSM state transitions, patience system, or navigator behavior.
