# 15 — Framework migration: SoundSystem, effects, drag/pickup/placement

Type: grilling
Status: open
Blocked by: 06

## Question

Legacy Framework bag (Runtime/Framework, 52 files):
- SoundSystem (9 files: SoundSystem, SoundEmitter, SoundDef, SoundHandle, SoundMixer, SoundRequestBuilder, SoundGameObjectPool, Interpolator) — dies with CoreDirector (06), but decide what replaces positional audio (01).
- Interactions/Effects (20 files: PlaySoundEffect, CameraShakeEffect, TeleportEffect, ApplyForceEffect, ApplyRepulsionForceEffect, PlayVfxEffect, PlayTimelineEffect, SpawnObjectsEffect, ActivateObjectsEffect + EffectBuilder + IInteractionEffect) — some die with CoreDirector (06), decide the rest.
- Drag (8 files incl. DragManager) + Pickup (2: PickableObject, IPickableItem) + Placement (7: AreaDropTargeter, ItemReceptacle, PlacementData, RaycastSlotTargeter, GridPlacement, DeliveryBoxUnboxProvider) + Addons (5: InteractionAddon, PickupAddon, FurniturePlacementAddon, PlayerAddonHost).

Decide per subsystem: what stays Unity-specific (fine as adapters, no clean dependency), what moves to clean ports, what gets quarantined (archive folder, not deleted — quarantine policy, map Notes). Note: DragManager subscribes to input GameEvents (02) — coordinate. Dead subsystems (e.g. Effects folder per 06 findings) are MOVED to a dedicated archive folder, never deleted.

## Answer

<!-- resolution recorded here -->