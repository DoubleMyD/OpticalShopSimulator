# 🕶️ Optical Shop Simulator — Master Game Design Document

**Version:** 5.1 (Updated Master Specification — Consistency & Edge-Case Audit Resolved)  
**Engine:** Unity 3D — First Person  
**Scope:** Solo / Small Team Development (MVP Scoped)  
**Status:** Production Ready Specification — All Inconsistencies Resolved  

**Companion Design Specifications (Subordinate SSoTs):**

* **UI/UX & Visual Identity:** `docs/design/ui_ux_design_art_direction_specification.md` (*Warm Artisanal Eyewear Atelier* dual-register palette, SIL OFL typography, WCAG AA / colorblind tokens, and all 18 UI Toolkit surfaces)
* **2D Item Previews & Iconography (`UI-007`):** `docs/design/ui_007_visual_item_previews_specification.md` (38 `256×256` editorial sprites, `UiItemIconResolver`, and future 3D thumbnail baker bridge)
* **Demo 3D Art, Audio & Shop Layout:** `docs/design/demo_3d_art_audio_layout_specification.md` ($0 free-asset & Blender hero-prop pipeline, URP lighting presets, SFX/music rollout, and exact `14 m × 9 m` Unity scene coordinates implementing §15 and §20.8)

---

## Master Index

