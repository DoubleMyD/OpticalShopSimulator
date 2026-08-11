# CustomerRequest Generator: Inspector Global Toggle

## Problem
`CustomerRequestGenerator.Generate()` always picks from all `RequestType` values using weighted random. No way to force specific request types for testing.

## Solution
Inspector-driven allow-list on `CustomerManager`.

### Data Model
- `[SerializeField] private List<RequestType> allowedTypes;` on `CustomerManager`
- Empty = default weighted random (unchanged)
- Non-empty = only these types spawn

### Generator Change
New overload: `Generate(int reputationLevel, IEnumerable<RequestType> allowList)`
- Filter weight table by allowList, renormalize to 1.0f, pick via roll
- If empty filtered result → fall back to all types

### Integration
`CustomerManager.SpawnCustomer()` passes `allowedTypes` when non-empty.

## Trade-offs
+ No editor code needed
+ Works in editor without entering play mode
+ Zero runtime cost when unused (empty list)
+ Preserves existing weighted behavior within selected subset
