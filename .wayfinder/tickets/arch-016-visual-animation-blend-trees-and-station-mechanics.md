# Ticket: Arch-016 Visual Animation Blend Trees & Station Mechanics

## Question

How should customer NPC locomotion/posture blend trees, reaction states (delight on Perfect Fit, agitation on low patience, storm-off on angry walkout), and station tactile mechanical animators (Lens Cutter spindle spin & stress LEDs, Cash drawer open, Receipt printer eject) be architected and driven from Clean Architecture domain events?

## Type

wayfinder:task

## Resolution

Designed and implemented reactive animation adapters bridging domain lifecycle events into Unity Animator controllers and mechanical visual tweens:
- `CustomerAnimationAdapter`:
  - Listens to `CustomerStateChangedDomainEvent` and `CustomerPatienceChangedDomainEvent` from `IDomainEventBus`.
  - Locomotion & Posture: Maps FSM states (`Walking`, `Browsing`, `QueueAtLobbyChair`, `SeatedAtPhoropter`, `WaitingForGlasses`, `CheckoutCounter`) to Animator parameters (`IsWalking`, `IsSitting`).
  - Reaction Triggers:
    - Patience < 25%: Triggers agitated fidget / foot-tapping state.
    - Perfect Fit Examination completion: Triggers `HappyReaction` trigger (nod of approval / smile).
    - Walkout / High Price Rejection: Triggers `AngryReaction` trigger (frustrated gesture and rapid storm-off pace).
- `StationAnimationAdapter`:
  - Mechanical Workbench Feedback:
    - Lens Cutter: Procedural spindle rotation during `ProcessLensCutProgressUseCase` ticks; dynamic material emission color changes (Green >= 50% wear, Yellow 20-49% wear, Red flashing < 20% wear).
    - Cash Register: Smooth spring drawer translation open on cash transaction; receipt paper mesh scale-up animation on checkout completion.
    - Snellen Station: Physical 10° snap on axis wheel rotation and lens slot translation when inserting trial lenses.
- Maintains strict decoupling: The domain emits pure C# events without knowledge of `UnityEngine.Animator`, `Transform`, or shaders.
