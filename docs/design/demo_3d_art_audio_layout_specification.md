# Demo 3D Art, Audio & Shop Layout Specification — Optical Shop Simulator ($0 Free-Asset Pipeline)

**Status:** Draft for Approval (Pre-Production Vertical Slice / Demo)  
**Target Engine:** Unity `6000.4.3f1` (URP)  
**Baseline Codebase:** `main` @ `v0.7-post-ui007-cleanup-complete` (`203/203` EditMode, `61/61` PlayMode, `0` compile/USS warnings, `0` missing scripts)  
**Budget Constraint:** **$0 (100% Free Assets + Custom Low-Poly in Blender / Unity URP)**  
**Parent Authorities:**

- `docs/optical_shop_simulator_master_gdd_v5_2_personas_audit.md` (§1 Art Direction D22, §§4, 6, 7, 8–9, 13, 15, 16, 20.1, 20.8, 20.11, 20.14–20.15)
- `docs/design/ui_ux_design_art_direction_specification.md` (*Warm Artisanal Eyewear Atelier* palette & personas)
- `docs/design/ui_007_visual_item_previews_specification.md` (38 2D editorial sprites & future 3D thumbnail bridge)

---

## 1. Obiettivo & Perimetro della Demo (Vertical Slice)

Trasformare l'attuale prototipo funzionale (greybox + primitive) in una **Demo giocabile, coerente e presentabile** (dal *Title Screen* ai primi 3–5 giorni completi di core loop, inclusi attacchi mattutini `RIV-001` e piazzamento arredi) **senza spendere budget in asset** e **senza alterare la logica di gameplay né rompere i 264 test automatici**.

- **In Scope (Demo / Vertical Slice):**
  - Guscio negozio completo **`14 m × 9 m`** + terrazza `4 m` + strada `8 m` + facciata esterna base di *LuxOptic Corp*.
  - Tutte le **stazioni fisse** (Bancone/Cassa/Impulse, Snellen, Molatrice, Banco Riparazioni, Ufficio Laptop + Letto) e prop interattivi del core loop.
  - Tutti i **12 SKU retail** in 3D + occhiali assemblati + 2 scaffali starter (+ extra shelf) + 2 sedute starter + 2–3 decorazioni dimostrative.
  - **4–6 varianti visive di clienti NPC** + **Sidewalk Promoter** con set base di animazioni Humanoid (Mixamo).
  - **~24 SFX prioritari** del core loop + **3 loop musicali** (*Morning*, *Open Shop*, *Night*).
  - Lighting URP per fase (*Morning / Open / Grace / Night*) + shader/VFX essenziali (Ghost piazzamento, DoF Snellen, Graffiti/Spugna, taglio lente).
- **Out of Scope (Post-Demo / Full MVP):**
  - Estensione esterna con anello guardia `120 m`, guardia notturna e 3 nodi fisici di Night Sabotage.
  - Tutti i `12 × 3` NPC finali, i 4 stati visivi completi della facciata *LuxOptic*, i 3 stem musicali adattivi + layer Stealth, e il sistema vocale Barks (11 eventi, GDD §20.14).
  - Eventuale *Editor Thumbnail Baker 3D* per rimpiazzare gli sprite di `UI-007` (opzionale a fine produzione 3D).

---

## 2. Regole di Coerenza Visiva a Budget $0 ("Anti-Asset-Flip")

Il rischio principale usando asset gratuiti da fonti diverse è l'incoerenza di stile, scala e texture. Per ottenere una resa **cozy e professionale** con asset gratuiti si applicano **5 regole vincolanti**:

