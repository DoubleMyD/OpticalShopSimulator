# 14 — Customer FSM migration: states → domain events

Type: grilling
Status: open
Blocked by: 10, 11

## Question

Legacy FSM (Customers/FSM: CustomerStateMachine + 6 states incl. SnellenTestMinigameState, QueueAtLobbyChairState, WaitingForGlassesState) + Workflow controller (CustomerWorkflowController: lifecycle stages, station assignment, desk reservation) + NPCDispatchHandler + Patience (CustomerPatience, decay rate 2.0/s).

Clean side: `CustomerStateId` enum + `TransitionCustomerStateUseCase` + Customer aggregate with domain events (CustomerStateChangedDomainEvent, CustomerPatienceDepletedDomainEvent, CustomerServedDomainEvent).

Decide:
1. FSM states → domain events mapping: which FSM transitions become TransitionCustomerStateUseCase calls, which stay visual (animation-driven)?
2. Who drives transitions: legacy FSM code, or clean use cases with FSM as subscriber? (Likely clean drives, FSM adapts — decide.)
3. Patience: clean CustomerPatience aggregate + TickCustomerPatienceUseCase exist — legacy Patience/ decay stays or migrates?
4. NPCDispatchHandler: station routing (depends on 07) — migrate with 07 or here?

## Answer

<!-- resolution recorded here -->