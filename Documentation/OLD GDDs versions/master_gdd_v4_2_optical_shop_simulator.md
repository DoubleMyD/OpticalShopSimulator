# 🕶️ Optical Shop Simulator — Master Game Design Document

**Version:** 4.2 (Unified Master Specification — Fully Reconciled Architecture, Pacing & UX)  
**Engine:** Unity 3D — First Person  
**Scope:** Solo / Small Team Development (MVP Scoped)  
**Status:** Approved Master Specification  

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
* **Open Shop Phase (Real-time Operations & Service):** Customers arrive according to Reputation level. The player manages seating queues and station minigames (Snellen Exam, Lens Cutter Workbench, Repair Bench, Checkout Register). The phase ends automatically when the operational clock (**480 real-time seconds / 8 minutes**) reaches zero, triggering a **60-second grace window** for remaining active jobs.
  * *Early Close QoL:* If all spawned daily customers have been served before the 480-second timer expires, a HUD prompt (`"All daily appointments served — Press [T] to Close Shop Early"`) allows skipping straight to the Night Phase.
* **Night Phase (Management, Planning & Sabotage):** Fully **untimed**. The player uses the Laptop Hub for financial review, inventory restocking, price matrix tuning, and competitor monitoring. Free-form holographic furniture placement is enabled. Players may explore the 3D Exterior Zone to perform nighttime rival pranks/sabotage while avoiding the patrol guard. Interacting with the **Office Bed** saves data and advances to the next day.

### Daily Phase Rules Matrix

| Operational Dimension | Morning Phase | Open Shop Phase | Night Phase |
| :--- | :--- | :--- | :--- |
| **Time Limit** | Soft Untimed (Player-controlled sign) | Hard Timed (480s + 60s grace, or `[T]` Early Close) | Fully Untimed (Free exploration) |
| **Customer AI Spawns** | Inactive | Active (Scales 4 $\rightarrow$ 6 $\rightarrow$ 8 inside cap) | Inactive |
| **Minigame Stations** | Maintenance only (Graffiti cleaning) | All Stations Active (Exam, Cutter, Repair, Checkout) | Inactive |
| **Exterior Access** | Immediate Storefront Exterior | Immediate Storefront Exterior | Full District Street Navigation |
| **Phase Conclusion** | Flipping `"OPEN"` Door Sign | Operational Clock Expires / Early Close | Sleeping in Office Bed |

### 2.1 Day 1 Onboarding & Diegetic Tutorial
To prevent new-player overwhelm without breaking immersion, **Day 1** features an optional, non-intrusive **Diegetic Checklist** on the top-left HUD (toggleable via *"Skip Guided Prompts"* in the Pause Menu):
* **Morning Phase (Day 1):** 2 pre-paid starter boxes (*Plastic Frames* & *Clear Lenses*) spawn outside the door. Prompts guide the player to pick up boxes (`[F]`), stock display shelves (`[E]`), inspect the Laptop Hub (`[Tab]`), and flip the sign to `"OPEN"`.
* **Open Shop Phase (Day 1 — Scripted First 3 Customers):**
  1. *Customer 1 (Walk-in Repair — Loose Screw):* Introduces Front Desk diagnostic handoff and the Repair Bench without requiring stock or an eye exam.
  2. *Customer 2 (Simple Sphere Prescription):* Introduces the Snellen Eye Exam (Phase 1 Sphere only), Lens Cutter Machine (Steel Cutter Head), and Cash Register change assembly.
  3. *Customer 3 (Standard Order + Impulse Accessory):* Introduces countertop impulse add-ons and POS contactless checkout.
* **Night Phase (Day 1):** Prompts the player to review the Financial Report on the Laptop Hub and sleep in the Office Bed to trigger the first end-of-day save.

---

## 3. Core Economy & Unified XP Ledger

