# Customer & Station Linkage Design

## 1. Understanding Summary
*   **What is being built:** A generic, reusable system linking Customer AI and interactable Stations (e.g., Snellen Test) together.
*   **Why it exists:** To create the core gameplay loop of customers arriving, navigating to stations, waiting for player interaction, and proceeding based on success/failure.
*   **Who it is for:** Casual players looking for accessible simulation gameplay.
*   **Key Constraints:** Customer patience must be paused during interaction and refilled upon waiting. Editor configuration must be simple (using drag-and-drop Transforms).
*   **Explicit Non-Goals:** The specific logic for queuing and payments is out of scope for this linkage design.

## 2. Assumptions
*   NavMesh and basic `CustomerNavigator` are functioning.
*   The `StationComponent` already implements `IInteractable` and we can safely expand it with generic virtual methods.
*   "Interruption" means the player cancels the minigame mid-session. The customer suffers no immediate penalty other than their patience resuming its normal decay.

## 3. Decision Log
| Decision | Alternatives Considered | Rationale |
|----------|-------------------------|-----------|
| **Generic Station-Driven Behavior** | AI Blackboard; Hardcoded States | A generic Station tells the Customer State Machine what to do (where to stand, what animation to play). This ensures the Customer FSM is highly reusable for future station types (Checkout, Displays) without modifying customer logic. |
| **Generic Wait State** | Hardcoded `WaitAtExamChairState` | Hardcoding would cause massive technical debt as new stations are added. A generic `WaitAtStationState` ensures scalability. |
| **No Penalty for Mid-Session Interrupts** | Customer instantly leaves angry | Keeps the game casual-friendly. If the player leaves the minigame, patience simply resumes decaying from where it was paused. |

## 4. Final Design: Architecture & Data Flow

### The Base `StationComponent` Contract
To make customers agnostic of the specific station type, the base `StationComponent` provides generic routing and animation instructions:
*   `Transform GetApproachPoint()`: Yields the destination for `NavMeshAgent`.
*   `Transform GetWaitPoint()`: Yields the final snapped position for waiting.
*   `string GetWaitAnimationTrigger()`: Yields the Animator trigger (e.g., "Sit", "StandWait").
*   `void NotifyCustomerArrived(GameObject customer)`: Informs the station to lock itself as occupied and wait for player interaction.

### The Customer FSM Flow
1.  **`NavigateToStationState`**: Upon spawn, `CustomerManager` assigns a free station to the customer. The customer uses `navigator.MoveTo(station.GetApproachPoint().position)`.
2.  **`WaitAtStationState`**: 
    *   Snaps to `station.GetWaitPoint()`.
    *   Fires `station.GetWaitAnimationTrigger()`.
    *   Restores Patience to 100% and begins decay.
    *   Calls `station.NotifyCustomerArrived(gameObject)`.
3.  **`InteractState`**: 
    *   When the player triggers the station, the station fires an event transitioning the customer to this state.
    *   Patience decay is paused.
4.  **Completion/Interruption**:
    *   If the minigame is cancelled (no ticket), the customer reverts to `WaitAtStationState` (patience resumes).
    *   If the minigame succeeds (ticket generated), the customer transitions to `QueueState`.