1. **Unificazione Materiali in Unity URP (Regola d'Oro):**
   - Non tenere le texture/materiali eterogenei dei pack gratuiti quando stonano: **riassegna materiali URP/Lit o URP/SimpleLit flat/low-poly** derivati da una **singola palette condivisa** ancorata ai token di `_variables.uss` (*Warm Artisanal Eyewear Atelier*):
     - **Legni caldi (pavimento, bancone, scaffali, cornici):** Rovere miele `#C89D6C`, Noce caldo `#5A4030`, Noce scuro `#33251D`.
     - **Intonaci & Tessuti (pareti, tende, divani):** Avorio/Crema `#F2E9DA`, Sabbia `#DDD0BC`, Salvia boutique `#5C7A67`.
     - **Metalli & Dettagli:** Ottone satinato `#C99A49` (metallic `0.75`, smoothness `0.55`), Acciaio laboratorio `#9BA4AC`, Nero opaco `#2B2724`.
     - **Contrasto *LuxOptic Corp* (rivale di fronte):** Vetro freddo azzurro-grigio `#6B8BA4`, acciaio lucido, insegna fredda ciano/blu per staccare subito dal calore artigianale della bottega del giocatore.
2. **Budget Poligonale & Scala Reale:**
   - `1 Unity Unit = 1 metro`; altezza soffitto negozio = `3.4 m`; altezza occhi player = `1.65 m`; altezza bancone = `0.95 m`.
   - **Silhouette chunky low-poly (GDD D22):** flat shading o smussatura morbida coerente; piccoli prop (occhiali, spray, cacciavite) `150–500 tris`; mobili/stazioni `500–2.500 tris`; NPC `2.500–5.000 tris`.
3. **Leggibilità a `2.5 m` & Colorblind-Safety (GDD §20.11):**
   - Ogni elemento interattivo chiave deve distinguersi per **forma** oltre che per colore (es. lenti di prova `+` con bordo esagonale/spesso rosso e `-` circolare blu; testine *Steel / Carbide / Diamond* con colore + zigrinatura/punta differente).
4. **Illuminazione Calda URP (Impatto Visivo #1 a Costo Zero):**
   - *Morning:* luce direzionale morbida calda (`#FFE4B8`), ombre leggere, luce interna soffusa.
   - *Open Shop:* luce diurna nitida (`#FFF5E4`) + faretti caldi sugli scaffali espositivi e sul bancone.
   - *Grace Window (480–540 s):* luce tramonto ambrata (`#FFAE66`) per segnalare visivamente la chiusura imminente senza ansia.
   - *Night:* cielo blu notte (`#1B2436`) + lampade interne calde (`#FFCB80`) accese su ufficio e vetrina.
5. **Tracciamento Licenze Obbligatorio (`docs/THIRD_PARTY_LICENSES.md`):**
   - Ammessi esclusivamente asset con licenza **CC0 / Public Domain**, **MIT**, **SIL OFL**, **Standard Unity Asset Store Free EULA**, **Mixamo (royalty-free)** o **CC-BY 4.0** (solo con attribuzione registrata). **Vietati** asset `CC-BY-NC` (non commerciali) o con licenza ambigua.

---

## 3. Fonti Gratuite Approvate ($0)

| Ambito | Fonti Gratuite Consigliate | Licenza | Uso Principale |
| :--- | :--- | :--- | :--- |
| **3D Modulare & Prop** | **Kenney.nl** (*Furniture Kit*, *City Kit Commercial/Suburban*, *Retro Urban*), **Quaternius** (*Ultimate Modular Interior / Stylized Nature / Characters*), **KayKit** (versioni gratuite), **Poly Pizza** (filtro CC0), **Unity Asset Store** (filtro *Free* + *URP* + *Low Poly*) | CC0 / Free EULA | Guscio negozio, strada, sedie, divani, piante, tappeti, ufficio, scatole |
| **3D Hero Props Custom** | **Blender** (gratuito, open-source) | Proprietario (tuo) | 6 montature, 3 lenti, 3 accessori, Snellen (occhiale prova/tabellone), Molatrice + 3 testine, attrezzi riparazione |
| **NPC & Animazioni** | **Quaternius Universal/Stylized Characters** (CC0) o **Kenney Character Assets** + **Mixamo** (animazioni Humanoid gratuite) | CC0 / Royalty-Free | Clienti (swap colori/accessori per ottenere 4–6 varianti) + Sidewalk Promoter + clip `Idle/Walk/Sit/Talk/React` |
| **Audio SFX** | **Kenney Audio Packs** (UI/Interface/Impact/Foley), **Freesound.org** (filtro rigoroso *CC0*), **Sonniss GDC Game Audio Bundles** (gratuiti, royalty-free), **Audacity** (editing/taglia/normalizza) | CC0 / Royalty-Free | Tutti i 30+ cue di `AudioCueDatabase.asset` |
| **Musica** | **FreePD.com** (CC0), **OpenGameArt.org** (filtro CC0), **Incompetech / Kevin MacLeod** (CC-BY 4.0), **Pixabay Music** (verifica licenza commerciale) | CC0 / CC-BY | Loop *Morning* (acustica), *Open* (bossa/jazz leggero), *Night* (lo-fi) |

---

## 4. Inventario Completo Asset — Demo vs Post-Demo

### 4.1 Architettura & Ambiente (`Assets/Art/Environment/`)

| Asset | Scope | Strategia ($0) | Note Tecniche |
| :--- | :---: | :--- | :--- |
| Guscio interno `14 m × 9 m` (pavimento, pareti perimetrali, vetrina frontale in vetro, porta ingresso, porta retrobottega, soffitto con faretti) | **Demo** | **Free Pack** (Kenney/Quaternius) + **Blender** per vetrina/dimensioni esatte | Muri con collider solidi; mezza parete (`h = 1.15 m`) tra showroom e laboratorio posteriore |
| Terrazza/marciapiede `4 m` + strada `8 m` + edifici di sfondo stilizzati | **Demo** | **Free Pack** (Kenney City Kit / Quaternius) | Chiudere la visuale stradale alle estremità con alberi/palazzi così non si vede il vuoto |
| Facciata **LuxOptic Corp** — Stato 1 (*Thriving* moderno/freddo + insegna) | **Demo** | **Free Pack** + insegna/vetrina in Blender o Unity | Posizionata a `Z = -12.5 m` di fronte alla vetrina del giocatore |
| Facciata **LuxOptic Corp** — Stati 2–4 (*Struggling* neon/saldi, *Failing* assi, *Bankrupt* catene + "FOR LEASE") | **Post-Demo** | **Blender / Unity variants** | Toggle figli guidato da `RivalVitalityState` |
| Anello pattuglia `120 m` + 3 nodi fisici Night Sabotage (*Spray*, *Glue*, *LabelSwap*) | **Post-Demo** | **Free Pack + Blender** | Rimandato alla milestone 3D Night Stealth |

### 4.2 Stazioni Fisse & Prop Interattivi (`Assets/Art/Stations/` & `Assets/Prefabs/Stations/`)

| Asset | Scope | Strategia ($0) | Target Prefab / Scena |
| :--- | :---: | :--- | :--- |
| **Bancone Front Desk & Cassa (`2.5 m`)** + vassoio/bowl ordini + Registratore Cassa (cassetto, banconote, monete) + POS + **Impulse Rack** (3 slot) | **Demo** | **Ibrido:** base bancone da Free Pack; cassa/POS/Impulse Rack/bowl in **Blender** | `/DeskStation` (`DeskStation.prefab`) |
| **Postazione Snellen:** poltrona oftalmica + tabellone Snellen retroilluminato + **occhiale di prova / forottero** con ghiere rotanti + valigetta lenti (`+` rosse / `-` blu) + biglietto Rx | **Demo** | **Blender (Hero Prop)** | `/SnellenTestStation` + `PrescriptionTicket.prefab` |
| **Molatrice Lenti (Lens Cutter):** corpo macchina + LED stato + vassoio ordini + **rack magnetico 6 posti** + **3 testine** (`Steel`, `Carbide`, `Diamond`) | **Demo** | **Blender (Hero Prop)** | `/LensCutterStation` |
| **Banco Riparazioni:** banco + lampada/lente + cacciavite + pinze + caddy 6 astine + vaschetta ultrasuoni (toggle T2) | **Demo** | **Ibrido:** tavolo Free Pack + attrezzi/caddy/vaschetta in **Blender** | `/RepairWorkbenchStation` |
| **Ufficio (retro destro):** scrivania + **Laptop** (*OpticOS*) + **Letto Ufficio** (`OfficeBed`) | **Demo** | **Free Pack** (Kenney Furniture Kit / Quaternius) | `/ShopPCStation`, `/OfficeBedStation` |
| **Cartello Porta "OPEN / CLOSED"** (girevole), **Scatola Consegna** (`Cardboard Box`), **Secchio & Spugna** (`RIV-001`) | **Demo** | **Free Pack / Blender semplice** | `CCardboard Box (Closed).prefab`, `SpongeBucketStation`, `DoorSign` |
| **Modelli visivi Upgrade Stazioni** (`Auto-Phoropter`, `Digital Refractor`, `Auto-Feed Clamp`, `Smart Register`, `Order Tablet`) | **Post-Demo** (toggle base in Demo) | **Blender** (piccoli moduli agganciabili alle stazioni esistenti) | Attivati su acquisto in `ShopProgressionState` |

### 4.3 Catalogo Prodotti 3D — 12 SKU + Assemblati (`Assets/Prefabs/Inventory/CatalogItems/`)

Tutti i 12 `SGlassesItemDefinition` hanno già `previewPrefab` cablato: basta sostituire le mesh primitive nei prefab esistenti mantenendo GUID, collider, `CatalogItem` e `ItemDataProxy`.

| Gruppo | Quantità | Asset Exact IDs | Scope | Strategia ($0) | Budget Mesh |
| :--- | :---: | :--- | :---: | :--- | :--- |
| **Montature** | 6 | `frame_plastic_square`, `frame_plastic_round`, `frame_metal_square`, `frame_metal_aviator`, `frame_acetate_square`, `frame_acetate_round` | **Demo** | **Blender (Hero Batch)** — 1 base condivisa modificata in 6 silhouette | `150–400 tris` ciascuna; 3 materiali distinti (plastica opaca, metallo ottone/acciaio, acetato tartarugato) |
| **Lenti grezze** | 3 | `lens_clear`, `lens_bluecut`, `lens_photochromic` | **Demo** | **Blender** (1 sola mesh disco/menisco + 3 materiali URP) | `64–120 tris` (trasparente neutro, riflesso azzurro, tinta scura) |
| **Accessori Impulse** | 3 | `acc_microfiber`, `acc_spray`, `acc_case` | **Demo** | **Blender** (3 prop semplici: panno piegato, flacone spray, custodia rigida) | `100–300 tris` ciascuno |
| **Occhiali assemblati** | 1 prefab dinamico | `GlassesItem.prefab` | **Demo** | Riutilizza le 6 montature + 3 materiali lente | Zero nuove mesh |

### 4.4 Arredi Mobili, Espansioni & 6 Decorazioni (`Assets/Data/Economy/Furnitures/`)

| Asset | ID (`ShopUpgradeCatalog`) | Footprint (`0.5 m` cell) | Scope | Strategia ($0) |
| :--- | :--- | :---: | :---: | :--- |
| **Scaffale Espositore (6 slot)** + `ghostPrefab` | `furniture_extra_shelf` (2 starter → max 6) | `1.0 × 0.5 m` (`2 × 1` celle) | **Demo** | **Blender / Free Pack** (con `NavMeshObstacle` carving) |
| **Sedie Attesa Starter (×2)** | Base (`StoreCap = 4`) | `0.5 × 0.5 m` ciascuna | **Demo** | **Free Pack** (Kenney/Quaternius) |
| **Lounge Expansion (+2)** & **Luxury Sofa (+2)** | `upgrade_seating_lounge`, `upgrade_seating_luxury_sofa` | Anchor fissi predefiniti | **Demo** (Lounge) / **Full** (Sofa) | **Free Pack** |
| **Decorazioni cosmetiche (×6):** *Magazine Rack* (`$20`), *Potted Plant* (`$30`), *Framed Poster* (`$45`), *Showroom Rug* (`$60`), *Display Mannequin Head* (`$90`), *Neon Sign* (`$150`) | `fixture_*` | `1–2` celle | **Demo** (Plant, Poster, Rug) / **Full** (tutti e 6) | **Free Pack** (Plant/Rug/Rack/Poster) + **Blender** (Mannequin Head, Neon Sign) |

### 4.5 NPC & Animazioni (`Assets/Art/Characters/` & `Assets/Prefabs/Customers/`)

| Asset | Scope | Strategia ($0) | Note |
| :--- | :---: | :--- | :--- |
| **Clienti NPC:** 1 rig umanoide base con **4–6 varianti visive** (abiti/capelli/palette diverse) in Demo; estendibile a `12 × 3` in Full | **Demo** (4–6) / **Full** (12×3) | **Quaternius Characters (CC0)** o **Kenney** + material/accessory swap in Unity | Mantenere gerarchia compatibile con `Ccasual_Female_K.prefab` (`NavMeshAgent` radius `0.3 m`, `BillboardUIDocument`, `CustomerAnimationAdapter`) |
| **Sidewalk Promoter NPC** + cartello/volantini (`RIV-001`) | **Demo** | Variante del rig umanoide + cartello sandwich semplice | Collegato a `SidewalkPromoterController` (zero `NavMeshObstacle`) |
| **Guardia Notturna** + torcia cono `60° / 10 m` | **Post-Demo** | Variante rig umanoide + prop torcia | Per Night Stealth |
| **Clip Animazioni Humanoid (9 base):** `Idle`, `Walk` (`1.5 m/s`), `SitDown`, `SeatedIdle`, `StandUp`, `Talk/Interact`, `ReactHappy`, `ReactAngry`, `PromoterWave` | **Demo** | **Mixamo** (gratuito, export FBX *Without Skin* → Avatar Humanoid) | Zero animazioni fatte a mano |

### 4.6 Audio — SFX (`AudioCueDatabase.asset`) & Musica (GDD §§15, 20.15)

**Vincolo tecnico critico:** non riordinare mai gli indici enum `0..37` di `SoundCueId` (`IAudioPort.cs`); assegnare solo i nuovi `.wav`/`.ogg` nelle entry corrispondenti di `Assets/Audio/AudioCueDatabase.asset` via Unity Inspector / `unity-cli`.

- **Lotto 1 — SFX Core Demo (Priorità Alta — 24 cue):**
  - *Snellen (`SFX_Stations/Snellen`):* `OccluderSlide (22)`, `TrialLensInsert (0)`, `AxisDialDetent (1)`, `FocusPerfectTone (2)`, `ExamCompletedChime (17)`.
  - *Lens Cutter (`SFX_Stations/Cutter`):* `CutterHeadSnap (3)`, `CutterHumOptimal (4, loop)`, `CutterScreechWorn (5, loop)`, `CutterShatter (6)`.
  - *Repair Bench (`SFX_Stations/Repair`):* `RepairScrewDriver (23)`, `RepairBendCreak (24)`, `RepairPartSnap (25)`, `RepairSlip (26)`, `RepairComplete (27)`.
  - *Cassa & Negozio (`SFX_Stations/CashRegister`, `SFX_Ambience`, `SFX_UI`, `Footsteps`):* `DoorBellChime (7)`, `ImpulsePick (28)`, `CashDrop (29)`, `CashDrawerKaChing (8)`, `CoinPick (9)`, `BillPick (10)`, `POSBeep (11)`, `ReceiptPrint (12)`, `SignFlip (31)`, `ClosingBell (21)`, `GraffitiScrub (32)`, `LevelUp (36)`, `CustomerWalkout (37)`, `Footstep (19, già popolato ×9)`.
- **Lotto 2 — SFX Sabotage / Post-Demo (8 cue):** `SabotageSuccess (13)`, `PatrolWhistle (14)`, `GraffitiSpray (15)`, `BouncerLeave (16)`, `SecurityWhistle (30)`, `SabotageSpray (33)`, `SabotageGlue (34)`, `SabotageLabelSwap (35)`.
- **Musica (GDD §20.15):**
  - **Demo (3 tracce loop CC0/Royalty-Free):** *Morning* (chitarra acustica calma ~90 BPM), *Open Shop* (bossa/jazz caldo ~110 BPM), *Night* (lo-fi morbido ~70 BPM) + breve stinger `LevelUp`.
  - **Post-Demo:** 3 stem di intensità su *Open Shop*, layer tick-clock per *Grace Window*, pizzicato stealth per *Night Sabotage* e mormorii *Barks* (§20.14).

### 4.7 VFX & Shader URP (`Assets/Art/VFX/` & `Assets/Art/Shaders/`)

| Asset | Scope | Strategia ($0) |
| :--- | :---: | :--- |
| **Ghost Placement Shader** (Fresnel traslucido: verde `#6FD19E` valido / rosso `#F07567` bloccato) | **Demo** | Unity URP Shader Graph (~15 nodi) |
| **Snellen Chart Blur / DoF** | **Demo** | Taratura materiale/volume esistente su `SnellenChartBlur.cs` |
| **Graffiti Decals (4 varianti) + Bolle Spugna** (`RIV-001`) | **Demo** | 4 PNG trasparenti (GIMP/Krita) + URP Decal / Particle System |
| **VFX Stazioni base:** scintille/polvere molatrice, frantumazione lente (`Shatter`), stelline *Perfect Fit / Level Up* | **Demo** | Unity Particle System (builtin soft-circle/quad low-poly) |

---

## 5. Planimetria Esatta & Coordinate Unity (`14 m × 9 m` — GDD §20.8)

Sistema di riferimento pulito e allineato alla griglia **`0.5 m`**:

- **Origine `(0, 0, 0)`:** centro della soglia della **porta d'ingresso** (livello pavimento `Y = 0`).
- **Interno Negozio:** `X ∈ [-7.0, +7.0]` (`14 m`), `Z ∈ [0.0, +9.0]` (`9 m`), altezza `Y = 3.4 m`.
- **Terrazza / Marciapiede:** `X ∈ [-8.0, +8.0]`, `Z ∈ [-4.0, 0.0]` (`4 m` di profondità).
- **Strada:** `Z ∈ [-12.0, -4.0]` (`8 m` di larghezza).
- **Facciata *LuxOptic Corp*:** `Z = -12.5 m`, centrata su `X = 0` di fronte al negozio.

    Z = +9.0  +------------------------[Porta Retrobottega (0, 9.0)]------------------------+
              |  EXAM ROOM (Snellen)   |   LABORATORIO (Cutter + Repair)   |    UFFICIO     |
              |  [Exam Chair (-5,7.2)] | [Lens Cutter (-1.5,7.5)]          | [Desk+Laptop   |
              |  [Snellen Chart (-5,8.8)] [Repair Bench (+1.5,7.5)]        |  (+5.2, 7.8)]  |
    Z = +5.5  |                        | - - - Mezza Parete (h=1.15m) - - -| [Bed (+5.8,6.2)]
              |                                                                             |
              |  [Zona Attesa / Lounge]             [AREA PIAZZAMENTO LIBERA]               |
              |  Starter 1 (-5.5, 4.0)              (fino a 4 scaffali extra +              |
              |  Starter 2 (-5.5, 2.5)               decorazioni; corridoi >= 1.0 m)        |
              |  Lounge +2 (-4.0, 4.0/2.5)                                                  |
              |  Sofa   +2 (-5.5, 1.0)         [Scaffale 1 (-1.5, 3.0)]  [Scaffale 2 (0.5, 3.0)]
              |                                                                             |
              |                                         +------------------------------+    |
              |                                         | BANCONE FRONT DESK & CASSA   |    |
              |                                         | centro (+3.5, 2.2), largh 2.5m|   |
              |                                         | [Bowl][Register][POS][Impulse]|   |
    Z =  0.0  +------------------------[   PORTA INGRESSO (0, 0)   ]------------------------+
              |  [Drop Zone Consegne]      [Secchio/Spugna]        [Coda Esterna (+3.0,-1.5)]
              |     (-3.5, -1.8)            (-1.5, -0.6)           [Promoter (+4.5, -2.5)]
    Z = -4.0  ============================== MARCIAPIEDE (4 m) ==============================
                                              STRADA (8 m)
    Z = -12.0 ===============================================================================
                                       [ LUXOPTIC CORP (0, -12.5) ]

### Tabella Anchor & Oggetti Iniziali (Allineati a `0.5 m` e Corridoi `≥ 1.0 m`)

| Oggetto / Zona | Tipo | Posizione Suggerita `(X, Z)` | Rotazione Y | Note Critiche (`IMP-014` / NavMesh) |
| :--- | :--- | :---: | :---: | :--- |
| **Porta Ingresso + Cartello OPEN/CLOSED** | Fisso | `(0.0, 0.0)` | `0°` | Luce apertura `1.6 m`; `shopEntrance` a `(0.0, 0.5)` |
| **Bancone Front Desk & Cassa (`2.5 × 0.8 m`)** | Fisso | `(+3.5, +2.2)` | `180°` | Punto cliente a `(+3.5, +1.2)`; spazio giocatore dietro al bancone `Z ∈ [2.7, 4.0]` |
| **Sedute Attesa Starter (×2)** | Fisso (anchor) | `(-5.5, +4.0)` e `(-5.5, +2.5)` | `90°` | Raggiungibili con corridoio `> 2.0 m` |
| **Anchor Lounge (+2) & Luxury Sofa (+2)** | Espansione | `(-4.0, +4.0 / +2.5)` e `(-5.5, +1.0)` | `90°` | Disattivi a Day 1, attivati all'acquisto |
| **Scaffali Starter (×2, `1.0 × 0.5 m`)** | Mobile (Grid) | `(-1.5, +3.0)` e `(+0.5, +3.0)` | `0°` | `NavMeshObstacle` carving attivo; corridoio centrale `1.0 m` tra i due e `≥ 1.5 m` attorno |
| **Exam Chair + Tabellone Snellen** | Fisso | Chair `(-5.0, +7.2)` / Chart `(-5.0, +8.8)` | `0°` | Accesso libero da corridoio sinistro (`X = -3.0`) |
| **Lens Cutter** | Fisso | `(-1.5, +7.5)` | `180°` | Area operatore a `(-1.5, +6.3)` dietro la mezza parete |
| **Repair Bench** | Fisso | `(+1.5, +7.5)` | `180°` | Area operatore a `(+1.5, +6.3)` affiancata al Cutter |
| **Ufficio — Laptop & Letto** | Fisso | Laptop `(+5.2, +7.8)` / Bed `(+5.8, +6.2)` | `270°` | Zona dedicata retro-destra |
| **Delivery Drop Zone** | Esterno | `(-3.5, -1.8)` | `0°` | Terrazza a sinistra della porta (lontana dalla coda clienti) |
| **Sponge & Bucket (`RIV-001`)** | Esterno | `(-1.5, -0.6)` | `0°` | Accanto alla vetrina sinistra (raggiungibile subito all'uscita) |
| **Exterior Queue Point & Promoter** | Esterno | Queue `(+3.0, -1.5)` / Promoter `(+4.5, -2.5)` | `180°` | A destra della porta; `CustomerSpawn` a bordo strada `(-9.0, -3.2)` e `(+9.0, -3.2)` |

---

## 6. Guardrail Tecnici di Integrazione (Zero Regressioni)

1. **Preservare la gerarchia logica dei Prefab:** per stazioni, prodotti e NPC, sostituire **solo il nodo figlio visuale (`Visual` / `Mesh`)**, mantenendo intatti root, script, `Collider`, `NavMeshAgent`/`NavMeshObstacle`, punti `sitPoint`/`displayAnchor` e GUID `.meta`.
2. **Validazione NavMesh & Coordinate PlayMode Tests (`PlacementNavMeshValidationTests.cs`):** dopo aver spostato gli anchor sul layout `14 × 9 m` e rifatto il bake del `NavMeshSurface` (`Agent Radius = 0.3 m`), aggiornare o derivare dagli anchor di scena eventuali coordinate fisse nei test di piazzamento (es. cella aperta e barriera corridoio in `PlacementNavMeshValidationTests.cs`) e verificare `PlacementNavMeshValidationTests` (`4/4`) e `CustomerRosterAndCapacityPlayModeTests` (`6/6`) al 100%.
3. **Nessuna modifica YAML grezza:** ogni aggiornamento a `OpticalShop.unity`, `AudioCueDatabase.asset` e prefab passa solo da Unity Editor / `unity-cli`.
4. **Gate di verifica per ogni milestone `ART-*`:** `0` errori/warning, `0` missing script, **`≥ 203/203` EditMode**, **`61/61` PlayMode**, più check visivo in Game View (`1920×1080` e `1280×720`) su tutte e 4 le fasi di luce.

---

## 7. Roadmap Incrementale per la Demo (`ART-001` → `ART-006`)

| ID | Milestone | Contenuto Principale | Risultato Visibile |
| :---: | :--- | :--- | :--- |
| **`ART-001`** | **Layout `14×9 m` + Guscio & Lighting URP** | Struttura `14×9 m` + terrazza `4 m` + strada `8 m` + facciata base *LuxOptic*, posizionamento anchor esatti §5, bake NavMesh, palette materiali condivisa e 4 preset luce (*Morning/Open/Grace/Night*) | Il negozio ha dimensioni reali, corridoi corretti e atmosfera *warm cozy* |
| **`ART-002`** | **12 SKU 3D + Arredi Base** | 6 montature, 3 lenti, 3 accessori in Blender, `GlassesItem`, scaffali starter + shader Ghost verde/rosso + sedute starter + 3 decorazioni | Scaffali, scatole e bancone mostrano veri occhiali e arredi |
| **`ART-003`** | **Hero Stations 3D** | Sostituzione visuale delle 4 stazioni (Bancone/Cassa/Impulse, Snellen + occhiale di prova, Molatrice + 3 testine, Banco Riparazioni) + Ufficio Laptop/Bed + Cartello porta | Tutti i minigiochi hanno prop tattili leggibili a `2.5 m` |
| **`ART-004`** | **NPC & Animazioni Humanoid** | 4–6 varianti clienti (Quaternius/Kenney CC0 + swap colori) + Sidewalk Promoter + clip Mixamo (`Idle/Walk/Sit/Talk/Happy/Angry/Wave`) | Il negozio prende vita con clienti vari e animati |
| **`ART-005`** | **Audio Demo (SFX + Musica)** | Popolamento ~24 SFX core CC0/Royalty-Free in `AudioCueDatabase.asset` + 3 loop musicali (*Morning/Open/Night*) + bilanciamento mixer | Feedback tattile completo su stazioni, cassa, porta e ciclo giorno |
| **`ART-006`** | **VFX Polish & Demo Playtest** | Graffiti decal + bolle spugna, scintille/shatter molatrice, stelline *Perfect Fit / Level Up*, taratura DoF Snellen + playtest completo Giorni 1–5 | **Demo giocabile pronta** per feedback e bilanciamento `WF-008` |