1. [Game Overview & Target Personas](#1-game-overview--target-personas)
2. [Macro Game Loop & Day 1 Onboarding](#2-macro-game-loop--day-1-onboarding)
3. [Core Economy & Unified XP Ledger](#3-core-economy--unified-xp-ledger)
4. [Inventory, Stock & Impulse Racks](#4-inventory-stock--impulse-racks)
5. [FPS Interaction & Master Keybindings](#5-fps-interaction--master-keybindings)
6. [Customer AI, Capacity & Patience Engine](#6-customer-ai-capacity--patience-engine)
7. [Minigame Architecture & Stations](#7-minigame-architecture--stations)
   * 7.1 [Snellen Eye Test (3-Phase Trial Frame Flow)](#71-snellen-eye-test-3-phase-trial-frame-flow)
   * 7.2 [Lens Cutter Machine & Tool Wear](#72-lens-cutter-machine--tool-wear)
   * 7.3 [Repair Bench](#73-repair-bench)
   * 7.4 [Checkout Counter, Cash Register & Impulse Add-Ons](#74-checkout-counter-cash-register--impulse-add-ons)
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
18. [Resolved Parameters & Validation Targets](#18-resolved-parameters--validation-targets)
19. [Change Log](#19-change-log)
20. [Resolved Production Parameters](#20-resolved-production-parameters)

---

## 1. Game Overview & Target Personas

### Concept

*Optical Shop Simulator* is a first-person 3D commercial management game set in a vibrant urban shopping district. Players restore, operate, and scale an independent optical boutique. The experience combines satisfying tactile crafting (precision lens cutting, trial frame fitting, bench repairs, and manual cash register operation) with cozy commercial management (stock procurement, display layout, price tuning, and rival shop buyout).

### Primary Player Fantasy

**Entrepreneurial Craftsman.** The game delivers the satisfaction of building a local business from a modest storefront into an elite optical laboratory. Players experience physical interactions alongside strategic shop scaling without heavy mental math or frustrating soft-locks.

### Win Condition

Victory requires completing two interconnected objectives:

* **Primary Objective:** Reach Maximum Shop Reputation (Level 6 on the Unlock Matrix — 5,000 XP).
* **Secondary Objective:** Reduce the flagship competitor (**LuxOptic Corp**) to **0% Vitality** and purchase the **Commercial Buyout Deed ($10,000.00)** via the Laptop Hub. The deed is available only when both conditions hold (Level 6 **and** 0% Vitality).

### Target Audience & Player Personas

**Persona methodology:** The profiles below are qualitative, research-ready hypotheses used to evaluate product fit. They are not claims about measured market shares or statistically validated customer segments. The former 45% / 35% / 20% estimates have been removed because the GDD does not cite research supporting those proportions. Validate these profiles through interviews, store-page tests and prototype playtests before assigning audience percentages.

The target audience is not simply “people who like simulator games”. Potential interest can come from different combinations of lifestyle, desired emotional experience, creative interests and tolerance for the actual mechanics.

#### Persona 1 — Giulia, the After-Work Decompressor

**Role:** Core-fit persona

**About**

* Age: 29
* Work: Junior graphic designer at a small agency
* Lifestyle: Lives with a flatmate, spends much of the day in front of a screen, and has limited energy for demanding activities after work.
* Gaming habits: Plays in short evening sessions; enjoys *PowerWash Simulator*, *Unpacking* and low-pressure management or crafting games. Often watches cozy-game videos before buying.
* Digital confidence: High; comfortable with interfaces, but does not want to learn complex systems after work.
* Spending context: Moderate discretionary budget; tends to wait for a sale or a convincing creator recommendation.
* Offline interests & media influences: Visits design markets and small exhibitions; follows cozy-game creators, interior styling and desk-setup content.

**Life context & emotional needs**
Giulia's workday is full of feedback, deadlines and decisions. In the evening she wants to feel capable and see a clear result without having to compete, study complex systems or keep up with a story.

**Motivations**

* Transform a neglected space into an attractive, orderly shop.
* Enjoy tangible feedback: placing stock, aligning components, hearing a machine complete a task.
* Make gradual progress and see the shop visibly improve.
* Have a routine she can return to without remembering a complicated narrative.

**Core needs**

* Clear objectives and readable feedback.
* A forgiving learning curve and recoverable mistakes.
* Satisfying interactions, coherent sound and visible progress.
* The ability to prepare at her own pace.

**Pain points / purchase barriers**

* The 8-minute Open Shop phase, customer patience decay and walkout penalties may turn a relaxing session into a stressful one.
* Repeating the same service sequence could become monotonous if customer orders and station interactions lack enough variation.
* Nighttime stealth and rival sabotage may feel out of place if they interrupt the cozy business fantasy.

**Why Optical Shop Simulator may interest her**
The tactile shop routine, low-poly visual identity, untimed preparation and visible business restoration match her desire for calm, concrete progress.

**What could make her reject it**
If the timed service phase feels like a constant performance test, or if optimization and penalties dominate the relaxing routine, the product promise will not match her expectations.

**Design implication**
Protect the calm preparation and management loop; make time pressure legible and fair; ensure that mistakes are recoverable and that the sensory satisfaction remains rewarding even on imperfect days.

#### Persona 2 — Davide, the Systems & Business Optimizer

**Role:** Core-fit persona

**About**

* Age: 36
* Work: Operations coordinator for a small retail company
* Lifestyle: Balances work and family commitments; enjoys hobbies with measurable progress and clear systems.
* Gaming habits: Plays *Supermarket Simulator*, *Two Point Hospital* and other management or tycoon games. Reads update notes, compares strategies and enjoys planning efficient layouts.
* Digital confidence: High; comfortable learning layered interfaces and comparing numerical information.
* Spending context: Stable discretionary budget; more willing to pay for a game with depth and replayability.
* Offline interests & media influences: Follows business, technology and strategy content; enjoys board-game nights and management/strategy communities.

**Life context & emotional needs**
Davide spends his working life coordinating people and processes. In games he enjoys having control over a system, spotting bottlenecks and turning limited resources into a more efficient operation.

**Motivations**

* Build a profitable shop from a modest starting point.
* Understand the relationship between stock, prices, customer types and revenue.
* Unlock equipment and make meaningful investment decisions.
* Improve throughput and solve operational bottlenecks.
* Complete a clear long-term objective, including the rival-shop buyout.

**Core needs**

* Consistent rules and transparent cause-and-effect.
* Useful financial reports and meaningful upgrade choices.
* Progression that rewards planning rather than arbitrary grinding.
* Enough strategic depth to support experimentation without requiring spreadsheet-level micromanagement.

**Pain points / purchase barriers**

* If price tuning or stock choices have little impact, the management layer may feel cosmetic.
* If the optimal upgrade path is obvious and mandatory, decisions lose meaning.
* Contradictory economic rules or unexplained customer behavior will undermine trust.
* Excessive manual station work could obstruct the strategic layer he came for.

**Why Optical Shop Simulator may interest him**
The price matrix, SKU tiers, stock planning, equipment upgrades, customer archetypes and rival vitality system offer a compact business-management loop with tangible consequences.

**What could make him reject it**
If the economy is too shallow, if progression is mostly a sequence of mandatory purchases, or if the buyout objective takes too long without meaningful decisions.

**Design implication**
Keep the economy internally consistent, communicate why each upgrade matters and preserve more than one viable route to progress. Validate the revenue targets against actual player behavior, not only theoretical averages.

#### Persona 3 — Chiara, the Curious Creative Explorer

**Role:** Adjacent / conditional-fit persona

**About**

* Age: 25
* Work: Visual merchandising assistant in a fashion retailer
* Lifestyle: Interested in design, accessories, visual culture and discovering unusual themes. Plays games occasionally, but does not identify as a simulator enthusiast.
* Gaming habits: Enjoys exploration, customization and approachable games; may try a game because its setting or visual identity feels distinctive.
* Digital confidence: High with visual and creative tools; moderate patience for complex management interfaces.
* Spending context: Limited-to-moderate discretionary budget; discovery, presentation and a distinctive theme influence purchase decisions.
* Offline interests & media influences: Visits vintage markets, design fairs and fashion pop-ups; follows fashion, eyewear, visual merchandising and lifestyle creators.

**Life context & emotional needs**
Chiara likes discovering how products are presented and how a space communicates its identity. She is curious about the world of eyewear, but does not necessarily want to manage a business in depth.

**Motivations**

* Explore a distinctive retail environment.
* Handle and understand different frames, lenses and repair tasks.
* Customize displays and create a shop with a recognizable visual identity.
* Learn a little about an unfamiliar subject through interaction rather than reading tutorials.

**Core needs**

* Immediate clarity about what to do and why.
* Visually understandable tools and customer feedback.
* A strong sense of place and satisfying object interactions.
* A reason to care about the shop beyond numerical progression.

**Pain points / purchase barriers**

* Repeated optimization, inventory calculations and long upgrade grinds may feel like work.
* The Snellen exam may be interesting at first but become confusing if its visual feedback is not intuitive.
* A first-person format may not appeal if movement and interaction feel cumbersome.

**Why Optical Shop Simulator may interest her**
The optical-retail theme is unusual, the physical stations offer novelty, and the shop-restoration fantasy connects to her interest in product presentation.

**What could make her reject it**
If the game quickly becomes an economy simulator with little visual discovery, or if its systems assume prior knowledge of management games.

**Design implication**
Make the optical theme understandable through visual feedback, let shop presentation feel rewarding, and introduce management complexity gradually. Treat this segment as a discovery opportunity rather than assuming it will enjoy every simulator mechanic.

#### Persona 4 — Luca, the Action-First Player

**Role:** Anti-persona — deliberate product mismatch

**About**

* Age: 32
* Work: IT support specialist
* Lifestyle: Social and competitive; usually plays to unwind through high-energy experiences with friends.
* Gaming habits: Prefers action games, shooters, competitive multiplayer and story-driven adventures. Rarely plays job simulators or slow management games.
* Digital confidence: High; familiar with complex controls, but values speed and immediate feedback over administrative interfaces.
* Spending context: Moderate discretionary budget, primarily allocated to multiplayer releases and games played with friends.
* Offline interests & media influences: Follows esports, competitive streamers and action-game communities; attends gaming meetups more readily than design or retail events.

**Life context & emotional needs**
Luca wants immediate momentum, challenge and dramatic change. He enjoys mastering reflex-based systems and overcoming opponents, but has little interest in simulating routine work.

**Motivations**

* Fast feedback and high-intensity challenges.
* Clear conflict, competition and dramatic stakes.
* Variety in objectives and environments.
* A strong narrative or social reason to keep playing.

**Core needs**

* Rapid pacing and frequent novelty.
* Skill expression through reflexes or direct competition.
* Strong narrative momentum or multiplayer interaction.

**Pain points / reasons the product is unlikely to appeal**

* Stocking shelves, setting prices, serving customers and repeating station minigames feel too close to routine work.
* The cozy low-poly tone and gradual progression may seem slow.
* The rival sabotage system is not enough to compensate for the absence of combat, competitive multiplayer or a strong narrative.
* A mostly single-player, first-person shop-management loop does not match his preferred play pattern.

**Why Optical Shop Simulator is unlikely to interest him**
Its central pleasure is careful, tactile routine and gradual business growth, almost the opposite of the fast-paced experiences he seeks.

**What could make him reconsider**
A substantial action or competitive layer could change the proposition, but adding one solely to attract this persona would risk diluting the game's core identity.

**Design implication**
Do not redesign the product around this segment. Use Luca as a boundary test: features should not be added merely because they might attract players whose core motivations conflict with the intended experience.

#### Cross-persona evaluation

When evaluating a feature, ask:

1. Does it strengthen the core experience for Giulia or Davide?
2. Does it make the theme more legible or inviting for Chiara without burdening the core loop?
3. Does it create an unnecessary compromise aimed at Luca, the anti-persona?

A feature does not need to appeal to every persona. The goal is a coherent product for the intended audience, not universal appeal.

### Guiding Design Principles

* **Tactile Physics & Immediate Clarity:** Actions feel heavy, clicky, and responsive.
* **Zero Mental Math Burden:** Change due, price tolerance indicators, and order details are explicitly visible on screens and displays.
* **Forgiving Execution, Legible Time Pressure:** Imprecise measurements or minor mistakes should have recoverable consequences (for example, reduced bonuses rather than automatic failure). The Open Shop phase is nevertheless timed (480 s + 60 s grace), with patience decay and walkout penalties; it must be presented and balanced as a light-management challenge, not described as entirely stress-free.

### Art Direction (v4.6)

**Stylized low-poly 3D with a warm, cozy tone.** Chunky, readable silhouettes and tactile props, soft warm lighting, and a restrained palette that evolves from the starter shop to the flagship boutique. Station props stay readable at the 2.5 m interaction range; color-coded elements (patience ring, Red/Blue trial lenses) are paired with shape or icon cues (see Accessibility in Section 20.11); the Snellen depth-of-field effect (Section 16) is tuned to stay legible on flat-shaded low-poly materials. For concrete UI/UX visual tokens, 2D item iconography, and the 3D/audio/layout production pipeline implementing this pillar, see the Companion Design Specifications linked in the document header.

---

## 2. Macro Game Loop & Day 1 Onboarding

The operational cycle is split into three daily phases:

* **Morning Phase (Preparation & Maintenance):** Delivery boxes spawn outside the storefront. Rival graffiti may appear on exterior walls. The player unpacks inventory onto shelves, cleans walls, and sets up displays. The phase remains **untimed** until the player manually flips the door sign to **"OPEN"**.
* **Open Shop Phase (Real-time Operations & Service):** Customers arrive according to Reputation level; the spawn scheduler distributes the **Baseline Roster** (generated once at the start of the phase) across the 480-second service window (scheduled within the first 450 s of the 480 s service window so late arrivals still have time to be served before grace starts); the Sidewalk Promoter may suppress not-yet-spawned optical entries (see Section 8). The player manages seating queues and station minigames (Snellen Exam, Lens Cutter Workbench, Repair Bench, Checkout Register). At **480 real-time seconds / 8 minutes**, new customer spawns stop and a **60-second grace window** begins. During this window, active station interactions may be completed and waiting customers decay at **2× their otherwise-applicable patience rate**. At **540 seconds**, any customers still in the shop or in the exterior queue automatically walk out (applying the normal walkout penalty); any unfinished station job is canceled and its unconsumed items return to storage. Each forced departure applies only the standard `−15 XP` walkout penalty once. The register/stations are closed and the Night Phase begins.
  * *Early Close QoL:* If the full Baseline Roster (minus any Promoter-suppressed entries) has spawned and every customer has either completed checkout or left, with no active station interaction and no customer remaining inside or in the exterior queue, a HUD prompt (`"All daily customers cleared — Press [T] to Close Shop Early"`) allows skipping the remaining clock and moving straight to the Night Phase.
* **Night Phase (Management, Planning & Sabotage):** Fully **untimed**. The player uses the Laptop Hub for financial review, inventory restocking, price matrix tuning, and competitor monitoring. Grid-snapped holographic placement of shelves and decorative fixtures is enabled (validated against customer navigation; see Section 6). Players may explore the 3D Exterior Zone to perform nighttime rival pranks/sabotage while avoiding the patrol guard. Interacting with the **Office Bed** saves data and advances to the next day.

### Daily Phase Rules Matrix

| Operational Dimension | Morning Phase | Open Shop Phase | Night Phase |
| :--- | :--- | :--- | :--- |
| **Time Limit** | Soft Untimed (Player-controlled sign) | 480s service + 60s grace; forced close at 540s, or `[T]` Early Close | Fully Untimed (Free exploration) |
| **Customer AI Spawns** | Inactive | Active (roster scales 5 $\rightarrow$ 16 per day; interior capacity 4 base $\rightarrow$ 6 / 8 via seating expansions) | Inactive |
| **Minigame Stations** | Maintenance only (graffiti cleaning, box handling) | All stations active (Exam, Cutter, Repair, Checkout) plus graffiti cleaning | Inactive |
| **Exterior Access** | Immediate Storefront Exterior | Immediate Storefront Exterior | Full District Street Navigation |
| **Laptop Hub** | Full access | Limited Mode (clock and patience keep running; Promoter dismissal + read-only views) | Full access |
| **Phase Conclusion** | Flipping `"OPEN"` Door Sign | 540s forced close / all customers cleared and `[T]` Early Close | Sleeping in Office Bed |

### 2.1 Day 1 Onboarding & Diegetic Tutorial

To prevent new-player overwhelm without breaking immersion, **Day 1** features an optional, non-intrusive **Diegetic Checklist** on the top-left HUD (toggleable via *"Skip Guided Prompts"* in the Pause Menu):

* **Morning Phase (Day 1):** 3 pre-paid starter boxes (*Plastic Frames*, *Clear Lenses*, and *Microfiber Cloths*) spawn outside the door. They contain **5 Plastic Frames, 5 Clear Lenses, and 1 Microfiber Cloth** (v5.1): this provides enough stock for the Day 1 roster (one repair and four optical customers) **plus 1 spare set** so that even if a player shatters a Tier 1 lens on an exhausted head or mismanages stock, Day 1 does not immediately require emergency credit debt, while still avoiding unlocking later-tier accessories early. Prompts guide the player to pick up boxes (`[F]`), stock display shelves and the Countertop Impulse Rack (`[E]` while holding a box), inspect the Laptop Hub (`[Tab]`), and flip the sign to `"OPEN"`.
* **Open Shop Phase (Day 1 — Scripted First 3 Customers):**
  1. *Customer 1 (Walk-in Repair — Loose Screw):* Introduces Front Desk diagnostic handoff and the Repair Bench without requiring stock or an eye exam.
  2. *Customer 2 (Simple Sphere Prescription):* The scripted order uses default Suggested Retail prices regardless of Price Matrix edits (classified as Fair Price). It introduces the Snellen Eye Exam (Phase 1 Sphere only), Lens Cutter Machine (Steel Cutter Head), and **Cash** change assembly. The tutorial forces cash payment for this customer.
  3. *Customer 3 (Standard Order + Impulse Accessory):* The scripted order is evaluated at the default Suggested Retail prices (Fair Price), guarantees one in-stock impulse pickup, and forces **Card/POS** payment so both mechanics are demonstrated even if the player experimented with the Price Matrix. On Day 1, impulse pickup is disabled for Customers 1 and 2 so the single starter Microfiber Cloth is reserved for Customer 3 (guaranteed pickup); Customers 4–5 use the normal roll (0% when the rack is empty). Payment method for Customers 1, 4 and 5 uses the normal random roll, and from Day 2 all impulse pickups and payment methods use their normal random rolls.
* **Night Phase (Day 1):** Prompts the player to review the Financial Report on the Laptop Hub and sleep in the Office Bed to trigger the first end-of-day save. `Skip Guided Prompts` disables tutorial checklist prompts only; it does not remove the scripted Day 1 customer sequence or its guaranteed payment/impulse demonstrations.

---

## 3. Core Economy & Unified XP Ledger

Satisfied customer transactions and completed repair jobs generate **Cash ($)** and **Shop Reputation (XP)**. Reinvesting cash funds inventory orders, cutter head replacements, machine upgrades, shop decorations, and sabotage operations.

### Player Wallet ($) & Tip Formula

* **Inflow:** Direct customer sales (frames, lenses, impulse accessories), service tips, and repair fees.

* **Outflow:** Stock procurement, cutter head replacement, machine/seating upgrades, furniture purchases, sabotage operations, and commercial buyout acquisition.
* **Bankruptcy Protection (Zero Soft-Lock):** The cash wallet cannot drop below **$0.00**. If cash is insufficient, emergency basic *Plastic Frames* and *Clear Lenses* remain purchasable on credit. Cash on hand is applied first at face value; only the **shortfall** (item cost minus cash applied) is marked up by **1.2×** and added to a separate **Outstanding Credit Debt** balance; it is not silently deducted from the wallet. The player can review and repay this balance manually through the Laptop Hub; the debt has no interest in the MVP. All non-emergency purchases require sufficient available cash. Credit debt is serialized in the save file. The player's starting cash balance is **$250.00** (Section 20.1).
* **Tip Calculation Rule (Single Source of Truth):** Tips are calculated exclusively on the **base service total** (configured Frame + Lens price for optical orders; base Repair Fee for repairs). Impulse accessories and the Ultrasonic Deep Clean surcharge are excluded. Tips are additional customer payments and are recorded as a separate revenue line. They are included in the final amount collected at checkout (cash or POS), but they do not change the pre-service price-gate result:
  * **Perfect Fit Eye Exam:** **+50% Cash Tip** when the order is eligible for tips (**Fair Price** or **Super Deal**) + **+15 XP** for a technically perfect exam. An *Accepted Markup* penalty disables the Cash Tip, but does **not** remove the +15 XP technical-quality reward. A *Sloppy Fit* removes both Perfect Fit bonuses.
  * **1st-Attempt Perfect Repair:** **+25% Cash Tip** + **+5 Bonus XP**.
  * **No other tip sources:** archetypes do not modify tip amounts; the only tips in the MVP are the Perfect Fit and 1st-Attempt Perfect Repair tips above.

### Unified Shop Reputation (XP) Ledger

A progress bar on the top-left HUD displays current Reputation Level (1–6) and numerical XP progression.

| Event / Trigger | XP Delta | Condition / Notes |
| :--- | :--- | :--- |
| **Standard Glasses Sale** | **+10 XP** | Base reward upon checkout completion |
| **Perfect Fit Eye Exam Bonus** | **+15 XP** | All tested values for both eyes and every phase unlocked at the Reputation level snapshotted at the start of the Open Shop Phase are locked within target tolerance. Awarded for technical accuracy even if the order received an *Accepted Markup* penalty; that penalty disables the Cash Tip, not XP. Not awarded for *Sloppy Fit*. |
| **Super Deal Price Bonus** | **+5 XP** | Order priced at $\le 0.90 \times P_{\text{sug}}$ |
| **Completed Repair Job** | **+5 XP** / **+8 XP** | **+5 XP** (Loose Screw / Bent Frame) or **+8 XP** (Broken Arm), plus **+5 Bonus XP** (+25% base tip) for 1st-attempt *Perfect Repair* |
| **High Price Rejection (`Over Budget`)** | **−5 XP** | Customer rejects price at Front Desk (`ExitAngryState`) |
| **Failed Repair (2nd Strike Miss)** | **−5 XP** | Both repair attempts missed (`ExitAngryState`) |
| **Lost Sale (Out of Stock)** | **0 XP** | Customer leaves through `ExitNeutralState` because no eligible SKU is on hand; no penalty |
| **Graffiti Penalty** | **−5 XP** | Per checkout completed while exterior graffiti is active |
| **Patience Walkout** | **−15 XP** | Customer patience drops to 0% before checkout, or forced departure at 540 s (`ExitWalkoutState`); applied once per customer |
| **Caught Sabotaging ($0 Wallet Fallback)** | **−25 XP** | Only applied if player has $0 cash to pay municipal fine |

**Level Rules (v4.4):** Reputation Level never decreases. Negative XP deltas are floored at the XP threshold of the player's current level (they can erase progress toward the next level, never the level itself). A level-up earned during the Open Shop Phase is applied when the Night Phase begins and is shown on the Financial Report; the HUD bar stays full until then. All level-dependent values during a day (roster size, customer request tiers, capacity, `R_target`) use the level snapshotted at the start of the Open Shop Phase.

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

**Unit definitions (v4.4):** one Frame unit = one frame; one Lens unit = one matched lens set (OD + OS) for one pair of glasses. One cutting attempt per order consumes one cutter head use regardless of per-eye values.

### Delivery, Display Shelves & Countertop Impulse Rack

* **Delivery Boxes:** Ordered stock arrives outside the storefront during the Morning Phase. Picking up a box (`[F]`) and targeting a display shelf projects a holographic placement preview ghost; `[E]` places the stock into the targeted slot and `[F]` drops the box.

* **Display Shelves:** Hold up to **6 slots per shelf unit** (frames and lenses). Boxes left in customer walking lanes during Open Shop hours trigger AI path recalculations and increase customer patience decay rates by **$1.2\times$**.
* **Countertop Impulse Rack:** A dedicated 3-slot display rack (*Microfiber Cloth*, *Cleaning Spray*, *Hard Shell Case*) sits directly beside the Cash Register, holding up to **10 units per slot** from standard delivery boxes.
* **Stock Flow (v4.5):** On-hand stock = display shelves + backroom. When the Front Desk order is confirmed, the required frame and lens are reserved automatically (shelves first, then backroom) and placed in the Lens Cutter order tray; after a shatter, a spare lens of the same SKU is drawn the same way (if none is on hand the order is cancelled, see Section 7.2). At the start of each Morning Phase the Countertop Impulse Rack is automatically refilled from backroom accessory stock up to 10 units per slot, so accessories left unplaced at bedtime are never stranded; the Laptop Hub's Stock & Supplies tab displays combined on-hand inventory (rack/shelves plus backroom). In the MVP, shelf contents do not affect customer behavior beyond being the preferred pick source and a visual stock indicator.

---

## 5. FPS Interaction & Master Keybindings

* **Raycast System:** Continuous camera-center raycast (**2.5-meter range**) targeting objects implementing `IInteractable`.
* **Visual Seating Feedback:** Customers display a color-coded patience ring ($\text{Green} \rightarrow \text{Yellow} \rightarrow \text{Red}$) in world-space above their heads.

### Master Input Keybinding Matrix

| Input | Context / Station | Action |
| :--- | :--- | :--- |
| `[W][A][S][D]` + Mouse | First-Person Movement | Walk & look (2.5m `IInteractable` raycast) |
| `[E]` | World / Stations / Register | Primary interact, confirm exam step, start cutter, print receipt |
| `[F]` | Delivery Boxes / Maintenance | Pick up / drop physical box or cleaning sponge (`[E]` places a held box's stock into a targeted shelf/rack slot) |
| `[Space]` | Lens Cutter / Repair Bench | Brake cutter stress (`Cutter`) / Stop alignment needle (`Repair`) |
| `[Right Mouse Button]` | Contextual | Exit the active station camera. At the Cash Register: removes the last bill or coin from the assembled change tray while the tray is non-empty; with an empty tray it exits the register |
| `[Left Mouse Button]` | Stations / Exterior | Select trial lenses, pick change denominations, press UI buttons; hold to scrub graffiti or spray (`[Hold LMB]`) |
| `[Q]` | Cash Register | Exit the register camera at any time (the assembled change tray is kept) |
| `[Mouse Wheel]` / `[Drag]` | Snellen Exam / Repair Bench | Rotate Axis Dial ($10^\circ$ steps) / Drag replacement temple arm |
| `[Tab]` | Inside Shop / Office | Quick-open Laptop Hub (Limited Mode during Open Shop Phase; clock keeps running) |
| `[T]` | Open Shop Phase (All daily customers cleared) | Early Close Shop (skip remaining clock to Night Phase) |
| `[Esc]` | Any phase | Pause menu (freezes the game clock in every phase; the Laptop Hub does not pause) |

---

## 6. Customer AI, Capacity & Patience Engine

### Customer Archetypes

For each day's **Baseline Roster** (generated once at the start of the Open Shop Phase), the repair quota is `round(baseline traffic × 0.20)` (standard nearest-integer rounding); the remaining roster is optical. Day 1's five-customer roster therefore contains one guaranteed tutorial repair.

| Archetype | Budget Max Multiplier ($P_{\text{sug}}$) | Base Patience Decay | Unique Behavior |
| :--- | :--- | :--- | :--- |
| **Budget-Conscious (*Risparmiatore*)** | $\le 1.15\times$ | $1.4\text{ u/sec}$ (Very Patient) | Checks prices closely; rejects high markup; content to wait seated. |
| **Standard** | $\le 1.35\times$ | $2.0\text{ u/sec}$ (Balanced) | Moderate waiting tolerance; accepts mild price increases (no tip modifier; see Section 3). |
| **Professional (*Professionista*)** | $\le 1.80\times$ | $2.8\text{ u/sec}$ (Hasty) | High budget; requests the highest in-stock lens tier unlocked at the snapshotted level; demands quick front desk service. |

Customer requests are constrained to stock tiers unlocked at the Reputation level snapshotted at the start of the Open Shop Phase; no customer can request a locked SKU. The optical order is generated when the customer enters `FrontDeskOrderState`, choosing only SKUs with at least 1 unit on hand (shelves + backroom). Professional customers request the highest such lens tier. If either category (frame or lens) has no eligible SKU, the customer leaves through `ExitNeutralState`. Runtime archetype spawn weights and SKU selection weights are defined in Section 20.2; the uniform SKU mix in Section 11 is a benchmark assumption, not a runtime spawn rule.

### FSM State Architecture

```
[SpawnState] ──► [LobbyQueueState] ──► [FrontDeskOrderState]
                                              │
          ┌───────────────────────────────────┼───────────────────────────────────┐
          ▼                                   ▼                                   ▼
 (Price > Budget Max)                (Repair Walk-In ~20%)              (Price <= Budget Max)
          │                                   │                                   │
[ExitAngryState] (-5 XP)          [WaitingForRepairState]             [SnellenExamState]        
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

#### Exit States (v4.4)

* `[ExitAngryState]` (**−5 XP**): Over Budget rejection at the Front Desk and Failed Repair (2nd strike).
* `[ExitWalkoutState]` (**−15 XP**, applied once per customer): patience reaches 0 before checkout, or forced departure at 540 s (customers inside the shop or in the exterior queue). Reachable from every state in which patience decays.
* `[ExitNeutralState]` (**0 XP**): Out of Stock at order generation (see Customer Archetypes above); recorded as a *Lost Sale* on the Financial Report with no walkout penalty.
* Every optical customer goes through `[SnellenExamState]`; the optical order (frame + lens SKUs) is generated when the customer enters `[FrontDeskOrderState]`.
* Stand-aside waiting: a customer that cannot enter the next exclusive resource (exam chair, waiting seat, counter) returns to `[LobbyQueueState]` (interior, standing) and keeps its target state until the resource frees.

### Pre-Service Price Sensitivity Gate

Price verification occurs at the Front Desk before the exam or lens cut begins. For optical orders, `P` is the configured retail price of the requested frame plus requested lens, and `P_sug` is the sum of those two SKUs' suggested retail prices. The price category is locked at this pre-service check; any later Sloppy Fit discount does not retroactively change the category. Repair jobs bypass this price gate:

* **Super Deal ($P \le 0.90 \times P_{\text{sug}}$):** Green `$$$` emote; **+15 patience units restored** (capped at 100); **+5 bonus XP** on checkout; eligible for tips and Countertop Impulse Add-Ons (`45%` base / `65%` *Perfect Fit*).
* **Fair Price ($0.90 \times P_{\text{sug}} < P \le 1.00 \times P_{\text{sug}}$):** Green smile emote; normal processing; the standard **+10 XP** is awarded at successful optical checkout; eligible for tips and Countertop Impulse Add-Ons (`45%` base / `65%` *Perfect Fit*).
* **Accepted Markup ($1.00 \times P_{\text{sug}} < P \le \text{Budget Max}$):** Sweat drop emote; instant **−15 patience units** (floored at 0); the price is accepted with no immediate rejection, but normal patience and walkout rules still apply. **All Cash Tips and impulse purchases are disabled** (`ImpulseChance = 0%`). XP for completed work and technical exam accuracy is unaffected.
* **Over Budget ($P > \text{Budget Max}$):** Red angry emote; immediate rejection (`ExitAngryState`, **−5 XP**).

### Dynamic Store Capacity & Patience Rules (Clarified v5.1)

* **Pool Capacity vs. Exclusive Stations:**
  * Capacity is a **single interior pool counter** (`StoreCap`, starting at **4**) that counts every customer NPC physically inside the shop (whether standing in `LobbyQueueState`, at the counter, in the exam chair, or seated). Customers beyond `StoreCap` wait in the exterior queue (`LobbyQueueState`, outside the entrance) and enter in arrival order as soon as an interior pool slot opens.
  * **Initial Furniture & Stations (Base `StoreCap = 4`):** The shop starts with **1 Front Desk/Checkout Counter** (one counter with two interaction points—order terminal and register—serving 1 customer at a time), **1 Exam Chair** (1 customer), and **2 Waiting Seats** (2 customers, shared by `WaitingForGlassesState` and `WaitingForRepairState`). Because $1 + 1 + 2 = 4$, under normal flow every customer inside has a dedicated station or seat; if two customers need the same station simultaneously (e.g., two customers finishing exams before lenses are cut), the second customer stands aside in the interior `LobbyQueueState` (still using 1 pool slot, decaying at their archetype's base rate) until a Waiting Seat opens.
  * **Seating Expansions (`6-Cap` and `8-Cap`):**
    * *Lounge Expansion (+2 Waiting Seats, increases `StoreCap` from 4 $\rightarrow$ 6):* Unlocks for purchase at **Rep Level 3** ($600.00). Until purchased, `StoreCap` remains **4**.
    * *Luxury Sofa Expansion (+2 Waiting Seats, increases `StoreCap` from 6 $\rightarrow$ 8):* Unlocks for purchase at **Rep Level 5** ($1,200.00, requires Lounge Expansion). Until purchased, `StoreCap` remains at its previous value (4 or 6).
    * Seating expansions snap into predefined floor-plan anchor slots (Section 20.8). `StoreCap` is always `4 + 2 × (purchased seating expansions)`.
* **Patience Scale:** Every customer spawns with **100 patience units**. Lobby/exterior-queue and front-desk customers use their archetype base decay rate; seated customers use **1.0 u/sec** instead, giving a full seated patience bar 100 seconds of buffer. `SnellenExamState` and `WaitingForRepairState` customers are treated as seated (**1.0 u/sec**, modifiers apply) and are never frozen; only `WaitingForGlassesState` has a freeze (below), because that wait is caused by the shared Lens Cutter rather than by active service on that customer. Patience decay stops when the customer enters `CheckoutCashRegisterState`.
* **Patience Modifier Stacking:** Apply active modifiers multiplicatively to the applicable state rate: graffiti `×1.25`, blocked walking lanes `×1.20`, and closing grace `×2.00`. The cutter interaction freeze overrides all decay modifiers and sets the affected `WaitingForGlassesState` customers' decay to `0`.
* **Patience Freeze (Clarified):** Customer patience in `WaitingForGlassesState` is **100% frozen** whenever the player is actively interacting with the **Lens Cutter Machine** (whether cutting that specific customer's lenses or another queued order). Once the player exits the Lens Cutter camera, normal seated decay ($1.0\text{ u/sec}$) resumes until checkout begins.
* **Closing Clock Grace Window:** At 480s, new spawns stop and the **60-second grace window** begins. During that window, waiting customers decay at **$2× their otherwise-applicable rate**; at 540s, any remaining customers walk out and the Night Phase begins.
* **Customer Navigation & Placement Rule (v4.4):** Front Desk/Checkout Counter, Exam Chair, Lens Cutter, Repair Bench, Laptop and Office Bed are fixed anchors and cannot be moved. Shelves and decorative fixtures are placed on a snap grid (AABB-validated) and carry a `NavMeshObstacle` (carving). A placement is rejected if, after carving, any customer destination (entrance, counter, exam chair, waiting seats, exterior queue point) is unreachable from the entrance.

---

## 7. Minigame Architecture & Stations

### 7.1 Snellen Eye Test (3-Phase Trial Frame Flow)

#### Workflow

1. **Trial Frame Setup:** Customer sits in the exam chair. The occluder covers OS (`SoundDef_OccluderSlide`); player tests OD (Right Eye) first.
2. **Phase 1: Sphere Adjustment (per eye):**
   * Customer gives a visual hint (*"Far away is blurry"* / *"Can't read close up"*).
   * Player picks lenses from the color-coded trial case:
     * **Red (+):** Convex lenses ($+0.50, +1.00, +1.50$, etc.).
     * **Blue (-):** Concave lenses ($-0.50, -1.00, -1.50$, etc.).
   * Live HLSL Depth-of-Field shader sharpens/blurs the Snellen chart in real time. Customer responds with clear audio/text feedback. Press `[E]` to confirm Sphere.
3. **Phase 2: Cylinder Adjustment (Astigmatism — Rep Level 3+):**
   * Chart rotates to the Astigmatic Clock Dial.
   * Player selects cylindrical lenses from the bottom rack until line weight becomes uniform across all radial spokes. Press `[E]` to confirm Cylinder.
4. **Phase 3: Axis Alignment (Astigmatism — Rep Level 3+):**
   * Trial Frame displays a $0^\circ\text{–}180^\circ$ graduated dial.
   * Mouse wheel or drag rotates the lens in discrete **$10^\circ$ steps** with mechanical detent feedback (`SoundDef_AxisDial_Detent`).
   * Aligning within **$\pm 5^\circ$** removes remaining distortion and triggers `SoundDef_Focus_PerfectTone`. Axis positions are modulo 180° (180° ≡ 0°) and the error is the shortest angular distance on that cycle. Because steps and targets are multiples of 10°, the ±5° tolerance in practice means an exact step match; it is kept so non-multiple targets can be introduced without rule changes. Press `[E]` to confirm Axis.
5. **Switch Eye & Complete:** Occluder slides to OD; repeat all phases unlocked at the current level for OS. Generated prescription updates on `CustomerRequest`.
   * Value ranges, pre-sets and error bands: Section 20.3.

#### Forgiving "Sloppy Fit" Rule & Exact Change Guarantee (v5.1)

If the player locks values slightly off target, the customer **does not leave or fail**. The prescription records the measured values; at checkout, the customer accepts the glasses and receives no Perfect Fit bonuses (**no +50% Cash Tip and no +15 XP**). The discount rule depends on the price category: for a configured price at or below suggested retail, subtract **10% of the combined suggested retail price**; for an Accepted Markup, reduce the configured price by **10% of that configured price**. In both cases the final price cannot fall below wholesale cost. Let `P_configured` be the configured Frame + Lens retail price checked at the Front Desk and `P_wholesale` the combined base wholesale cost:

* `P_configured ≤ P_sug` (both Super Deal or Fair Price): `final = max(P_wholesale, P_configured − 0.10 × P_sug)`. Equivalently, any existing price discount `D_price = 1 − P_configured / P_sug` and the `10%` Sloppy Fit penalty are added (`D_total = D_price + 10%`), never compounded.
* `P_configured > P_sug` (Accepted Markup): `final = max(P_wholesale, 0.90 × P_configured)`, so a Sloppy Fit reduces but never erases the accepted markup.
* **Mathematical Guarantee for Cash Register Coins (`50¢, 25¢, 10¢`):**
  * Because `P_configured` is always a whole dollar (`$1.00` steps) and every `P_sug` in the catalog ends in `$0` or `$5` (`$45, $85, $160, $30, $55, $95`), `0.10 × P_sug` is always a multiple of **$0.50** (e.g., `$7.50`,`$10.00`, `$14.00`), and`0.90 × P_configured` is always a multiple of **$0.10** (e.g., `$72.00`, `$72.90`).
  * Furthermore, a Sloppy Fit order **never receives a tip** (since tips require a *Perfect Fit* exam or *1st-Attempt Perfect Repair*), and all impulse accessories (`$8, $12, $15`) and repair fees (`$20, $25, $35` + optional `+$10` surcharge) are whole dollars.
  * Conversely, when a **+50% or +25% Tip** applies, there is no Sloppy Fit discount, so the base price is an integer dollar amount and the tip is a multiple of **$0.50** (for +50% on integer dollars) or **$0.25** (for +25% on integer dollars).
  * Therefore, every checkout total and change amount is strictly a multiple of **$0.10** or **$0.25** (never mixed, e.g., `$0.35` can never occur), guaranteeing that the cash register denominations (`$50, $20, $10, $5, $1` | `50¢, 25¢, 10¢`) can always assemble exact change without needing `5¢` nickels or `1¢` pennies.

---

### 7.2 Lens Cutter Machine & Tool Wear

#### Workbench Cutter Head Matrix

The compatibility column lists each head's **native tier**. A head can also process materials from any lower tier, but never a higher tier (Steel = T1 only; Carbide = T1–T2; Diamond = T1–T3). The material tier of an optical cut is the higher of the selected frame tier and lens tier; the active head tier must meet or exceed that value. The `Replacement Head Cost` below is the price of a **consumable replacement head**, not the price of the machine-tier upgrade. A new head starts at 100% remaining durability; each cutting attempt consumes one use, including an attempt that shatters a lens. Remaining durability decreases evenly over the listed service life.

| Cutter Head Type | Tier Unlock | Compatible Materials | Service Life | Replacement Head Cost (Laptop) |
| :--- | :--- | :--- | :--- | :--- |
| **Standard (Steel)** | Level 1 (Default) | Clear Lenses / Plastic Frames | 15 cuts | $15.00 |
| **Carbide (Reinforced)** | Level 2 (Rep 2+) | Metal Frames (Tier 2; Blue-cut Lenses unlock at Rep 3) | 12 cuts | $35.00 |
| **Diamond** | Level 3 (Rep 3+) | Photochromic Lenses / Acetate Frames | 10 cuts | $65.00 |

**Upgrade & Head Rules (v4.4):** Buying Cutter T2 or T3 (Section 10) grants one new head of that tier at 100% durability; further heads are bought as replacements, and Carbide/Diamond replacement heads are not purchasable before their machine upgrade. The Lens Cutter Order Ticket always shows the *Required Head Tier* (higher of frame and lens tier) and a warning when the installed head is under-tiered (shatter risk 75%). Tier 1 cuts have no stress bar; the stress bar and brake apply only to Tier 2/3 cuts. Durability is stored as an integer count of uses remaining; the 50% / 20% LED and sound thresholds are computed from that count.

#### Wear Cycle, Stress Brake & Shatter Mechanics

* **Normal Operating Conditions (0% Shatter Risk):** Shatter risk remains at **0%** as long as the active cutter head matches or exceeds the material tier, remaining durability is $> 0\%$, and cutting stress stays $\le 75\%$.
* **100%–50% Remaining Durability:** Smooth cut, clean motor hum (`SoundDef_Cutter_Hum_Optimal`).
* **49%–20% Remaining Durability:** Yellow LED indicator illuminates on the spindle.
* **Below 20% Remaining Durability (Critical):** Red flashing LED, high-pitched friction screech (`SoundDef_Cutter_Screech_Worn`), cutting speed reduced by 40%.
* **Stress Bar & Brake (`[Space]`):** During any Tier 2 or Tier 3 cut (including Blue-Cut and Photochromic lenses), a cutting stress bar rises; holding `[Space]` brakes spindle speed to keep stress below the **75% threshold** (rates and timings: Section 20.4).
* **Shatter Trigger ($P_{\text{shatter}}$):** Operating with **0% remaining durability**, exceeding 75% cutting stress, or using an under-tiered cutter head (e.g., Steel head on Acetate frame) elevates shatter risk to **75%**. The player may still attempt a cut with an exhausted head, but the risk applies; replacing it is the safe option.
  * *Shatter Event:* Loud glass crash (`SoundDef_Cutter_Shatter`). The raw lens is destroyed, while the frame returns undamaged to the tray. A spare lens of the same SKU is drawn automatically from stock for a retry; if none is on hand, the order is cancelled, the frame returns to stock and the customer leaves through `ExitNeutralState` (0 XP).
* **Magnetic 3D Tool Rack:** Workbench features a magnetic side rack. One click expels the worn head; clicking a spare head snaps it onto the spindle (`SoundDef_Cutter_HeadSnap`).

---

### 7.3 Repair Bench

#### Operational Role & AI Flow

Walk-in repair customers (target **20% of daily spawns**, rounded to the nearest whole customer for each day, capped at max **1 active repair customer at a time**) provide rapid cash and XP injections without requiring raw lens stock or a Snellen eye exam:

* **FSM Path:** `[SpawnState]` $\rightarrow$ `[LobbyQueueState]` $\rightarrow$ `[FrontDeskOrderState]` (Diagnostic handoff, no price gate) $\rightarrow$ `[WaitingForRepairState]` (Seated, patience decays at $1.0\text{ u/sec}$) $\rightarrow$ `[CheckoutCashRegisterState]` $\rightarrow$ `[ExitSatisfiedState]`.
* **No Stock Dependency (Zero Soft-Lock):** Micro-parts (screws, nose pads, generic temple arms) are drawn from an infinite built-in **Bench Parts Caddy** included in the flat service fee.
* **Repair Cap Enforcement (v4.5):** the Spawn Scheduler holds a due repair entry until no repair customer is active (defined as any repair customer currently in `LobbyQueueState`, `FrontDeskOrderState`, `WaitingForRepairState`, or `CheckoutCashRegisterState`); if the 480 s window closes first, the entry is dropped with no penalty and the day's actual repair count (and `R_target`) reflects it.

#### Repair Job Types & Minigames

| Repair Type | Tier Unlock | Input Mechanic & Controls | Success Condition | Payout & XP |
| :--- | :--- | :--- | :--- | :--- |
| **1. Loose Screw** | Level 1 (Default) | Hold `[E]` to drive micro-screwdriver; release inside green torque zone. | Release within target zone before over-torquing (red zone). | **$20.00** / +5 XP (+5 XP & +25% tip Perfect) |
| **2. Bent Frame** | Level 1 (Default) | Alignment needle oscillates across bridge gauge; press `[Space]` to bend back. | Stop needle inside central $0^\circ$ alignment zone (2 passes). | **$25.00** / +5 XP (+5 XP & +25% tip Perfect) |
| **3. Broken Arm** | Level 2 (Rep 2+) | Drag matching temple arm from Bench Caddy to hinge socket, then tap `[E]` to pin. | Correct arm side (Left/Right) + color match snapped into socket. | **$35.00** / +8 XP (+5 XP & +25% tip Perfect) |

Tuning values (zones, speeds, windows): Section 20.5.

#### Forgiving Two-Strike Rule & T2 Upgrade

* **Two-Strike Tolerance:** Players have **2 complete attempts** per repair job. An attempt is one full execution of that repair minigame. For Bent Frame, the required **two alignment passes are both part of one attempt**, not two separate attempts.
  * *1st Attempt Miss:* Minor slip (`SoundDef_Repair_Slip`), immediate full retry allowed.
  * *2nd Attempt Miss (Failure):* Glasses returned unharmed; customer leaves disappointed (`ExitAngryState`, **$0.00**, **−5 XP**).

* **Perfect Repair Bonus:** Completing the entire job on the **1st attempt** inside the inner bullseye zone grants a **+25% Cash Tip** (calculated on base repair fee) and **+5 Bonus XP**. For Bent Frame, both alignment passes must land in the inner bullseye; for Broken Arm, the correct side and color must be selected on the first attempt.
* **Repair Bench T2 Upgrade ($1,000.00 — Rep Level 4):** Widens green target zones by **+30%** across all repair minigames and unlocks **Ultrasonic Deep Clean** (auto-completes alongside any repair for a flat **+$10.00** hygiene surcharge added to the ticket; excluded from the +25% tip calculation).

---

### 7.4 Checkout Counter, Cash Register & Impulse Add-Ons

#### Impulse Purchase Trigger Rules (Zero Friction)

* When a satisfied optical customer steps up to `CheckoutCashRegisterState` (provided they did **not** receive an *Accepted Markup* sweat-drop penalty at the front desk, which sets `ImpulseChance = 0%`), they have a **45% base chance** (increased to **65%** on a *Perfect Fit* exam) to automatically pick up 1 available accessory from the **Countertop Impulse Rack** (chosen uniformly at random among the rack slots that have stock). Repair customers bypass the price gate and use the **45% base chance**; they have no exam-based increase. If the rack has no available stock, the chance is `0%`.
* The item is added directly to the register's `TOTAL` with a cheerful bark (*"I'll grab a cleaning spray too!"* + `SoundDef_Impulse_Pick`)—requiring zero extra labor. The impulse item is intentionally excluded from the Front Desk `Budget Max` check; it may therefore raise the final checkout total above the archetype's optical-order budget. Accepted Markup still disables impulse purchases.

#### Dual-Channel Payment Processing

* **Card / POS Contactless (~30%):** Customer holds card; POS displays total. Click green button to emit `SoundDef_POS_Beep` and conclude sale in 2 seconds; the wallet is credited with the full total.
* **Cash Operations (~70%):**
  1. Glasses placed in delivery tray. Customer drops cash on counter (amount generated per Section 20.9) (`SoundDef_Cash_Drop`).
  2. Click cash to open drawer with mechanical *"KA-CHING!"* (`SoundDef_CashDrawer_KaChing`).
  3. **Green LED Display:** Shows `TOTAL: $XX.XX` (including any tip, itemized on a separate `TIP` line), `RECEIVED: $XX.XX`, `CHANGE DUE: $XX.XX` (**Zero mental math required**).
  4. **Tactile Change Assembly:** Click bill/coin slots (`$50, $20, $10, $5, $1` | `50¢, 25¢, 10¢`) to assemble change. Right-click (`[RMB]`) removes incorrect bills/coins. Denomination slots have unlimited virtual availability in the MVP; there is no separate cash-drawer float inventory. On receipt completion, the wallet is credited with `RECEIVED − CHANGE`.
  5. **Receipt Printer:** When change matches, *"Print Receipt"* flashes green; click or press `[E]` to print (`SoundDef_Receipt_Print`) and complete sale.

---

## 8. Sabotage System & Night Stealth

### Tone & Design Alignment

To preserve the game's **cozy entrepreneurial** core, sabotage is strictly **optional and prank-based**. Players can win purely through high-reputation organic commerce (which passively pressures the rival), or accelerate rival decline through low-stakes nighttime pranks in the 3D Exterior Zone.

### Incoming Rival Attacks (Morning / Open Phase)

**LuxOptic Corp** can launch at most one incoming attack every **2 in-game days** (at least 2 days after the previous attack day: `CurrentDay - LastIncomingAttackDay ≥ 2`, i.e., 1 full day in between), and only when its **Vitality is > 25%**. Day 1 is protected by the tutorial; initialize `LastIncomingAttackDay = 0`, making Day 2 the earliest possible attack day. If Vitality is above 25% and `CurrentDay - LastIncomingAttackDay ≥ 2`, the game performs one incoming-attack probability check at the start of the Morning Phase (`40%` chance; expected interval between attacks $\approx 2 + (1 / 0.40 - 1) = 3.5$ days; see Section 20.6). On success, exactly one permitted attack is selected according to the Vitality thresholds in Section 9; on failure, no attack occurs. `LastIncomingAttackDay` is updated to `CurrentDay` only when an attack actually occurs.

* **1. Exterior Graffiti (Morning Phase):** Cartoonish tags appear on the player's storefront glass/walls, increasing customer patience decay by **$1.25\times$** and applying a **−5 XP** penalty per checkout until cleaned. Equip the **Sponge & Bucket** by the front door and scrub 3–4 decals (`[Hold LMB]`, ~5 seconds total).
* **2. Rival Sign-Spinner / Promoter (Open Phase):** Stands on the public sidewalk handing out flyers, suppressing **30% of the scheduled optical roster entries while active** (rounded per Section 11; repair walk-ins are unaffected). Dismissed either by paying the **Shady Contact ($100.00)** via the Laptop Hub (charged immediately on confirmation) or by completing checkout for **3 customers with a Super Deal** while the Promoter is active (`≤ 0.90 × P_sug`) to make them leave out of embarrassment. Dismissal restores the normal spawn rate for future arrivals; already spawned customers are not removed.

### Outgoing Player Sabotage (Night Phase — 3D Exterior Zone — Clarified v5.1)

During the untimed **Night Phase**, the player can cross the street to **LuxOptic Corp** and interact (`[E]`) with marked **Sabotage Nodes** once unlocked and authorized via the Laptop Hub.

* **Authorization & State Lifecycle (Single Source of Truth):**
  * Each of the three prank actions is a **one-time successful action per save slot** (`SabotageCompleted[id] = true`); their Vitality impacts stack.
  * Clicking **"Authorize"** on the Laptop Hub sets an **in-memory session flag** (`SabotageAuthorizedTonight[id] = true`) that activates the 3D interaction node across the street for the current Night Phase. **No cash is deducted at authorization.**
  * If the player does not perform the action, cancels it, or is caught by the guard before completing it, **no cash is charged** and **`SabotageCompleted[id]` remains `false`**—the player may retry that same night or on any future night (if the player quits/reloads without sleeping, the session authorization simply resets to `false` and can be re-authorized for free). If the player no longer has enough cash when the action finishes, the action fails to commit (no charge, no Vitality change, and `SabotageCompleted[id]` stays `false`).
  * The listed cash cost is deducted **only at the exact moment the action finishes successfully**, simultaneously setting `SabotageCompleted[id] = true` (permanently disabling that node for the rest of the save) and immediately applying the Vitality reduction.
  * The legal Commercial Buyout is a separate endgame transaction executed directly from the Laptop Hub.

| Sabotage Action | Unlock | Cost ($) | Vitality Impact | Execution Mechanic (3D Exterior) | Catch Risk |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **1. Spray Paint Facade** | Rep Liv. 2 | $25.00 | **−10% Vitality** | Equip spray can; hold `[LMB]` for 3 sec on rival window node. | Low (10%) |
| **2. Glue / Block Entrance** | Rep Liv. 3 | $50.00 | **−20% Vitality** | Place *"Closed for Repairs"* sign & jam front door lock (`[Hold E]`, 4 sec). | Medium (25%) |
| **3. Swap Display Lenses** | Rep Liv. 5 | $120.00 | **−35% Vitality** | Sneak to exterior display hatch; swap prescription labels (`[E]` timing check). | High (45%) |
| **4. Commercial Buyout** | Max Rep + 0% Vitality | $10,000.00 | **Permanent Acquisition** | Executed cleanly via Laptop Hub (Legal Acquisition). | 0% (Legal) |

### Night Security Patrol & Stealth Rules

* **Patrol Behavior:** A single **District Security Guard** walks a predictable, telegraphed waypoint loop along the street at night with a visible **flashlight cone**.

* **Catch Trigger:** Catch risk is rolled **once per action attempt**, at the first moment the player is spotted inside the flashlight cone while the action is in progress (after 0.5 s of continuous line-of-sight; see Section 20.6). Staying out of the cone guarantees **0% catch rate**. A failed timing check on *Swap Display Lenses* never triggers a catch by itself: outside the cone it simply cancels the attempt (no cost, no penalty, can be retried); inside the cone it triggers the roll.
* **Fine Penalty:** If caught, the guard blows a whistle (`SoundDef_Security_Whistle`), teleports the player back to their storefront, cancels the sabotage attempt (leaving the action repeatable), and charges a municipal fine calculated as `min(current wallet, clamp(20% of wallet, $30, $250))`. The fine can never reduce the wallet below $0. If wallet is $0, the player receives a **−25 XP** penalty instead.

---

## 9. Rival Shop System (LuxOptic Corp)

* **Single Primary Competitor (MVP Scoped):** The district features one flagship corporate rival (**LuxOptic Corp**) directly across the street, starting at **100% Vitality** on Day 1.
* **Organic Market Pressure (100% Cozy Path):** At the **Daily Rival Resolution** (see below), if the player's **Core Service Revenue** achieves or exceeds that day's **Daily Gross Revenue Target** ($R_{\text{target}}$, equal to `F` × the expected daily gross; see Section 11), LuxOptic loses **−5% Vitality** naturally due to lost market share. The target uses the player's Reputation level snapshotted at the start of the Open Shop Phase and the final count of optical and repair customers actually spawned during the day (excluding any entries suppressed by the Sidewalk Promoter or dropped due to the active-repair cap at 480 s). This organic reduction stacks with any sabotage completed that day.
* **Daily Recovery:** If the player misses their daily revenue target *and* successfully completes no sabotage that day, LuxOptic recovers **+5% Vitality** (capped at 100%). If any sabotage is completed that day, no recovery occurs, regardless of revenue. **Vitality at 0% is terminal and never recovers**; once LuxOptic is bankrupt, the prank nodes are disabled and only the Commercial Buyout remains available.
* **Daily Rival Resolution (timing):** runs when the player uses the Office Bed, after any Night sabotage of that day. Sabotage Vitality impacts are applied immediately when each action completes; the organic reduction or recovery is then applied and Vitality is clamped to 0–100%. "That day" means the Morning, Open Shop and Night phases of the same day.
* **Vitality Threshold States:**
  * **100%–51% (Thriving):** Clean modern storefront; can trigger Morning Graffiti or Sidewalk Promoter events.
  * **50%–26% (Struggling):** Flickering neon sign, clearance posters in window; Sidewalk Promoter attacks disabled (Graffiti only).
  * **25%–1% (Failing):** Partially boarded windows; all incoming rival sabotage disabled.
  * **0% (Bankrupt / Condemned):** Doors chained, *"FOR LEASE"* sign displayed; prank nodes are disabled. When the player has also reached Reputation Level 6, the **$10,000.00 Commercial Buyout Deed** unlocks on the Laptop Hub (before Level 6 the deed is shown locked as *Requires Level 6*). Purchasing the deed is the final victory action and permanently removes LuxOptic as a competitor.

---

## 10. The Laptop Hub & Price Matrix

Central management console (`[Tab]`). In the Open Shop Phase it opens in **Limited Mode**: the clock and customer patience keep running (no pause), price edits, purchases and upgrades are disabled, and only read-only views plus the Rival Intel *Shady Contact* dismissal are available. It features 5 dedicated tabs:

1. **Price Matrix Tab:** Adjust retail prices per individual frame and lens SKU (impulse accessories stay at suggested retail in the MVP) in **$1.00 increments** or via quick presets (`-10% Super Deal`, `Suggested Retail`, `+15% Margin`). The `-10% Super Deal` preset must resolve, after $1 rounding, to a configured SKU price at or below 90% of that SKU's suggested retail price; otherwise the UI displays the nearest valid Super Deal price. The `+15% Margin` preset rounds each SKU **down** to the next $1, so any frame + lens combination stays at or below 1.15 × combined `P_sug` and rounding alone never pushes a Budget-Conscious customer over budget. Displays live color-coded archetype icons showing which customer tiers will accept or reject the current combined optical-order price.
2. **Stock & Supplies Tab:** Procurement catalog for frames, lenses, impulse accessories, and cutter head replacements. Also displays Outstanding Credit Debt and allows manual repayment from available cash.
3. **Financial Reports Tab:** End-of-day breakdowns of Core Service Revenue, ancillary revenue (tips, impulse add-ons, cleaning surcharges), stock costs, credit debt, repair fees, walkouts, and XP progression.
4. **Rival Intel & Sabotage Tab:** Monitor LuxOptic Corp Vitality, authorize nighttime sabotage actions (activated for tonight, charged only on successful completion), dismiss sidewalk promoters, or execute the Commercial Buyout.
5. **Shop Upgrades Tab:** Purchase machine tier upgrades (`Cutter T2/T3`, `Repair Bench T2`), station efficiency upgrades (see below; 5 upgrades), seating expansions (`Lounge 6-Cap` / `Luxury Sofa 8-Cap`), and decorative display fixtures. Cutter T2/T3 prices ($450/$680) purchase the machine upgrade/unlock; replacement heads are purchased separately at the costs in Section 7.2.

### Station Efficiency Upgrades (v5.0)

Throughput from Level 3 upward is addressed with purchasable upgrades that shorten the player's time per customer (see the Service-Time Budget in Section 11 and the station times in Section 20.7). Efficiency upgrades never auto-confirm a phase and never award Perfect Fit by themselves; the player still confirms every step with `[E]`.

| Upgrade | Station | Unlock | Price | Effect | Target Time |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **Auto-Phoropter** | Snellen Exam | Rep 3 | **$400.00** | Cylinder and Axis wheels start pre-set 2 steps away from the target (or 1 step on Axis when Cylinder is none); the player adjusts and confirms each phase. | Three-phase exam 45 s → 16 s |
| **Digital Refractor** | Snellen Exam | Rep 5 (requires Auto-Phoropter) | **$900.00** | Sphere also starts within one step of the target. | Three-phase exam 16 s → 8 s |
| **Auto-Feed Clamp** | Lens Cutter | Rep 4 | **$500.00** | The reserved frame and lens clamp automatically when the cut starts and release automatically afterwards. | Load + unload 5 s → 1 s |
| **Smart Register** | Checkout | Rep 3 | **$300.00** | One click dispenses the exact change; manual tactile assembly stays available. | Cash checkout 15 s → 4 s |
| **Order Tablet** | Front Desk | Rep 5 | **$600.00** | The customer's order and price check appear pre-filled; the player only confirms. | Front desk 6 s → 3 s |

Purchased upgrades are part of the unlocked-items save state. No Repair Bench efficiency upgrade is planned: Repair Bench T2 already eases the minigames.

---

## 11. Economy Balancing & Pacing Framework

### Target Gross Revenue Formula

The MVP derives the daily benchmark directly from the unlocked catalog rather than using an unrelated fixed average ticket:

* `N_base(L)` is the unmodified baseline daily roster from the matrix, generated once at the start of the Open Shop Phase as the Baseline Roster. `N_optical` and `N_repair` below are the **actual final counts** of optical and repair customers after any Sidewalk Promoter suppression (Section 8) or unserved repair cap drop at 480 s (Section 7.3); the matrix values are the unmodified baseline.
* Baseline repair quota: `N_repair_base = round(N_base × 0.20)` (standard nearest-integer rounding); the remaining entries are optical (`N_optical_base = N_base − N_repair_base`). The Sidewalk Promoter suppresses only optical entries: while active, the optical entries scheduled in the active interval are kept at `round(0.70 × entries)` (suppressed entries are evenly spaced); dismissal restores normal spawning for future entries and already spawned customers are not removed. Repair walk-ins are never suppressed by the Promoter.
* `N_daily = N_optical + N_repair` (actual final roster). Example, Level 1 with the Promoter active for the full window: 4 optical entries → 3 kept, plus 1 repair, so the actual roster is 3 optical + 1 repair.
* For benchmark calculations only, optical SKU selection is uniformly distributed across all unlocked frame SKUs and all unlocked lens SKUs; frame and lens choices are independent. Runtime customer archetype weighting may produce a different actual mix.
* Repair types are uniformly distributed across repair types unlocked at that level (Level 1: Loose Screw $20 and Bent Frame $25 $\rightarrow$ mean $22.50; Level 2+: all three $\rightarrow$ mean $26.67).
* The benchmark uses suggested retail prices and base repair fees. Tips, impulse add-ons, cleaning surcharges, and player price-matrix changes are excluded. This produces `R_expected`; the rival target is `F × R_expected` (see below).
* The Reputation level used for the target is snapshotted at the start of the Open Shop Phase. The target amount is calculated from the final count of customers actually spawned during the Open Shop Phase once the spawn schedule finishes (excluding Promoter-suppressed optical entries and any unspawned repair entry dropped at 480 s, regardless of whether an early close with [T] occurs).

Definitions:

\[
A_{\text{optical}}(L)=\operatorname{mean}(\text{unlocked frame retail})+
\operatorname{mean}(\text{unlocked lens retail})
\]

\[
A_{\text{repair}}(L)=\operatorname{mean}(\text{unlocked base repair fees})
\]

\[
R_{\text{expected}}(L)=N_{\text{optical}}(L)A_{\text{optical}}(L)+N_{\text{repair}}(L)A_{\text{repair}}(L)
\]

The rival's daily target applies the tunable **TargetFactor** `F` (initial value **0.90**, stored in central configuration):

\[
R_{\text{target}}(L)=F\cdot R_{\text{expected}}(L)
\]

\[
A_{\text{ticket}}(L)=R_{\text{expected}}(L)/N_{\text{daily}}(L)
\]

The rival's daily target check compares **Core Service Revenue** (optical Frame + Lens revenue after the actual configured price/Sloppy Fit adjustment, plus base repair fees) against `R_target`. Tips, impulse accessories, and Ultrasonic Deep Clean surcharges are reported as ancillary revenue and do not count toward this check. The **Daily Net Contribution Target** equals `R_expected` minus `N_optical × A_optical_COGS`, where `A_optical_COGS` is the mean unlocked frame wholesale cost plus the mean unlocked lens wholesale cost (repair parts are included in the repair fee and have no separately tracked COGS in the MVP). It is a planning benchmark before tips, impulse sales, or debt repayment (there is no rent or wage cost in the MVP); it is not an additional wallet transaction.

### Master Economic Balance & Pacing Matrix

| Level | Rep XP | Store Cap (Base $\rightarrow$ Max)* | Daily Traffic | Avg. Ticket ($)** | Expected Daily Gross ($) | Rival Target ($, F = 0.90) | Daily Net Contribution ($) | Station / Capacity Upgrade ($) | Recommended Stock Restock Budget ($) |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **1** | 0 XP | **4** | **5** (4+1) | **64.50** | **322.50** | **290.25** | **222.50** | — (Starter Kit) | ~$125.00 (Plastic + Clear) |
| **2** | 300 XP | **4** | **7** (6+1) | **85.24** | **596.67** | **537.00** | **386.67** | Cutter T2 / Carbide: **$450.00** | ~$250.00 (Metal + Sprays) |
| **3** | 800 XP | **4 $\rightarrow$ 6** | **9** (7+2) | **89.54** | **805.83** | **725.25** | **525.83** | Cutter T3 / Diamond: **$680.00** + Lounge: **$600.00** + Auto-Phoropter **$400.00** / Smart Register **$300.00** | ~$350.00 (Blue-Cut + Cases) |
| **4** | 1,600 XP | **6** | **11** (9+2) | **118.71** | **1,305.83** | **1,175.25** | **840.83** | Repair Bench T2: **$1,000.00** + Auto-Feed Clamp **$500.00** | ~$600.00 (Acetate Frames) |
| **5** | 3,000 XP | **6 $\rightarrow$ 8** | **13** (10+3) | **126.67** | **1,646.67** | **1,482.00** | **1,063.33** | 8-Cap Luxury Sofa: **$1,200.00** + Digital Refractor **$900.00** + Order Tablet **$600.00** | ~$1,500.00 (Photochromic Stock) |
| **6 (MAX)** | 5,000 XP | **8** | **16** (13+3) | **132.29** | **2,116.67** | **1,905.00** | **1,358.33** | Commercial Buyout Deed: **$10,000.00** | Full Catalog Restock |

*\*`Store Cap` starts at 4 and increases to 6 at Level 3+ only once the Lounge expansion ($600) is purchased, and to 8 at Level 5+ only once the Luxury Sofa expansion ($1,200) is purchased (Section 6).*  
*\*\*`Avg. Ticket` is the modelled blended ticket under the assumptions above, not a guaranteed per-customer amount. Recommended Restock Budgets are planning estimates, not mandatory fixed costs.*

*Calibration note (v4.6): a simulation at suggested-retail prices with a uniform SKU mix showed that `F = 1.0` is met on only about 45–50% of days even when every customer is served (about 33–38% with 5% walkouts). With `F = 0.90`, and including 5% walkouts and 20% Sloppy Fit, the hit rate rises to roughly 60–81% under the uniform benchmark (and 50–81% in runtime simulations at Level 4–5; see Section 20.16). Pricing every order at `0.90 × P_sug` (before any Sloppy Fit reduction) sits at the `F = 0.90` target boundary when all customers are served, so the Promoter's Super Deal dismissal path does not conflict with organic pressure. Results with the runtime archetype and SKU weights are in Section 20.16.*

### Service-Time Budget & Analytical Breakdown (v5.1)

Station times are the target active hands-on times for an average player (including station camera transitions and minor navigation between adjacent stations, defined in Section 20.7). The reference is the **480 s** service window (the 60 s grace window is extra slack); the design target is **utilization ≤ 85%** with the upgrades available at each level.

**Explicit Formula per Customer Type:**

* **Optical Customer Time ($T_{\text{opt}}$):** `FrontDesk + Exam + Cut (Load/Unload + Mean Core Cut) + Blended Checkout` (where Blended Checkout = `0.70 × Cash + 0.30 × Card`).
* **Repair Customer Time ($T_{\text{rep}}$):** `FrontDesk + Mean Unlocked Repair Minigame + Blended Checkout`.

| Level | Roster (`N_opt + N_rep`) | $T_{\text{opt}}$ (No Upg / Upg) | $T_{\text{rep}}$ (No Upg / Upg) | Total Time Without Upgrades | Utilization (No Upg) | Total Time With Upgrades | Utilization (With Upg) |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **1** | 4 + 1 | 46.7 s / 46.7 s | 34.7 s / 34.7 s | **221.5 s** (~222 s) | **46%** | **221.5 s** (~222 s) | **46%** |
| **2** | 6 + 1 | 47.9 s / 47.9 s | 38.4 s / 38.4 s | **325.8 s** (~326 s) | **68%** | **325.8 s** (~326 s) | **68%** |
| **3** | 7 + 2 | 73.5 s / 36.8 s | 38.4 s / 30.7 s | **591.3 s** (~591 s) | **123%** | **319.0 s** (~319 s) | **66%** |
| **4** | 9 + 2 | 74.8 s / 34.1 s | 38.4 s / 30.7 s | **750.0 s** (750 s) | **156%** | **368.3 s** (~368 s) | **77%** |
| **5** | 10 + 3 | 75.8 s / 24.0 s | 38.4 s / 27.7 s | **873.2 s** (~873 s) | **182%** | **323.1 s** (~323 s) | **67%** |
| **6** | 13 + 3 | 75.8 s / 24.0 s | 38.4 s / 27.7 s | **1,100.6 s** (~1,101 s) | **229%** | **395.1 s** (~395 s) | **82%** |

*Notes on Breakdown:*

* **Blended Checkout:** Without Smart Register = $0.70 \times 15\text{ s} + 0.30 \times 4\text{ s} = 11.7\text{ s}$. With Smart Register (Lv 3+) = $0.70 \times 4\text{ s} + 0.30 \times 4\text{ s} = 4.0\text{ s}$.
* **Mean Core Cut (unlocked frame × lens combinations, higher tier governs):** Lv 1 (1×1) = $4.0\text{ s}$; Lv 2 (2×1) = $5.2\text{ s}$; Lv 3 (2×2) = $5.8\text{ s}$; Lv 4 (3×2) = $7.23\text{ s}$ (rounded to $7.1\text{ s}$ in the budget table); Lv 5–6 (3×3) = $8.19\text{ s}$ (rounded to $8.1\text{ s}$ in the budget table).
* **Mean Repair Minigame:** Lv 1 (Loose Screw 12 s, Bent Frame 22 s) = **17.0 s**; Lv 2+ (adds Broken Arm 28 s) = **20.67 s**.
* Without efficiency upgrades, Levels 3–6 exceed 100% of the 480 s window, making station efficiency upgrades a core progression requirement. A player 30% slower than average generally stays close to the service-window target, but the simulated walkout rate ranges from 0.9% to 10.4% across levels (Section 20.16); Level 6 exceeds a rounded 10% upper estimate.

---

## 12. Data Persistence & Save System

* **Save Trigger:** Sleeping in the Office Bed during the Night Phase writes atomically via `.tmp` swap to `%APPDATA%/LocalLow/[Studio]/OpticalShopSimulator/save_slot_01.json`. Quit and crash rules: Section 20.10.
* **Serialized State Payload:**
  1. **Player & Economy:** Current Day, Cash Balance (`$`), Outstanding Credit Debt (`$`), Reputation Level & XP, unlocked items/upgrades (including purchased cutter tier, Repair Bench tier, station efficiency upgrades, and seating expansions), Day 1 tutorial completion flags, `BuyoutComplete` flag, and persistent end-of-day financial report history.
  2. **Inventory & Shelves:** Exact item counts per Display Shelf slot, unlimited Backroom Storage, Countertop Impulse Rack stock, the **installed cutter head** and all spare heads (uses remaining stored as integers).
  3. **Unpacked Boxes Safety:** Any physical delivery boxes left unpacked on the floor at bedtime are automatically unpacked into **unlimited backroom storage** to prevent lost inventory. Backroom storage has no capacity limit in the MVP.
  4. **Station Reset Safety (fallback):** The Open→Night transition (Section 2) already cancels unfinished jobs and returns items; on save, any item still in a station slot is returned to storage as a safety net.
  5. **Rival State:** LuxOptic Corp Vitality (`0%–100%`), active graffiti flags, `LastIncomingAttackDay`, and per-action boolean flags (`SabotageCompleted[id]`) recording which one-time player sabotage actions have been **successfully completed** (transient session authorization flags are not persisted across saves).
  6. **Pending Orders, Prices & Layout:** Orders placed on the Laptop Hub that will be delivered next Morning, the configured Price Matrix (per frame and lens SKU), and the grid layout of placed shelves and decorative fixtures.

---

## 13. Unlock Matrix

| Level | XP Threshold | Stock & Repairs Unlocked | Cutter & Station Upgrades | Sabotage & Endgame Unlocked |
| :--- | :--- | :--- | :--- | :--- |
| **1** | 0 XP | Plastic Frames, Clear Lenses, Cloths, Loose Screw & Bent Frame Repairs | Standard Steel Head | None |
| **2** | 300 XP | Metal Frames, Cleaning Sprays, Broken Arm Repair | Carbide Head (Cutter T2, $450 to purchase) | Spray Paint Facade ($25) |
| **3** | 800 XP | Blue-Cut Lenses, Hard Cases, Snellen Cylinder + Axis phases, 6-Customer Lounge (+2 seats, $600 to purchase) | Diamond Head (Cutter T3, $680 to purchase); Auto-Phoropter ($400) and Smart Register ($300) | Glue / Block Entrance ($50) |
| **4** | 1,600 XP | Acetate Frames | Repair Bench T2 ($1,000); Auto-Feed Clamp ($500) | — |
| **5** | 3,000 XP | Photochromic Lenses, 8-Customer Boutique (Luxury Sofa +2 seats, $1,200 to purchase) | Digital Refractor ($900), Order Tablet ($600) | Swap Display Lenses ($120) |
| **6 (MAX)** | 5,000 XP | No new SKUs or repairs (catalog complete) | No new upgrades (all stations available) | Commercial Buyout Deed ($10,000), also requires 0% Vitality |

*Design Note:* The **Diamond Cutter Head (Cutter T3)** unlocks at Level 3 alongside Blue-Cut Lenses so players can prepare their workbench before **Acetate Frames** unlock at Level 4.

---

## 14. UI & Interface Mock-Ups

### 14.1 General HUD (FPS Perspective)

```text
+------------------------------------------------------------------------------------+
| [REP LVL. 3] [=======>    ] 1,350/1,600 XP      OPEN PHASE - 06:45 | CASH: $1,240  |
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
| (-) BLUE: [-0.50][-1.00]...   | [ -0.25 ][ -0.50 ]...  | <--  [ 70° ]  -->        |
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
| For: Blue-Cut / Metal   |   |                                 |   | N/A (Tier 1)   |
|                         |   +---------------------------------+   | (T2/T3 only)   |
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

*When a tip applies, the register display adds a `TIP` term to `TOTAL`.*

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
| `SoundDef_Coin_Pick` | `SFX_Stations/CashRegister` | Picking a coin from the drawer | Coin clink |
| `SoundDef_Bill_Pick` | `SFX_Stations/CashRegister` | Picking a bill from the drawer | Bill rustle |
| `SoundDef_POS_Beep` | `SFX_Stations/CashRegister` | POS contactless approval | Electronic confirmation beep |
| `SoundDef_Receipt_Print` | `SFX_Stations/CashRegister` | Transaction receipt print | Thermal printer whir |
| `SoundDef_Security_Whistle` | `SFX_Ambience/Exterior` | Spotted by Night Security Guard | Sharp patrol whistle |
| `SoundDef_Sign_Flip` | `SFX_Ambience` | Door sign flipped to OPEN | Wooden sign flip clack |
| `SoundDef_Closing_Bell` | `SFX_Ambience` | 480 s grace window starts / 540 s forced close | Shop closing bell |
| `SoundDef_Graffiti_Scrub` | `SFX_Stations/Maintenance` | Scrubbing graffiti with the sponge | Wet sponge scrub |
| `SoundDef_Sabotage_Spray` | `SFX_Ambience/Exterior` | Spray Paint Facade in progress | Aerosol hiss |
| `SoundDef_Sabotage_Glue` | `SFX_Ambience/Exterior` | Glue / Block Entrance in progress | Sticky squelch and lock jam |
| `SoundDef_Sabotage_LabelSwap` | `SFX_Ambience/Exterior` | Swap Display Lenses timing check | Paper label rustle and hatch click |
| `SoundDef_LevelUp` | `SFX_UI` | Level-up shown at Night start | Warm ascending chime |
| `SoundDef_Customer_Walkout` | `SFX_Ambience` | Customer leaves via `ExitWalkoutState` | Door slam and huff |

---

## 16. Scope & Risk Register

| Feature / System | Complexity | Risk Level | Mitigation Strategy |
| :--- | :--- | :--- | :--- |
| **HLSL Snellen DoF Shader** | Medium | Medium | Utilize URP Volume Depth-of-Field overrides with per-eye focal blur parameters. |
| **Grid Placement Physics** | Medium | Low | Use AABB bounding box collision checks prior to shelf/floor snap. |
| **Customer AI NavMesh** | Medium | Medium | Pre-bake the base navigation mesh; placeable shelves/fixtures use `NavMeshObstacle` carving with a reachability validation at placement time; implement waypoint queuing arrays, exclusive-station occupancy and dynamic cap checks. |
| **Cutter Head Wear Pipeline** | Low | Low | Centralize wear stats and shatter modifiers in ScriptableObjects. |
| **Night Stealth Flashlight Cone** | Low | Low | Trigger volume + raycast line-of-sight check from guard patrol waypoint agent. |
| **JSON Serialization** | Low | Low | Atomic write via temporary `.tmp` save files with unpacked-box safety fallback. |
| **Catalog-Derived Economy Targets** | Medium | Medium | Centralize SKU costs/prices and roster counts in one balance calculator; validate outputs with automated tests. |
| **Timed Phase Closure & Customer Cleanup** | Medium | Medium | Use a single phase-state authority; cancel unfinished jobs and return items before entering Night Phase. |
| **Credit Debt Ledger** | Low | Low | Keep cash wallet and outstanding debt as separate serialized balances. |
| **Exclusive-Station Occupancy** | Medium | Medium | One occupancy manager owns counter, exam chair and waiting seats; stand-aside waiting prevents deadlocks; cover with an automated simulation of full-capacity rosters. |
| **Stock Reservation & Out-of-Stock Exits** | Low | Low | Reserve stock at order confirmation and release it on cancel; unit-test the shatter-without-spare path. |
| **Throughput vs Efficiency Upgrades** | Medium | Medium | Station times and upgrade effects are set in Section 20.7; validate against measured prototype timings and keep the 85% utilization target and `F` in central configuration. |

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
| **D8** | Reputation Level Rules | Level never decreases; XP penalties floored at current level threshold; level-ups applied at Night start | Prevents de-leveling against purchased upgrades and mid-day rule changes. |
| **D9** | Stock & Exit States | Orders generated from in-stock SKUs; `ExitNeutralState` for Out of Stock; separate `ExitWalkoutState` | Removes undefined out-of-stock behavior and separates penalties by cause. |
| **D10** | Capacity Model | Pool counter + exclusive stations + stand-aside lobby; capacity requires purchasing the unlocked expansion | Prevents counter/chair deadlocks and resolves the level-vs-purchase ambiguity. |
| **D11** | Roster & Promoter | Baseline Roster generated once; Promoter suppresses optical entries only; target uses actual counts | Makes roster, repair quota and rival target deterministic. |
| **D12** | Laptop in Open Phase | Limited Mode, no pause | Allows Promoter dismissal without a free-pause exploit. |
| **D13** | Furniture Placement | Grid snap + fixed anchors + `NavMeshObstacle` reachability validation | Prevents path-blocking soft-locks. |
| **D14** | Credit & Cutter Rules | 1.2× on shortfall only; Cutter upgrade includes first head; one cut per order | Closes arithmetic and unit ambiguities. |
| **D15** | Rival Resolution Timing | Resolved at the Bed, after Night sabotage | Defines what "that day" means for recovery and organic pressure. |
| **D16** | Sloppy Fit Pricing | Discount = 10% of `P_sug` off the configured price (up to `P_sug`); 10% off the configured price for Accepted Markup | One readable rule that preserves the markup and guarantees exact cash register change. |
| **D17** | Backroom Retrieval | Impulse rack auto-refilled from backroom at Morning start | Prevents stranded accessory stock. |
| **D18** | Repair Cap Enforcement | Due repair entry held until no repair customer is active; dropped without penalty if the window closes | Keeps the 1-active-repair cap and roster consistent. |
| **D19** | Shatter Without Spare Lens | Order cancelled, `ExitNeutralState` | Avoids an unwinnable wait. |
| **D20** | Throughput Strategy | Station efficiency upgrades (Auto-Phoropter, Digital Refractor, Auto-Feed Clamp, Smart Register, Order Tablet) | Keeps the 480 s window and roster; upgrades add a progression goal. |
| **D21** | Rival Target Factor | `R_target = 0.90 × R_expected` | Makes organic pressure reachable at Fair Price (hit rate about 60–81% in benchmark / 50–81% in runtime simulations instead of about 30–50%). |
| **D22** | Art Direction | Stylized low-poly, warm and cozy | Fits the cozy tactile fantasy and keeps asset production manageable. |
| **D23** | Parameter Resolution | Every former TBD value is set in Section 20 as an initial configuration value | Implementation can start from one source of numbers; Section 18 lists the validation targets. |
| **D24** | Pause & Quit | `[Esc]` pause freezes the clock in every phase; quitting mid-day discards the unsaved day after a confirmation | Matches the Bed-only save trigger and avoids a pause exploit through the Laptop. |
| **D25** | Stronger Efficiency Effects | Exam 45 → 16 → 8 s, load 5 → 1 s, cash checkout 15 → 4 s, front desk 6 → 3 s; 5 upgrades | Brings utilization from 123–230% to 66–82% at Levels 3–6. |
| **D26** | Sabotage Authorization State | Authorization is a transient session flag for the current Night; cost and one-time completion commit only on success | Prevents losing one-time sabotage actions or money on aborted/caught attempts. |

---

## 18. Resolved Parameters & Validation Targets

Every value that was open before v5.0 has an initial value in Section 20. The values are starting points that live in central configuration; the targets below decide when to retune them after prototype and playtest measurements.

| Parameter | Status | Where |
| :--- | :--- | :--- |
| Starting cash & Day 1 starter boxes | Set: $250 + 5 Plastic, 5 Clear, 1 Cloth | 2.1, 20.1 |
| Archetype weights; SKU weights | Set | 20.2 |
| Seating prices & pool breakdown | Set: $600 / $1,200 (4 $\rightarrow$ 6 $\rightarrow$ 8) | 6, 20.1 |
| Spawn scheduler | Set | 20.2 |
| Snellen values and error bands | Set | 20.3 |
| Cutter stress tuning | Set | 20.4 |
| Repair tuning (level-scoped averages) | Set | 11, 20.5 |
| Rival attack chance, cooldown & guard | Set: 40% after 2-day cooldown (~3.5d gap) | 8, 20.6 |
| Quit behavior; platform; settings | Set | 20.10 |
| Shelf slot stack size; shelf units; furniture catalog | Set | 20.1 |
| Service-time budget & analytical formulas | Set | 10, 11, 20.7 |
| Organic-pressure calibration | Set: F = 0.90 | 11, 20.16 |
| Placement grid; floor plan | Set | 20.8 |
| Cash-offer generation & coin proof | Set | 7.1, 20.9 |
| Accessibility; progressive onboarding | Set | 20.11, 20.12 |
| Ending and post-victory | Set | 20.13 |
| Localization; customer models and barks | Set | 20.14 |
| Music | Set | 20.15 |

**Validation targets** (measure in the prototype; retune the Section 20 values if missed):

| Metric | Target |
| :--- | :--- |
| Utilization of the 480 s window at average skill | ≤ 85% at every level |
| Walkout rate at average skill | ≤ 3% |
| Organic target hit rate for a competent player | 65–80% target; **not yet met at every level** (Level 4 simulation: 50% in the 95%-served / 20%-Sloppy-Fit case; see Section 20.16) |
| Perfect Fit rate for the average player | ≥ 50% |
| Days to reach Level 6 | 28–40 |
| Cash needed vs earned | Every purchase affordable within one level of unlocking |

**Implementation rule:** all values in Section 20 should live in ScriptableObjects or a single balance configuration asset. The formulas and state transitions in this GDD remain the source of truth; changing a tuning value must not create a second implementation of the same rule.

---

## 19. Change Log

### v5.1 (Consistency & Edge-Case Audit Resolution)

* **Day 1 Starter Stock Margin (Section 2.1):** Increased starter boxes from 4 to **5 Plastic Frames and 5 Clear Lenses** (keeping 1 Microfiber Cloth) to provide 1 spare optical set on Day 1.

* **Store Cap & Furniture Clarity (Sections 6, 11, 20.8):** Explicitly reconciled the base 4-slot pool (`1 Counter + 1 Exam Chair + 2 Waiting Seats`) with the `4 → 6` (Level 3+ Lounge) and `6 → 8` (Level 5+ Luxury Sofa) progression in the Master Economic Balance Matrix.
* **Service-Time Budget Formula & Level-Scoped Repairs (Sections 11, 20.5, 20.7):** Added the explicit per-customer service-time formula ($T_{\text{opt}}$ and $T_{\text{rep}}$) and clarified that Level 1 repair averages exclude *Broken Arm* (`17.0 s` mean vs `20.67 s` at Level 2+).
* **Sloppy Fit & Coin Representability Proof (Section 7.1):** Documented the exact arithmetic proof showing why whole-dollar price steps, `0.10 × P_sug` / `0.90 × P_configured` Sloppy Fit rules, and mutually exclusive tips never produce mixed `$0.05` remainders, guaranteeing exact change with `50¢ / 25¢ / 10¢` coins.
* **Sabotage Authorization vs. One-Time Completion State (Sections 8, 12, 17):** Clarified that Laptop authorization sets a transient session flag for the current Night, whereas cash deduction and the permanent `SabotageCompleted[id]` save flag commit only on successful completion.
* **Rival Attack Interval Math (Sections 8, 20.6):** Restored the expected gap between incoming attacks to **`~3.5 days`** (`2`-day minimum wait + `(1 / 0.40 - 1)` expected extra days).
* **Active Repair Customer Definition (Section 7.3):** Clarified that "no active repair customer" checks all active interior FSM states (`LobbyQueueState` through `CheckoutCashRegisterState`).
* **Post-Audit Formula & Rule Refinements (Sections 2, 4, 7.1, 8, 9, 10, 11, 20):** Aligned Level 3–6 mean core cut times (`5.8 s / 7.23 s / 8.19 s`), Level 4 unupgraded service total (`750.0 s`), maximum cash change (`$100.00`), Auto-Phoropter initial offset (`2 steps`), cooldown wording (`1 full day in between`), insufficient-cash sabotage safeguard, bark event count (`11` including impulse pickup), Rep 4 onboarding tip (`Auto-Feed Clamp`), runtime hit-rate range (`50–81%`), and final spawned customer counts in `R_target`.

### v5.0

* All former TBD values set in Section 20; Section 18 records resolution status and validation targets; rent and wages clarified as none in MVP.

### v4.6

* Station efficiency upgrades, Service-Time Budget table, rival target factor `F = 0.90`, stylized low-poly art direction.

### v4.5

* Consistency audit of v4.4: axis tolerance restored, Professional request wording, Early Close and ledger rows, Sloppy Fit formula clarification, shatter without spare lens, repair cap enforcement, Unlock Matrix, audio coverage.

### v4.4

* Buyout Deed gating, catch-risk rule, cutter stress-bar mock, HUD XP mock, Day 1 impulse demonstration, Baseline Roster vs Promoter, patience units, exit states, reputation level rules, pool capacity model, rival resolution timing, credit/cutter/stock rules, save payload, audio IDs.

---

## 20. Resolved Production Parameters (v5.1)

All values below are initial central-configuration values (ScriptableObject or one balance asset). They are the single source of numbers; rules elsewhere reference them. Validation targets are listed in Section 18.

### 20.1 Economy, Procurement & Furniture

| Parameter | Value |
| :--- | :--- |
| Starting cash | **$250.00** (starter stock of 5 Plastic Frames, 5 Clear Lenses, 1 Microfiber Cloth is prepaid) |
| Lounge expansion (+2 waiting seats, cap 4 $\rightarrow$ 6) | **$600.00**, unlocks at Rep 3 |
| Luxury Sofa expansion (+2 waiting seats, cap 6 $\rightarrow$ 8) | **$1,200.00**, unlocks at Rep 5, requires the Lounge |
| Delivery box | Up to 10 units of one SKU; order limit 50 units per SKU per night; no shipping fee |
| Cutter heads | Arrive as 1-unit boxes and mount on the magnetic rack at unpack; the rack holds 6 spare heads |
| Shelf units | Start with 2 units (12 slots); extra shelf unit **$120.00**, maximum 6 units |
| Shelf slot stack size | 10 units per slot (same as the impulse rack) |
| Decorative fixtures (cosmetic only) | Magazine Rack $20, Potted Plant $30, Framed Poster $45, Rug $60, Display Mannequin Head $90, Neon Sign $150 |
| Rent and wages | None in the MVP |

### 20.2 Customers: Weights & Spawn Scheduler

**Archetype spawn weights by Reputation level** (repair customers draw an archetype from the same weights; Day 1 scripted Customers 1–3 are Standard):

| Level | Budget-Conscious | Standard | Professional |
| :--- | :--- | :--- | :--- |
| **1** | 50% | 50% | 0% |
| **2** | 45% | 45% | 10% |
| **3** | 40% | 45% | 15% |
| **4** | 35% | 45% | 20% |
| **5** | 30% | 45% | 25% |
| **6** | 25% | 45% | 30% |

**SKU selection weights** (tier order T1 / T2 / T3). Frame and lens are drawn independently, using the number of tiers unlocked in each category; weights are renormalized over SKUs that are in stock:

| Archetype | 1 tier unlocked | 2 tiers unlocked | 3 tiers unlocked |
| :--- | :--- | :--- | :--- |
| **Budget-Conscious** (frame and lens) | 100% | 65 / 35 | 55 / 30 / 15 |
| **Standard** (frame and lens) | 100% | 40 / 60 | 30 / 45 / 25 |
| **Professional** (frame) | 100% | 25 / 75 | 15 / 40 / 45 |
| **Professional** (lens) | Always the highest in-stock unlocked tier | | |

**Spawn scheduler:**

* The Baseline Roster has `N_base` entries; entry `i` (0-based) is scheduled at `t_i = (i + U(0.1, 0.9)) × 450 / N_base` seconds, with a minimum gap of 6 s between consecutive entries. The last spawn is never later than 450 s, so every customer has time to be served before 480 s.
* Customers spawn at the street-edge point and walk at 1.5 m/s to the exterior queue point or the entrance.
* Repair entries are assigned to random positions in the roster and follow the Repair Cap Enforcement rule (Section 7.3).
* **Day 1 (scripted):** Customer 1 spawns at 10 s; Customer 2 spawns when Customer 1 enters `WaitingForRepairState` or at 90 s, whichever comes first; Customer 3 spawns when Customer 2 enters `WaitingForGlassesState` or at 180 s, whichever comes first; Customers 4–5 use the normal schedule inside the 240–450 s part of the window.

### 20.3 Snellen Exam Values

| Parameter | Value |
| :--- | :--- |
| Sphere targets | Magnitude 0.50–2.00 D at Levels 1–2 and 0.50–3.00 D at Level 3+, in 0.50 D steps; sign 50% convex (Red) / 50% concave (Blue); never 0. OD and OS are drawn independently with a difference of at most 1.50 D |
| Trial case | Sphere lenses ±0.50 to the level maximum (±2.00 D at Lv 1–2, ±3.00 D at Lv 3+) |
| Cylinder (Lv 3+) | Each eye has 50% chance of no cylinder; otherwise −0.50 to −2.00 D in 0.25 D steps. The cylinder rack includes a *None* slot |
| Axis (when cylinder is present) | 10° to 180° in 10° steps; positions are modulo 180° (180° ≡ 0°) |
| Perfect Fit bands | Sphere: exact step. Cylinder: within ±0.25 D (one step). Axis: ±5° (exact step). A target cylinder of 0 requires *None*. All bands apply to both eyes and every phase unlocked at the snapshotted level |
| Sloppy Fit | Any value outside its Perfect band |
| Customer feedback (sphere) | 0 steps off: *Clear!*; 1 step: *A little blurry…*; 2+ steps: *Still very blurry*. Blur radius = 1.5% of screen height per 0.50 D of error, capped at 6% |
| Pre-set by upgrades | Auto-Phoropter: cylinder starts 2 steps (0.50 D) and axis starts 2 steps (20°) from the target (random sign). Digital Refractor: sphere starts 1 step (0.50 D) from the target |
| Design target | Average player reaches Perfect Fit on at least 50% of exams at every level |

### 20.4 Cutter Stress Tuning

| Parameter | Value |
| :--- | :--- |
| Tier 1 cut | No stress bar; fixed core cut of 4 s |
| Tier 2 cut | Nominal core cut 6 s; stress rises +15%/s while cutting |
| Tier 3 cut | Nominal core cut 8 s; stress rises +20%/s while cutting |
| Brake (`[Space]` held) | Stress falls 10%/s and cut progress runs at ×0.5 |
| Stress reaches 100% | Immediate shatter |
| Shatter roll | One roll at cut completion with **75%** chance if any hazard occurred (stress above 75% at any moment, head at 0% durability, or under-tiered head); otherwise 0% |
| Worn head (below 20% durability) | Cut progress ×0.6; stress rate unchanged |
| Cut time with optimal braking | Tier 2 ≈ 6.4 s; Tier 3 ≈ 10.1 s (plus load and unload time, Section 20.7) |

### 20.5 Repair Minigame Tuning

| Repair | Unlock | Mechanic values (base) | Repair Bench T2 |
| :--- | :--- | :--- | :--- |
| **Loose Screw** | Rep 1 | Torque gauge fills 0→100% in 2.5 s while `[E]` is held. Green zone 60–85% (25% wide); bullseye 70–80% (10% wide); above 85% is over-torque | Green 32.5% wide, bullseye 13% wide |
| **Bent Frame** | Rep 1 | Needle oscillates over ±40° with a 1.8 s period; green zone ±8°; bullseye ±3°. Two passes per attempt; the needle is 15% faster on the second pass | Green ±10.4°, bullseye ±3.9° |
| **Broken Arm** | Rep 2+ | The caddy shows 6 arms (2 sides × 3 colors: Black, Tortoise, Silver); the ticket shows the required side and color; no timing component | No change |

Target average repair times: Loose Screw 12 s, Bent Frame 22 s, Broken Arm 28 s (mean active repair minigame time: **17.0 s** at Level 1; **20.67 s** at Level 2+).

### 20.6 Rival & Night Security

| Parameter | Value |
| :--- | :--- |
| Incoming attack probability | **40%** per day once the 2-day cooldown is clear (`CurrentDay − LastIncomingAttackDay ≥ 2`; expected interval between attacks $\approx 2 + (1/0.40 - 1) = 3.5$ days) |
| Selection weights (Thriving) | Graffiti **60%**, Sidewalk Promoter **40%**; Struggling: Graffiti 100% |
| Graffiti | 3–4 decals, scrubbed in about 5 s total |
| Sidewalk Promoter | Active from opening until dismissed or until the Open Shop Phase ends |
| Guard patrol | 8 waypoints, loop of 120 m at 1.6 m/s with 3 s pauses at 4 waypoints (about 87 s per loop) |
| Flashlight cone | 60° wide, 10 m range; spotted after 0.5 s of continuous line of sight inside the cone (this is the moment the catch roll happens) |

### 20.7 Station Times (Average Player)

| Station | Without upgrades | With upgrade |
| :--- | :--- | :--- |
| Front desk | 6 s | 3 s (Order Tablet) |
| Exam, sphere only (Lv 1–2) | 20 s (10 s per eye) | — |
| Exam, three phases (Lv 3+) | 45 s (22.5 s per eye) | 16 s (Auto-Phoropter), 8 s (Digital Refractor) |
| Cut | Load + unload 5 s plus core cut (4 / 6.4 / 10.1 s by tier) | Load + unload 1 s (Auto-Feed Clamp) |
| Checkout | Cash 15 s, card 4 s (70% / 30% split) | Cash 4 s (Smart Register) |
| Repair (minigame only) | Loose Screw 12 s, Bent Frame 22 s (Lv 1 mean 17.0 s); Broken Arm 28 s (Lv 2+ mean 20.67 s) | — |

Design target: utilization ≤ 85% of the 480 s window at average skill (Section 11).

### 20.8 Shop Layout & Placement

| Parameter | Value |
| :--- | :--- |
| Placement grid | Cell 0.5 m; rotation in 90° steps |
| Footprints | Shelf unit 1.0 × 0.5 m (2 × 1 cells); decorative fixtures 1–2 cells |
| Navigation | Agent radius 0.3 m; minimum clear corridor 1.0 m (2 cells) from the entrance to every customer destination |
| Interior | 14 m × 9 m. Entrance in the middle of the front wall; counter (Front Desk and Checkout, 2.5 m wide, 1 slot) to the right of the entrance; **2 starter waiting seats** to the left (with predefined floor-plan anchor slots for the +2 Lounge expansion and +2 Luxury Sofa expansion); Exam Chair (1 slot) at the rear left; Lens Cutter and Repair Bench side by side in the rear workshop behind a half-height partition; Office (Laptop and Bed) at the rear right; backroom door at the rear |
| Exterior | 4 m deep terrace; delivery drop zone to the left of the door; exterior queue point 3 m to the right of the entrance; 8 m wide street; LuxOptic directly across the street; 120 m guard loop |

### 20.9 Cash Offers

The customer offers `A = (floor(T / step) + 1) × step`, where `T` is the total and `step` is drawn as $10 (50%), $20 (25%), $50 (15%) or $100 (10%). The offer is therefore always above the total, so change is always due (up to $100.00 when T is an exact multiple of a $100 step). Card/POS stays at about 30% of customers.

### 20.10 Save, Quit, Platform & Settings

| Parameter | Value |
| :--- | :--- |
| Target platform | Windows 10/11 PC (Steam). Input: keyboard and mouse; gamepad is not in the MVP |
| Save slots | One slot (`save_slot_01.json`) |
| Quit rule | Quitting from the Pause menu or the desktop shows a confirmation that today's unsaved progress will be lost; there is no mid-day autosave. After a crash the game resumes at the Morning Phase of the last saved day |
| Pause | `[Esc]` pauses the clock in every phase; the Laptop Hub never pauses the Open Shop Phase |
| Settings menu | Master / Music / SFX / UI volumes; mouse sensitivity 0.1–3.0 (default 1.0) and invert Y; FOV 60–100 (default 75); resolution, window mode and VSync; quality presets Low / Medium / High; rebinding for every action in the Master Input Matrix; language (EN / IT); subtitles; text size; colorblind mode; hold-or-toggle options; reduced motion |

### 20.11 Accessibility

* **Colorblind modes:** Deuteranopia, Protanopia and Tritanopia palettes for the patience ring, price emotes and UI.
* **Color-independent cues:** the patience ring adds an icon (smile / neutral / frown) and a fill amount; trial lenses carry a `+` or `−` symbol and a convex or concave icon in addition to Red / Blue.
* **Text and captions:** text size 100% / 125% / 150%; subtitles for customer barks on by default; visual indicators for key sounds (cutter hum and screech, shatter, whistle).
* **Input:** hold-or-toggle for `[Hold E]`, `[Hold LMB]` and the brake; reduced motion disables head bob and camera shake.

### 20.12 Progressive Onboarding

One-time, non-blocking tips appear at the first occurrence of each trigger. They are replayable from Pause > Help and disabled by *Skip Guided Prompts*.

| Trigger | Tip |
| :--- | :--- |
| Reaching Rep 2 | Broken Arm repair and Cutter T2 availability |
| First Tier 2 cut | Stress bar and brake |
| Reaching Rep 3 | Cylinder and Axis phases; Auto-Phoropter and Smart Register available |
| First graffiti | Sponge and bucket |
| First Sidewalk Promoter | Dismissal options (Shady Contact or 3 Super Deals) |
| First walkout | Patience ring and how to read it |
| First Out of Stock | Restocking from the Laptop Hub |
| First credit purchase | Outstanding Credit Debt and repayment |
| First Accepted Markup | Tips and impulse purchases are disabled |
| Unlocking the first sabotage | Rival Intel tab and the guard's flashlight cone |
| Reaching Rep 4 | Repair Bench T2 and Auto-Feed Clamp |

### 20.13 Ending & Post-Victory

Buying the Commercial Buyout Deed triggers a short sequence (the LuxOptic sign is replaced by an annex of the player's shop) and an ending screen with statistics (days played, total revenue, Perfect Fit count). The player then chooses *Continue in Free Play* (default) or *Return to Menu*. In free play the player stays at Level 6, all rival mechanics are disabled (no attacks, no organic pressure, no sabotage), traffic stays at the Level 6 roster, and cash keeps accumulating with no further goals in the MVP. The save stores a `BuyoutComplete` flag.

### 20.14 Localization & Content

* **Languages:** English is the source language; Italian is the first translation. All player-facing strings live in string tables keyed by ID. Archetype display names are *Budget-Conscious*, *Standard*, *Professional* (Italian: *Risparmiatore*, *Standard*, *Professionista*).
* **Customer models:** 12 base models (4 per archetype look: casual, office, formal) with 3 palette variants each.
* **Barks:** text bubbles with short murmur sounds (no full voice acting), at least 4 variants for each of these 11 events: greeting, Super Deal / Fair / Markup / Over Budget reaction, exam feedback, waiting, impatience, impulse purchase, thanks, walkout.

### 20.15 Music

| Phase | Track | Character |
| :--- | :--- | :--- |
| Morning | Soft acoustic guitar loop | About 90 BPM, calm |
| Open Shop Phase | Light bossa / jazz in 3 intensity layers by customers inside | About 110 BPM |
| Grace window | Open track plus a ticking-clock layer | Tempo rises slightly |
| Night | Lo-fi ambient | About 70 BPM |
| Sabotage stealth | Low pizzicato tension layer that fades in near the guard's cone | Layer over Night |
| Level-up | Short stinger | Played at Night start |

### 20.16 Calibration Results

Simulated at suggested-retail prices with the weights above (15,000 days per cell; expected ticket compared with the uniform benchmark of Section 11):

| Level | Expected ticket vs benchmark | Target hit rate, all served | Target hit rate, 95% served + 20% Sloppy | Target hit rate, 90% served + 30% Sloppy | Walkouts at average skill | Walkouts, player 30% slower |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **1** | 1.000 | 100% | 81% | 63% | 0.1% | 0.9% |
| **2** | 1.001 | 89% | 65% | 47% | 0.9% | 5.6% |
| **3** | 1.022 | 92% | 70% | 50% | 0.5% | 3.7% |
| **4** | 0.967 | 72% | 50% | 35% | 0.9% | 7.6% |
| **5** | 0.993 | 79% | 58% | 40% | 0.2% | 2.6% |
| **6** | 1.020 | 89% | 67% | 47% | 1.0% | 10.4% |

Pacing (average Perfect Fit rate 50%, Fair Price): about 3.8, 4.4, 5.7, 8.0 and 9.9 days for Levels 1–5, roughly 32 days to Level 6. Cumulative net contribution is about $22,800, against about $6,630 of equipment purchases, $195 of sabotage and the $10,000 deed, so every purchase is affordable within one level of unlocking. **Known balance exception:** Level 4 reaches only a 50% organic target hit rate in the 95%-served / 20%-Sloppy-Fit simulation, below the 65% minimum validation target. This is an open balance issue, not a resolved parameter; tune and re-simulate the Level 4 SKU/archetype weights before calling the economy fully validated.

---

## Persona & Consistency Audit Addendum (v5.2)

### Persona changes

* Replaced feature-led player labels with four human-centered profiles: three potential-fit personas and one explicit anti-persona.

* Removed unsupported audience-share estimates (45% / 35% / 20%); the GDD contains no research evidence for those figures.
* Added life context, emotional needs, motivations, core needs, pain points, purchase barriers and product/design implications.
* Distinguished core-fit, adjacent-fit and deliberate product-mismatch audiences.

### Consistency issues clarified

1. **Cozy promise vs timed service:** the game has an 8-minute service phase, a 60-second grace period, patience decay and walkout penalties. It can be cozy in presentation and preparation, but it is not uniformly stress-free. The design principle now describes this accurately.
2. **Sloppy Fit discount wording:** the prose now matches the two formulas: subtract 10% of suggested retail when configured price is at/below suggested retail; reduce configured Accepted Markup by 10% of its own value. Wholesale remains the floor.
3. **Slower-player walkouts:** Section 20.16 reports a Level 6 walkout rate of 10.4% for a player 30% slower than average, so the former “~1–10%” summary understated the maximum.
4. **Level 4 organic rival target:** the simulated 50% hit rate in the 95%-served / 20%-Sloppy-Fit case misses the 65% minimum validation target. This remains an explicit balance task; no new SKU weights have been invented without simulation evidence.

### Items to validate in playtests (not silently assumed resolved)

* Whether the timed Open Shop phase feels fair to the core cozy audience, especially Giulia.

* Whether station repetition remains satisfying after several in-game days.
* Whether the optical theme and visual customization are enough to retain adjacent-fit players such as Chiara.
* Whether Level 4 pricing/archetype weights can meet the organic target without making the economy trivial or forcing one optimal strategy.
* Whether the night sabotage loop supports the intended cozy-business fantasy or feels tonally disconnected.
