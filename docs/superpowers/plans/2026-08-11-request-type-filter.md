# Request Type Filter Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add inspector-driven global toggle on `CustomerManager` that forces which `RequestType` values NPCs can spawn, for testing different customer request flows.

**Architecture:** New overload on `CustomerRequestGenerator.Generate()` accepts an allow-list. When non-empty, it filters the weight table to only those types and renormalizes. `CustomerManager.SpawnCustomer()` passes `allowedTypes` when populated.

**Tech Stack:** C#, Unity, no new dependencies.

---

### Task 1: Add `Generate(int, IEnumerable<RequestType>)` overload to CustomerRequestGenerator

**Files:**
- Modify: `Assets/Scripts/Runtime/Customers/Data/CustomerRequestGenerator.cs`

- [ ] **Step 1: Add the overload method**

Add this public method after line 61 (after existing `Generate`) in `CustomerRequestGenerator.cs`:

```csharp
        public static CustomerRequest Generate(int reputationLevel, IEnumerable<RequestType> allowList)
        {
            if (allowList == null || !allowList.Any())
                return Generate(reputationLevel);

            HashSet<RequestType> allowed = new HashSet<RequestType>(allowList);
            int weightRow = (reputationLevel >= 2) ? 1 : 0;

            // Collect allowed weights and renormalize
            float sum = 0f;
            for (int i = 0; i < weights.GetLength(1); i++)
            {
                if (allowed.Contains((RequestType)i))
                    sum += weights[weightRow, i];
            }

            // All allowed types have zero weight — fall back to random
            if (sum <= 0f)
                return Generate(reputationLevel);

            float roll = UnityEngine.Random.value * sum;

            for (int i = 0; i < weights.GetLength(1); i++)
            {
                if (!allowed.Contains((RequestType)i))
                    continue;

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

            // Fallback (shouldn't reach here due to renormalization)
            var fallback = allowed.First();
            return fallback switch
            {
                RequestType.EyeExam => GenerateEyeExam(),
                RequestType.FrameSale => GenerateFrameSale(reputationLevel),
                RequestType.RepairJob => CustomerRequest.CreateRepairJob(),
                RequestType.AccessoryPurchase => GenerateAccessoryPurchase(),
                _ => GenerateEyeExam()
            };
        }
```

Requires adding `using System.Linq;` at the top if not already present.

- [ ] **Step 2: Verify syntax compiles**

Run in Unity Editor: open `CustomerRequestGenerator.cs`, ensure no compilation errors. Check that `System.Linq` namespace is imported (line 1 of file currently has `using System;`).

If `using System.Linq;` is missing, add it to line 2:
```csharp
using System;
using System.Linq;
using UnityEngine;
```

- [ ] **Step 3: Manual verification**

In Unity Editor:
1. Add a `CustomerManager` to scene (or use existing)
2. Select the GameObject, inspect `allowedTypes` field in Inspector
3. Check "FrameSale" only
4. Enter play mode, wait for spawn
5. Verify spawned customer has FrameSale request type

---

### Task 2: Add `allowedTypes` field to CustomerManager

**Files:**
- Modify: `Assets/Scripts/Runtime/Customers/CustomerManager.cs`

- [ ] **Step 1: Add the inspector field**

Add after line 29 (after `departurePoint` field) in `CustomerManager.cs`:

```csharp
        [Header("Debug Settings")]
        [SerializeField] private List<RequestType> allowedTypes = new List<RequestType>();
```

This creates a serialized field visible in the Inspector when `CustomerManager` is selected. Unity will show checkboxes for each enum value. Empty list = default weighted random. Checked types = only those spawn.

- [ ] **Step 2: Wire up SpawnCustomer**

In `SpawnCustomer()`, replace line 169:

```csharp
CustomerRequest request = CustomerRequestGenerator.Generate(repLevel);
```

With:

```csharp
CustomerRequest request = allowedTypes.Count > 0
    ? CustomerRequestGenerator.Generate(repLevel, allowedTypes)
    : CustomerRequestGenerator.Generate(repLevel);
```

- [ ] **Step 3: Manual verification**

In Unity Editor:
1. Select `CustomerManager` GameObject in scene
2. In Inspector, set `Allowed Types` to check multiple types (e.g., FrameSale + RepairJob)
3. Enter play mode, spawn 5+ customers
4. Verify only selected types appear
5. Clear all checkboxes, enter play mode, verify weighted random returns

---

### Task 3: Final integration check

**Files:** none new

- [ ] **Step 1: Verify no regressions in existing flow**

In Unity Editor with `allowedTypes` cleared:
1. Spawn customers across reputation levels 1 and 2+
2. Verify all 4 request types still appear (weighted random)
3. Verify revenue/stock computation still works on generated requests

- [ ] **Step 2: Commit**

```bash
git add Assets/Scripts/Runtime/Customers/Data/CustomerRequestGenerator.cs
git add Assets/Scripts/Runtime/Customers/CustomerManager.cs
git commit -m "$(cat <<'EOF'
feat: add inspector allow-list filter for customer request types

Co-Authored-By: Claude Opus 4.7 <noreply@anthropic.com>
EOF
)"
```
