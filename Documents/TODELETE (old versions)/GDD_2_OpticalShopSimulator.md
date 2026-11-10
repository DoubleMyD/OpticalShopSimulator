# 🕶️ Optical Shop Simulator — Master Gameplay Design Document

**Version:** 2.0 (Rev: Gameplay design corrections — prescription flow, cutter model, edge cases, closing-time rules, bribe scaling — see §16 Decision Log D16–D22)  
**Engine:** Unity 3D — First Person  
**Scope:** 6-Month Solo Development (MVP Scoped)  
**Status:** Approved for Production  

---

## Master Index

1. [Game Overview](#1-game-overview)
2. [Macro Game Loop](#2-macro-game-loop)
3. [Core Economy & Progression](#3-core-economy--progression)
4. [Inventory & Stock System](#4-inventory--stock-system)
5. [FPS Interaction & Placement](#5-fps-interaction--placement)
6. [Customer AI & Patience Engine](#6-customer-ai--patience-engine)
7. [Minigame Architecture](#7-minigame-architecture)
8. [Sabotage System](#8-sabotage-system)
9. [Rival Shop System](#9-rival-shop-system)
10. [The Laptop Hub](#10-the-laptop-hub)
11. [Economy Balancing Framework](#11-economy-balancing-framework)
12. [Data Persistence & Save System](#12-data-persistence--save-system)
13. [Unlock Matrix](#13-unlock-matrix)
14. [Exterior Zone](#14-exterior-zone)
15. [Scope & Risk Register](#15-scope--risk-register)
16. [Decision Log](#16-decision-log)

---

## 1. Game Overview

### Concept
*Optical Shop Simulator* is a first-person 3D commercial management game set in an urban shopping district. Players restore, run, and scale an independent optical boutique. Success requires managing physical stock, conducting eye exams, cutting prescription lenses, repairing damaged frames, setting retail prices, and outmaneuvering rival shops through local commercial sabotage and eventual buyout.

### Primary Player Fantasy
**Entrepreneurial Craftsman.** The game delivers the satisfaction of building a business from a modest storefront into an elite optical laboratory. Players experience tactile crafting (precision lens fitting and repairs) and strategic business management (inventory ordering, spatial layout, price optimization, and competitor suppression).

### Win Condition
Victory requires completing two interconnected objectives:
* **Primary Objective:** Achieve Maximum Shop Reputation (Level 6 on the Unlock Matrix).
* **Secondary Objective:** Reduce all active Rival Shops to 0% Vitality and purchase the Commercial Buyout Deed ($10,000) via the Laptop Hub to establish market dominance.

### Tone & Setting
**Suburban Commercial Realism with Satirical Rivalry.** Core retail and lab interactions are rendered with realistic lighting and physical feedback. The narrative layer introduces light, satirical corporate rivalry (underhanded sabotage, street-level graffiti, hiring bouncers, and shady backroom contacts).

---

## 2. Macro Game Loop

The operational structure follows a daily cycle divided into three distinct phases:

* **Morning Phase (Preparation & Maintenance):** Delivery boxes spawn at the storefront entrance while rival graffiti may appear on exterior walls. The player stocks displays, cleans graffiti, and arranges store furniture. The phase remains active until the player manually flips the door sign to "OPEN", granting full control over preparation time. Uncleaned graffiti at the moment of opening carries over into store hours as a patience penalty.
* **Open Shop Phase (Real-time Operations & Service):** Customers spawn based on current Reputation level. The player manages customer queues, seating, and patience meters while executing station minigames (Snellen Eye Test, Lens Cutter, Repair Bench). Real-time stock ordering and price adjustments remain accessible via the Laptop. The phase ends automatically when the closing time clock (~8–10 real minutes) reaches zero.
* **Night Phase (Management, Planning & Sabotage):** An untimed exploration phase. The player uses the Laptop Hub for financial reviews, stock procurement, rival intelligence monitoring, and price optimization. Free-form furniture placement is available in holographic mode. The player can exit into the 3D Exterior Zone to conduct rival shop reconnaissance and street sabotage. Interacting with the Office Bed saves the game and advances to the next day.

### Daily Phase Rules Matrix

| Operational Dimension | Morning Phase | Open Shop Phase | Night Phase |
| :--- | :--- | :--- | :--- |
| **Time Limit** | Soft Untimed (Player-controlled sign) | Hard Timed (~8–10 real minutes) | Fully Untimed (Free exploration) |
| **Customer AI Spawns** | Inactive | Active (Gated by Rep & Bouncers) | Inactive |
| **Minigame Stations** | Maintenance only (Graffiti cleaning) | All Stations Active (Exam, Cutter, Repair) | Inactive |
| **Exterior Access** | Immediate Storefront Exterior | Immediate Storefront Exterior | Full District Street Navigation |
| **Phase Conclusion** | Flipping "OPEN" Sign | Operational Clock Expires | Sleeping in Office Bed |

---

## 3. Core Economy & Progression

Satisfied customer transactions and completed repair jobs generate Cash ($) and Reputation (XP). Reinvesting cash funds inventory orders, machine upgrades, shop decorations, and sabotage operations. Increasing Reputation unlocks advanced inventory tiers, machine upgrades, sabotage capabilities, and the final commercial buyout deed.

### Player Wallet ($)
* **Inflow:** Direct customer transactions (frame and lens sales, accessory impulse buys) and repair service fees.
* **Outflow:** Stock procurement, machine tier upgrades, furniture purchases, sabotage action deployment, trespass bribe payments, and final commercial buyout acquisition.
* **Bankruptcy Protection:** The wallet cannot drop below $0.00. If cash reaches $0.00, accessory inventory provides an emergency income floor, while basic plastic frames and clear lenses remain available via credit procurement at a 1.2× cost markup.

### Shop Reputation (XP)
* **XP Gain:** Successful sales (+10 XP), Perfect Fit eye exam calibrations (+15 XP multiplier), completed repairs (+5 XP).
* **XP Penalty:** Customer angry walkout (−15 XP), customer served with active exterior graffiti present (−5 XP per transaction).
* **HUD Display:** A visible progress bar on the top-left HUD displays current level and numerical XP progression.

---

## 4. Inventory & Stock System

Items follow a physical lifecycle: ordered digitally via the Laptop Hub, delivered in cardboard boxes to the storefront entrance, unpacked manually, and placed onto shop display shelves or machine slots.

### Stock Product Catalog

| Item Category | Variant | Base Cost ($) | Suggested Retail ($) | Minigame Requirement | Economic Role |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Frames** | Plastic (Tier 1) | $15.00 | $45.00 | Assembly required | High volume, low margin entry item |
| | Metal (Tier 2) | $35.00 | $85.00 | Assembly required | Balanced mid-game core stock |
| | Acetate (Tier 3) | $60.00 | $160.00 | High-stress cutter assembly | High margin, high fragility risk |
| **Lenses** | Clear (Tier 1) | $10.00 | $30.00 | Lens Cutter Machine | Standard issue prescription glass |
| | Blue-Cut (Tier 2) | $20.00 | $55.00 | Lens Cutter Machine | Mid-tier computer vision lens |
| | Photochromic (Tier 3) | $35.00 | $95.00 | Lens Cutter Machine | Premium light-adaptive lens |
| **Accessories** | Microfiber Cloth | $2.00 | $8.00 | None (Instant sale) | Zero-labor impulse purchase |
| | Cleaning Spray | $3.50 | $12.00 | None (Instant sale) | High percentage margin filler |
| | Hard Shell Case | $4.50 | $15.00 | None (Instant sale) | Premium impulse accessory |

### Physical Box Handling
* Delivery boxes spawn outside the entrance during the Morning Phase.
* Interacting with a box picks it up. Looking at a valid shelf display brings up a placement ghost preview.
* Pressing `[E]` transfers items from the box onto the display unit.
* Boxes left in customer walking lanes trigger AI pathing recalculations. They increase customer patience decay rates by 1.2× if left blocking aisles during the Open Shop Phase.

### Shelf Capacity
Display shelves have a fixed slot capacity (6 slots per standard shelf unit). When all slots are full, no additional items can be placed on that shelf. Players must rearrange or purchase additional shelf units to expand display capacity.

### Out-of-Stock Dispatch Block
The desk dispatch button (which sends a customer to WaitingForGlassesState or to the cutter flow) is greyed out with a **'No Stock'** tooltip if the required frame or lens for a FrameSale customer is not currently shelved. The customer remains at the desk. The player may manually dismiss the customer (no XP penalty) or wait until stock arrives (next morning delivery). If the customer is dismissed due to no stock, no XP penalty applies — it is a stock management failure, not a service failure.

### Delivery Boxes
Delivery boxes are persistent. They are not destroyed at end of Morning Phase. They can be unpacked at any time (Morning or Open Phase). Boxes left blocking customer walking aisles during Open Phase increase patience decay by 1.2× (see Physical Box Handling above).

---

## 5. FPS Interaction & Placement

### Interaction Model
* **Raycast System:** Continuous camera-center raycast (2.5-meter range) identifying objects implementing `IInteractable`.
* **Visual Cues:** Focused interactable objects display a dynamic outline shader and UI context tooltip.
* **Input Keybindings:**
  * `[E]` Context interaction / station lock-in
  * `[F]` Pick up / drop object
  * `[Right Mouse Button]` Cancel / exit station view
  * `[Tab]` Laptop quick-access (when in office)

### Customer Patience Display
Each customer in the shop has a world-space patience ring (colored arc) visible above their head in 3D space. The ring transitions from green → yellow → red as patience decreases. This is the primary patience feedback — no 2D HUD meter for individual customers.

### Spatial Layout and Holographic Placement
During the Night Phase, players can access the Free-Form Furniture Placement mode:
* Selecting furniture from the catalog projects a 3D holographic ghost preview aligned to a 0.25-meter grid.
* Valid locations render green; collisions with walls or existing geometry render red.
* Placing seating units (chairs, benches) creates designated waiting nodes that slow customer patience decay during shop hours.

---

## 6. Customer AI & Patience Engine

Customers spawn at the storefront entrance during the Open Shop Phase and evaluate available seating. If chairs are available, the customer enters a seated waiting state with standard patience decay. If no chairs are free, the customer stands in an aisle node, doubling their patience decay rate. When called, the customer queues at the service counter and locks into station interaction; their patience keeps draining in real time during minigames (see §7 Snellen Eye Test and decision D8). Successful service completion awards revenue and Reputation XP before the customer exits. If patience reaches 0% at any point, the customer leaves angry, deducting Reputation XP.

### Dynamic Patience Decay Formula

Base customer patience pool is $100$ units. The real-time decay rate $D_{\text{current}}$ (units/second) is calculated as:

$$D_{\text{current}} = D_{\text{base}} \times M_{\text{posture}} \times M_{\text{graffiti}} \times M_{\text{bouncer}}$$

Where:
* $D_{\text{base}} = 2.0\text{ units/sec}$ (Default 50-second patience lifespan).
* $M_{\text{posture}} = 1.0$ if Seated, $2.0$ if Standing in aisle.
* $M_{\text{graffiti}} = 1.5$ if exterior wall has uncleaned graffiti, $1.0$ if clean.
* $M_{\text{bouncer}} = 1.0$ (Bouncers reduce spawn volume rather than patience speed).

### Glasses Service Patience Rules

* **WaitingForGlassesState:** Customer patience is **fully paused** from the moment they enter WaitingForGlassesState until glasses are placed in the bowl (success) or they leave. The only active timer pressuring the player is the Open Shop clock.
* **Closing-Time Drain:** When the Open Shop clock hits 0, a **60-second grace window** begins. After the grace window, any customer still in WaitingForGlassesState has their patience resumed at **2× base decay rate** (closing-time accelerated drain). If patience hits 0, the customer leaves angry (−15 XP).
* **Desk single-occupancy:** The desk station is single-slot. A new customer cannot be processed at the desk while one is in WaitingForGlassesState. New customers wait in the seating area.

---

## 7. Minigame Architecture

### Snellen Eye Test
* **Design Intent:** A short multi-step procedure in which every action is an informed decision under pressure — listen, scroll in detents, lock it before their attention runs out. The session never starts in focus, and direction must always be knowable from feedback.
* **Station:** Exam Chair & Phoropter.
* **Mechanism:** The player looks through the phoropter eyepieces. Scrolling the mouse wheel adjusts the lens focal distance ($F_{\text{current}}$, float $0.00$ to $10.00$).
* **Visual & Audio Feedback:** A custom HLSL Depth-of-Field shader blurs or sharpens the Snellen wall chart texture in real-time based on $|F_{\text{current}} - F_{\text{target}}|$. The customer provides audio cues ("Extremely blurry...", "Getting clearer...", "Perfect!").
* **Focal Alignment Tolerances:**
  * **Out of Range:** $|F_{\text{current}} - F_{\text{target}}| > 0.25$ yields a blurry chart and negative customer feedback.
  * **Standard Tolerance:** $|F_{\text{current}} - F_{\text{target}}| \le 0.25$ clears the chart and generates a prescription record on the CustomerRequest object.
  * **Perfect Fit Target:** $|F_{\text{current}} - F_{\text{target}}| \le 0.02$ yields crisp focus, registering a Perfect Fit alongside a 1.5× sale price multiplier and 1.5× XP bonus.

#### Cancel Mid-Exam
If the player presses `[RMB]` to cancel mid-exam, the exam is cancelled. The customer returns to the desk waiting state. Their patience resumes at normal rate. A flat patience penalty is applied per D8. The player can start the exam again.

#### Patience Hits 0 During Exam
If customer patience reaches 0 during the Snellen exam, the customer stands up and leaves angry (angry walkout, −15 XP). The Snellen exam station is freed. No partial prescription is saved.

#### Non-Prescription Customers
Customers requesting fashion frames (frames only, no lens prescription) skip the Snellen exam entirely and go directly to the desk bowl flow — player fetches frame, places in bowl → transaction completes. Only customers requesting prescription lenses (clear, blue-cut, photochromic) require the Snellen exam.

#### Sloppy Exam Consequence
A player who locks inaccurate diopter values generates a prescription with those values recorded on the CustomerRequest. The customer accepts the glasses (they match the measured values). No Perfect Fit bonus is awarded. The sale price is at the base (lower) rate. No rejection occurs.

---

### Lens Cutter Machine
* **Station:** Optical Lab Workbench.
* **Prescription Data:** The active desk order's OD/OS values, required frame type, and required lens type are displayed on the Desk UI and stored on the CustomerRequest object. No physical prescription token is created or carried.

#### Stage 1 — Load
The player places a raw Frame and an uncut Lens into the cutter's two input slots. Either item can be removed and swapped freely at any time **before** confirming. There is no time pressure at this stage.

#### Stage 2 — Cut (confirm with `[E]`)
Once the player presses `[E]` to confirm, the stress-meter mini-game runs. The machine cuts the lens edges to fit the frame outline. Cutting generates real-time mechanical stress $S(t)$ ($0\%$ to $100\%$):

$$\frac{dS}{dt} = R_{\text{cut}} \times C_{\text{material}} - K_{\text{cooling}}$$

Where:
* $R_{\text{cut}} = 15.0\%/\text{sec}$ at normal speed, $5.0\%/\text{sec}$ when holding `[Space]` to damp speed.
* $C_{\text{material}} = 1.0$ (Plastic), $1.4$ (Metal), $2.2$ (Acetate).
* $K_{\text{cooling}} = 8.0\%/\text{sec}$ (Tier 1 Machine), $14.0\%/\text{sec}$ (Tier 2 Machine).

**Shatter Probability:** $P_{\text{shatter}}$ triggers if $S(t) > 75\%$:

$$P_{\text{shatter}} = \frac{S(t) - 75}{100}$$

#### Cut Outcomes
* **Success:** A finished `GlassesItem` is output. The frame and lens are consumed. The player carries it to the desk bowl.
* **Shatter (lens destroyed):** Only the lens is lost. The frame is returned to the player. The player fetches a new lens from the shelf and retries. There is **no limit on retries** — retries cost lens stock only.

#### Wrong-Combo Cut
If the player cuts the wrong frame+lens combination (does not match the active desk order), the glasses are assembled but will not satisfy the customer when placed in the bowl. The wasted lens is consumed. No additional penalty applies beyond the material cost.

#### Cutter Clears at End of Day
Any frame or lens left in the cutter input slots when the player sleeps (saves) are automatically returned to the stock shelf. No items persist in the cutter across days.

---

### Repair Bench
* **Station:** Service Bench.
* **Mechanism:** Serves walk-in repair customers via one of three randomized micro-tasks:
  1. **Loose Screw:** Hold `[E]` to fill a circular progress meter. Releasing inside the green zone secures the frame temple.
  2. **Bent Frame:** An indicator needle oscillates horizontally across a dial. Press `[Space]` when the needle aligns with the center target zone.
  3. **Broken Arm:** Drag-and-drop the correct replacement arm asset from the bench tray onto the highlighted hinge socket.
* **One Attempt Per Visit:** The player gets exactly one attempt per repair mini-game task per customer visit. If the attempt fails, the customer leaves unrepaired — no payment, −5 XP. They do not get a second chance in the same visit.
* **Patience Drains During Repair:** Customer patience drains at normal rate while the player is performing the repair mini-game. The repair mini-game must be completed before patience hits 0. If patience hits 0 during the repair mini-game, the customer leaves angry (−15 XP).

---

## 8. Sabotage System

Sabotage flows dynamically between competitors: players infiltrate rival premises or block doors during the Night Phase to drain rival Vitality. In retaliation, rivals deploy graffiti or bouncers against the player's store when their Vitality drops below key thresholds.

### Incoming Rival Sabotage
* **Graffiti Vandalism:** Applied to the store's exterior walls overnight. Increases customer patience decay rates by 1.5× until scrubbed during the Morning Phase using a sponge tool.
* **Rival Bouncer:** A hired guard stands outside the player's shop entrance **during the Open Shop Phase only**, reducing overall customer spawn volume by 50% until countered by paying a Shady Contact ($150.00) via the Laptop Hub. The bouncer does **not** interfere with Night Phase movement. The player can exit via the back of the shop during the Night Phase regardless of a rival bouncer.

### Outgoing Player Sabotage
Executed during the Night Phase by exploring the 3D Exterior Zone:

| Sabotage Action | Unlock Requirement | Operation Cost ($) | Vitality Impact on Rival | Detection Risk |
| :--- | :--- | :--- | :--- | :--- |
| **Spray Paint Facade** | Reputation Level 2 | $25.00 | −10% Vitality | Low (10% Base Catch Chance) |
| **Block Entrance** | Reputation Level 3 | $50.00 | −20% Vitality | Medium (25% Base Catch Chance) |
| **Lab Machine Tampering** | Reputation Level 5 | $120.00 | −35% Vitality | High (45% Base Catch Chance) |
| **Commercial Buyout** | Max Level + 0% Rival Vitality | $10,000.00 | Permanent Shop Elimination | Zero (Legal Acquisition) |

### Trespass & Detection Mechanics
Infiltrating rival premises during the Night Phase triggers security detection checks:
* If detected by night watchmen, the player is confronted and prompted for a Bribe Payment. The bribe scales dynamically to **30% of the player's current wallet balance** (minimum $50). If the player has $0, police impose the penalty (−50 Reputation XP) without seizing funds (wallet is already at $0). The wallet cannot go below $0 (bankruptcy protection applies).
* **Bribe Failure Penalty:** If the player cannot afford the minimum bribe, police issue a public penalty (−50 Reputation XP). Inventory stock and machine upgrades remain unaffected.

---

## 9. Rival Shop System

### Rival State & Vitality Engine
Rival businesses exist as physical storefronts in the Exterior Zone map. Each rival possesses a hidden Vitality Score ($0\%$ to $100\%$).
* **Natural Recovery:** Rivals recover $+5\%$ Vitality per in-game day if no sabotage is conducted against them, requiring sustained pressure.
* **Vitality Milestones:**
  * **100%–51% Vitality:** Normal commercial operations; active sabotage attacks against the player.
  * **50%–26% Vitality:** Distressed storefront visual state; reduced sabotage frequency against the player.
  * **25%–1% Vitality:** Boarded windows; rival sabotage disabled entirely.
  * **0% Vitality:** Storefront condemned; vulnerable to final Commercial Buyout.

---

## 10. The Laptop Hub

The Laptop Hub serves as the central administrative interface, structured into four accessible navigation tabs:

1. **Stock Order Tab:** Catalog browsing for frames, lenses, and accessories. Displays stock unit pricing, inventory levels, and unlocked items. Placed orders spawn as physical delivery boxes the following morning.
2. **End-of-Day Report:** Summarizes total revenue, gross profit, stock costs, satisfied customer counts, walkouts, and net Reputation XP gained.
3. **Rival Intel Tab:** Displays active rivals, estimated Vitality bars, active incoming sabotages, and buyout options.
4. **Pricing Matrix Tab:** Allows real-time price adjustments for all stock categories. Changes take effect **immediately** for all future transactions in the current session. The suggested retail price is displayed alongside the custom slider for reference.

---

## 11. Economy Balancing Framework

### Mathematical Model

#### Target Daily Gross Revenue
Target daily revenue $R_{\text{target}}$ at Reputation Level $L$ is modeled as:

$$R_{\text{target}}(L) = R_{\text{base}} \times (1 + \gamma)^{L - 1}$$

Where $\gamma = 0.45$ and $R_{\text{base}} = 150.00$.

Calculated daily gross revenue targets across progression tiers yield:
* **Level 1 Target:** $150.00
* **Level 2 Target:** $217.50
* **Level 3 Target:** $315.38
* **Level 4 Target:** $457.29
* **Level 5 Target:** $663.08
* **Level 6 Target:** $961.46

#### Upgrade Pricing and Time-To-Value (TTV)
Upgrade cost $C_{\text{upgrade}}$ for progression gates is calculated based on expected net daily income $I_{\text{net}}$ and a designated TTV target in days:

$$C_{\text{upgrade}} = I_{\text{net}} \times \text{TTV}_{\text{days}}$$

Where $\text{TTV}_{\text{days}} \in [2.5, 4.0]$.

#### Item Pricing and Conversion Probability
Setting a retail price $P_{\text{retail}}$ relative to suggested price $P_{\text{suggested}}$ alters the customer purchase conversion probability $P_{\text{buy}}$:

$$P_{\text{buy}} = \max\left(0, 1.0 - 0.5 \times \left(\frac{P_{\text{retail}} - P_{\text{suggested}}}{P_{\text{suggested}}}\right)\right)$$

If $P_{\text{retail}} > 2 \times P_{\text{suggested}}$, conversion drops to $0\%$.

### Master Economic Balance Matrix

| Level | Rep XP Required | Target Daily Traffic | Daily Gross Target ($) | Daily Net Target ($) | Major Upgrade Gate ($) | Sink/Source Ratio |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **1** | 0 XP (Start) | 6 Customers | $150.00 | $85.00 | Metal Frames: $250.00 | 0.43 |
| **2** | 300 XP | 10 Customers | $217.50 | $130.00 | Lens Cutter T2: $450.00 | 0.40 |
| **3** | 800 XP | 14 Customers | $315.38 | $195.00 | Acetate Frames: $680.00 | 0.38 |
| **4** | 1,600 XP | 18 Customers | $457.29 | $285.00 | Repair Bench T2: $1,000.00 | 0.37 |
| **5** | 3,000 XP | 24 Customers | $663.08 | $420.00 | Photochromic: $1,500.00 | 0.36 |
| **6 (MAX)** | 5,000 XP | 30 Customers | $961.46 | $610.00 | Final Buyout: $10,000.00 | 0.36 |

---

## 12. Data Persistence & Save System

### Save Logic & Serialization Trigger
* **Auto-Save Trigger:** Occurs when interacting with the Office Bed to conclude the Night Phase.
* **File Location:** `%APPDATA%/LocalLow/[StudioName]/OpticalShopSimulator/save_slot_01.json`
* **Lens Cutter Slot Handling:** Lens cutter input slots are **not** persisted. At save time, any frame or lens loaded in the cutter is returned to stock before the save is written.

### Master JSON Data Schema

```json
{
  "save_version": "1.0.0",
  "timestamp": "2026-03-30T22:15:30Z",
  "day_count": 14,
  "economy": {
    "wallet_balance": 1245.80,
    "reputation_xp": 1850,
    "reputation_level": 4
  },
  "shop_state": {
    "exterior_graffiti_active": false,
    "active_rival_bouncer": false,
    "door_sign_open": false
  },
  "pricing_matrix": {
    "frames": {
      "plastic": 45.00,
      "metal": 85.00,
      "acetate": 160.00
    },
    "lenses": {
      "clear": 30.00,
      "blue_cut": 55.00,
      "photochromic": 95.00
    },
    "accessories": {
      "cloth": 8.00,
      "spray": 12.00,
      "case": 15.00
    }
  },
  "inventory_boxed": [
    { "item_id": "frame_metal", "quantity": 10 },
    { "item_id": "lens_bluecut", "quantity": 15 }
  ],
  "inventory_shelved": [
    { "display_id": "shelf_unit_01", "slot_index": 0, "item_id": "frame_plastic" },
    { "display_id": "shelf_unit_01", "slot_index": 1, "item_id": "frame_metal" }
  ],
  "furniture_placements": [
    { "asset_id": "chair_waiting_leather", "pos_x": 3.25, "pos_y": 0.00, "pos_z": 1.50, "rot_y": 90.0 },
    { "asset_id": "display_rack_deluxe", "pos_x": -1.50, "pos_y": 0.00, "pos_z": 4.00, "rot_y": 180.0 }
  ],
  "machine_tiers": {
    "lens_cutter_tier": 2,
    "repair_bench_tier": 1
  },
  "rival_shops": [
    { "rival_id": "rival_optics_plus", "vitality": 45, "is_eliminated": false },
    { "rival_id": "rival_vision_corp", "vitality": 100, "is_eliminated": false }
  ]
}
```

---

## 13. Unlock Matrix

Progression moves linearly from Level 1 (Plastic Frames & Clear Lenses) through intermediate machine and stock tiers to Level 6 (Commercial Buyout Contract & Market Dominance).

### Full Game Unlock Schedule

| Level | XP Threshold | Stock Unlocked | Machine Upgrades | Rival System Events | Sabotage Unlocked |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **1** | 0 XP | Plastic Frames, Clear Lenses, Cloths | Cutter T1, Bench T1 | Tutorial introduction | None |
| **2** | 300 XP | Metal Frames, Cleaning Sprays | — | Rival #1 Spawns | Spray Paint Facade |
| **3** | 800 XP | Blue-Cut Lenses, Hard Cases | Lens Cutter T2 | Rival #1 Sabotage Active | Block Entrance |
| **4** | 1,600 XP | Acetate Frames | Repair Bench T2 | — | — |
| **5** | 3,000 XP | Photochromic Lenses | — | Rival #2 Spawns | Lab Machine Tampering |
| **6 (MAX)** | 5,000 XP | Commercial Buyout Contract | All Machines Maxed | Final Buyout Eligible | Commercial Buyout Deed |

---

## 14. Exterior Zone

### Environment Layout
The Exterior Zone is a self-contained 3D urban commercial street accessible via the storefront entrance.
* **Player's Boutique:** Center storefront featuring interactable exterior walls, display windows, and door sign.
* **Rival Storefronts:** Physical buildings situated along the street block that update visually based on Vitality states.
* **Street Navigation:** Constrained by sidewalk boundaries. Includes streetlights, parked vehicles, and night watchmen NPCs patrolling rival properties during the Night Phase.

---

## 15. Scope & Risk Register

| Feature / System | Complexity | Development Risk | Mitigation Strategy |
| :--- | :--- | :--- | :--- |
| **HLSL Snellen Shader** | Medium | Depth-of-field shader rendering issues | Utilize Unity Universal Render Pipeline (URP) Volume DoF overrides. |
| **Grid Furniture Placement** | Medium | Physics overlap bugs | Implement rigid AABB bounds checking prior to transform instantiation. |
| **NavMesh Customer AI** | Medium | Pathing bottlenecks | Pre-bake NavMesh nodes; use strict queue waypoint arrays. |
| **Rival Vitality Pipeline** | Low | Systemic balance oversights | Centralize all vitality parameters in a single ScriptableObject data asset. |
| **JSON Serialization** | Low | Data corruption on force quit | Write to temporary `.tmp` file first, then execute atomic replacement. |
| **3D Exterior Street Zone** | Medium | Art asset creation overhead | Utilize modular urban street kit assets; constrain scene boundaries. |

---

## 16. Decision Log

| ID | Decision Item | Selected Architecture | Rejected Alternatives | Design Rationale |
| :--- | :--- | :--- | :--- | :--- |
| **D1** | Opening Mechanics | Manual "OPEN/CLOSED" Door Sign | Automated Morning Clock | Grants full player agency over store readiness and stocking time. |
| **D2** | End Condition | Commercial Buyout Contract | Physical Explosive Bomb | Aligns the climax with the entrepreneur fantasy while preserving rival competition. |
| **D3** | Trespass Consequence | Bribe Payment / Cash Seizure | Action Cancellation Only | Imposes meaningful stakes without destroying physical equipment assets. |
| **D4** | Lens Shatter Mechanics | Interactive Stress Meter | Pure Probability Roll | Grants player agency through real-time risk management. |
| **D5** | Repair Failures | Zero Payment / Unrepaired Return | Material Destruction | Maintains operational consequences while respecting player time investment. |
| **D6** | Pricing Access | Integrated Laptop Hub Tab | Individual Shelf Tag Placement | Centralizes economic tuning into a streamlined management interface. |
| **D7** | Data Persistence | Night-Phase Sleep Auto-Save | Continuous Checkpoints / Manual Saves | Preserves operational stakes per in-game day. |
| **D8** | Exam Stakes & Cancellation | Cancel costs 10% of remaining patience and the customer remains seated; during the exam, patience drains in real time (no pause) plus a fixed cost per wheel detent | Patience Paused During Minigame / Immediate Angry Walkout on cancel | Keeps cancellation flexible while making fumbling costly — the test must be won by skill under pressure. |
| **D9** | Cutter Background Execution | Asynchronous Cutting with Dynamic Smoke Particle Feedback | Locked-in Modal Minigame | Enables true multitasking, environmental spatial awareness, and optical lab atmosphere. |
| **D10** | Prescription Transfer | ~~Physical `PrescriptionTicketItem` Token Passing~~ **REVOKED — see D16** | Virtual HUD Clipboard Sync | Superseded by D16. |
| **D11** | Exam Structure | Two-step exam, OD then OS; each eye locked explicitly with `[E]`, no undo after locking | Single-Dial One-Shot Measurement / Auto-Advance on Perfect Focus | A multi-step procedure feels like a real clinical exam; each lock is a committed decision that raises the stakes. |
| **D12** | Eye Test Input | Mouse wheel in 0.25 D detents with live diopter readout; dial span −12 … +8 D (replaces drag and the old 0.00–10.00 float) | Continuous Drag / Free-Float Slider | Discrete audible steps match real phoropter clicks and quarter-diopter prescriptions, preventing accidental micro-adjustments. |
| **D13** | In-Test Stakes | Shared patience-based attention budget: patience drains in real time during the exam plus a fixed cost per wheel detent | No In-Test Stakes (Free Fumbling) / Separate Focus Meter | Reuses the existing patience system to create time pressure without inventing new mechanics. |
| **D14** | Precision Model | Quarter-diopter grid: targets quantized to 0.25 D; Perfect Fit = exact match on both eyes | Analog ±0.02 Window / Code's ±0.1 Tolerance | Makes "perfect" a well-defined skill goal reachable by detent input rather than floating-point luck. |
| **D15** | Prescription Ticket Data | Ticket records the player-measured OD/OS values, not the hidden target | Record Hidden Answer | Exam outcomes actually shape downstream lens cutting — sloppy exams have real consequences in crafting. |
| **D16** | Prescription Ticket Removal | Virtual prescription on CustomerRequest (Desk UI shows OD/OS/frame/lens) | Physical PrescriptionTicketItem token (D10, revoked) | No-inventory game cannot support a physical token that must be carried, placed, and consumed — virtual data on the customer object achieves the same effect without blocking the player. |
| **D17** | Lens Cutter Interaction Model | Load-then-Confirm two-stage flow: free slot manipulation before [E] confirm; only the lens is lost on shatter; unlimited retries | Single-step instant-cut / ticket-gated cut | Separates the "set up the job" phase from the "commit to the cut" phase, eliminating accidental wrong-combo cuts while preserving the stress-meter challenge. |
| **D18** | Out-of-Stock Dispatch Block | Desk dispatch button greyed out with 'No Stock' tooltip | Dispatch allowed then fail mid-flow | Surfaces the stock-shortage information BEFORE the player commits the customer to WaitingForGlassesState, preventing an unrecoverable mid-flow failure. |
| **D19** | Closing-Time Grace Window | 60-second grace window after shop clock hits 0; then 2× patience drain begins | Instant patience drain at clock-zero / Day ends immediately regardless of active jobs | Prevents instant punishment at the exact second the clock hits zero while still creating meaningful closing-time pressure. |
| **D20** | Bribe Scaling | Dynamic: 30% of current wallet (min $50) | Fixed $200 bribe | A fixed bribe can be unpayable on low-cash days, turning a 'light challenge sim' moment into a game-breaking loss. Scaling preserves stakes without soft-locking. |
| **D21** | Repair Attempt Limit | One attempt per visit; fail = leave unrepaired, −5 XP | Unlimited retries / Two retries | Matches 'light challenge sim' tone — one chance per visit creates tension without repetitive punishment loops. |
| **D22** | Non-Prescription Customers | Fashion-frame customers skip Snellen exam; go directly to desk bowl flow | All customers require Snellen exam | Variety in customer request types reduces exam fatigue and rewards shelf stocking strategy for accessory/fashion frame sales. |
