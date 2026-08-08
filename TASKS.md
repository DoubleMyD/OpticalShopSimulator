# 📋 Project Task List

## Phase 1 — Foundation
- [x] **Core Framework & Infrastructure**
  - [x] Restored Kenney Future SDF font asset data to fix gameHudView binding
  - [x] Resolved double spending bug in economy manager

## Phase 2 — Player Foundation
- [-] **FPS Controller & Interaction System**
  - [ ] Decouple CPlayerController from addon framework and implement standalone PlayerAddonHost lifecycle management
  - [ ] Refactor IInteractable interface and decouple focusedBy logic
  - [x] Implemented configurable hold position and rotation offsets for pickable objects
  - [x] Updated SDF font asset to fix HUD and prompt text rendering
  - [x] Replaced Image with Label for cursor pointer in gameHUDView
  - [x] Refactored inline styles to USS classes and created UIConstants
  - [x] Extracted addon lifecycle management into a dedicated PlayerAddonHost component
  - [x] Decoupled focusedBy from canInteract in IInteractable interface
  - [x] Refactored CInputHandler to implement Unity Input System interfaces for action maps
- [x] **Inventory & Stock System** *(last: 158a7f8)*
  - [x] Implement DeliveryBox prefab and interaction logic for boxed delivery spawn mechanics
  - [x] Implemented shelf slot preview material and assigned preview assets to catalog items
  - [x] Added prefabricated delivery box with pickup interaction and IK animation rig
  - [x] Configured required unlock thresholds for catalog items and updated reputation gates
  - [x] Fixed missing itemCard and filterChip creation in shop UI
  - [x] Updated item card dimensions and shop UI layout styles
  - [x] Fixed inventory item state label rendering in shop sidebar
  - [x] Added debug button to force immediate delivery box spawning in editor window

## Phase 3 — Shop Flow & Management
- [x] **Shop Phase Manager** *(last: c0d8673)*
  - [x] Created shop UI layout and integrated Kenney Future font
  - [x] Added clock prefab with dedicated hand pivots to signal phase duration
- [ ] **Furniture Placement System**

## Phase 4 — Customer & AI Engine
- [x] **Customer AI & Patience Engine** *(last: a5a3d20)*
  - [x] Fixed NPC customer UI billboard visibility and orientation
  - [x] Fixed NPC customer state logic and associated UI elements
  - [x] Fixed runtime application of NPC patience bar style and color
  - [x] Implemented reputation-weighted customer request generation and station routing

## Phase 5 — Minigame Architecture
- [-] **Snellen Eye Test** *(last: 2dba8b0)*
  - [x] Refactored inline styles to USS classes and created UIConstants
  - [x] Integrated patience bar visibility toggling and removed tolerance ring from the Snellen test UI
  - [-] Adjusted blur shader parameter for Snellen chart material
  - [x] Added customer seated validation to exam chair focus condition
  - [x] Integrated target prescription data from requests into the exam chair station
- [ ] **Lens Cutter Machine**
- [ ] **Repair Bench**

## Phase 6 — Management & UI Hub
- [-] **Laptop Hub & Pricing Tab** *(last: 3b9490e)*
  - [x] Implemented laptop shop UI with category filters and dynamic item cards

## Phase 7 — Meta-Game & Expansion
- [ ] **Sabotage & Rival Systems**
- [ ] **Exterior Zone & Bomb System**
