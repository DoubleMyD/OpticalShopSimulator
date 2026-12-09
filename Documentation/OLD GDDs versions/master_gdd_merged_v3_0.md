# 🕶️ Optical Shop Simulator — Master Game Design Document

**Version:** 3.0 (Merged Master: Core Architecture + Casual Redesign Addendum)  
**Engine:** Unity 3D — First Person  
**Scope:** Solo / Small Team Development (MVP Scoped)  
**Status:** Approved Master Specification  

---

## Master Index

1. [Game Overview](#1-game-overview)
2. [Macro Game Loop](#2-macro-game-loop)
3. [Core Economy & Progression](#3-core-economy--progression)
4. [Inventory & Stock System](#4-inventory--stock-system)
5. [FPS Interaction & Placement](#5-fps-interaction--placement)
6. [Customer AI & Patience Engine](#6-customer-ai--patience-engine)
7. [Minigame Architecture & Stations](#7-minigame-architecture--stations)
   - 7.1 [Snellen Eye Test (3-Phase Trial Frame Flow)](#71-snellen-eye-test-3-phase-trial-frame-flow)
   - 7.2 [Lens Cutter Machine & Tool Wear](#72-lens-cutter-machine--tool-wear)
   - 7.3 [Repair Bench](#73-repair-bench)
   - 7.4 [Checkout Counter & Cash Register](#74-checkout-counter--cash-register)
8. [Sabotage System](#8-sabotage-system)
9. [Rival Shop System](#9-rival-shop-system)
10. [The Laptop Hub](#10-the-laptop-hub)
11. [Economy Balancing Framework](#11-economy-balancing-framework)
12. [Data Persistence & Save System](#12-data-persistence--save-system)
13. [Unlock Matrix](#13-unlock-matrix)
14. [UI & Interface Mock-Ups](#14-ui--interface-mock-ups)
15. [Audio Matrix & SoundDef System](#15-audio-matrix--sounddef-system)
16. [Scope & Risk Register](#16-scope--risk-register)
17. [Decision Log](#17-decision-log)

---

## 1. Game Overview

### Concept
*Optical Shop Simulator* is a first-person 3D commercial management game set in a vibrant urban shopping district. Players restore, operate, and scale an independent optical boutique. The experience combines satisfying tactile crafting (precision lens cutting, trial frame fitting, repair bench jobs, and manual cash register operation) with cozy commercial management (stock procurement, display layout, price tuning, and rival shop buyout).

### Primary Player Fantasy
**Entrepreneurial Craftsman.** The game delivers the satisfaction of building a local business from a modest storefront into an elite optical laboratory. Players experience physical interactions alongside strategic shop scaling without heavy mental math or frustrating soft-locks.

### Win Condition
Victory requires completing two interconnected objectives:
* **Primary Objective:** Reach Maximum Shop Reputation (Level 6 on the Unlock Matrix).
* **Secondary Objective:** Reduce all active Rival Shops to 0% Vitality and purchase the Commercial Buyout Deed ($10,000) via the Laptop Hub.

### Guiding Design Principles
- **Tactile Physics & Immediate Clarity:** Actions feel heavy, clicky, and responsive.
- **Zero Mental Math Burden:** Resto, price tolerance, and order details are explicitly visible on screens and displays.
- **Forgiving Casual Flow:** Mistakes (such as slightly imprecise lens choices or sloppy fits) result in lower profits/tips rather than abrupt failure or customer rage quit.

---

## 2. Macro Game Loop

The operational cycle is split into three daily phases:

* **Morning Phase (Preparation & Maintenance):** Delivery boxes spawn at the storefront. Rival graffiti may appear on exterior walls. The player unpacks inventory, cleans walls, and sets up displays. The phase remains untimed until the player manually turns the door sign to "OPEN".
* **Open Shop Phase (Real-time Operations & Service):** Customers arrive based on Reputation level. The player manages seating queues and station minigames (Snellen Exam, Lens Cutter Workbench, Repair Bench, Checkout Register). The phase ends automatically when the operational clock (8 real-time minutes / 480 seconds) reaches zero, triggering a 60-second grace window for remaining active jobs.
* **Night Phase (Management, Planning & Sabotage):** Fully untimed. The player uses the Laptop Hub for financial review, inventory restock, pricing matrix tuning, and competitor monitoring. Free-form holographic furniture layout is enabled. Players can explore the 3D Exterior Zone to perform rival reconnaissance or street sabotage. Interacting with the Office Bed saves data and advances to the next day.

### Daily Phase Rules Matrix

| Operational Dimension | Morning Phase | Open Shop Phase | Night Phase |
| :--- | :--- | :--- | :--- |
| **Time Limit** | Soft Untimed (Player-controlled sign) | Hard Timed (480 real seconds) | Fully Untimed (Free exploration) |
| **Customer AI Spawns** | Inactive | Active (Store hard cap: max 4 inside) | Inactive |
| **Minigame Stations** | Maintenance only (Graffiti cleaning) | All Stations Active (Exam, Cutter, Repair, Checkout) | Inactive |
| **Exterior Access** | Immediate Storefront Exterior | Immediate Storefront Exterior | Full District Street Navigation |
| **Phase Conclusion** | Flipping "OPEN" Sign | Operational Clock Expires | Sleeping in Office Bed |

---

## 3. Core Economy & Progression

Satisfied customer transactions and completed repair jobs generate Cash ($) and Reputation (XP). Reinvesting cash funds inventory orders, cutter head replacements, machine upgrades, shop decorations, and sabotage operations.

### Player Wallet ($)
* **Inflow:** Direct customer sales (frames, lenses, impulse accessories), tips for Perfect Fit service, and repair fees.
* **Outflow:** Stock procurement, testine/blade replacement, machine upgrades, furniture purchases, sabotage deployment, and commercial buyout acquisition.
* **Bankruptcy Protection:** The wallet cannot drop below $0.00. If cash reaches zero, emergency basic plastic frames and clear lenses remain purchasable on credit at a 1.2× cost markup.

### Shop Reputation (XP)
* **XP Gain:** Successful sale (+10 XP), Perfect Fit eye exam bonus (+15 XP), completed repair (+5 XP), super deal price bonus (+5 XP).
* **XP Penalty:** Angry walkout (−15 XP), customer served with active exterior graffiti (−5 XP per transaction), high price rejection (−5 XP).
* **HUD Display:** A progress bar on the top-left HUD displays current level and numerical XP progression.

---

## 4. Inventory & Stock System

### Stock Product Catalog

| Item Category | Variant | Base Cost ($) | Suggested Retail ($) | Minigame Requirement | Economic Role |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Frames** | Plastica (Tier 1) | $15.00 | $45.00 | Cutter Assembly | High volume, low margin entry item |
| | Metallo (Tier 2) | $35.00 | $85.00 | Cutter Assembly | Balanced mid-game core stock |
| | Acetato (Tier 3) | $60.00 | $160.00 | High-Stress Cutter Assembly | High margin, fragile risk |
| **Lenses** | Clear (Tier 1) | $10.00 | $30.00 | Lens Cutter Machine | Standard prescription glass |
| | Blue-Cut (Tier 2) | $20.00 | $55.00 | Lens Cutter Machine | Mid-tier computer vision lens |
| | Photochromic (Tier 3) | $35.00 | $95.00 | Lens Cutter Machine | Premium light-adaptive lens |
| **Accessories** | Microfiber Cloth | $2.00 | $8.00 | None (Checkout Impulse) | Zero-labor impulse buy |
| | Cleaning Spray | $3.50 | $12.00 | None (Checkout Impulse) | High margin impulse add-on |
| | Hard Shell Case | $4.50 | $15.00 | None (Checkout Impulse) | Premium impulse accessory |

### Delivery & Physical Placement
* Deliveries arrive outside the shop entrance during the Morning Phase.
* Picking up a box and targeting a display shelf projects a placement preview ghost.
* Display shelves have fixed slot limits (6 slots per shelf unit). Boxes left in customer walking lanes trigger AI path recalculations and increase customer patience decay rates by 1.2× during open shop hours.

---

## 5. FPS Interaction & Placement

* **Raycast System:** Continuous camera-center raycast (2.5-meter range) targeting objects implementing `IInteractable`.
* **Input Keybindings:**
  * `[E]` Context interaction / station lock-in / confirm
  * `[F]` Pick up / drop physical box
  * `[Right Mouse Button]` Cancel / exit station view / remove change from register
  * `[Tab]` Laptop Hub quick-access (when inside office)
* **Visual Seating Feedback:** Customers display a color-coded patience ring (Green $\rightarrow$ Yellow $\rightarrow$ Red) in world-space above their heads.

---

## 6. Customer AI & Patience Engine

### Customer Archetypes

| Archetipo | Budget Max Multiplier ($P_{\text{sug}}$) | Patience Decay Rate | Unique Behavior |
| :--- | :--- | :--- | :--- |
| **Risparmiatore** | $\le 1.15\times$ | $1.4\text{ u/sec}$ (Very Patient) | Checks prices closely; rejects high markup; content to wait seated. |
| **Standard** | $\le 1.35\times$ | $2.0\text{ u/sec}$ (Balanced) | Moderate waiting tolerance; accepts mild price increases; leaves average tips. |
| **Professionista** | $\le 1.80\times$ | $2.8\text{ u/sec}$ (Hasty) | High budget; requests top tier lenti; demands quick front desk service. |

### FSM State Architecture
```
[SpawnState] ──► [LobbyQueueState] ──► [FrontDeskOrderState]
                                              │
                    ┌─────────────────────────┴─────────────────────────┐
                    ▼                                                   ▼
         (Price > Budget Max)                                (Price <= Budget Max)
                    │                                                   │
          [ExitAngryState] (-5 XP)                                      ▼
                                                              [SnellenExamState] (If Prescription)
                                                                        │
                                                                        ▼
                                                          [WaitingForGlassesState]
                                                          (Patience Frozen during cut)
                                                                        │
                                                                        ▼
                                                         [CheckoutCashRegisterState]
                                                                        │
                                                                        ▼
                                                            [ExitSatisfiedState]
```

### Pre-Service Price Sensitivity Gate
Price check occurs at the front desk before the exam or lens cut begins:
- **Super Deal ($P < 0.90 \times P_{\text{sug}}$):** Emote `$$$` green; +15 patience restored; +5 bonus XP on checkout.
- **Fair Price ($0.90 \le P \le 1.00 \times P_{\text{sug}}$):** Smile green; normal processing (+10 XP).
- **Accepted Markup ($1.00 \times P_{\text{sug}} < P \le \text{Budget Max}$):** Sweat drop emote; instant −15% patience penalty; sale guaranteed but no tips awarded.
- **Over Budget ($P > \text{Budget Max}$):** Angry red emote; immediate rejection (`ExitAngryState`, −5 XP penalty).

### Store Flow & Patience Rules
- **Store Hard Cap:** Maximum 4 customers active inside the shop concurrently.
- **Seated Buff:** Seated customers decay at $1.0\text{ u/sec}$, providing over 100 seconds of total buffer time.
- **Patience Freeze:** Customer patience is **100% frozen** while in `WaitingForGlassesState` while the player operates the Lens Cutter.
- **Closing Clock Grace Window:** When shop clock reaches 0, a 60-second grace window begins. Afterwards, remaining customers in `WaitingForGlassesState` decay at $2\times$ base speed until served or walked out.

---

## 7. Minigame Architecture & Stations

### 7.1 Snellen Eye Test (3-Phase Trial Frame Flow)

#### Workflow
1. **Trial Frame Setup:** Customer sits in exam chair. Occluder covers OS (`SoundDef_OccluderSlide`); player tests OD first.
2. **Phase 1: Sphere Adjustment (OD & OS):**
   - Customer gives visual hint (*"Far away is blurry"* / *"Can't read close up"*).
   - Player picks lenses from color-coded case:
     - **Red (+):** Convex lenses (+0.50, +1.00, +1.50, etc.).
     - **Blue (-):** Concave lenses (-0.50, -1.00, -1.50, etc.).
   - Live HLSL Depth-of-Field shader sharpens/blurs Snellen chart. Customer responds with clear audio/text feedback. Press `[E]` to confirm Sphere.
3. **Phase 2: Cylinder Adjustment (Astigmatism, Rep 3+):**
   - Chart rotates to Astigmatic Clock Dial.
   - Player selects cylindrical lens from bottom rack until line weight becomes uniform across all radial spokes. Press `[E]` to confirm Cylinder.
4. **Phase 3: Axis Alignment (Astigmatism, Rep 3+):**
   - Trial Frame displays 0°–180° graduated dial.
   - Mouse wheel or drag rotates lens in discrete 10° steps with mechanical detent sounds (`SoundDef_AxisDial_Detent`).
   - Aligning within $\pm 5^\circ$ removes remaining distortion and triggers `SoundDef_Focus_PerfectTone`. Press `[E]` to confirm Axis.
5. **Switch Eye & Complete:** Occluder slides to OD; repeat for OS. Generated prescription updates on `CustomerRequest`.

#### Sloppy Fit Rule
If the player locks a value slightly off target, the customer **does not leave or fail**. The prescription takes measured values. At checkout, the customer accepts the glasses but waives the +50% tip/XP Perfect Fit bonus and applies a minor discount.

---

### 7.2 Lens Cutter Machine & Tool Wear

#### Workbench Testine Matrix

| Testina Type | Tier Unlock | Compatible Material | Service Life | Unit Cost (Laptop) |
| :--- | :--- | :--- | :--- | :--- |
| **Standard (Steel)** | Level 1 (Default) | Clear Lenses / Plastic Frames | 15 cuts | $15.00 |
| **Carbide (Reinforced)**| Level 2 (Rep 2+) | Blue-Cut / Metal Frames | 12 cuts | $35.00 |
| **Diamond** | Level 3 (Rep 3+) | Photochromic / Acetate Frames | 10 cuts | $65.00 |

#### Wear Cycle & Shatter Mechanics
- **100%–50% Wear:** Smooth cut, clean motor hum (`SoundDef_Cutter_Hum_Optimal`).
- **49%–20% Wear:** Yellow LED indicator on spindle.
- **< 20% Wear (Critical):** Red flashing LED, high-pitched screech (`SoundDef_Cutter_Screech_Worn`), cutting speed reduced by 40%.
- **Shatter Trigger ($P_{\text{shatter}}$):** Operating at 0% wear or using an under-tiered testina (e.g., Steel testina on Acetate frame) elevates shatter risk to **75%**.
  - **Shatter Event:** Loud glass crash (`SoundDef_Cutter_Shatter`). Raw lens is destroyed; frame returns undamaged to tray. Player inserts a new lens to retry.
- **Magnetic 3D Tool Rack:** Workbench includes a magnetic side rack. One click expels the worn head; clicking a spare head snaps it onto the spindle (`SoundDef_Cutter_HeadSnap`).

---

### 7.3 Repair Bench
Walk-in repair customers feature 3 quick interactive repair tasks:
1. **Loose Screw:** Hold `[E]` to fill meter; release in green zone to tighten hinge.
2. **Bent Frame:** Needle oscillates across dial; press `[Space]` in central target zone.
3. **Broken Arm:** Drag-and-drop replacement temple arm from tray to hinge socket.
- **Single Attempt Rule:** 1 attempt per customer visit. Failure sends customer away unrepaired (−5 XP, no pay).

---

### 7.4 Checkout Counter & Cash Register

#### Dual-Channel Processing
- **Card / POS Contactless (~30%):** Customer holds card; POS displays total. Click green button to emit `SoundDef_POS_Beep` and conclude sale in 2 seconds.
- **Cash Operations (~70%):**
  1. Glasses placed in delivery tray. Customer drops cash on counter (`SoundDef_Cash_Drop`).
  2. Click cash to open drawer with mechanical *"KA-CHING!"* (`SoundDef_CashDrawer_KaChing`).
  3. **Green LED Display:** Shows `TOTAL: $XX.XX`, `RECEIVED: $XX.XX`, `CHANGE DUE: $XX.XX` (Zero mental math required).
  4. **Tactile Change Assembly:** Click bill/coin slots ($50, $20, $10, $5, $1 | 50¢, 25¢, 10¢) to assemble change. Right-click removes incorrect bill/coin.
  5. **Receipt Printer:** When change matches, *"Print Receipt"* flashes green; click to print (`SoundDef_Receipt_Print`) and complete sale.

---

## 8. Sabotage System

### Incoming Rival Attacks
- **Graffiti:** Applied to exterior walls overnight. Increases customer patience decay by 1.5× until cleaned with sponge in Morning Phase.
- **Rival Bouncer:** Stands outside shop during Open Phase, reducing customer spawn rate by 50%. Dismissed by paying Shady Contact ($150.00) via Laptop.

### Outgoing Player Sabotage (Night Phase)

| Sabotage Action | Unlock Requirement | Operation Cost ($) | Vitality Impact | Detection Risk |
| :--- | :--- | :--- | :--- | :--- |
| **Spray Paint Facade** | Reputation Level 2 | $25.00 | −10% Vitality | Low (10% Catch Rate) |
| **Block Entrance** | Reputation Level 3 | $50.00 | −20% Vitality | Medium (25% Catch Rate) |
| **Lab Machine Tampering** | Reputation Level 5 | $120.00 | −35% Vitality | High (45% Catch Rate) |
| **Commercial Buyout** | Max Level + 0% Rival Vitality | $10,000.00 | Permanent Rival Elimination | Zero (Legal Acquisition) |

* **Night Security Bribe:** If caught by patrol guards, player must pay a bribe equal to **30% of current wallet balance** (min $50). If wallet is $0, police issue a −50 XP penalty without reducing cash below $0.

---

## 9. Rival Shop System

- **Vitality Decay & Recovery:** Rivals naturally recover +5% Vitality per day if left unchecked.
- **Vitality States:**
  - **100%–51%:** Full operations, active counter-sabotage.
  - **50%–26%:** Distressed storefront, reduced sabotage activity.
  - **25%–1%:** Boarded storefront windows, sabotage disabled.
  - **0%:** Storefront condemned, open for Commercial Buyout ($10,000).

---

## 10. The Laptop Hub

Central management console featuring 5 dedicated tabs:
1. **Price Matrix Tab:** Set retail prices with real-time margin calculation and market risk feedback.
2. **Stock & Supplies Tab:** Procurement catalog for frames, lenti, accessories, and cutter testine replacements.
3. **Financial Reports Tab:** End-of-day breakdowns of income, stock cost, tips, walkouts, and XP progress.
4. **Rival Intel & Sabotage Tab:** Monitor competitor Vitality, launch sabotage operations, or execute buyouts.
5. **Shop Upgrades Tab:** Purchase machine tier upgrades and decorative display fixtures.

---

## 11. Economy Balancing Framework

### Target Gross Revenue Formula
Target daily revenue $R_{\text{target}}$ at Level $L$:

$$R_{\text{target}}(L) = 150.00 \times (1 + 0.45)^{L - 1}$$

### Master Economic Balance Matrix

| Level | Rep XP Required | Target Daily Traffic | Daily Gross Target ($) | Daily Net Target ($) | Major Upgrade Gate ($) |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **1** | 0 XP (Start) | 6 Customers | $150.00 | $85.00 | Metal Frames: $250.00 |
| **2** | 300 XP | 10 Customers | $217.50 | $130.00 | Cutter T2 / Carbide: $450.00 |
| **3** | 800 XP | 14 Customers | $315.38 | $195.00 | Acetate / Diamond: $680.00 |
| **4** | 1,600 XP | 18 Customers | $457.29 | $285.00 | Repair Bench T2: $1,000.00 |
| **5** | 3,000 XP | 24 Customers | $663.08 | $420.00 | Photochromic Stock: $1,500.00 |
| **6 (MAX)** | 5,000 XP | 30 Customers | $961.46 | $610.00 | Commercial Buyout Deed: $10,000.00 |

---

## 12. Data Persistence & Save System

- **Save Trigger:** Sleeping in the Office Bed at Night saves state to `%APPDATA%/LocalLow/[Studio]/OpticalShopSimulator/save_slot_01.json`.
- **Cutter Slot Safety:** Active item slots in Lens Cutter clear back to storage shelves upon saving to prevent state corruption.

---

## 13. Unlock Matrix

| Level | XP Threshold | Stock Unlocked | Cutter Testina Unlocked | Sabotage Unlocked |
| :--- | :--- | :--- | :--- | :--- |
| **1** | 0 XP | Plastic Frames, Clear Lenses, Cloths | Testina Standard (Acciaio) | None |
| **2** | 300 XP | Metal Frames, Cleaning Sprays | Testina Carburo | Spray Paint Facade |
| **3** | 800 XP | Blue-Cut Lenses, Hard Cases | Testina Diamantata | Block Entrance |
| **4** | 1,600 XP | Acetate Frames | — | — |
| **5** | 3,000 XP | Photochromic Lenses | — | Lab Machine Tampering |
| **6 (MAX)** | 5,000 XP | Commercial Buyout Deed | All Testine Maxed | Commercial Buyout Deed |

---

## 14. UI & Interface Mock-Ups

### 14.1 HUD General (FPS Perspective)
```
+------------------------------------------------------------------------------------+
| [REP LIV. 3] [=======>    ] 450/600 XP          FASE APERTO - 06:45 | CASSA: $1,240|
+------------------------------------------------------------------------------------+
|                                                                                    |
|                                  [ ( O ) ]                                         |
|                                   Pazienza (Verde/Giallo/Rosso)                     |
|                              +----------------+                                    |
|                              | NPC Cliente    |                                    |
|                              +----------------+                                    |
|                                                                                    |
|                                      +  Mirino FPS                                 |
|                          [E] Interagisci con Banco                                 |
|                                                                                    |
+------------------------------------------------------------------------------------+
| OBIETTIVO: Servi il cliente al banco | Scatoloni da riporre: 2                     |
+------------------------------------------------------------------------------------+
```

### 14.2 Snellen Exam Station (3-Phase Flow)
```
+------------------------------------------------------------------------------------+
| ESAME DELLA VISTA: OCCHIO DESTRO (OD)                     PAZIENZA NPC: [=====>  ] |
+------------------------------------------------------------------------------------+
|    [TABELLONE OTTOTIPICO]     |                  [TRIAL FRAME NPC]                 |
|                               |                                                    |
|         E                     |            +------------+   +------------+         |
|       F P                     |            |  LENTE OD  |   |  OCCLUSORE |         |
|     T O Z                     |            |  ATTIVA    |   |  CHIUSO    |         |
|   L P E D                     |            +------------+   +------------+         |
|  P E C F D                    |                   NPC: "Vedo ancora un po' sfocato"|
| (DoF Shader Dinamico)         |                                                    |
+-------------------------------+----------------------------------------------------+
| [VALIGETTA LENTI SFERICHE]    | [LENTI CILINDRICHE]    | [GHIERA ASSE (0°-180°)]   |
| (+) ROSSO: [+0.50][+1.00]...  | (Rep 3+)               | Rotella Mouse / Drag:     |
| (-) BLU:   [-0.50][-1.00]...  | [ -0.25 ][ -0.50 ]...  |  <--  [ 70° ]  -->        |
+------------------------------------------------------------------------------------+
| CONTROLLI: [Click] Inserisci Lente | [E] Conferma Misura | [RMB] Esci dall'Esame   |
+------------------------------------------------------------------------------------+
```

### 14.3 Lens Cutter Workbench & Testine Rack
```
+------------------------------------------------------------------------------------+
| LENS CUTTER - BANCO DI TAGLIO                                 ORDINE: #104 (OD)    |
+------------------------------------------------------------------------------------+
| [RACK TESTINE 3D]       |       [CAMERA DI TAGLIO CENTRALE]       | [SCHEDA ORDINE]|
|                         |                                         | Montatura:     |
| [TESTINA 1: ACCIAIO]    |   +---------------------------------+   | Plastica (T1)  |
| Usura: [=====>  ] 65%   |   |   [SLOT FRAME]   [SLOT LENTE]   |   |                |
| Per: Clear / Plastica   |   |   (Alloggiamento) (Grezza Clear)|   | Lente:         |
|                         |   |                                 |   | Clear (+1.50)  |
| [TESTINA 2: CARBURO]    |   |          [MANDRINO]             |   +----------------+
| Usura: [========] 100%  |   |     (Testina Attiva: T1)        |   | [STRESS TAGLIO]|
| Per: Blue-Cut / Metallo |   |                                 |   | [====>     ]40%|
|                         |   +---------------------------------+   | (Limite: 75%)  |
| [TESTINA 3: DIAMANTE]   |                                         |                |
| Bloccata (Rep 3+)       |  Stato Macchina: PRONTA AL TAGLIO       | Rischio Rottura|
|                         |                                         | BASSO (0%)     |
+-------------------------+-----------------------------------------+----------------+
| CONTROLLI: [E] Avvia Taglio | [Spazio] Frena Stress | [Click Rack] Cambia Testina  |
+------------------------------------------------------------------------------------+
```

### 14.4 Checkout Counter & Cash Register
```
+------------------------------------------------------------------------------------+
| BANCO CASSA - CHECKOUT                                     CLIENTE: [FELICE ^_^]   |
+------------------------------------------------------------------------------------+
| [AREA CLIENTE & VASSOIO]      |               [REGISTRATORE DI CASSA]              |
|                               |  +----------------------------------------------+  |
| +--------------------------+  |  | TOTALE: $85.00 | RICEVUTO: $100 | RESTO: $15.00  |  |
| | Vassoio Consegna Occhiali|  |  +----------------------------------------------+  |
| | [Occhiali Pronti [V] ]   |  |  [CASSETTO CONTANTI APERTO]                     |  |
| +--------------------------+  |  | BANCONOTE: [$50]  [$20]  [$10]  [$5]  [$1]     |  |
|                               |  | MONETE:    [50¢]  [25¢]  [10¢]               |  |
| Banconote Porge Cliente:      |  +----------------------------------------------+  |
| [$100.00] (Click per incasso) |  Resto Preparato: $15.00 (Click destro per rimuovere)
|                               |  [ >>> STAMPA SCONTRINO (INVIO) <<< ] Lampeggia     |
+-------------------------------+----------------------------------------------------+
| [TERMINALE POS CONTACTLESS]   | [ESPOSITORE ACCESSORI IMPULSO]                     |
| IMPORTO: $85.00               | [Spray Pulizia $12] [Panno $8] [Custodia $15]      |
| [ ( o ) Bip Carta ]           | Cliente: "Aggiungo anche lo spray!" (+12$)         |
+------------------------------------------------------------------------------------+
| CONTROLLI: [Click SX] Preleva Resto | [Click DX] Annulla Moneta | [E] Consegna     |
+------------------------------------------------------------------------------------+
```

---

## 15. Audio Matrix & SoundDef System

| ID SoundDef ScriptableObject | Audio Mixer Channel | Trigger Event | Sound Description |
| :--- | :--- | :--- | :--- |
| `SoundDef_TrialLens_Insert` | `SFX_Stations/Snellen` | Inserting lens into Trial Frame | Solid plastic/metal click |
| `SoundDef_AxisDial_Detent` | `SFX_Stations/Snellen` | Axis dial rotation step (10°) | Mechanical notched detent |
| `SoundDef_Focus_PerfectTone`| `SFX_Stations/Snellen` | Perfect prescription alignment | Harmonic crystalline chime |
| `SoundDef_Cutter_HeadSnap` | `SFX_Stations/Cutter` | Head swap on spindle | Magnetic snap |
| `SoundDef_Cutter_Hum_Optimal`| `SFX_Stations/Cutter`| Cutting with healthy head | Smooth motor hum |
| `SoundDef_Cutter_Screech_Worn`|`SFX_Stations/Cutter`| Cutting with testina <20% wear | High-pitched friction screech |
| `SoundDef_Cutter_Shatter` | `SFX_Stations/Cutter` | Lens destruction event | Sharp glass shatter |
| `SoundDef_DoorBell_Chime` | `SFX_Ambience` | Customer entering storefront | Classic shop door bell |
| `SoundDef_CashDrawer_KaChing`|`SFX_Stations/CashRegister`| Cash transaction initiated | Mechanical *"KA-CHING!"* |
| `SoundDef_Coin_Pick` / `Bill_Pick`|`SFX_Stations/CashRegister`| Picking cash/coin from drawer | Coin clink / bill rustle |
| `SoundDef_POS_Beep` | `SFX_Stations/CashRegister`| POS contactless approval | Electronic beep |
| `SoundDef_Receipt_Print` | `SFX_Stations/CashRegister`| Transaction receipt print | Thermal printer whir |

---

## 16. Scope & Risk Register

| Feature / System | Complexity | Risk Level | Mitigation Strategy |
| :--- | :--- | :--- | :--- |
| **HLSL Snellen DoF Shader** | Medium | Medium | Utilize URP Volume Depth-of-Field overrides. |
| **Grid Placement Physics** | Medium | Low | Use AABB bounding box collision checks prior to snap. |
| **Customer AI NavMesh** | Medium | Medium | Pre-bake navigation meshes; implement waypoint queuing arrays. |
| **Cutter Testina Wear Pipeline** | Low | Low | Centralize wear stats and shatter modifiers in ScriptableObjects. |
| **JSON Serialization** | Low | Low | Atomic write via temporary `.tmp` save files. |

---

## 17. Decision Log

| ID | Decision Item | Selected Architecture | Design Rationale |
| :--- | :--- | :--- | :--- |
| **D1** | Opening Mechanics | Manual "OPEN/CLOSED" Door Sign | Grants full player control over preparation and inventory setup. |
| **D2** | End Condition | Commercial Buyout Deed ($10,000) | Aligns victory with entrepreneurship fantasy. |
| **D3** | Casual Exam Flow | 3-Phase Trial Frame (Sphere/Cyl/Axis) | Replaces mathematical complexity with intuitive, satisfying feedback. |
| **D4** | Forgiving Fit Rule | Sloppy Fit payout penalty (No Walkout) | Eliminates frustrating soft-locks for casual players. |
| **D5** | Cutter Tool Wear | Physical magnetic rack + Head wear matrix | Adds tactile laboratory maintenance without overwhelming complexity. |
| **D6** | Cash Register Operation | Dual-channel cash & POS + Automated change LED | Provides satisfying physical handling with zero mental math strain. |
| **D7** | Pricing Matrix | Pre-Service Front Desk Gate | Evaluates customer budget before service begins, preventing wasted labor. |