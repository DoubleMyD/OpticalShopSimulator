# 15 — Framework migration: SoundSystem, effects, drag/pickup/placement

Type: grilling
Status: resolved
Blocked by: 06
Assignee: Claude (2026-12-10)

## Question

Legacy Framework bag (Runtime/Framework, 52 files):
- SoundSystem (9 files: SoundSystem, SoundEmitter, SoundDef, SoundHandle, SoundMixer, SoundRequestBuilder, SoundGameObjectPool, Interpolator) — dies with CoreDirector (06), but decide what replaces positional audio (01).
- Interactions/Effects (20 files: PlaySoundEffect, CameraShakeEffect, TeleportEffect, ApplyForceEffect, ApplyRepulsionForceEffect, PlayVfxEffect, PlayTimelineEffect, SpawnObjectsEffect, ActivateObjectsEffect + EffectBuilder + IInteractionEffect) — some die with CoreDirector (06), decide the rest.
- Drag (8 files incl. DragManager) + Pickup (2: PickableObject, IPickableItem) + Placement (7: AreaDropTargeter, ItemReceptacle, PlacementData, RaycastSlotTargeter, GridPlacement, DeliveryBoxUnboxProvider) + Addons (5: InteractionAddon, PickupAddon, FurniturePlacementAddon, PlayerAddonHost).

Decide per subsystem: what stays Unity-specific (fine as adapters, no clean dependency), what moves to clean ports, what gets quarantined (archive folder, not deleted — quarantine policy, map Notes). Note: DragManager subscribes to input GameEvents (02) — coordinate. Dead subsystems (e.g. Effects folder per 06 findings) are MOVED to a dedicated archive folder, never deleted.

## Answer

### Resolution (2026-12-10, grilling — user confirmed all, 2 rounds)

Facts verified first (explore agent, 2026-12-10): Drag core live — `DragManager` is an inspector-wired scene component (1 scene ref), not a singleton, subscribes 3 GameEvent SOs; sole consumer `PhoropterDial` (Snellen) + `DiopterHandler`; `Drag/Examples/` (GameObjectDraggable, UIDraggable, RotateHandler) 0 refs. Pickup live — 4 `PickableObject` subclasses (CatalogItem/DeliveryBox/GlassesItem/PrescriptionTicketItem), 20+ refs, no singletons owned. Placement slot trio live (ShelfInteractable/BowlComponent/DeskTransactionManager/LensCutterStation); `DeliveryBoxUnboxProvider` consumes EconomyManager/InventoryManager/BoxInterfaceController singletons; `PlacedFurniture` 0 refs + TODO stub; `CategoryPlacementFilter` zero instantiations. Addons live (player prefab carrier; InteractionAddon 3 SOs, FurniturePlacementAddon 3 SOs; PlayerAddonHost live-in-scene only). Interactions/ interfaces live (station backbone; CPlayerController implements 6 movement interfaces); `InteractableProxy` 0 C# callers but 3 YAML scene/prefab refs. Clean stack has NO counterpart for any of Drag/Pickup/Placement/Addons.

### Decisions

1. **Drag stays legacy-side** (Unity adapter, fine per ticket premise). GameEvent SO subscriptions (3) die with 02's SO-layer sweep — Dial needs no drag events. No port, no clean counterpart (none exists, none needed).
2. **Pickup stays legacy-side** — Unity interaction plumbing (carry/drop/Instantiate), no clean domain concept. No changes.
3. **Placement slot trio stays**; `DeliveryBoxUnboxProvider` singleton rewire rides 09 (unbox stays legacy-side per 08; provider reads → GCR-resolved services, 12's pattern). `GridPlacement/PlacedFurniture.cs` → quarantine. `CategoryPlacementFilter` quarantined only if zero refs confirmed.
4. **Addons stay legacy-side**; GameEvent SO subscriptions (InteractionAddon, FurniturePlacementAddon) die with 02's sweep. FurniturePlacementAddon stays — furniture fog already owns the flow (13).
5. **Interactions/ interfaces stay** (station backbone). `InteractableProxy`: strip from 3 scene/prefab YAML refs + quarantine file (dead-in-code, zero C# callers).
6. **SoundSystem + Interactions/Effects: no-op in 15** — 06 already quarantined both folders wholesale (SoundSystem 8 files, Effects 9 + EffectBuilder/CameraShakeBuilder + CoreDirector.cs). Positional audio replaced by 19's extension; nothing left to decide.
7. **02 coordination**: the 3 GameEvent SO consumers (DragManager, InteractionAddon, FurniturePlacementAddon) are the **last GameEvent SO subscribers** — wholesale quarantine + these consumers ride 18 (02's plan already covers). No new ticket.
8. **15 quarantine list (final)**: `Drag/Examples/` (3 files), `Placement/GridPlacement/PlacedFurniture.cs`, `CategoryPlacementFilter` (if zero refs), `InteractableProxy` (file + 3 YAML refs stripped). 06's list executes under 06.

### 15 checklist (execution order)

1. Quarantine: `Drag/Examples/` (3 files), `Placement/GridPlacement/PlacedFurniture.cs`, `CategoryPlacementFilter` (verify zero refs first), `InteractableProxy` (strip 3 YAML refs in OpticalShop.unity, TestScene_PhysicalStock.unity, DeskStation shelf prefab; move file).
2. Note in map fog: DragManager/InteractionAddon/FurniturePlacementAddon GameEvent subscriptions die with 02's SO-layer sweep (18 owns wholesale quarantine).
3. Verify: dotnet build clean; main scene opens (no missing scripts — PlacedFurniture/InteractableProxy refs stripped); PhoropterDial drag works; pickup/carry/drop works.