# 🕶️ Optical Shop Simulator — Gameplay Design Document (GDD)

> **Version:** 0.3 (In Review — Pricing System Added)  
> **Author:** Solo Dev  
> **Engine:** Unity 3D — First Person  
> **Scope:** 6-month solo development  
> **Status:** 🟡 In Review  

---

## 📑 Master Index

| # | Section | Status |
|---|---------|--------|
| [1](#1-game-overview) | Game Overview | ✅ Defined |
| [2](#2-macro-game-loop) | Macro Game Loop | ✅ Defined |
| [3](#3-core-economy--progression) | Core Economy & Progression | ✅ Defined |
| [4](#4-inventory--stock-system) | Inventory & Stock System | ✅ Defined |
| [5](#5-fps-interaction--placement) | FPS Interaction & Placement | ✅ Defined |
| [6](#6-customer-ai--patience-engine) | Customer AI & Patience Engine | ✅ Defined |
| [7](#7-minigame-architecture) | Minigame Architecture | ✅ Defined |
| [8](#8-sabotage-system) | Sabotage System (Rivals + Player) | ✅ Defined |
| [9](#9-rival-shop-system) | Rival Shop System | ✅ Defined |
| [10](#10-the-laptop-hub) | The Laptop Hub (Night Phase) | ✅ Defined |
| [11](#11-economy-balancing-framework) | Economy Balancing Framework | 🟡 TBD (methodology only) |
| [12](#12-data-persistence--save-system) | Data Persistence & Save System | ✅ Defined |
| [13](#13-unlock-matrix) | Unlock Matrix | ✅ Defined |
| [14](#14-exterior-zone) | Exterior Zone (World Map) | ✅ Defined |
| [15](#15-scope--risk-register) | Scope & Risk Register | ✅ Defined |
| [16](#16-decision-log) | Decision Log | ✅ Defined |

---

## 1. Game Overview

### Concept

A first-person 3D optical shop simulator. The player owns and operates an eyewear shop in a shared commercial district. The goal is to build the most efficient and prestigious optical shop while systematically sabotaging and ultimately eliminating all rival shops in the area.

### Primary Player Fantasy

**Entrepreneur.** The player feels the satisfaction of building a business from scratch — managing stock, upgrading machinery, satisfying customers, and outmaneuvering competitors through both honest commerce and escalating sabotage.

### Win Condition

- **Primary:** Reach **maximum Reputation level** (full Unlock Matrix completed).
- **Secondary:** Purchase and deploy a **Bomb** to permanently destroy every rival shop on the map.
- The game ends when both conditions are met.

### Tone & Setting

**Casual and fun-first.** The game targets casual players — it should feel light, accessible, and satisfying rather than demanding or stressful. The absurdist elements (rival sabotage, shady contacts, bombing shops) are intentionally leaning into comedy. Depth comes from the entrepreneurial strategy layer, not from execution difficulty.

> **Design Principle:** If a mechanic feels like work rather than fun, it needs to be simplified or made optional. Fun is the primary filter for every design decision.

### Scope Note
>
> **⚠️ 6-month solo development.** All features in this GDD are **MVP-scoped**. The Scope & Risk Register (Section 15) flags everything that risks timeline overrun.

---

## 2. Macro Game Loop

The game runs on a **daily cycle** divided into three sequential phases. Data persists across all phases via the Core Economy & State systems. Each in-game day is a single loop iteration.

```
┌───────────────────────────────────────────────────────┐
│                 MORNING PHASE (Real-time Timed)       │
│  Duration: ~2–3 real minutes (TBD via playtesting)   │
│                                                       │
│  • Deliveries arrive at the door                      │
│  • Rival Graffiti appears on exterior (if active)     │
│  • Player CAN clean graffiti (but is not forced to)   │
│  • Phase ends automatically when timer hits 0         │
│  • ⚠️ Uncleaned graffiti PERSISTS into Open Phase     │
│    → affects customer patience all day                │
└──────────────────────────┬────────────────────────────┘
                           │
                           ▼
┌───────────────────────────────────────────────────────┐
│                OPEN SHOP PHASE (Real-time Timed)      │
│  Duration: ~8–12 real minutes (TBD via playtesting)  │
│                                                       │
│  • Customers spawn and navigate the shop              │
│  • Player manages patience via fast service           │
│  • Minigames triggered at stations                    │
│  • Rival Bouncer active (if deployed): -50% spawns    │
│  • New deliveries can still arrive mid-phase          │
│  • Player can place stock orders from the Laptop      │
│    mid-phase (arrives next morning)                   │
│  • Phase ends at closing time automatically           │
└──────────────────────────┬────────────────────────────┘
                           │
                           ▼
┌───────────────────────────────────────────────────────┐
│                 NIGHT PHASE (Untimed, Free-form)      │
│                                                       │
│  • Use Laptop: order stock, view report, check rivals │
│  • Free-form furniture placement (holographic mode)   │
│  • Travel to Exterior Zone to sabotage rival shops    │
│  • Phase ends when player manually "goes to sleep"    │
└──────────────────────────┬────────────────────────────┘
                           │
                           ▼
          ┌────────────────────────────┐
          │ AUTO-SAVE → Day +1 begins  │
          └────────────────────────────┘
```

### Phase Rules Summary

| Phase | Timed? | Player-Ended? | Key Constraint |
|-------|--------|---------------|----------------|
| Morning | Yes (real clock) | **No (auto-ends)** | Graffiti not cleaned persists into Open Phase |
| Open Shop | Yes (real clock) | No (auto-closes) | Service + mid-phase stock management |
| Night | No | Yes (sleep) | Free exploration + planning |

> **Design Note — Morning Graffiti:** The Morning Phase ending automatically (not by player action) is a deliberate design choice. If the player prioritizes stocking shelves over cleaning graffiti, they pay the price all day with accelerated patience decay. This is a **meaningful daily trade-off**, not a punishment.

---

## 3. Core Economy & Progression

The backbone of the game. All other systems feed into and draw from this.

### 3.1 Player Wallet ($)

- **Source:** Successful customer transactions, repair jobs.
- **Sink:** Stock orders, machine upgrades, furniture, sabotage actions, counter-sabotage payments, **Bomb purchase (max tier)**.
- **Floor:** The wallet cannot go negative. If the player can't afford stock, they cannot open with full inventory.

### 3.2 Shop Reputation (XP)

- **Earned by:**
  - Customer exits satisfied (+Rep)
  - "Perfect Fit" bonus on Snellen Eye Test (+Rep multiplier)
  - Repair Bench jobs completed (+small Rep)
- **Lost by:**
  - Customer patience hits 0% (walks out angry) (−Rep)
  - Active Graffiti not cleaned (ongoing −Rep modifier per customer served dirty)
  - Rival sabotage effects (indirect Rep drain)
- **Display:** A visible HUD bar or level indicator in the shop.

### 3.3 The Unlock Matrix

Reputation level gates all major content. This is the **progression spine** of the game.

| Level | Unlock |
|-------|--------|
| 1 | Starting loadout: Plastic Frames, Basic Clear Lenses, Manual Lens Cutter |
| 2 | Metal Frames unlock; Rival #1 appears on map |
| 3 | Blue-Cut Lens unlock; Lens Cutter Tier 2 (faster, lower shatter chance) |
| 4 | Premium Acetate Frames; Repair Bench Tier 2 (extra repair type) |
| 5 | Photochromic Lenses; Rival #2 appears on map |
| MAX | **Bomb unlocked**; final prestige tier of all machines |

> **Design Note — Rival Appearances vs. Rival Sabotage Events:**
>
> - **Rival appearances** (new shops showing up) are tied to Reputation milestones — a structural event.
> - **Rival sabotage events** (graffiti, bouncer) are **random** — they can occur at any time once a rival exists.
> - The **type** of sabotage available to a rival scales with: (a) total number of active rivals, and (b) player's current Reputation level. Higher stakes = more aggressive rival behavior.

---

## 4. Inventory & Stock System

Manages all physical and digital assets. Items flow through three states:

```
IN-TRANSIT (Ordered via Laptop) → BOXED (Delivered to door) → ON SHELF (Sellable)
```

### 4.1 Item Categories

#### Frames

| Material | Tier | Notes |
|----------|------|-------|
| Plastic | 1 | Cheapest, highest volume |
| Metal | 2 | Mid-range margin |
| Premium Acetate | 3 | Highest margin, fragile to Lens Cutter shatter |

*Shapes:* Square, Round, Aviator (cosmetic variation, affects Prescription Ticket pairing UI)

#### Lenses

| Type | Tier | Notes |
|------|------|-------|
| Clear | 1 | Standard |
| Blue-Cut | 2 | Unlocked at Rep 3 |
| Photochromic | 3 | Unlocked at Rep 5, highest price |

#### Accessories

- Microfiber cloths, cleaning sprays, cases.
- **Design role:** High-margin, zero-minigame items. Impulse purchases at counter. Counter-balances cash flow in slow days.
- **Decorator Items:** Certain shop decorations (display signs, potted plants, award plaques) increase the **random probability** of customers spontaneously purchasing accessories. This creates a passive income optimization system — spend money on aesthetics, earn more on impulse buys.

### 4.2 Box Handling (FPS Physical Flow)

1. Delivery boxes appear at the front door each Morning Phase.
2. Player physically picks up a delivery box. This opens a **Box Interface** (UI) where the player can select a specific item type contained within that box.
3. While holding the box and having an item selected, the player aims at a valid position on a shelf and presses [E] to place the item physically on the shelf.
4. Boxes cannot be left in walkways — they block customer pathing. This creates light time pressure in the Morning Phase.

---

## 5. FPS Interaction & Placement

The mechanical bridge between the player and the 3D shop world.

### 5.1 Core Interaction Model

- **Raycast Selector:** Detects `IInteractable` objects in player's crosshair.
- **[E] Key:** Context-sensitive — opens station UI, picks up object, or triggers action.
- **Interaction Highlight:** A subtle outline or tooltip appears on the focused interactable.

### 5.2 Interactable Stations

| Station | Trigger | Opens |
|---------|---------|-------|
| Exam Chair + Phoropter | Customer requests eye exam | Snellen Eye Test minigame |
| Lens Cutter Machine | Player initiates with materials | Lens Cutter minigame |
| Repair Bench | Walk-in customer arrives | Repair Bench minigame |
| Laptop | Player approaches | Laptop Hub UI |
| Delivery Box | Morning Phase | Pick-up action |
| Shelf | Holding a box | Stock action |
| OPEN Sign | Morning Phase | Transitions to Open Shop Phase |
| Bed/Exit | Night Phase | Triggers auto-save + new day |

### 5.3 Free-Form Furniture Placement (Night Phase Only)

- Activated via a dedicated UI button during Night Phase.
- Player selects furniture from a catalog (Shelf, Counter, Chair, Display Unit).
- A **holographic ghost preview** of the object renders in the world.
- **Collision check:** Ghost turns red if overlapping geometry or existing furniture.
- On confirm (E), the 3D asset spawns and its transform is written to the **JSON save file**.
- Chairs directly affect Customer Patience decay rate — more chairs = slower decay for seated customers.

---

## 6. Customer AI & Patience Engine

An automated state machine that populates the shop and applies real-time pressure.

### 6.1 Customer Spawning

- **Rate:** Driven by current Reputation level. Higher Rep = more customers per session.
- **Bouncer Sabotage modifier:** −50% spawn rate while a Rival Bouncer is active.
- **Spawn point:** Front door (exterior side).

### 6.2 State Machine

```
[SPAWN]
   │
   ▼
[EVALUATE SPACE]
   ├─ Chairs available? → [SIT & WAIT] ──────────────────────────┐
   └─ No chairs? → [STAND & WAIT] (faster patience decay)        │
                                                                  ▼
                                                         [QUEUE FOR COUNTER]
                                                                  │
                                                                  ▼
                                                         [INTERACT WITH PLAYER]
                                                         (triggers minigame or sale)
                                                                  │
                                                                  ▼
                                                            [EXIT SATISFIED]
                                                            (+Rep, +Money)

[PATIENCE → 0%] → [EXIT ANGRY] → (−Rep)  [from any waiting state]
```

### 6.3 Patience Meter

- Visual: A UI slider above the customer's head, visible in 3D world space.
- **Base decay rate:** X units/second (TBD via playtesting).
- **Decay Modifiers (stackable):**

| Condition | Effect |
|-----------|--------|
| No available chairs | 2× decay rate |
| Active Graffiti on shop exterior | 1.5× decay rate |
| Customer is being actively served | Decay paused |
| "Perfect" service at previous station | Small patience refill |

### 6.4 Customer Request Types

| Type | Minigame Triggered | Revenue |
|------|--------------------|---------|
| Eye Exam + Lens Order | Snellen → Lens Cutter | High |
| Frame + Lens (stock pair) | None (direct sale) | Medium |
| Repair Job | Repair Bench | Medium (no material cost) |
| Accessory Purchase | None | Low (instant) |

---

## 7. Minigame Architecture

Minigames are the active **labor layer** of the game. They convert raw materials or damaged items into revenue. All minigames are triggered from specific stations and lock the player into a focused UI context.

### 7.1 The Snellen Eye Test

**Trigger:** Customer requests eye exam at the Exam Chair.  
**Input:** Customer NPC (with hidden target prescription value).  
**Output:** A `PrescriptionTicket` data object `{ MyopiaValue: float, LensType: enum }`.  

**Gameplay:**

- The player looks through a 3D phoropter machine interface.
- Mouse wheel rotates a physical lens dial (continuous float value).
- A Snellen chart texture on the far wall **blurs/sharpens** dynamically based on proximity to the target value (shader-driven).
- The customer gives **audio cues** as the player adjusts: *"Too blurry!" → "Getting better..." → "That's it!"*
- **Stopping within tolerance range:** Standard success → generates Prescription Ticket.
- **Stopping exactly on target:** "Perfect Fit" bonus → multiplied sale price + Reputation bonus.

**Progression Link:** No machine upgrade here — the "skill" is purely player-driven. The difficulty scales via the hidden target range getting narrower at higher Reputation levels.

---

### 7.2 The Lens Cutter Machine

**Trigger:** Player initiates at the machine with correct materials.  
**Input:** `PrescriptionTicket` + `RawLens` (from inventory) + `Frame` (from inventory).  
**Output:** A finished, fitted lens+frame unit ready for sale.  

**Gameplay:**

1. Player places the raw lens into the machine slot (physical interaction).
2. Selects the frame shape on a digital screen interface.
3. Presses a large physical button (3D interactable).
4. A **progress bar** fills while grinding SFX plays.
5. On completion: success → sellable item added to counter.

**Shatter Chance — Stress Meter System:**

- A **Stress Meter** fills during the cutting process (visible on the machine interface).
- The player can **hold a button** to slow the cutting speed, reducing how fast the stress meter rises — but slowing costs real time.
- If the stress meter reaches critical levels, shatter **probability increases** (it's still probabilistic, never guaranteed).
- **Ignoring the meter:** At max stress, there is a meaningful but non-guaranteed shatter chance.
- **Machine Tier Effect:** Higher-tier machines have a slower base stress rise rate, making shatter increasingly unlikely without sacrificing much time. This makes machine upgrades feel valuable and rewarding.
- **Design Principle:** The player always has agency to prevent shatter. The stress meter is a *risk management* layer, not a punishment. This fits the casual-fun tone — skilled players can ignore it most of the time and only intervene on high-stakes cuts.

---

### 7.3 The Repair Bench

**Trigger:** Walk-in customer arrives with a broken item.  
**Input:** Broken item (no material cost to player).  
**Output:** Cash payment + small Rep gain.  

**Gameplay (randomized per visit):** One of three micro-tasks is selected:

| Task | Mechanic |
|------|----------|
| **Loose Screw** | Click and hold [E] on the screw; a circular progress wheel fills. |
| **Bent Frame** | A moving needle oscillates left-right; press [Space] when needle hits the green "sweet spot." |
| **Broken Arm** | Drag-and-drop a matching spare temple arm from a side panel onto the correct frame profile. |

**Progression Link:** Repair Bench Tier 2 (unlocked at Rep 4) adds a 4th repair type (TBD) and reduces the fail-state timer on the needle task.

> ✅ **Resolved:** If the player fails a repair task, the **customer leaves unsatisfied** (no payment, −small Rep) but the item is returned — it is not destroyed. This keeps the consequence meaningful without being punishing, consistent with the casual-fun design tone.

---

## 8. Sabotage System

The dynamic meta-layer that prevents the daily loop from becoming repetitive. Sabotage flows in both directions: **Rivals act on the player's shop, and the player acts on rivals**.

### 8.1 Rival Sabotage (Incoming Threats)

| Rival Action | Gameplay Effect | Player Counter |
|--------------|-----------------|----------------|
| **Spray Graffiti** | +1.5× patience decay rate for all customers; minor Rep drain per customer served | Morning Phase: Click-to-clean interaction on affected wall |
| **Hire Bouncer** | −50% customer spawn rate during Open Phase | Night Phase: Pay Shady Contact via Laptop |

> **Frequency:** Rival sabotage triggers are probabilistic, not daily guaranteed. Probability scales with the Rival's "threat level" (inverse of their health state).

### 8.2 Player Sabotage (Outgoing Attacks)

Performed during the **Night Phase** by traveling to the **Exterior Zone** (Section 14).

Player sabotage actions are **tiered by Reputation unlock**:

| Tier | Action | Effect on Rival | Unlock Condition |
|------|--------|-----------------|------------------|
| 1 | **Spray Paint Rival Shop** | Reduces their customer spawn (mirrored mechanic) | Rep Level 2 |
| 2 | **Block their Door** | Prevents customer entry for one morning | Rep Level 3 |
| 3 | **Enter & Break Machine** | Disables one of their stations for X days | Rep Level 5 |
| MAX | **Deploy Bomb** | Permanently destroys the rival shop (WIN trigger) | Max Tier unlock |

> ✅ **Resolved — Trespass Consequence: Bribe Cost.**
> If the player is caught trespassing in a rival shop, they must **pay a bribe** to avoid further consequences. The bribe amount scales with the action severity (breaking a machine = higher bribe than scouting).
>
> **Can't afford the bribe?** Two simultaneous penalties apply:
>
> - **Wallet is drained to $0** (entire remaining cash confiscated as the bribe)
> - **Reputation penalty** applied (equivalent to a significant number of angry customers leaving)
>
> This makes trespassing a high-risk, high-reward action. Getting caught while near-broke is potentially catastrophic — consistent with the casual/absurdist tone of shady backroom deals gone wrong.

---

## 9. Rival Shop System

### 9.1 Overview

Rival shops are **systemic antagonists**, not narrative characters. They exist as obstacles that scale with the player's success and can be permanently eliminated.

### 9.2 Rival Introduction

- Rivals appear on the **Exterior Zone map** as new shop buildings as the player hits Reputation milestones.
- Each new rival represents a new threat source and a new sabotage target.
- **Rival count:** At least 2 rivals in the MVP (appearing at Rep 2 and Rep 5). Exact count TBD.

### 9.3 Rival State / Health — Vitality System

Each rival shop has a hidden **Vitality score** (0–100%). Player sabotage actions directly drain it.

**Vitality Drain Per Sabotage Action:**

| Sabotage Action | Vitality Drain |
|-----------------|----------------|
| Spray Paint rival shop | −10% |
| Block rival door (one morning) | −20% |
| Enter & break a machine | −35% |

**Vitality Recovery:** +5% per in-game day where no sabotage was applied. This forces **sustained pressure** — you can't drain a rival once and wait. You must keep attacking to prevent them from recovering.

**Vitality Thresholds:**

| Vitality | Rival Behavior | Visual State |
|----------|----------------|-------------|
| 100–51% | Full sabotage activity | Normal shop appearance |
| 50–26% | Reduced sabotage frequency | Visible wear on building |
| 25–1% | Sabotage stops entirely | Boarded windows, rundown exterior |
| 0% | Vulnerable — Bomb can now be deployed | "Condemned" visual state |
| Destroyed | Permanently removed from map | Rubble / empty lot |

> ✅ **Confirmed: Two-Step Elimination.** The Bomb requires Vitality = 0%. Two sabotage strategies emerge naturally: **burst** (Enter & Break = fastest drain at −35%) vs. **sustained low-cost** (Spray Paint daily at −10%, −5% recovery = net −5%/day). This gives the player meaningful strategic choice.

### 9.4 Rival Laptop Intel

On the Laptop, the **"Check Rivals"** screen shows:

- Each rival's name/icon
- Their current Vitality bar (approximate — not exact)
- Active sabotage they've deployed (if the player has discovered it)

---

## 10. The Laptop Hub

Available during the **Night Phase** only. The player approaches the laptop in their back office area and presses [E] to open a full-screen UI.

### 10.1 Sections

| Tab | Function |
|-----|----------|
| **📦 Stock Order** | Browse item catalog; order stock (arrives next morning); manage cash flow |
| **📊 End-of-Day Report** | Today's earnings, customer count, satisfaction rate, Rep gained/lost |
| **🕵️ Rival Intel** | View rival Vitality, active sabotages, threat level |
| **🏷️ Pricing** | Set sell prices for all item categories in your shop |

> **Mid-Phase Laptop Access:** The Laptop is also accessible during the **Open Shop Phase**. Orders placed mid-phase arrive the next morning. This adds a multitasking dimension — the player must balance serving customers with checking stock levels and placing urgent orders.

### 10.2 Stock Order Details

- The catalog is organized by category (Frames / Lenses / Accessories).
- Items above the player's current unlock tier are shown but grayed out.
- Orders placed before "going to sleep" arrive the next Morning Phase as delivery boxes at the door.
- **Cash-flow tension:** Ordering too much stock sinks available capital. No stock = no sales. This is the entrepreneur's core daily puzzle.

### 10.3 Pricing Tab Details

- Displays all item categories currently in the player's inventory.
- Each item has a **price slider or numeric input** to set the sell price.
- **Suggested Price** is shown as a reference (based on material cost + a standard margin).
- The player can price above or below the suggestion:
  - **Overpricing:** Reduces the probability a customer completes a purchase (patience-independent).
  - **Underpricing:** Increases conversion rate but reduces margin.
- Prices are **persistent** — set once, apply until changed. Saved to the JSON file.
- **Accessibility:** Pricing tab is available during both **Open Shop Phase** and **Night Phase** (allows real-time price adjustments mid-day in response to demand).

> **Design Note:** This is the core entrepreneur micro-decision. The player sets prices based on their stock level, their current cash need, and how busy the shop is. High stock + slow day → lower prices to clear inventory. Low stock + busy day → premium pricing.

---

## 11. Economy Balancing Framework

> 🟡 **Status: TBD — no hardcoded values yet. This section defines the methodology for balancing, not the numbers.**

### 11.1 Core Balancing Levers

1. **Daily Revenue Target:** How much money should a "good" day generate? Set a per-tier target (e.g., $150/day at Tier 1, $400/day at Tier 3).
2. **Item Margin:** Sale price − material cost = gross margin. Margins should increase with tier to reward progression investment.
3. **Time-to-Value:** How many days of good play should it take to afford the next major upgrade? Aim for ~3–5 days per tier gate.
4. **Sink-to-Source Ratio:** Total money sinks (stock + upgrades + sabotage + furniture) must feel challenging but never impossible. The player should always feel one good day away from their next goal.

### 11.2 Balancing Process

1. Set the Bomb price as the ceiling (the most expensive item in the game).
2. Work backwards: what does the player need to earn in total to reach that point?
3. Set daily income targets per tier to produce a rough playtime estimate.
4. Adjust via playtesting: track the "pain threshold" — the moment a player feels stuck or bored.

### 11.3 Economy Red Flags (Watch During Testing)

- Player runs out of money and has no stock → **death spiral** (needs a bailout mechanic or a minimum daily accessory income floor).
- Player can afford everything too quickly → remove a tier gate or reduce item margins.
- Bomb is unaffordable even at max tier → the game has no climax. Adjust pricing.

---

## 12. Data Persistence & Save System

### 12.1 Save Trigger

- **Auto-save only**, triggered at the end of the Night Phase when the player "goes to sleep."
- No manual save. No mid-phase rollback. This adds daily-loop tension: if you mismanage today, you live with it tomorrow.

### 12.2 JSON Save File — Data Schema (Draft)

```json
{
  "day": 12,
  "wallet": 847.50,
  "reputation": {
    "level": 3,
    "xp": 2340,
    "xpToNextLevel": 4000
  },
  "inventory": {
    "frames": [{ "type": "Metal", "shape": "Aviator", "qty": 5 }],
    "lenses": [{ "type": "Bluecut", "qty": 8 }],
    "accessories": [{ "type": "MicrofiberCloth", "qty": 12 }]
  },
  "shop": {
    "furniture": [
      { "id": "shelf_01", "position": [2.0, 0, 1.5], "rotation": [0, 90, 0] },
      { "id": "chair_01", "position": [4.0, 0, 3.0], "rotation": [0, 0, 0] }
    ],
    "machines": {
      "lensCutter": { "tier": 2 },
      "repairBench": { "tier": 1 }
    }
  },
  "rivals": [
    { "id": "rival_01", "name": "VisionPlus", "vitality": 75, "active_sabotage": "bouncer" },
    { "id": "rival_02", "name": "LensCo", "vitality": 100, "active_sabotage": null }
  ],
  "active_sabotage_on_player": {
    "graffiti": false,
    "bouncer": true
  },
  "pricing": {
    "frames": {
      "Plastic": 45.00,
      "Metal": 85.00,
      "PremiumAcetate": 160.00
    },
    "lenses": {
      "Clear": 30.00,
      "BlueCut": 55.00,
      "Photochromic": 95.00
    },
    "accessories": {
      "MicrofiberCloth": 8.00,
      "CleaningSpray": 12.00,
      "Case": 15.00
    }
  }
}
```

### 12.3 Implementation Notes

- Use `JsonUtility` or `Newtonsoft.Json` (via Unity Package Manager) for serialization.
- Save file lives in `Application.persistentDataPath`.
- Load on game start; validate schema version on load for future-proofing.

---

## 13. Unlock Matrix

The full progression ladder from start to win condition.

| Reputation Level | Items Unlocked | Machine Upgrades | Rival Events | Sabotage Unlocked |
|-----------------|----------------|------------------|--------------|-------------------|
| 1 (Start) | Plastic Frames, Clear Lenses, Accessories | Lens Cutter T1, Repair Bench T1 | None | None |
| 2 | Metal Frames | — | Rival #1 appears | Spray Paint rival |
| 3 | Blue-Cut Lenses | Lens Cutter T2 | — | Block Door |
| 4 | Premium Acetate | Repair Bench T2 | — | — |
| 5 | Photochromic Lenses | — | Rival #2 appears | Enter & Break Machine |
| MAX | — | All machines maxed | — | **Bomb** unlocked |

---

## 14. Exterior Zone

### 14.1 Overview

A small shared 3D outdoor area accessible from the player's shop during the **Night Phase**. The zone contains:

- The player's own shop (entrance/facade)
- Rival shop buildings (added as rivals unlock)
- Street environment (ambient, non-interactive)

### 14.2 Navigation

- Player exits their shop via the front door during Night Phase.
- The zone is a short, contained walkable area — not a full open world.
- Rival buildings have interactable facades (doors, walls).

### 14.3 Sabotage at Rival Locations

The player approaches a rival building and uses context-sensitive interactions based on their current unlock tier (see Section 8.2). Higher-tier sabotage (entering the shop, deploying Bomb) has proximity requirements and risk consequences.

> ✅ **Resolved:** Trespass consequence = Bribe cost. If player can't afford, wallet →0 and Rep penalty applied. See Section 8.2.

---

## 15. Scope & Risk Register

| Feature | Risk Level | Notes |
|---------|------------|-------|
| Snellen blur shader | 🟡 Medium | Requires a depth-of-field or custom blur shader; test early |
| Free-form furniture placement | 🟡 Medium | Collision detection + JSON persistence; well-understood problem |
| Customer AI state machine | 🟡 Medium | NavMesh required; patience timers must be frame-rate independent |
| Trespass/Detection system | ✅ Resolved | Bribe cost; can't afford = wallet →0 + rep penalty. See §8.2 |
| Rival Vitality system | 🟢 Low | Simple float with modifiers; straightforward to implement |
| JSON save/load | 🟢 Low | Standard Unity pattern |
| Bomb final win condition | 🟢 Low | Triggered event; simple state check |
| Exterior Zone (3D space) | 🟡 Medium | Requires art assets and a second scene/zone |
| Corporate Promoter NPC | ⬛ Out of Scope | Deferred post-MVP |
| Economy balancing | 🟡 Medium | No numbers yet; must prototype early with placeholder values |

---

## 16. Decision Log

| # | Decision | Alternatives Considered | Rationale |
|---|----------|------------------------|-----------|
| D1 | Rivals gated by Reputation milestones (not time) | Time-gated rivals; procedural rivals | Ties rival threats to player success; more meaningful tension |
| D2 | Bomb = final win condition (max tier + rival at 0% Vitality) | Rep-only win; bomb-at-any-time | Two-step climax: progress to max tier, then drain rival. More satisfying and strategic |
| D3 | Exterior Zone is a 3D walkable space | Abstract map screen; in-game menu | Fits first-person immersion; supports future feature expansion |
| D4 | Save = auto-save at Night Phase end only | Manual save; checkpoint save | Preserves daily-loop tension; simpler implementation |
| D5 | Shatter = Stress Meter system (player can intervene) | Pure random; pure skill-check | Gives agency without punishing; casual-friendly; makes machine upgrades meaningful |
| D6 | Laptop accessible in Open Phase AND Night Phase | Night Phase only | Adds multitasking depth during shop hours; more entrepreneur flavor |
| D7 | Morning Phase ends on timer (not player action) | Player flips OPEN sign | Graffiti-or-stock trade-off becomes a meaningful daily decision; uncleaned graffiti persists |
| D8 | Trespass consequence = Bribe cost | Timer escape; reputation penalty | Fits the casual/absurdist tone; feels like a shady business negotiation |
| D9 | Repair Bench failure = customer leaves unsatisfied | Item destroyed | Keeps consequence meaningful without frustrating the player |
| D10 | Rival sabotage events are random; type scales with rival count + Rep | Events only at Rep milestones | Keeps constant pressure without feeling scripted; scales naturally with game state |
| D11 | Rival Vitality drains per sabotage action; recovers +5%/day | One-time drain; no recovery | Sustained pressure required; rewards strategic, consistent sabotage campaigns |
| D12 | Decorator items boost accessory purchase probability | Accessories always random | Gives aesthetic choices economic consequence; deepens the shop-building loop |
| D13 | Corporate Promoter deferred post-MVP | Include as weekly NPC | 6-month scope constraint; add if time permits |
| D14 | Bribe failure = wallet to $0 + Rep penalty | Forced exit with action cancelled; rep penalty only | Catastrophic but fair; consistent with the high-risk nature of trespassing; no death spiral since stock isn't lost |
| D15 | Pricing set via Laptop Hub (Pricing tab, MVP) | In-world price tags; automatic pricing | Laptop Hub is already the management hub; centralizing pricing there reduces UI complexity and fits the entrepreneur fantasy |

12 tasks created. Execution order maps to GDD dependencies:

Phase 1 — Foundation

  1. Core Framework & Infrastructure (economy, save/load, events)

Phase 2 — Player Foundation
  2. FPS Controller & Interaction System
  3. Inventory & Stock Management

Phase 3 — Shop Flow
  4. Shop Phase Manager (morning/open/night cycles)
  5. Furniture Placement System (night phase only)

Phase 4 — Customers
  6. Customer AI & Patience Engine

Phase 5 — Minigames
  7. Minigame: Snellen Eye Test
  8. Minigame: Lens Cutter
  9. Minigame: Repair Bench

Phase 6 — Management UI
 10. Laptop Hub UI (stock order, report, rival intel, pricing)

Phase 7 — Meta-Game
 11. Sabotage & Rival Systems
 12. Exterior Zone & Bomb System

Dependencies flow forward: each phase needs the prior phase's systems wired up. Pricing is tab #4 inside the Laptop Hub (task 10).