Satisfied customer transactions and completed repair jobs generate **Cash ($)** and **Shop Reputation (XP)**. Reinvesting cash funds inventory orders, cutter head replacements, machine upgrades, shop decorations, and sabotage operations.

### Player Wallet ($) & Tip Formula
* **Inflow:** Direct customer sales (frames, lenses, impulse accessories), service tips, and repair fees.
* **Outflow:** Stock procurement, cutter head replacement, machine/seating upgrades, furniture purchases, sabotage operations, and commercial buyout acquisition.
* **Bankruptcy Protection (Zero Soft-Lock):** The wallet cannot drop below **$0.00**. If cash reaches zero, emergency basic *Plastic Frames* and *Clear Lenses* remain purchasable on credit at a **$1.2\times$ cost markup**.
* **Tip Calculation Rule (Single Source of Truth):** Tips are calculated exclusively on the **base service total** (Frames + Lenses for optical orders; base Repair Fee for repairs, excluding impulse accessories and ultrasonic cleaning surcharges):
  * **Perfect Fit Eye Exam:** **+50% Cash Tip** when the order is eligible for tips (**Fair Price** or **Super Deal**) + **+15 XP** for a technically perfect exam. An *Accepted Markup* penalty disables the Cash Tip, but does **not** remove the +15 XP technical-quality reward. A *Sloppy Fit* removes both Perfect Fit bonuses.
  * **1st-Attempt Perfect Repair:** **+25% Cash Tip** + **+5 Bonus XP**.

### Unified Shop Reputation (XP) Ledger
A progress bar on the top-left HUD displays current Reputation Level (1–6) and numerical XP progression.

| Event / Trigger | XP Delta | Condition / Notes |
| :--- | :--- | :--- |
| **Standard Glasses Sale** | **+10 XP** | Base reward upon checkout completion |
| **Perfect Fit Eye Exam Bonus** | **+15 XP** | All tested axes/diopters locked within target tolerance. Awarded for technical accuracy even if the order received an *Accepted Markup* penalty; that penalty disables the Cash Tip, not XP. Not awarded for *Sloppy Fit*. |
| **Super Deal Price Bonus** | **+5 XP** | Order priced at $< 0.90 \times P_{\text{sug}}$ |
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
| `[Right Mouse Button]` | Stations / Cash Register | Exit station camera / Remove last bill or coin from change tray |
| `[Mouse Wheel]` / `[Drag]` | Snellen Exam / Repair Bench | Rotate Axis Dial ($10^\circ$ steps) / Drag replacement temple arm |
| `[Tab]` | Inside Shop / Office | Quick-open Laptop Hub interface |
| `[T]` | Open Shop Phase (Queue Empty) | Early Close Shop (skip remaining clock to Night Phase) |

---

## 6. Customer AI, Capacity & Patience Engine

### Customer Archetypes

| Archetype | Budget Max Multiplier ($P_{\text{sug}}$) | Base Patience Decay | Unique Behavior |
| :--- | :--- | :--- | :--- |
| **Budget-Conscious (*Risparmiatore*)** | $\le 1.15\times$ | $1.4\text{ u/sec}$ (Very Patient) | Checks prices closely; rejects high markup; content to wait seated. |
| **Standard** | $\le 1.35\times$ | $2.0\text{ u/sec}$ (Balanced) | Moderate waiting tolerance; accepts mild price increases; leaves average tips. |
| **Professional (*Professionista*)** | $\le 1.80\times$ | $2.8\text{ u/sec}$ (Hasty) | High budget; requests Tier 2–3 lenses; demands quick front desk service. |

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
Price verification occurs at the Front Desk before the exam or lens cut begins (comparing total retail price against combined $P_{\text{sug}}$):
- **Super Deal ($P < 0.90 \times P_{\text{sug}}$):** Green `$$$` emote; **+15 patience restored**; **+5 bonus XP** on checkout; eligible for tips and Countertop Impulse Add-Ons (`45%` base / `65%` *Perfect Fit*).
- **Fair Price ($0.90 \le P \le 1.00 \times P_{\text{sug}}$):** Green smile emote; normal processing (**+10 XP**); eligible for tips and Countertop Impulse Add-Ons (`45%` base / `65%` *Perfect Fit*).
- **Accepted Markup ($1.00 \times P_{\text{sug}} < P \le \text{Budget Max}$):** Sweat drop emote; instant **−15% patience penalty**; sale guaranteed, but **all Cash Tips and impulse purchases are disabled** (`ImpulseChance = 0%`). XP for completed work and technical exam accuracy is unaffected.
- **Over Budget ($P > \text{Budget Max}$):** Red angry emote; immediate rejection (`ExitAngryState`, **−5 XP**).

