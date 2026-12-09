# 🕶️ Optical Shop Simulator — Master Game Design Document

**Version:** 4.3 (Corrected Master Specification — Economy, Phase Rules & System Consistency)  
**Engine:** Unity 3D — First Person  
**Scope:** Solo / Small Team Development (MVP Scoped)  
**Status:** Revised Master Specification — Pending Production Sign-off  

---

## Master Index

1. [Game Overview & Target Personas](#1-game-overview--target-personas)
2. [Macro Game Loop & Day 1 Onboarding](#2-macro-game-loop--day-1-onboarding)
3. [Core Economy & Unified XP Ledger](#3-core-economy--unified-xp-ledger)
4. [Inventory, Stock & Impulse Racks](#4-inventory-stock--impulse-racks)
5. [FPS Interaction & Master Keybindings](#5-fps-interaction--master-keybindings)
6. [Customer AI, Capacity & Patience Engine](#6-customer-ai-capacity--patience-engine)
7. [Minigame Architecture & Stations](#7-minigame-architecture--stations)
   - 7.1 [Snellen Eye Test (3-Phase Trial Frame Flow)](#71-snellen-eye-test-3-phase-trial-frame-flow)
   - 7.2 [Lens Cutter Machine & Tool Wear](#72-lens-cutter-machine--tool-wear)
   - 7.3 [Repair Bench](#73-repair-bench)
   - 7.4 [Checkout Counter, Cash Register & Impulse Add-Ons](#74-checkout-counter-cash-register--impulse-add-ons)
8. [Sabotage System & Night Stealth](#8-sabotage-system--night-stealth)
9. [Rival Shop System (LuxOptic Corp)](#9-rival-shop-system-luxoptic-corp)
10. [The Laptop Hub & Price Matrix](#10-the-laptop-hub--price-matrix)
11. [Economy Balancing & Pacing Framework](#11-economy-balancing--pacing-framework)
12. [Data Persistence & Save System](#12-data-persistence--save-system)
13. [Unlock Matrix](#13-unlock-matrix)
14. [UI & Interface Mock-Ups](#14-ui--interface-mock-ups)
15. [Audio Matrix & SoundDef System](#15-audio-matrix--sounddef-system)
16. [Scope & Risk Register](#16-scope--risk-register)
17. [Decision Log](#17-decision-log)
18. [Open Production Parameters](#18-open-production-parameters)

---

## 1. Game Overview & Target Personas

### Concept
*Optical Shop Simulator* is a first-person 3D commercial management game set in a vibrant urban shopping district. Players restore, operate, and scale an independent optical boutique. The experience combines satisfying tactile crafting (precision lens cutting, trial frame fitting, bench repairs, and manual cash register operation) with cozy commercial management (stock procurement, display layout, price tuning, and rival shop buyout).

### Primary Player Fantasy
**Entrepreneurial Craftsman.** The game delivers the satisfaction of building a local business from a modest storefront into an elite optical laboratory. Players experience physical interactions alongside strategic shop scaling without heavy mental math or frustrating soft-locks.

### Win Condition
Victory requires completing two interconnected objectives:
* **Primary Objective:** Reach Maximum Shop Reputation (Level 6 on the Unlock Matrix — 5,000 XP).
* **Secondary Objective:** Reduce the flagship competitor (**LuxOptic Corp**) to **0% Vitality** and purchase the **Commercial Buyout Deed ($10,000.00)** via the Laptop Hub.

### Target Audience & Player Personas
1. **Primary Persona — Elena (The Cozy Tactile Sim Fan, ~45%):** Enjoys first-person job simulators (*PowerWash Simulator*, *Supermarket Simulator*, *Gas Station Simulator*) for sensory satisfaction (magnetic clicks, mechanical whirring, orderly shelves) without stressful time crunches.
2. **Secondary Persona — Marco (The Progression & Tycoon Optimizer, ~35%):** Motivated by economic milestones, SKU margin tuning via the Laptop Hub, unlocking higher-tier equipment, and executing the $10,000 Commercial Buyout efficiently.
3. **Tertiary Persona — Sofia (The Curious Theme & Casual Explorer, ~20%):** Drawn by the unique optical boutique theme and interactive Snellen eye-exam mechanics; relies on zero mental math, clear color-coded UI, and forgiving *Sloppy Fit* mechanics.

### Guiding Design Principles
- **Tactile Physics & Immediate Clarity:** Actions feel heavy, clicky, and responsive.
- **Zero Mental Math Burden:** Change due, price tolerance indicators, and order details are explicitly visible on screens and displays.
- **Forgiving Casual Flow:** Imprecise measurements or minor mistakes reduce bonus tips/XP rather than causing abrupt customer walkouts or economic soft-locks.

---

## 2. Macro Game Loop & Day 1 Onboarding

The operational cycle is split into three daily phases:

* **Morning Phase (Preparation & Maintenance):** Delivery boxes spawn outside the storefront. Rival graffiti may appear on exterior walls. The player unpacks inventory onto shelves, cleans walls, and sets up displays. The phase remains **untimed** until the player manually flips the door sign to **"OPEN"**.
* **Open Shop Phase (Real-time Operations & Service):** Customers arrive according to Reputation level; the spawn scheduler distributes the final daily roster across the 480-second service window. The player manages seating queues and station minigames (Snellen Exam, Lens Cutter Workbench, Repair Bench, Checkout Register). At **480 real-time seconds / 8 minutes**, new customer spawns stop and a **60-second grace window** begins. During this window, active station interactions may be completed and waiting customers decay at **2× their otherwise-applicable patience rate**. At **540 seconds**, any customers still in the shop automatically walk out (applying the normal walkout penalty); any unfinished station job is canceled and its unconsumed items return to storage. Each forced departure applies only the standard `−15 XP` walkout penalty once. The register/stations are closed and the Night Phase begins.
  * *Early Close QoL:* If the full daily roster has spawned and every customer has either completed checkout or left, with no active station interaction and no customer remaining inside or in the exterior queue, a HUD prompt (`"All daily customers cleared — Press [T] to Close Shop Early"`) allows skipping the remaining clock and moving straight to the Night Phase.
* **Night Phase (Management, Planning & Sabotage):** Fully **untimed**. The player uses the Laptop Hub for financial review, inventory restocking, price matrix tuning, and competitor monitoring. Free-form holographic furniture placement is enabled. Players may explore the 3D Exterior Zone to perform nighttime rival pranks/sabotage while avoiding the patrol guard. Interacting with the **Office Bed** saves data and advances to the next day.

### Daily Phase Rules Matrix

| Operational Dimension | Morning Phase | Open Shop Phase | Night Phase |
| :--- | :--- | :--- | :--- |
| **Time Limit** | Soft Untimed (Player-controlled sign) | 480s service + 60s grace; forced close at 540s, or `[T]` Early Close | Fully Untimed (Free exploration) |
| **Customer AI Spawns** | Inactive | Active (Scales 4 $\rightarrow$ 6 $\rightarrow$ 8 inside cap) | Inactive |
| **Minigame Stations** | Maintenance only (Graffiti cleaning) | All Stations Active (Exam, Cutter, Repair, Checkout) | Inactive |
| **Exterior Access** | Immediate Storefront Exterior | Immediate Storefront Exterior | Full District Street Navigation |
| **Phase Conclusion** | Flipping `"OPEN"` Door Sign | 540s forced close / all customers cleared and `[T]` Early Close | Sleeping in Office Bed |

### 2.1 Day 1 Onboarding & Diegetic Tutorial
To prevent new-player overwhelm without breaking immersion, **Day 1** features an optional, non-intrusive **Diegetic Checklist** on the top-left HUD (toggleable via *"Skip Guided Prompts"* in the Pause Menu):
* **Morning Phase (Day 1):** 3 pre-paid starter boxes (*Plastic Frames*, *Clear Lenses*, and *Microfiber Cloths*) spawn outside the door. They contain **4 Plastic Frames, 4 Clear Lenses, and 1 Microfiber Cloth**: enough for the Day 1 roster (one repair and four optical customers) plus the guaranteed impulse demonstration, without unlocking later-tier accessories early. Prompts guide the player to pick up boxes (`[F]`), stock display shelves (`[E]`), inspect the Laptop Hub (`[Tab]`), and flip the sign to `"OPEN"`.
* **Open Shop Phase (Day 1 — Scripted First 3 Customers):**
  1. *Customer 1 (Walk-in Repair — Loose Screw):* Introduces Front Desk diagnostic handoff and the Repair Bench without requiring stock or an eye exam.
  2. *Customer 2 (Simple Sphere Prescription):* The scripted order uses default Suggested Retail prices regardless of Price Matrix edits. It introduces the Snellen Eye Exam (Phase 1 Sphere only), Lens Cutter Machine (Steel Cutter Head), and **Cash** change assembly. The tutorial forces cash payment for this customer.
  3. *Customer 3 (Standard Order + Impulse Accessory):* The scripted order is evaluated at the default Suggested Retail prices (Fair Price), guarantees one in-stock impulse pickup, and forces **Card/POS** payment so both mechanics are demonstrated even if the player experimented with the Price Matrix. After Day 1, impulse pickup and payment method use their normal random rolls.
* **Night Phase (Day 1):** Prompts the player to review the Financial Report on the Laptop Hub and sleep in the Office Bed to trigger the first end-of-day save. `Skip Guided Prompts` disables tutorial checklist prompts only; it does not remove the scripted Day 1 customer sequence or its guaranteed payment/impulse demonstrations.

---

## 3. Core Economy & Unified XP Ledger

Satisfied customer transactions and completed repair jobs generate **Cash ($)** and **Shop Reputation (XP)**. Reinvesting cash funds inventory orders, cutter head replacements, machine upgrades, shop decorations, and sabotage operations.

### Player Wallet ($) & Tip Formula
* **Inflow:** Direct customer sales (frames, lenses, impulse accessories), service tips, and repair fees.
* **Outflow:** Stock procurement, cutter head replacement, machine/seating upgrades, furniture purchases, sabotage operations, and commercial buyout acquisition.
* **Bankruptcy Protection (Zero Soft-Lock):** The cash wallet cannot drop below **$0.00**. If cash is insufficient, emergency basic *Plastic Frames* and *Clear Lenses* remain purchasable on credit at a **$1.2× cost markup**. The unpaid amount is added to a separate **Outstanding Credit Debt** balance; it is not silently deducted from the wallet. The player can review and repay this balance manually through the Laptop Hub; the debt has no interest in the MVP. All non-emergency purchases require sufficient available cash. Credit debt is serialized in the save file. The player's **starting cash balance is a production parameter marked TBD** and must be fixed before the first economy playtest.
* **Tip Calculation Rule (Single Source of Truth):** Tips are calculated exclusively on the **base service total** (configured Frame + Lens price for optical orders; base Repair Fee for repairs). Impulse accessories and the Ultrasonic Deep Clean surcharge are excluded. Tips are additional customer payments and are recorded as a separate revenue line. They are included in the final amount collected at checkout (cash or POS), but they do not change the pre-service price-gate result:
  * **Perfect Fit Eye Exam:** **+50% Cash Tip** when the order is eligible for tips (**Fair Price** or **Super Deal**) + **+15 XP** for a technically perfect exam. An *Accepted Markup* penalty disables the Cash Tip, but does **not** remove the +15 XP technical-quality reward. A *Sloppy Fit* removes both Perfect Fit bonuses.
  * **1st-Attempt Perfect Repair:** **+25% Cash Tip** + **+5 Bonus XP**.

### Unified Shop Reputation (XP) Ledger
A progress bar on the top-left HUD displays current Reputation Level (1–6) and numerical XP progression.

| Event / Trigger | XP Delta | Condition / Notes |
| :--- | :--- | :--- |
| **Standard Glasses Sale** | **+10 XP** | Base reward upon checkout completion |
| **Perfect Fit Eye Exam Bonus** | **+15 XP** | All tested values for both eyes and every phase unlocked at the player's current Reputation level are locked within target tolerance. Awarded for technical accuracy even if the order received an *Accepted Markup* penalty; that penalty disables the Cash Tip, not XP. Not awarded for *Sloppy Fit*. |
| **Super Deal Price Bonus** | **+5 XP** | Order priced at $\le 0.90 \times P_{\text{sug}}$ |
| **Completed Repair Job** | **+5 XP** / **+8 XP** | **+5 XP** (Loose Screw / Bent Frame) or **+8 XP** (Broken Arm), plus **+5 Bonus XP** (+25% base tip) for 1st-attempt *Perfect Repair* |
| **High Price Rejection (`Over Budget`)** | **−5 XP** | Customer rejects price at Front Desk (`ExitAngryState`) |
| **Failed Repair (2nd Strike Miss)** | **−5 XP** | Both repair attempts missed (`ExitAngryState`) |
| **Graffiti Penalty** | **−5 XP** | Per checkout completed while exterior graffiti is active |
| **Patience Walkout** | **−15 XP** | Customer patience drops to 0% before checkout |
| **Caught Sabotaging ($0 Wallet Fallback)** | **−25 XP** | Only applied if player has $0 cash to pay municipal fine |

---

## 4. Inventory, Stock & Impulse Racks

### Stock Product Catalog

| Item Category | Variant | Base Cost ($) | Suggested Retail ($P_{\text{sug}}$) | Minigame Requirement | Economic Role |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Frames** | Plastic (Tier 1) | $15.00 | $45.00 | Cutter Assembly | High volume, low margin entry item |
| | Metal (Tier 2) | $35.00 | $85.00 | Cutter Assembly | Balanced mid-game core stock |
| | Acetate (Tier 3) | $60.00 | $160.00 | High-Stress Cutter Assembly | High margin, fragile risk |
| **Lenses** | Clear (Tier 1) | $10.00 | $30.00 | Lens Cutter Machine | Standard prescription glass |
| | Blue-Cut (Tier 2) | $20.00 | $55.00 | Lens Cutter Machine | Mid-tier computer vision lens |
| | Photochromic (Tier 3) | $35.00 | $95.00 | Lens Cutter Machine | Premium light-adaptive lens |
| **Accessories** | Microfiber Cloth | $2.00 | $8.00 | None (Checkout Impulse) | Zero-labor impulse buy |
| | Cleaning Spray | $3.50 | $12.00 | None (Checkout Impulse) | High margin impulse add-on |
| | Hard Shell Case | $4.50 | $15.00 | None (Checkout Impulse) | Premium impulse accessory |

### Delivery, Display Shelves & Countertop Impulse Rack
* **Delivery Boxes:** Ordered stock arrives outside the storefront during the Morning Phase. Picking up a box (`[F]`) and targeting a display shelf projects a holographic placement preview ghost.
* **Display Shelves:** Hold up to **6 slots per shelf unit** (frames and lenses). Boxes left in customer walking lanes during Open Shop hours trigger AI path recalculations and increase customer patience decay rates by **$1.2\times$**.
* **Countertop Impulse Rack:** A dedicated 3-slot display rack (*Microfiber Cloth*, *Cleaning Spray*, *Hard Shell Case*) sits directly beside the Cash Register, holding up to **10 units per slot** from standard delivery boxes.

---

## 5. FPS Interaction & Master Keybindings

* **Raycast System:** Continuous camera-center raycast (**2.5-meter range**) targeting objects implementing `IInteractable`.
* **Visual Seating Feedback:** Customers display a color-coded patience ring ($\text{Green} \rightarrow \text{Yellow} \rightarrow \text{Red}$) in world-space above their heads.

### Master Input Keybinding Matrix

| Input | Context / Station | Action |
| :--- | :--- | :--- |
| `[W][A][S][D]` + Mouse | First-Person Movement | Walk & look (2.5m `IInteractable` raycast) |
| `[E]` | World / Stations / Register | Primary interact, confirm exam step, start cutter, print receipt |
| `[F]` | Delivery Boxes / Maintenance | Pick up / drop physical box or cleaning sponge |
| `[Space]` | Lens Cutter / Repair Bench | Brake cutter stress (`Cutter`) / Stop alignment needle (`Repair`) |
| `[Right Mouse Button]` | Contextual | Exit the active station camera; at the Cash Register, remove the last bill or coin from the assembled change tray |
| `[Mouse Wheel]` / `[Drag]` | Snellen Exam / Repair Bench | Rotate Axis Dial ($10^\circ$ steps) / Drag replacement temple arm |
| `[Tab]` | Inside Shop / Office | Quick-open Laptop Hub interface |
| `[T]` | Open Shop Phase (All daily customers cleared) | Early Close Shop (skip remaining clock to Night Phase) |

---

## 6. Customer AI, Capacity & Patience Engine

### Customer Archetypes

For each day's roster, the repair quota is `round(daily traffic × 0.20)` (standard nearest-integer rounding); the remaining roster is optical. Day 1's five-customer roster therefore contains one guaranteed tutorial repair.

| Archetype | Budget Max Multiplier ($P_{\text{sug}}$) | Base Patience Decay | Unique Behavior |
| :--- | :--- | :--- | :--- |
| **Budget-Conscious (*Risparmiatore*)** | $\le 1.15\times$ | $1.4\text{ u/sec}$ (Very Patient) | Checks prices closely; rejects high markup; content to wait seated. |
| **Standard** | $\le 1.35\times$ | $2.0\text{ u/sec}$ (Balanced) | Moderate waiting tolerance; accepts mild price increases; leaves average tips. |
| **Professional (*Professionista*)** | $\le 1.80\times$ | $2.8\text{ u/sec}$ (Hasty) | High budget; requests the highest lens tier currently unlocked; demands quick front desk service. |

Customer requests are always constrained to stock tiers currently unlocked by the player's Reputation level; no customer can request a locked SKU. Professional customers request the highest currently unlocked lens tier. Runtime archetype spawn weights and non-Professional SKU selection weights remain **TBD balancing data**; the uniform SKU mix in Section 11 is a benchmark assumption, not a runtime spawn rule.

### FSM State Architecture
```
[SpawnState] ──► [LobbyQueueState] ──► [FrontDeskOrderState]
                                              │
          ┌───────────────────────────────────┼───────────────────────────────────┐
          ▼                                   ▼                                   ▼
 (Price > Budget Max)                (Repair Walk-In ~20%)              (Price <= Budget Max)
          │                                   │                                   │
[ExitAngryState] (-5 XP)          [WaitingForRepairState]             [SnellenExamState] (If Rx)
                                              │                                   │
                                              │                       [WaitingForGlassesState]
                                              │                       (Patience Frozen on Cut)
                                              │                                   │
                                              └─────────────────┬─────────────────┘
                                                                ▼
                                                  [CheckoutCashRegisterState]
                                                  (+Impulse Accessory Roll)
                                                                │
                                                                ▼
                                                      [ExitSatisfiedState]
```

### Pre-Service Price Sensitivity Gate
Price verification occurs at the Front Desk before the exam or lens cut begins. For optical orders, `P` is the configured retail price of the requested frame plus requested lens, and `P_sug` is the sum of those two SKUs' suggested retail prices. The price category is locked at this pre-service check; any later Sloppy Fit discount does not retroactively change the category. Repair jobs bypass this price gate:
- **Super Deal ($P \le 0.90 \times P_{\text{sug}}$):** Green `$$$` emote; **+15 patience restored** (capped at 100%); **+5 bonus XP** on checkout; eligible for tips and Countertop Impulse Add-Ons (`45%` base / `65%` *Perfect Fit*).
- **Fair Price ($0.90 \times P_{\text{sug}} < P \le 1.00 \times P_{\text{sug}}$):** Green smile emote; normal processing; the standard **+10 XP** is awarded at successful optical checkout; eligible for tips and Countertop Impulse Add-Ons (`45%` base / `65%` *Perfect Fit*).
- **Accepted Markup ($1.00 \times P_{\text{sug}} < P \le \text{Budget Max}$):** Sweat drop emote; instant **−15% patience penalty**; the price is accepted with no immediate rejection, but normal patience and walkout rules still apply. **All Cash Tips and impulse purchases are disabled** (`ImpulseChance = 0%`). XP for completed work and technical exam accuracy is unaffected.
- **Over Budget ($P > \text{Budget Max}$):** Red angry emote; immediate rejection (`ExitAngryState`, **−5 XP**).

### Dynamic Store Capacity & Patience Rules
- **Scalable Store Capacity:**
  - *Level 1–2 (Starter Shop):* **4 Customers Max** inside (1 Front Desk, 1 Exam Chair, 2 Waiting Seats).
  - *Level 3–4 (Expanded Lounge):* **6 Customers Max** inside (+2 Waiting Chairs upgrade).
  - *Level 5–6 (Flagship Boutique):* **8 Customers Max** inside (+2 Luxury Sofa upgrade).
  - Capacity counts every customer NPC physically inside the shop, including customers at the front desk, exam chair, repair bench, checkout, and waiting seats. Customers beyond the cap remain in the exterior queue, do not occupy interior slots, and decay at their archetype's base patience rate. Repair-bench and checkout positions use existing interior capacity slots; moving to a service station does not create an extra slot.
- **Patience Scale:** Every customer spawns with **100 patience units**. Lobby/exterior-queue and front-desk customers use their archetype base decay rate; seated customers use **1.0 u/sec** instead, giving a full seated patience bar 100 seconds of buffer. Patience decay stops when the customer enters `CheckoutCashRegisterState`.
- **Patience Modifier Stacking:** Apply active modifiers multiplicatively to the applicable state rate: graffiti `×1.25`, blocked walking lanes `×1.20`, and closing grace `×2.00`. The cutter interaction freeze overrides all decay modifiers and sets the affected `WaitingForGlassesState` customers' decay to `0`.
- **Patience Freeze (Clarified):** Customer patience in `WaitingForGlassesState` is **100% frozen** whenever the player is actively interacting with the **Lens Cutter Machine** (whether cutting that specific customer's lenses or another queued order). Once the player exits the Lens Cutter camera, normal seated decay ($1.0\text{ u/sec}$) resumes until checkout begins.
- **Closing Clock Grace Window:** At 480s, new spawns stop and the **60-second grace window** begins. During that window, waiting customers decay at **$2× their otherwise-applicable rate**; at 540s, any remaining customers walk out and the Night Phase begins.

---

## 7. Minigame Architecture & Stations

### 7.1 Snellen Eye Test (3-Phase Trial Frame Flow)

#### Workflow
1. **Trial Frame Setup:** Customer sits in the exam chair. The occluder covers OS (`SoundDef_OccluderSlide`); player tests OD (Right Eye) first.
2. **Phase 1: Sphere Adjustment (OD & OS):**
   - Customer gives a visual hint (*"Far away is blurry"* / *"Can't read close up"*).
   - Player picks lenses from the color-coded trial case:
     - **Red (+):** Convex lenses ($+0.50, +1.00, +1.50$, etc.).
     - **Blue (-):** Concave lenses ($-0.50, -1.00, -1.50$, etc.).
   - Live HLSL Depth-of-Field shader sharpens/blurs the Snellen chart in real time. Customer responds with clear audio/text feedback. Press `[E]` to confirm Sphere.
3. **Phase 2: Cylinder Adjustment (Astigmatism — Rep Level 3+):**
   - Chart rotates to the Astigmatic Clock Dial.
   - Player selects cylindrical lenses from the bottom rack until line weight becomes uniform across all radial spokes. Press `[E]` to confirm Cylinder.
4. **Phase 3: Axis Alignment (Astigmatism — Rep Level 3+):**
   - Trial Frame displays a $0^\circ\text{–}180^\circ$ graduated dial.
   - Mouse wheel or drag rotates the lens in discrete **$10^\circ$ steps** with mechanical detent feedback (`SoundDef_AxisDial_Detent`).
   - Aligning within **$\pm 5^\circ$** removes remaining distortion and triggers `SoundDef_Focus_PerfectTone`. Press `[E]` to confirm Axis.
5. **Switch Eye & Complete:** Occluder slides to OD; repeat for OS. Generated prescription updates on `CustomerRequest`.

#### Forgiving "Sloppy Fit" Rule
If the player locks values slightly off target, the customer **does not leave or fail**. The prescription records the measured values; at checkout, the customer accepts the glasses, receives no Perfect Fit bonuses (**no +50% Cash Tip and no +15 XP**), and receives a **10-percentage-point discount** against the suggested Frame + Lens retail total. If the order also qualifies for *Super Deal*, the two discount rates are added (not compounded): `D_total = D_super + 10%`, where `D_super = max(0, 1 - P_configured / P_sug)` and `P_configured` is the configured Frame + Lens retail price checked at the Front Desk. The final Frame + Lens price is `max(P_wholesale, P_sug × (1 - D_total))`; it can never fall below the combined base wholesale cost. Impulse accessories, repair fees, and service surcharges are excluded from this discount calculation.

---

### 7.2 Lens Cutter Machine & Tool Wear

#### Workbench Cutter Head Matrix

The compatibility column lists each head's **native tier**. A head can also process materials from any lower tier, but never a higher tier (Steel = T1 only; Carbide = T1–T2; Diamond = T1–T3). The material tier of an optical cut is the higher of the selected frame tier and lens tier; the active head tier must meet or exceed that value. The `Replacement Head Cost` below is the price of a **consumable replacement head**, not the price of the machine-tier upgrade. A new head starts at 100% remaining durability; each cutting attempt consumes one use, including an attempt that shatters a lens. Remaining durability decreases evenly over the listed service life.

| Cutter Head Type | Tier Unlock | Compatible Materials | Service Life | Replacement Head Cost (Laptop) |
| :--- | :--- | :--- | :--- | :--- |
| **Standard (Steel)** | Level 1 (Default) | Clear Lenses / Plastic Frames | 15 cuts | $15.00 |
| **Carbide (Reinforced)** | Level 2 (Rep 2+) | Blue-Cut Lenses / Metal Frames | 12 cuts | $35.00 |
| **Diamond** | Level 3 (Rep 3+) | Photochromic Lenses / Acetate Frames | 10 cuts | $65.00 |

#### Wear Cycle, Stress Brake & Shatter Mechanics
- **Normal Operating Conditions (0% Shatter Risk):** Shatter risk remains at **0%** as long as the active cutter head matches or exceeds the material tier, remaining durability is $> 0\%$, and cutting stress stays $\le 75\%$.
- **100%–50% Remaining Durability:** Smooth cut, clean motor hum (`SoundDef_Cutter_Hum_Optimal`).
- **49%–20% Remaining Durability:** Yellow LED indicator illuminates on the spindle.
- **Below 20% Remaining Durability (Critical):** Red flashing LED, high-pitched friction screech (`SoundDef_Cutter_Screech_Worn`), cutting speed reduced by 40%.
- **Stress Bar & Brake (`[Space]`):** During any Tier 2 or Tier 3 cut (including Blue-Cut and Photochromic lenses), a cutting stress bar rises; holding `[Space]` brakes spindle speed to keep stress below the **75% threshold**.
- **Shatter Trigger ($P_{\text{shatter}}$):** Operating with **0% remaining durability**, exceeding 75% cutting stress, or using an under-tiered cutter head (e.g., Steel head on Acetate frame) elevates shatter risk to **75%**. The player may still attempt a cut with an exhausted head, but the risk applies; replacing it is the safe option.
  - *Shatter Event:* Loud glass crash (`SoundDef_Cutter_Shatter`). The raw lens is destroyed, while the frame returns undamaged to the tray. The player inserts a spare raw lens to retry.
- **Magnetic 3D Tool Rack:** Workbench features a magnetic side rack. One click expels the worn head; clicking a spare head snaps it onto the spindle (`SoundDef_Cutter_HeadSnap`).

---

### 7.3 Repair Bench

#### Operational Role & AI Flow
Walk-in repair customers (target **20% of daily spawns**, rounded to the nearest whole customer for each day, capped at max **1 active repair customer at a time**) provide rapid cash and XP injections without requiring raw lens stock or a Snellen eye exam:
* **FSM Path:** `[SpawnState]` $\rightarrow$ `[LobbyQueueState]` $\rightarrow$ `[FrontDeskOrderState]` (Diagnostic handoff, no price gate) $\rightarrow$ `[WaitingForRepairState]` (Seated, patience decays at $1.0\text{ u/sec}$) $\rightarrow$ `[CheckoutCashRegisterState]` $\rightarrow$ `[ExitSatisfiedState]`.
* **No Stock Dependency (Zero Soft-Lock):** Micro-parts (screws, nose pads, generic temple arms) are drawn from an infinite built-in **Bench Parts Caddy** included in the flat service fee.

#### Repair Job Types & Minigames

| Repair Type | Tier Unlock | Input Mechanic & Controls | Success Condition | Payout & XP |
| :--- | :--- | :--- | :--- | :--- |
| **1. Loose Screw** | Level 1 (Default) | Hold `[E]` to drive micro-screwdriver; release inside green torque zone. | Release within target zone before over-torquing (red zone). | **$20.00** / +5 XP (+5 XP & +25% tip Perfect) |
| **2. Bent Frame** | Level 1 (Default) | Alignment needle oscillates across bridge gauge; press `[Space]` to bend back. | Stop needle inside central $0^\circ$ alignment zone (2 passes). | **$25.00** / +5 XP (+5 XP & +25% tip Perfect) |
| **3. Broken Arm** | Level 2 (Rep 2+) | Drag matching temple arm from Bench Caddy to hinge socket, then tap `[E]` to pin. | Correct arm side (Left/Right) + color match snapped into socket. | **$35.00** / +8 XP (+5 XP & +25% tip Perfect) |

#### Forgiving Two-Strike Rule & T2 Upgrade
* **Two-Strike Tolerance:** Players have **2 complete attempts** per repair job. An attempt is one full execution of that repair minigame. For Bent Frame, the required **two alignment passes are both part of one attempt**, not two separate attempts.
  * *1st Attempt Miss:* Minor slip (`SoundDef_Repair_Slip`), immediate full retry allowed.
  * *2nd Attempt Miss (Failure):* Glasses returned unharmed; customer leaves disappointed (`ExitAngryState`, **$0.00**, **−5 XP**).
* **Perfect Repair Bonus:** Completing the entire job on the **1st attempt** inside the inner bullseye zone grants a **+25% Cash Tip** (calculated on base repair fee) and **+5 Bonus XP**. For Bent Frame, both alignment passes must land in the inner bullseye; for Broken Arm, the correct side and color must be selected on the first attempt.
* **Repair Bench T2 Upgrade ($1,000.00 — Rep Level 4):** Widens green target zones by **+30%** across all repair minigames and unlocks **Ultrasonic Deep Clean** (auto-completes alongside any repair for a flat **+$10.00** hygiene surcharge added to the ticket; excluded from the +25% tip calculation).

---

### 7.4 Checkout Counter, Cash Register & Impulse Add-Ons

#### Impulse Purchase Trigger Rules (Zero Friction)
- When a satisfied optical customer steps up to `CheckoutCashRegisterState` (provided they did **not** receive an *Accepted Markup* sweat-drop penalty at the front desk, which sets `ImpulseChance = 0%`), they have a **45% base chance** (increased to **65%** on a *Perfect Fit* exam) to automatically pick up 1 available accessory from the **Countertop Impulse Rack**. Repair customers bypass the price gate and use the **45% base chance**; they have no exam-based increase. If the rack has no available stock, the chance is `0%`.
- The item is added directly to the register's `TOTAL` with a cheerful bark (*"I'll grab a cleaning spray too!"* + `SoundDef_Impulse_Pick`)—requiring zero extra labor. The impulse item is intentionally excluded from the Front Desk `Budget Max` check; it may therefore raise the final checkout total above the archetype's optical-order budget. Accepted Markup still disables impulse purchases.

#### Dual-Channel Payment Processing
- **Card / POS Contactless (~30%):** Customer holds card; POS displays total. Click green button to emit `SoundDef_POS_Beep` and conclude sale in 2 seconds.
- **Cash Operations (~70%):**
  1. Glasses placed in delivery tray. Customer drops cash on counter (`SoundDef_Cash_Drop`).
  2. Click cash to open drawer with mechanical *"KA-CHING!"* (`SoundDef_CashDrawer_KaChing`).
  3. **Green LED Display:** Shows `TOTAL: $XX.XX`, `RECEIVED: $XX.XX`, `CHANGE DUE: $XX.XX` (**Zero mental math required**).
  4. **Tactile Change Assembly:** Click bill/coin slots (`$50, $20, $10, $5, $1` | `50¢, 25¢, 10¢`) to assemble change. Right-click (`[RMB]`) removes incorrect bills/coins. Denomination slots have unlimited virtual availability in the MVP; there is no separate cash-drawer float inventory. On receipt completion, the wallet is credited with `RECEIVED − CHANGE`.
  5. **Receipt Printer:** When change matches, *"Print Receipt"* flashes green; click or press `[E]` to print (`SoundDef_Receipt_Print`) and complete sale.

---

## 8. Sabotage System & Night Stealth

### Tone & Design Alignment
To preserve the game's **cozy entrepreneurial** core, sabotage is strictly **optional and prank-based**. Players can win purely through high-reputation organic commerce (which passively pressures the rival), or accelerate rival decline through low-stakes nighttime pranks in the 3D Exterior Zone.

### Incoming Rival Attacks (Morning / Open Phase)
**LuxOptic Corp** can launch at most one incoming attack every **2 in-game days**, and only when its **Vitality is > 25%**. Day 1 is protected by the tutorial; initialize `LastIncomingAttackDay = 0`, making Day 2 the earliest possible attack day. If Vitality is above 25% and at least 2 in-game days have elapsed since the previous incoming attack, the game performs one incoming-attack probability check at the start of the Morning Phase. On success, exactly one permitted attack is selected according to the Vitality thresholds in Section 9; on failure, no attack occurs. The cooldown is reset only when an attack actually occurs.
* **1. Exterior Graffiti (Morning Phase):** Cartoonish tags appear on the player's storefront glass/walls, increasing customer patience decay by **$1.25\times$** and applying a **−5 XP** penalty per checkout until cleaned. Equip the **Sponge & Bucket** by the front door and scrub 3–4 decals (`[Hold LMB]`, ~5 seconds total).
* **2. Rival Sign-Spinner / Promoter (Open Phase):** Stands on the public sidewalk handing out flyers, reducing customer spawn rate by **30% while active**. Dismissed either by paying the **Shady Contact ($100.00)** via the Laptop Hub (charged immediately on confirmation) or by serving **3 customers with a Super Deal** (`≤ 0.90 × P_sug`) to make them leave out of embarrassment. Dismissal restores the normal spawn rate for future arrivals; already spawned customers are not removed.

### Outgoing Player Sabotage (Night Phase — 3D Exterior Zone)
During the untimed **Night Phase**, the player can cross the street to **LuxOptic Corp** and interact (`[E]`) with marked **Sabotage Nodes** once unlocked and authorized via the Laptop Hub; the listed cost is committed only when the action completes successfully. Each of the three prank actions is a **one-time action per save slot**; their Vitality impacts stack. The legal Commercial Buyout is a separate endgame transaction:

| Sabotage Action | Unlock | Cost ($) | Vitality Impact | Execution Mechanic (3D Exterior) | Catch Risk |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **1. Spray Paint Facade** | Rep Liv. 2 | $25.00 | **−10% Vitality** | Equip spray can; hold `[LMB]` for 3 sec on rival window node. | Low (10%) |
| **2. Glue / Block Entrance** | Rep Liv. 3 | $50.00 | **−20% Vitality** | Place *"Closed for Repairs"* sign & jam front door lock (`[Hold E]`, 4 sec). | Medium (25%) |
| **3. Swap Display Lenses** | Rep Liv. 5 | $120.00 | **−35% Vitality** | Sneak to exterior display hatch; swap prescription labels (`[E]` timing check). | High (45%) |
| **4. Commercial Buyout** | Max Rep + 0% Vitality | $10,000.00 | **Permanent Acquisition** | Executed cleanly via Laptop Hub (Legal Acquisition). | 0% (Legal) |

### Night Security Patrol & Stealth Rules
* **Patrol Behavior:** A single **District Security Guard** walks a predictable, telegraphed waypoint loop along the street at night with a visible **flashlight cone**.
* **Catch Trigger:** Catch risk is only rolled if the player is **spotted inside the flashlight cone** while performing an action (or if they fail the timing check). Staying out of the cone guarantees **0% catch rate**.
* **Fine Penalty:** If caught, the guard blows a whistle (`SoundDef_Security_Whistle`), teleports the player back to their storefront, cancels the sabotage, and charges a municipal fine calculated as `min(current wallet, clamp(20% of wallet, $30, $250))`. The fine can never reduce the wallet below $0. If wallet is $0, the player receives a **−25 XP** penalty instead. A sabotage cost is deducted only when its action completes successfully; a caught attempt is not charged.

---

## 9. Rival Shop System (LuxOptic Corp)

* **Single Primary Competitor (MVP Scoped):** The district features one flagship corporate rival (**LuxOptic Corp**) directly across the street, starting at **100% Vitality** on Day 1.
* **Organic Market Pressure (100% Cozy Path):** At the end of each day, if the player's **Core Service Revenue** achieves or exceeds that day's **Daily Gross Revenue Target** ($R_{\text{target}}$), LuxOptic loses **−5% Vitality** naturally due to lost market share. The target uses the player's Reputation level snapshotted at the start of the Open Shop Phase and the final actual customer roster count after spawn modifiers. This organic reduction stacks with any sabotage completed that day.
* **Daily Recovery:** If the player misses their daily revenue target *and* successfully completes no sabotage that day, LuxOptic recovers **+5% Vitality** (capped at 100%). If any sabotage is completed that day, no recovery occurs, regardless of revenue. **Vitality at 0% is terminal and never recovers**; once LuxOptic is bankrupt, the prank nodes are disabled and only the Commercial Buyout remains available.
* **Vitality Threshold States:**
  * **100%–51% (Thriving):** Clean modern storefront; can trigger Morning Graffiti or Sidewalk Promoter events.
  * **50%–26% (Struggling):** Flickering neon sign, clearance posters in window; Sidewalk Promoter attacks disabled.
  * **25%–1% (Failing):** Partially boarded windows; all incoming rival sabotage disabled.
  * **0% (Bankrupt / Condemned):** Doors chained, *"FOR LEASE"* sign displayed; unlocks the **$10,000.00 Commercial Buyout Deed** on the Laptop Hub. Purchasing the deed is the final victory action and permanently removes LuxOptic as a competitor.

---

## 10. The Laptop Hub & Price Matrix

Central management console (`[Tab]`) featuring 5 dedicated tabs:
1. **Price Matrix Tab:** Adjust retail prices per individual SKU in **$1.00 increments** or via quick presets (`-10% Super Deal`, `Suggested Retail`, `+15% Margin`). The `-10% Super Deal` preset must resolve, after $1 rounding, to a configured SKU price at or below 90% of that SKU's suggested retail price; otherwise the UI displays the nearest valid Super Deal price. Displays live color-coded archetype icons showing which customer tiers will accept or reject the current combined optical-order price.
2. **Stock & Supplies Tab:** Procurement catalog for frames, lenses, impulse accessories, and cutter head replacements. Also displays Outstanding Credit Debt and allows manual repayment from available cash.
3. **Financial Reports Tab:** End-of-day breakdowns of Core Service Revenue, ancillary revenue (tips, impulse add-ons, cleaning surcharges), stock costs, credit debt, repair fees, walkouts, and XP progression.
4. **Rival Intel & Sabotage Tab:** Monitor LuxOptic Corp Vitality, authorize nighttime sabotage actions (charged on successful completion), dismiss sidewalk promoters, or execute the Commercial Buyout.
5. **Shop Upgrades Tab:** Purchase machine tier upgrades (`Cutter T2/T3`, `Repair Bench T2`), seating expansions (`6-Cap` / `8-Cap`), and decorative display fixtures. Cutter T2/T3 prices ($450/$680) purchase the machine upgrade/unlock; replacement heads are purchased separately at the costs in Section 7.2. Seating expansion prices remain **TBD balancing data** and must be set in the Shop Upgrade catalog before production.

---

## 11. Economy Balancing & Pacing Framework

### Target Gross Revenue Formula

The previous fixed geometric target (`$150 × 1.45^(L−1)`) and its Average Ticket values did not reconcile with the actual catalog: even a Level 1 standard optical order is `$45 + $30 = $75`, before tips or accessories. The MVP therefore derives the daily benchmark from the unlocked catalog rather than using an unrelated fixed average ticket.

For the initial balancing pass, use these explicit assumptions:
- `N_daily` is the actual final customer roster count after daily event modifiers. If the Sidewalk Promoter remains active for the full spawn window, its −30% modifier produces `round(baseline traffic × 0.70)` using standard nearest-integer rounding. If dismissed during the phase, the normal spawn rate resumes for future arrivals; already spawned customers are not removed. The traffic values in the matrix are the unmodified baseline.
- The repair quota is `N_repair = round(N_daily × 0.20)` using standard nearest-integer rounding.
- The remaining customers are optical customers: `N_optical = N_daily − N_repair`.
- For benchmark calculations only, optical SKU selection is uniformly distributed across all unlocked frame SKUs and all unlocked lens SKUs; frame and lens choices are independent. Runtime customer archetype weighting may produce a different actual mix.
- Repair types are uniformly distributed across repair types unlocked at that level.
- The benchmark uses suggested retail prices and base repair fees. Tips, impulse add-ons, cleaning surcharges, and player price-matrix changes are excluded.
- The Reputation level used for the target is snapshotted at the start of the Open Shop Phase. The target amount is calculated from the final actual roster count once the spawn schedule is complete (including any change caused by dismissing the Sidewalk Promoter).

Definitions:

\[
A_{\text{optical}}(L)=\operatorname{mean}(\text{unlocked frame retail})+
\operatorname{mean}(\text{unlocked lens retail})
\]

\[
A_{\text{repair}}(L)=\operatorname{mean}(\text{unlocked base repair fees})
\]

\[
R_{\text{target}}(L)=N_{\text{optical}}(L)A_{\text{optical}}(L)+N_{\text{repair}}(L)A_{\text{repair}}(L)
\]

\[
A_{\text{ticket}}(L)=R_{\text{target}}(L)/N_{\text{daily}}(L)
\]

The rival's daily target check compares **Core Service Revenue** (optical Frame + Lens revenue after the actual configured price/Sloppy Fit adjustment, plus base repair fees) against `R_target`. Tips, impulse accessories, and Ultrasonic Deep Clean surcharges are reported as ancillary revenue and do not count toward this check. The **Daily Net Contribution Target** is the same expected gross target minus `N_optical × A_optical_COGS`, where `A_optical_COGS` is the mean unlocked frame wholesale cost plus the mean unlocked lens wholesale cost (repair parts are included in the repair fee and have no separately tracked COGS in the MVP). It is a planning benchmark before rent, wages, tips, impulse sales, or debt repayment; it is not an additional wallet transaction.

### Master Economic Balance & Pacing Matrix

| Level | Rep XP | Store Cap | Daily Traffic | Avg. Ticket ($)* | Daily Gross Target ($) | Daily Net Contribution ($) | Station / Capacity Upgrade ($) | Recommended Stock Restock Budget ($) |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **1** | 0 XP | 4 Max | **5** | **64.50** | **322.50** | **222.50** | — (Starter Kit) | ~$125.00 (Plastic + Clear) |
| **2** | 300 XP | 4 Max | **7** | **85.24** | **596.67** | **386.67** | Cutter T2 / Carbide: **$450.00** | ~$250.00 (Metal + Sprays) |
| **3** | 800 XP | 6 Max | **9** | **89.54** | **805.83** | **525.83** | Cutter T3 / Diamond: **$680.00** + Lounge (**TBD**) | ~$350.00 (Blue-Cut + Cases) |
| **4** | 1,600 XP | 6 Max | **11** | **118.71** | **1,305.83** | **840.83** | Repair Bench T2: **$1,000.00** | ~$600.00 (Acetate Frames) |
| **5** | 3,000 XP | 8 Max | **13** | **126.67** | **1,646.67** | **1,063.33** | 8-Cap Luxury Sofa Upgrade (**TBD**) | ~$1,500.00 (Photochromic Stock) |
| **6 (MAX)** | 5,000 XP | 8 Max | **16** | **132.29** | **2,116.67** | **1,358.33** | Commercial Buyout Deed: **$10,000.00** | Full Catalog Restock |

*\*`Avg. Ticket` is the modelled blended ticket under the assumptions above, not a guaranteed per-customer amount. The target figures are initial balancing benchmarks and must be playtested against actual customer mix, configured prices, tips, impulse sales, and service throughput. Recommended Restock Budgets are planning estimates, not mandatory fixed costs.*

---

## 12. Data Persistence & Save System

* **Save Trigger:** Sleeping in the Office Bed during the Night Phase writes atomically via `.tmp` swap to `%APPDATA%/LocalLow/[Studio]/OpticalShopSimulator/save_slot_01.json`.
* **Serialized State Payload:**
  1. **Player & Economy:** Current Day, Cash Balance (`$`), Outstanding Credit Debt (`$`), Reputation Level & XP, unlocked items/upgrades, Day 1 tutorial completion flags, and persistent end-of-day financial report history.
  2. **Inventory & Shelves:** Exact item counts per Display Shelf slot, unlimited Backroom Storage, Countertop Impulse Rack stock, and Spare Cutter Heads' remaining durability percentages.
  3. **Unpacked Boxes Safety:** Any physical delivery boxes left unpacked on the floor at bedtime are automatically unpacked into **unlimited backroom storage** to prevent lost inventory. Backroom storage has no capacity limit in the MVP.
  4. **Station Reset Safety:** Active item slots in the Lens Cutter and Repair Bench return items to storage upon saving to prevent state corruption.
  5. **Rival State:** LuxOptic Corp Vitality (`0%–100%`), active morning graffiti flags, cooldown timer since last incoming rival attack, and per-action flags recording which one-time player sabotage actions have been used.

---

## 13. Unlock Matrix

| Level | XP Threshold | Stock & Repairs Unlocked | Cutter & Station Upgrades | Sabotage & Endgame Unlocked |
| :--- | :--- | :--- | :--- | :--- |
| **1** | 0 XP | Plastic Frames, Clear Lenses, Cloths, Screw/Bend Repairs | Standard Steel Head | None |
| **2** | 300 XP | Metal Frames, Cleaning Sprays, Broken Arm Repair | Carbide Head (Cutter T2) | Spray Paint Facade ($25) |
| **3** | 800 XP | Blue-Cut Lenses, Hard Cases, 6-Customer Lounge | Diamond Head (Cutter T3) | Glue / Block Entrance ($50) |
| **4** | 1,600 XP | Acetate Frames | Repair Bench T2 ($1,000) | — |
| **5** | 3,000 XP | Photochromic Lenses, 8-Customer Boutique | — | Swap Display Lenses ($120) |
| **6 (MAX)** | 5,000 XP | All Catalog Maxed | All Stations Maxed | Commercial Buyout Deed ($10,000) |

*Design Note:* The **Diamond Cutter Head (Cutter T3)** unlocks at Level 3 alongside Blue-Cut Lenses so players can prepare their workbench before **Acetate Frames** unlock at Level 4.

---

## 14. UI & Interface Mock-Ups

### 14.1 General HUD (FPS Perspective)
```text
+------------------------------------------------------------------------------------+
| [REP LVL. 3] [=======>    ] 450/800 XP          OPEN PHASE - 06:45 | CASH: $1,240  |
+------------------------------------------------------------------------------------+
|                                                                                    |
|                                  [ ( O ) ]                                         |
|                                   Patience (Green/Yellow/Red)                      |
|                              +----------------+                                    |
|                              | NPC Customer   |                                    |
|                              +----------------+                                    |
|                                                                                    |
|                                      +  FPS Reticle                                |
|                          [E] Interact with Counter                                 |
|                                                                                    |
+------------------------------------------------------------------------------------+
| OBJECTIVE: Serve customer at front desk | Unpacked boxes: 2                        |
+------------------------------------------------------------------------------------+
```

### 14.2 Snellen Exam Station (3-Phase Flow)
```text
+------------------------------------------------------------------------------------+
| EYE EXAM: RIGHT EYE (OD)                                  NPC PATIENCE: [=====>  ] |
+------------------------------------------------------------------------------------+
|    [SNELLEN OPTOTYPE CHART]   |                  [NPC TRIAL FRAME]                 |
|                               |                                                    |
|         E                     |            +------------+   +------------+         |
|       F P                     |            |  OD LENS   |   |  OCCLUDER  |         |
|     T O Z                     |            |  ACTIVE    |   |  CLOSED    |         |
|   L P E D                     |            +------------+   +------------+         |
| P E C F D                     |                 NPC: "Still a little blurry..."    |
| (Dynamic HLSL DoF Shader)     |                                                    |
+-------------------------------+----------------------------------------------------+
| [SPHERICAL LENS CASE]         | [CYLINDRICAL LENSES]   | [AXIS DIAL (0°-180°)]     |
| (+) RED:  [+0.50][+1.00]...   | (Rep 3+)               | Mouse Wheel / Drag:       |
| (-) BLUE: [-0.50][-1.00]...   | [ -0.25 ][ -0.50 ]...  |  <--  [ 70° ]  -->        |
+------------------------------------------------------------------------------------+
| CONTROLS: [Click] Insert Lens | [E] Confirm Step | [RMB] Exit Exam Station         |
+------------------------------------------------------------------------------------+
```

### 14.3 Lens Cutter Workbench & Cutter Head Rack
```text
+------------------------------------------------------------------------------------+
| LENS CUTTER WORKBENCH                                         ORDER: #104 (OD/OS)  |
+------------------------------------------------------------------------------------+
| [3D CUTTER HEAD RACK]   |       [CENTRAL CUTTING CHAMBER]         | [ORDER TICKET] |
|                         |                                         | Frame:         |
| [HEAD 1: STEEL]         |   +---------------------------------+   | Plastic (T1)   |
| Remaining Durability: [=====>  ] 65%    |   |   [FRAME SLOT]   [LENS SLOT]    |   |                |
| For: Clear / Plastic    |   |   (Clamped)      (Raw Clear)    |   | Lens & Rx:     |
|                         |   |                                 |   | Clear (+1.50)  |
| [HEAD 2: CARBIDE]       |   |           [SPINDLE]             |   +----------------+
| Remaining Durability: [========] 100%   |   |      (Active Head: T1)          |   | [CUT STRESS]   |
| For: Blue-Cut / Metal   |   |                                 |   | [====>     ]40%|
|                         |   +---------------------------------+   | (Limit: 75%)   |
| [HEAD 3: DIAMOND]       |                                         |                |
| Locked (Rep 3+)         |  Machine Status: READY TO CUT           | Shatter Risk:  |
|                         |                                         | 0% (Safe)      |
+-------------------------+-----------------------------------------+----------------+
| CONTROLS: [E] Start Cut | [Space] Stress Brake | [Click Rack] Swap Cutter Head     |
+------------------------------------------------------------------------------------+
```

### 14.4 Checkout Counter, Cash Register & Impulse Rack
```text
+------------------------------------------------------------------------------------+
| CHECKOUT COUNTER                                           CUSTOMER: [HAPPY ^_^]   |
+------------------------------------------------------------------------------------+
| [CUSTOMER & DELIVERY TRAY]    |                 [CASH REGISTER]                    |
|                               |  +----------------------------------------------+  |
| +--------------------------+  |  | ORDER: $75.00 + SPRAY: $12.00 = TOTAL: $87.00 |  |
|                               |  | RECEIVED: $100.00       CHANGE: $13.00         |  |
| | Glasses Delivery Tray    |  |  +----------------------------------------------+  |
| | [Finished Glasses [V] ]  |  |  [OPEN CASH DRAWER]                               |
| +--------------------------+  |  | BILLS: [$50]  [$20]  [$10]  [$5]  [$1]          |
|                               |  | COINS: [50¢]  [25¢]  [10¢]                      |
| Cash Offered by Customer:     |  +----------------------------------------------+  |
| [$100.00] (Click to collect)  |  Assembled Change: $13.00 ([RMB] to remove)        |
|                               |  [ >>> PRINT RECEIPT (E / CLICK) <<< ] Flashing    |
+-------------------------------+----------------------------------------------------+
| [CONTACTLESS POS TERMINAL]    | [COUNTERTOP IMPULSE RACK]                          |
| AMOUNT DUE: $87.00            | [Spray $12 (x8)] [Cloth $8 (x10)] [Case $15 (x6)]  |
| [ ( o ) Tap Card ]            | Customer: "I'll grab a cleaning spray too!" (+$12) |
+-------------------------------+----------------------------------------------------+
| CONTROLS: [LMB] Pick Change | [RMB] Remove Bill/Coin | [E] Print Receipt           |
+------------------------------------------------------------------------------------+
```

---

## 15. Audio Matrix & SoundDef System

| ID SoundDef ScriptableObject | Audio Mixer Channel | Trigger Event | Sound Description |
| :--- | :--- | :--- | :--- |
| `SoundDef_OccluderSlide` | `SFX_Stations/Snellen` | Sliding occluder over eye | Smooth mechanical slide click |
| `SoundDef_TrialLens_Insert` | `SFX_Stations/Snellen` | Inserting lens into Trial Frame | Solid plastic/metal click |
| `SoundDef_AxisDial_Detent` | `SFX_Stations/Snellen` | Axis dial rotation step ($10^\circ$) | Mechanical notched detent |
| `SoundDef_Focus_PerfectTone` | `SFX_Stations/Snellen` | Perfect prescription alignment | Harmonic crystalline chime |
| `SoundDef_Cutter_HeadSnap` | `SFX_Stations/Cutter` | Cutter head swap on spindle | Magnetic metallic snap |
| `SoundDef_Cutter_Hum_Optimal` | `SFX_Stations/Cutter` | Cutting with healthy head | Smooth motor hum |
| `SoundDef_Cutter_Screech_Worn` | `SFX_Stations/Cutter` | Cutting with head below 20% remaining durability | High-pitched friction screech |
| `SoundDef_Cutter_Shatter` | `SFX_Stations/Cutter` | Lens destruction event | Sharp glass shatter |
| `SoundDef_Repair_ScrewDriver` | `SFX_Stations/Repair` | Holding `[E]` on Loose Screw | Micro-screwdriver whirring |
| `SoundDef_Repair_BendCreak` | `SFX_Stations/Repair` | Bending frame bridge (`[Space]`) | Subtle metallic/acetate flex creak |
| `SoundDef_Repair_PartSnap` | `SFX_Stations/Repair` | Snapping replacement temple arm | Crisp hinge snap |
| `SoundDef_Repair_Slip` | `SFX_Stations/Repair` | 1st-attempt repair miss | Dull metallic slip |
| `SoundDef_Repair_Complete` | `SFX_Stations/Repair` | Successful repair completion | Positive verification chime |
| `SoundDef_DoorBell_Chime` | `SFX_Ambience` | Customer entering storefront | Classic shop door bell |
| `SoundDef_Impulse_Pick` | `SFX_Stations/CashRegister` | Customer grabs countertop impulse item | Soft item pickup rustle |
| `SoundDef_Cash_Drop` | `SFX_Stations/CashRegister` | Customer places bills on counter | Crisp paper drop |
| `SoundDef_CashDrawer_KaChing` | `SFX_Stations/CashRegister` | Cash transaction initiated | Mechanical *"KA-CHING!"* |
| `SoundDef_Coin_Pick` / `Bill_Pick` | `SFX_Stations/CashRegister` | Picking cash/coin from drawer | Coin clink / bill rustle |
| `SoundDef_POS_Beep` | `SFX_Stations/CashRegister` | POS contactless approval | Electronic confirmation beep |
| `SoundDef_Receipt_Print` | `SFX_Stations/CashRegister` | Transaction receipt print | Thermal printer whir |
| `SoundDef_Security_Whistle` | `SFX_Ambience/Exterior` | Spotted by Night Security Guard | Sharp patrol whistle |

---

## 16. Scope & Risk Register

| Feature / System | Complexity | Risk Level | Mitigation Strategy |
| :--- | :--- | :--- | :--- |
| **HLSL Snellen DoF Shader** | Medium | Medium | Utilize URP Volume Depth-of-Field overrides with per-eye focal blur parameters. |
| **Grid Placement Physics** | Medium | Low | Use AABB bounding box collision checks prior to shelf/floor snap. |
| **Customer AI NavMesh** | Medium | Medium | Pre-bake navigation meshes; implement waypoint queuing arrays and dynamic cap checks. |
| **Cutter Head Wear Pipeline** | Low | Low | Centralize wear stats and shatter modifiers in ScriptableObjects. |
| **Night Stealth Flashlight Cone** | Low | Low | Trigger volume + raycast line-of-sight check from guard patrol waypoint agent. |
| **JSON Serialization** | Low | Low | Atomic write via temporary `.tmp` save files with unpacked-box safety fallback. |
| **Catalog-Derived Economy Targets** | Medium | Medium | Centralize SKU costs/prices and roster counts in one balance calculator; validate outputs with automated tests. |
| **Timed Phase Closure & Customer Cleanup** | Medium | Medium | Use a single phase-state authority; cancel unfinished jobs and return items before entering Night Phase. |
| **Credit Debt Ledger** | Low | Low | Keep cash wallet and outstanding debt as separate serialized balances. |

---

## 17. Decision Log

| ID | Decision Item | Selected Architecture | Design Rationale |
| :--- | :--- | :--- | :--- |
| **D1** | Opening Mechanics | Manual `"OPEN/CLOSED"` Door Sign + `[T]` Early Close | Grants full player control over preparation and eliminates empty-store waiting. |
| **D2** | End Condition | Single Rival (*LuxOptic Corp*) + $10,000 Buyout Deed | Scopes competitor AI for MVP while offering both cozy organic and prank paths to 0% Vitality. |
| **D3** | Casual Exam Flow | 3-Phase Trial Frame (Sphere/Cyl/Axis) | Replaces optical math with intuitive visual/audio feedback. |
| **D4** | Forgiving Fit & Repair Rules | Sloppy Fit tip/discount rule + 2-Strike Repair tolerance | Prevents minor technical mistakes from causing automatic failure while retaining the separate patience/walkout system. |
| **D5** | Cutter Tool Wear | Physical magnetic rack + Head wear & stress matrix | Adds tactile laboratory maintenance without overwhelming complexity. |
| **D6** | Cash Register & Impulse | Dual-channel cash/POS + Automated change LED + Impulse rack | Provides satisfying physical handling with zero mental math and automatic margin boosters. |
| **D7** | Daily Traffic Pacing | Scaled 5 $\rightarrow$ 16 daily customers + 4/6/8 shop capacity | Aligns daily traffic and interior capacity with a catalog-derived revenue benchmark while keeping service times genuinely cozy. |


---

## 18. Open Production Parameters

The following values are not logical contradictions, but they are required before implementation can be considered production-ready. They must be set in centralized configuration data rather than hard-coded across systems.

| Parameter | Current Status | Required Decision |
| :--- | :--- | :--- |
| Starting wallet balance | **TBD** | Set the exact Day 1 starting cash; starter stock is prepaid. |
| Runtime customer archetype weights | **TBD** | Define Budget-Conscious / Standard / Professional spawn percentages by Reputation level. |
| Runtime optical SKU weights | **TBD** | Define how non-Professional customers select among unlocked frame and lens SKUs. |
| Seating expansion prices | **TBD** | Set the Level 3 Lounge and Level 5 Luxury Sofa purchase prices. |
| Spawn scheduler | **TBD** | Define exact arrival intervals/distribution while guaranteeing the final roster spawns within the 480-second window. |
| Snellen trial values | **TBD** | Define the complete Sphere/Cylinder lens-value ranges and increments, generated target prescription ranges, and the error bands separating Perfect Fit from Sloppy Fit. Axis targets remain multiples of 10°. |
| Cutter stress tuning | **TBD** | Define stress increase per cut, brake reduction rate, and the time profile for Tier 2/3 materials. |
| Repair minigame tuning | **TBD** | Define base green-zone/bullseye widths, needle speed, torque timing windows, and Broken Arm color/side generation. Repair Bench T2 widens the base green zones by 30%. |
| Incoming rival attack chance and selection weights | **TBD** | Define the probability of an attack when the 2-day cooldown is clear, plus selection weights between Graffiti and Sidewalk Promoter when both are permitted (Thriving state). |
| Application quit behavior | **TBD** | Define whether quitting outside the Bed save trigger prompts a warning, autosaves, or discards the current unsaved day. |

**Implementation rule:** all TBD values above should live in ScriptableObjects or a single balance configuration asset. The formulas and state transitions in this GDD remain the source of truth; changing a tuning value must not create a second implementation of the same rule.