### Dynamic Store Capacity & Patience Rules
- **Scalable Store Capacity:**
  - *Level 1–2 (Starter Shop):* **4 Customers Max** inside (1 Front Desk, 1 Exam Chair, 2 Waiting Seats).
  - *Level 3–4 (Expanded Lounge):* **6 Customers Max** inside (+2 Waiting Chairs upgrade).
  - *Level 5–6 (Flagship Boutique):* **8 Customers Max** inside (+2 Luxury Sofa upgrade).
- **Seated Buff:** Seated customers decay at **$1.0\text{ u/sec}$**, providing over 100 seconds of total buffer time.
- **Patience Freeze (Clarified):** Customer patience in `WaitingForGlassesState` is **100% frozen** whenever the player is actively interacting with the **Lens Cutter Machine** (whether cutting that specific customer's lenses or another queued order). Once the player exits the Lens Cutter camera, normal seated decay ($1.0\text{ u/sec}$) resumes until checkout begins.
- **Closing Clock Grace Window:** When the 480s shop clock reaches 0, a **60-second grace window** begins. Afterwards, remaining customers decay at **$2\times$ base speed** until served or walked out.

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

| Cutter Head Type | Tier Unlock | Compatible Materials | Service Life | Unit Cost (Laptop) |
| :--- | :--- | :--- | :--- | :--- |
| **Standard (Steel)** | Level 1 (Default) | Clear Lenses / Plastic Frames | 15 cuts | $15.00 |
| **Carbide (Reinforced)** | Level 2 (Rep 2+) | Blue-Cut Lenses / Metal Frames | 12 cuts | $35.00 |
| **Diamond** | Level 3 (Rep 3+) | Photochromic Lenses / Acetate Frames | 10 cuts | $65.00 |

#### Wear Cycle, Stress Brake & Shatter Mechanics
- **Normal Operating Conditions (0% Shatter Risk):** Shatter risk remains at **0%** as long as the active cutter head matches or exceeds the material tier, wear is $> 0\%$, and cutting stress stays $\le 75\%$.
- **100%–50% Wear:** Smooth cut, clean motor hum (`SoundDef_Cutter_Hum_Optimal`).
- **49%–20% Wear:** Yellow LED indicator illuminates on the spindle.
- **< 20% Wear (Critical):** Red flashing LED, high-pitched friction screech (`SoundDef_Cutter_Screech_Worn`), cutting speed reduced by 40%.
- **Stress Bar & Brake (`[Space]`):** During high-tier cuts (Metal/Acetate), a cutting stress bar rises; holding `[Space]` brakes spindle speed to keep stress below the **75% threshold**.
- **Shatter Trigger ($P_{\text{shatter}}$):** Operating at **0% wear**, exceeding 75% cutting stress, or using an under-tiered cutter head (e.g., Steel head on Acetate frame) elevates shatter risk to **75%**.
  - *Shatter Event:* Loud glass crash (`SoundDef_Cutter_Shatter`). The raw lens is destroyed, while the frame returns undamaged to the tray. The player inserts a spare raw lens to retry.
- **Magnetic 3D Tool Rack:** Workbench features a magnetic side rack. One click expels the worn head; clicking a spare head snaps it onto the spindle (`SoundDef_Cutter_HeadSnap`).

---

### 7.3 Repair Bench

#### Operational Role & AI Flow
Walk-in repair customers (~20% of daily spawns, capped at max 1 active repair customer at a time) provide rapid cash and XP injections without requiring raw lens stock or a Snellen eye exam:
* **FSM Path:** `[SpawnState]` $\rightarrow$ `[LobbyQueueState]` $\rightarrow$ `[FrontDeskOrderState]` (Diagnostic handoff, no price gate) $\rightarrow$ `[WaitingForRepairState]` (Seated, patience decays at $1.0\text{ u/sec}$) $\rightarrow$ `[CheckoutCashRegisterState]` $\rightarrow$ `[ExitSatisfiedState]`.
* **No Stock Dependency (Zero Soft-Lock):** Micro-parts (screws, nose pads, generic temple arms) are drawn from an infinite built-in **Bench Parts Caddy** included in the flat service fee.

#### Repair Job Types & Minigames

| Repair Type | Tier Unlock | Input Mechanic & Controls | Success Condition | Payout & XP |
| :--- | :--- | :--- | :--- | :--- |
| **1. Loose Screw** | Level 1 (Default) | Hold `[E]` to drive micro-screwdriver; release inside green torque zone. | Release within target zone before over-torquing (red zone). | **$20.00** / +5 XP (+5 XP & +25% tip Perfect) |
| **2. Bent Frame** | Level 1 (Default) | Alignment needle oscillates across bridge gauge; press `[Space]` to bend back. | Stop needle inside central $0^\circ$ alignment zone (2 passes). | **$25.00** / +5 XP (+5 XP & +25% tip Perfect) |
| **3. Broken Arm** | Level 2 (Rep 2+) | Drag matching temple arm from Bench Caddy to hinge socket, then tap `[E]` to pin. | Correct arm side (Left/Right) + color match snapped into socket. | **$35.00** / +8 XP (+5 XP & +25% tip Perfect) |

#### Forgiving Two-Strike Rule & T2 Upgrade
* **Two-Strike Tolerance:** Players have **2 attempts** per repair job.
  * *1st Attempt Miss:* Minor slip (`SoundDef_Repair_Slip`), immediate retry allowed.
  * *2nd Attempt Miss (Failure):* Glasses returned unharmed; customer leaves disappointed (`ExitAngryState`, **$0.00**, **−5 XP**).
* **Perfect Repair Bonus:** Completing the job on the **1st attempt** inside the inner bullseye zone grants a **+25% Cash Tip** (calculated on base repair fee) and **+5 Bonus XP**.
* **Repair Bench T2 Upgrade ($1,000.00 — Rep Level 4):** Widens green target zones by **+30%** across all repair minigames and unlocks **Ultrasonic Deep Clean** (auto-completes alongside any repair for a flat **+$10.00** hygiene surcharge added to the ticket; excluded from the +25% tip calculation).

---

### 7.4 Checkout Counter, Cash Register & Impulse Add-Ons

#### Impulse Purchase Trigger Rules (Zero Friction)
- When a satisfied customer steps up to `CheckoutCashRegisterState` (provided they did **not** receive an *Accepted Markup* sweat-drop penalty at the front desk, which sets `ImpulseChance = 0%`), they have a **45% base chance** (increased to **65%** on a *Perfect Fit* exam) to automatically pick up 1 available accessory from the **Countertop Impulse Rack**.
- The item is added directly to the register's `TOTAL` with a cheerful bark (*"I'll grab a cleaning spray too!"* + `SoundDef_Impulse_Pick`)—requiring zero extra labor and bypassing the Front Desk `Budget Max` check.

#### Dual-Channel Payment Processing
- **Card / POS Contactless (~30%):** Customer holds card; POS displays total. Click green button to emit `SoundDef_POS_Beep` and conclude sale in 2 seconds.
- **Cash Operations (~70%):**
  1. Glasses placed in delivery tray. Customer drops cash on counter (`SoundDef_Cash_Drop`).
  2. Click cash to open drawer with mechanical *"KA-CHING!"* (`SoundDef_CashDrawer_KaChing`).
  3. **Green LED Display:** Shows `TOTAL: $XX.XX`, `RECEIVED: $XX.XX`, `CHANGE DUE: $XX.XX` (**Zero mental math required**).
  4. **Tactile Change Assembly:** Click bill/coin slots (`$50, $20, $10, $5, $1` | `50¢, 25¢, 10¢`) to assemble change. Right-click (`[RMB]`) removes incorrect bills/coins.
  5. **Receipt Printer:** When change matches, *"Print Receipt"* flashes green; click or press `[E]` to print (`SoundDef_Receipt_Print`) and complete sale.

---

## 8. Sabotage System & Night Stealth

### Tone & Design Alignment
To preserve the game's **cozy entrepreneurial** core, sabotage is strictly **optional and prank-based**. Players can win purely through high-reputation organic commerce (which passively pressures the rival), or accelerate rival decline through low-stakes nighttime pranks in the 3D Exterior Zone.

### Incoming Rival Attacks (Morning / Open Phase)
**LuxOptic Corp** only launches attacks when its **Vitality is > 25%** and no more than **once every 2 in-game days**:
* **1. Exterior Graffiti (Morning Phase):** Cartoonish tags appear on the player's storefront glass/walls, increasing customer patience decay by **$1.25\times$** and applying a **−5 XP** penalty per checkout until cleaned. Equip the **Sponge & Bucket** by the front door and scrub 3–4 decals (`[Hold LMB]`, ~5 seconds total).
* **2. Rival Sign-Spinner / Promoter (Open Phase):** Stands on the public sidewalk handing out flyers, reducing customer spawn rate by **30%**. Dismissed either by paying the **Shady Contact ($100.00)** via the Laptop Hub or by serving **3 customers with a Super Deal** (`< 0.90x P_sug`) to make them leave out of embarrassment.

### Outgoing Player Sabotage (Night Phase — 3D Exterior Zone)
During the untimed **Night Phase**, the player can cross the street to **LuxOptic Corp** and interact (`[E]`) with marked **Sabotage Nodes** once unlocked and funded via the Laptop Hub:

| Sabotage Action | Unlock | Cost ($) | Vitality Impact | Execution Mechanic (3D Exterior) | Catch Risk |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **1. Spray Paint Facade** | Rep Liv. 2 | $25.00 | **−10% Vitality** | Equip spray can; hold `[LMB]` for 3 sec on rival window node. | Low (10%) |
| **2. Glue / Block Entrance** | Rep Liv. 3 | $50.00 | **−20% Vitality** | Place *"Closed for Lice"* sign & jam front door lock (`[Hold E]`, 4 sec). | Medium (25%) |
| **3. Swap Display Lenses** | Rep Liv. 5 | $120.00 | **−35% Vitality** | Sneak to exterior display hatch; swap prescription labels (`[E]` timing check). | High (45%) |
| **4. Commercial Buyout** | Max Rep + 0% Vitality | $10,000.00 | **Permanent Elimination** | Executed cleanly via Laptop Hub (Legal Acquisition). | 0% (Legal) |

### Night Security Patrol & Stealth Rules
* **Patrol Behavior:** A single **District Security Guard** walks a predictable, telegraphed waypoint loop along the street at night with a visible **flashlight cone**.
* **Catch Trigger:** Catch risk is only rolled if the player is **spotted inside the flashlight cone** while performing an action (or if they fail the timing check). Staying out of the cone guarantees **0% catch rate**.
* **Fine Penalty:** If caught, the guard blows a whistle (`SoundDef_Security_Whistle`), teleports the player back to their storefront, cancels the sabotage, and charges a municipal fine of **20% of current wallet balance (min $30, max $250)**. If wallet is $0, the player receives a **−25 XP** penalty instead (never soft-locking cash).

---

## 9. Rival Shop System (LuxOptic Corp)

* **Single Primary Competitor (MVP Scoped):** The district features one flagship corporate rival (**LuxOptic Corp**) directly across the street, starting at **100% Vitality** on Day 1.
* **Organic Market Pressure (100% Cozy Path):** Every day the player achieves or exceeds their **Daily Gross Revenue Target** ($R_{\text{target}}$), LuxOptic loses **−5% Vitality** naturally due to lost market share.
* **Daily Recovery:** If the player misses their daily revenue target *and* performs no sabotage, LuxOptic recovers **+5% Vitality** (capped at 100%).
* **Vitality Threshold States:**
  * **100%–51% (Thriving):** Clean modern storefront; can trigger Morning Graffiti or Sidewalk Promoter events.
  * **50%–26% (Struggling):** Flickering neon sign, clearance posters in window; Sidewalk Promoter attacks disabled.
  * **25%–1% (Failing):** Partially boarded windows; all incoming rival sabotage disabled.
  * **0% (Bankrupt / Condemned):** Doors chained, *"FOR LEASE"* sign displayed; unlocks the **$10,000.00 Commercial Buyout Deed** on the Laptop Hub.

---

## 10. The Laptop Hub & Price Matrix

Central management console (`[Tab]`) featuring 5 dedicated tabs:
1. **Price Matrix Tab:** Adjust retail prices per individual SKU in **$1.00 increments** or via quick presets (`-10% Super Deal`, `Suggested Retail`, `+15% Margin`). Displays live color-coded archetype icons showing which customer tiers will accept or reject the current price.
2. **Stock & Supplies Tab:** Procurement catalog for frames, lenses, impulse accessories, and cutter head replacements.
3. **Financial Reports Tab:** End-of-day breakdowns of gross revenue, stock costs, tips, repair fees, walkouts, and XP progression.
4. **Rival Intel & Sabotage Tab:** Monitor LuxOptic Corp Vitality, fund nighttime sabotage operations, dismiss sidewalk promoters, or execute the Commercial Buyout.
5. **Shop Upgrades Tab:** Purchase machine tier upgrades (`Cutter T2/T3`, `Repair Bench T2`), seating expansions (`6-Cap` / `8-Cap`), and decorative display fixtures.

---

## 11. Economy Balancing & Pacing Framework

### Target Gross Revenue Formula
Target daily gross revenue $R_{\text{target}}$ at Reputation Level $L$:

$$R_{\text{target}}(L) = 150.00 \times (1 + 0.45)^{L - 1}$$

### Master Economic Balance & Pacing Matrix

| Level | Rep XP | Store Cap | Daily Traffic | Avg. Ticket ($)* | Daily Gross Target ($) | Daily Net Target ($) | Station / Capacity Upgrade ($) | Recommended Stock Restock Budget ($) |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **1** | 0 XP | 4 Max | **5** | ~$30.00 | $150.00 | $85.00 | — (Starter Kit) | ~$125.00 (Plastic + Clear) |
| **2** | 300 XP | 4 Max | **7** | ~$31.07 | $217.50 | $130.00 | Cutter T2 / Carbide: **$450.00** | ~$250.00 (Metal + Sprays) |
| **3** | 800 XP | 6 Max | **9** | ~$35.04 | $315.38 | $195.00 | Cutter T3 / Diamond: **$680.00** + Lounge | ~$350.00 (Blue-Cut + Cases) |
| **4** | 1,600 XP | 6 Max | **11** | ~$41.57 | $457.29 | $285.00 | Repair Bench T2: **$1,000.00** | ~$600.00 (Acetate Frames) |
| **5** | 3,000 XP | 8 Max | **13** | ~$51.01 | $663.08 | $420.00 | 8-Cap Luxury Sofa Upgrade | ~$1,500.00 (Photochromic Stock) |
| **6 (MAX)** | 5,000 XP | 8 Max | **16** | ~$60.09 | $961.46 | $610.00 | Commercial Buyout Deed: **$10,000.00** | Full Catalog Restock |

*\*Note: `Avg. Ticket ($)` reflects the blended daily average across optical orders (Frame + Lens), walk-in repairs (~20% of traffic), impulse add-ons, and tips required to hit $R_{\text{target}}(L)$.*

---

## 12. Data Persistence & Save System

* **Save Trigger:** Sleeping in the Office Bed during the Night Phase writes atomically via `.tmp` swap to `%APPDATA%/LocalLow/[Studio]/OpticalShopSimulator/save_slot_01.json`.
* **Serialized State Payload:**
  1. **Player & Economy:** Current Day, Cash Balance (`$`), Reputation Level & XP, unlocked items/upgrades, and Day 1 tutorial completion flags.
  2. **Inventory & Shelves:** Exact item counts per Display Shelf slot, Countertop Impulse Rack stock, and Spare Cutter Heads durability percentages.
  3. **Unpacked Boxes Safety:** Any physical delivery boxes left unpacked on the floor at bedtime are automatically unpacked into backroom storage (or refunded at 100% cost if storage is full) to prevent lost inventory.
  4. **Station Reset Safety:** Active item slots in the Lens Cutter and Repair Bench return items to storage upon saving to prevent state corruption.
  5. **Rival State:** LuxOptic Corp Vitality (`0%–100%`), active morning graffiti flags, and cooldown timer since last rival sabotage.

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
| Wear: [=====>  ] 65%    |   |   [FRAME SLOT]   [LENS SLOT]    |   |                |
| For: Clear / Plastic    |   |   (Clamped)      (Raw Clear)    |   | Lens & Rx:     |
|                         |   |                                 |   | Clear (+1.50)  |
| [HEAD 2: CARBIDE]       |   |           [SPINDLE]             |   +----------------+
| Wear: [========] 100%   |   |      (Active Head: T1)          |   | [CUT STRESS]   |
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
| `SoundDef_Cutter_Screech_Worn` | `SFX_Stations/Cutter` | Cutting with head <20% wear | High-pitched friction screech |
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

---

## 17. Decision Log

| ID | Decision Item | Selected Architecture | Design Rationale |
| :--- | :--- | :--- | :--- |
| **D1** | Opening Mechanics | Manual `"OPEN/CLOSED"` Door Sign + `[T]` Early Close | Grants full player control over preparation and eliminates empty-store waiting. |
| **D2** | End Condition | Single Rival (*LuxOptic Corp*) + $10,000 Buyout Deed | Scopes competitor AI for MVP while offering both cozy organic and prank paths to 0% Vitality. |
| **D3** | Casual Exam Flow | 3-Phase Trial Frame (Sphere/Cyl/Axis) | Replaces optical math with intuitive visual/audio feedback. |
| **D4** | Forgiving Fit & Repair Rules | Sloppy Fit tip/discount rule + 2-Strike Repair tolerance | Eliminates frustrating soft-locks and abrupt customer walkouts for casual players. |
| **D5** | Cutter Tool Wear | Physical magnetic rack + Head wear & stress matrix | Adds tactile laboratory maintenance without overwhelming complexity. |
| **D6** | Cash Register & Impulse | Dual-channel cash/POS + Automated change LED + Impulse rack | Provides satisfying physical handling with zero mental math and automatic margin boosters. |
| **D7** | Daily Traffic Pacing | Scaled 5 $\rightarrow$ 16 daily customers + 4/6/8 shop capacity | Preserves exact gross/net revenue curve while keeping service times genuinely cozy. |
