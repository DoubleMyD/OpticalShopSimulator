# UI/UX Design & Art Direction Specification — Optical Shop Simulator

**Version:** 1.0 (Approved Design Spec)  
**Target Engine:** Unity `6000.4` UI Toolkit (Declarative UXML + USS, Advanced Text Generator `Dynamic`)  
**Baseline Codebase:** `main` @ `v0.4-morning-rival-attacks-complete` (`181/181` EditMode, `61/61` PlayMode)  
**Authoritative Anchors:** Master GDD v5.1/v5.2 (§§1, 2, 5, 6, 7.1–7.4, 8–10, 14, 15, 17 D22, 20.10–20.14), `DECISIONS.md`, `STATUS.md`, `TEST_MATRIX.md`

---

## 1. Obiettivo, Principi Guida & Filtro Personas

Questo documento è la **Single Source of Truth UI/UX** per trasformare l'interfaccia prototipale attuale (dark-slate generico, stili inline in `GameHUD.uxml` e `LaptopHub.uxml`, font `Kenney_Future_SDF`) in un'interfaccia coerente da **cozy optical boutique**, preservando integralmente l'architettura Clean MVP (`noEngineReferences: true` su Domain/Application/Tests) e la suite di test verdi.

### Principi Guida (Master GDD §1 & D22)

- **Fantasy:** *Entrepreneurial Craftsman* — boutique ottica indipendente 3D in prima persona (crafting tattile + gestione commerciale calda).
- **Art Direction (D22):** *Stylized low-poly 3D, warm and cozy tone* — silhouette chunky e leggibili, illuminazione calda, palette misurata che evolve da piccola bottega a flagship boutique; **cue cromatici sempre affiancati da forma/icona**.
- **Pilastri UX:** *Tactile Physics & Immediate Clarity*, *Zero Mental Math Burden*, *Forgiving Execution, Legible Time Pressure*.

### Filtro Decisionale Personas

| Persona | Ruolo | Bisogno UI Primario |
| :--- | :--- | :--- |
| **Giulia** (*After-Work Decompressor*) | Core-fit | Calma visiva, centro 3D libero, feedback tattile caldo, pressione temporale leggibile ma mai ansiogena. |
| **Davide** (*Systems & Business Optimizer*) | Core-fit | Densità informativa ordinata, cifre tabellari allineate, zero ambiguità su margini, stock e blocchi. |
| **Chiara** (*Curious Creative Explorer*) | Adjacent-fit | Identità visiva distintiva da boutique eyewear e strumenti ottici intuitivi, mai l'effetto "foglio Excel scuro". |
| **Luca** (*Competitive/Action*) | **Anti-Persona** | *Boundary test:* vietati combo counter, timer lampeggianti a schermo intero, neon esport o barre ansiose. |

---

## 2. Benchmark Steam, Visual Thesis & Spettro Diegetico

### 2.1 Benchmark Steam (Pattern di Riferimento)

- **Supermarket Simulator:** *Prendere* separazione tra HUD leggero in Open Phase, gestione ordinata al PC e prompt scatole/resto chiari. *Evitare* estetica grigio-blu sterile da grande distribuzione.
- **Two Point Hospital:** *Prendere* report finanziari e tab leggibili senza effetto Excel, forte pairing colore+icona. *Evitare* finestre multiple impilate e rumore di notifiche.
- **PowerWash Simulator:** *Prendere* disciplina dello spazio 3D (centro viewport libero) e micro-feedback appaganti. *Evitare* neutralità tecnica/industriale priva di calore boutique.
- **Potion Craft:** *Prendere* forte identità da bottega specialistica e strumenti con carattere proprio. *Evitare* skeuomorfismo illustrato pesante che degrada a 150% e complica la localizzazione IT.
- **Unpacking:** *Prendere* silenzio visivo, palette calda misurata e accessibilità integrata. *Evitare* minimalismo estremo nei pannelli gestionali ad alta densità dati.

### 2.2 Visual Thesis: *"Warm Artisanal Eyewear Atelier"*

L'interfaccia adotta una **dualità materica coordinata** che condivide la stessa temperatura calda (legno noce, carta avorio, ottone satinato):

1. **Registro "Carta & Atelier" (Chiaro Caldo — Avorio `#F6F1E7` + Inchiostro Espresso `#231D18`):** riservato a documenti e gestionali di lettura/analisi (`LaptopHub` / *OpticOS*, `EndOfDaySummary`, `BuyoutEnding`, `DeskRequestDisplay`). Elimina l'estetica prototipale scura e massimizza la leggibilità analitica.
2. **Registro "Noce, Lavagna Calda & Ottone" (Scuro Caldo — `#26201B` / `rgba(30,25,21,0.90)` + Avorio `#F7F2E8` + Ottone `#E5B85C`):** riservato a superfici sovrapposte al mondo 3D caldo e luminoso (`GameHUD`, `Day1Checklist`, `OnboardingTips`, `DeliveryBoxHud`, 5 Stazioni L2, `TitleScreen`, `PauseMenu`, `SettingsPanel`).

### 2.3 Spettro Diegetico (Mappatura Completa delle 18 Superfici UXML)

| Livello | Ruolo & Registro | Regola Viewport 3D | Superfici UXML Assegnate (18/18) |
| :--- | :--- | :--- | :--- |
| **L0 — World-Space Situato** | Ancorato a clienti/bancone, non-interattivo (`picking-mode="Ignore"`). Pill scura calda (clienti) / Carta Avorio (bancone). | Integrato nel 3D con regole distanza, fade e anti-overlap (§6.4). | `CustomerBillboardRoot`, `Customer_patience_bar_billboard`, `Customer_request_billboard`, `DeskRequestDisplay` *(4)* |
| **L1 — HUD Ambientale Minimal** | Periferico non-modale durante esplorazione 1P. Registro Scuro Caldo. | **≥ 80% centro schermo libero**; 6 zone perimetrali anti-collisione. | `GameHUD`, `Day1Checklist`, `OnboardingTips`, `DeliveryBoxHud` *(4)* |
| **L2 — Strumento di Stazione** | Semi-diegetico ancorato al banco/strumento durante crafting o dialogo. Registro Scuro Caldo + accenti ottici/LED. | **Viewport Safe-Zone 3D garantita** (45–70% superiore/centro libero). | `SnellenTestUXML`, `LensCutterOverlay`, `RepairWorkbenchOverlay`, `CashRegisterOverlay`, `CustomerDialogue` *(5)* |
| **L3 — Boutique OS, Documenti & Sistema** | Modali focalizzati su `--scrim-modal` caldo (no blur). **Carta & Atelier** per OS/Report/Atto; **Scuro Caldo** per Sistema. | Scrim al 74% caldo; 3D intravedibile come contesto su Pause/Title. | `LaptopHub`, `EndOfDaySummary`, `BuyoutEnding`, `TitleScreen`, `PauseMenu` (+ Help), `SettingsPanel` *(6 — nota: i 3 billboard condividono il root World-Space, coprendo integralmente tutte le 18 UXML)* |

---

## 3. Design System & Token USS (`_variables.uss`)

Tutti i valori cromatici, tipografici e geometrici risiedono come custom properties in `_variables.uss`. **Vietati** colori hardcoded o stili inline `style="..."` in UXML e C#.

### 3.1 Palette Semantica — Registro "Carta & Atelier" (Light)

| Token USS | Valore | Ruolo | Contrasto WCAG |
| :--- | :--- | :--- | :--- |
| `--surface-paper-base` | `#F6F1E7` | Sfondo finestra / foglio principale | Base chiara |
| `--surface-paper-elevated` | `#FFFDF9` | Card rialzate, celle input, riquadri riepilogo | Base elevata |
| `--surface-paper-muted` | `#EAE1D0` | Header tabelle, righe alternate, tab inattivi | Base secondaria |
| `--border-paper-subtle` | `#D5C8B3` | Divisori interni (`1px`) | Hairline morbido |
| `--border-paper-strong` | `#9E8C76` | Bordi input, cornici card | ≥ 3.0:1 |
| `--ink-primary` | `#231D18` | Titoli, valori primari, corpo testo | 14.7:1 (AAA) |
| `--ink-secondary` | `#594E43` | Etichette secondarie, sottotitoli | 7.1:1 (AAA) |
| `--ink-muted` | `#6E6154` | Hint, metadati, note | 5.2:1 (AA) |
| `--accent-brass-on-light` | `#8A5A12` | Tab attivo, badge livello, cornice flagship | 5.2:1 (AA) |
| `--state-positive-on-light` | `#1E6B47` | Profitti, conferme, *Perfect Fit* | 5.7:1 (AA) |
| `--state-warning-on-light` | `#945208` | *Limited Mode*, debito attivo, scorte basse | 5.6:1 (AA) |
| `--state-danger-on-light` | `#A83226` | Perdite, errori, sabotaggio, distruttive | 5.9:1 (AA) |
| `--state-info-on-light` | `#1E5B88` | Info tecniche, auto-refill, lente `(-)` | 6.4:1 (AA) |

### 3.2 Palette Semantica — Registro "Noce, Lavagna Calda & Ottone" (Dark)

| Token USS | Valore | Ruolo | Contrasto WCAG |
| :--- | :--- | :--- | :--- |
| `--surface-hud-base` | `rgba(30, 25, 21, 0.90)` | Contenitori HUD sul 3D caldo | Base HUD |
| `--surface-panel-dark` | `#26201B` | Modali sistema (`Title`/`Pause`/`Settings`) e dock L2 | Base scura |
| `--surface-panel-elevated` | `#332B24` | Card interne, slot opzioni, keycap | Superficie elevata |
| `--surface-led-display` | `#15241C` | Display LED verde `CashRegisterOverlay` | Base LED |
| `--scrim-modal` | `rgba(22, 18, 14, 0.74)` | Scrim dietro modali L3 (senza blur) | Isolamento |
| `--border-dark-subtle` | `rgba(213, 198, 175, 0.22)` | Divisori interni (`1px`) | Hairline |
| `--border-brass` | `#C99A49` | Bordi boutique, focus ring, highlight attivo | ≥ 5.5:1 |
| `--text-on-dark-primary` | `#F7F2E8` | Testo primario HUD, titoli, valori | 14.4:1 (AAA) |
| `--text-on-dark-secondary` | `#CFC3B2` | Etichette secondarie, corpi descrittivi | 9.3:1 (AAA) |
| `--text-on-dark-muted` | `#A89B8B` | Hint tasti, righe completate | 5.9:1 (AA) |
| `--accent-brass-on-dark` | `#E5B85C` | Orologio/fase attiva, Rep/XP, Buyout gold | 8.7:1 (AAA) |
| `--state-positive-on-dark` | `#6FD19E` | Saldo cassa positivo, zone target verdi | 8.6:1 (AAA) |
| `--state-led-text` | `#8CE5A8` | Cifre display LED cassa (fosforo morbido) | 9.7:1 (AAA) |
| `--state-warning-on-dark` | `#F0A84B` | *Grace Period*, usura gialla, avvisi operativi | 7.8:1 (AAA) |
| `--state-danger-on-dark` | `#F07567` | Allerta critica (Graffiti/Promoter), stress critico | 5.7:1 (AA) |
| `--state-info-on-dark` | `#74B9EB` | Lente `(-)` Concava, onboarding tips | 7.6:1 (AAA) |

### 3.3 Token Controlli CTA Unificati

- **Primary:** `#267350` sfondo / `#FFFDF9` testo (5.6:1) — conferme, `Stampa Ricevuta`, `Resume`, `Applica`.
- **Brass CTA:** `#C9912E` sfondo / `#1E1915` testo (6.2:1) — `Continue`, `Buyout Deed`, upgrade principali.
- **Secondary:** `#54493F` su dark (`#F7F2E8` testo) / `#DDD2C0` su light (`#231D18` testo).
- **Danger:** `#A83226` sfondo / `#FFFDF9` testo (6.5:1) — `Quit`, `Overwrite`, `Cancel Repair`.
- **Optical Lenses (`SnellenTest`):** `#9E3328` (`+` Red Convex) e `#1E5B88` (`-` Blue Concave), testo `#FFFDF9`, sempre accoppiati a simboli `+` / `-`.

### 3.4 Spaziatura, Raggi, Bordi & Guardrail USS Unity 6

- **Spacing (griglia 4px):** `--space-1: 4px`, `--space-2: 8px`, `--space-3: 12px`, `--space-4: 16px`, `--space-5: 20px`, `--space-6: 24px`, `--space-8: 32px`.
- **Raggi coerenti:** `--radius-xs: 4px` (keycap/badge), `--radius-sm: 6px` (bottoni/input), `--radius-md: 10px` (card/HUD/toast), `--radius-lg: 14px` (modali/*OpticOS*), `--radius-pill: 999px` (barre/toggle).
- **Bordi:** `--border-thin: 1px`, `--border-medium: 2px` (focus/target), `--border-accent: 4px` (banda laterale sx per alert/checklist/tip).
- **Solo USS Nativo (Vietato vs Alternativa):**
  - Vietato `backdrop-filter: blur` → usare `--scrim-modal` opaco caldo + bordo `1–2px`.
  - Vietato `display: grid` → usare `flex-direction`, `flex-wrap: wrap` e colonne percentuali/fisse.
  - Vietati `::before`/`::after`, ombre complesse, stili inline UXML e `new VisualElement` in C# → usare nodi UXML dichiarativi con `VectorImage` SVG e contrasto di superficie.

---

## 4. Tipografia OFL, Font Scaling & Accessibilità

### 4.1 Triade Tipografica (SIL OFL — Commercial-Safe, EN/IT Completo)

Tutti i `FontAsset` Unity 6 ATG devono essere configurati in modalità **`Dynamic`** (mai `Static`) con copertura completa di accenti italiani (`àèéìòù`, `ÀÈÉÌÒÙ`), trattini (`–`, `—`), valute (`$`, `€`, `¢`) e simboli (`°`, `±`, `×`, `✓`, `✕`).

| Token | Famiglia OFL | Asset ATG (`Dynamic`) | Uso |
| :--- | :--- | :--- | :--- |
| `--font-display` | **Lora** (*Bold*) | `Lora_Bold_ATG` | Titolo gioco, intestazioni pannelli, *OpticOS*, *Buyout Deed* |
| `--font-ui` | **Atkinson Hyperlegible Next** (*Regular / Bold*) | `Atkinson_Regular_ATG`, `Atkinson_Bold_ATG` | Tutto il testo UI, etichette, bottoni, dialoghi, checklist, tips |
| `--font-numeric` | **IBM Plex Mono** (*SemiBold*) | `IBMPlexMono_SemiBold_ATG` | **Cifre tabellari native** per clock, cassa, LED, prezzi, report, Rx (`-1.50 D / 120°`) |

### 4.2 Scala Tipografica & Classi Root Font Scaling (`100% → 150%`)

Applicata via classi root su `rootVisualElement` (`.font-scale--100`, `.font-scale--115`, `.font-scale--125`, `.font-scale--150`), con **cap elastico** su `--fs-display` e `--fs-h1` per evitare overflow in italiano a `1280×720`:

| Token | `100%` | `115%` | `125%` | `150%` | Uso |
| :--- | :---: | :---: | :---: | :---: | :--- |
| `--fs-display` | `28px` | `31px` | `33px` | `36px` *(capped)* | Titolo gioco, Buyout, modali hero |
| `--fs-h1` | `22px` | `25px` | `27px` | `30px` *(capped)* | Header pannelli principali |
| `--fs-h2` | `17px` | `19px` | `21px` | `24px` | Titoli sezioni, nomi stazioni, totali |
| `--fs-body` | `14px` | `16px` | `18px` | `21px` | Corpo testo, bottoni, tabelle, dialoghi |
| `--fs-ui-sm` | `13px` | `15px` | `16px` | `19px` | Checklist, tips, badge, valori secondari |
| `--fs-caption` | `12px` | `14px` | `15px` | `18px` | Hint tasti, metadati *(mai < 12px a 100%)* |

### 4.3 Accessibilità Colorblind (3 Profili) & Regola "Mai Solo Colore"

Rimappatura dei soli token semantici tramite classi root `.theme--cb-default`, `.theme--cb-deuteranopia`, `.theme--cb-protanopia`, `.theme--cb-tritanopia`:

| Stato / Coppia | Default | Deuteranopia / Protanopia | Tritanopia | Pairing Forma/Icona Obbligatorio |
| :--- | :--- | :--- | :--- | :--- |
| **Positivo / Target** | `#1E6B47` / `#6FD19E` | `#1B6CA8` / `#64B5F6` (Blu) | `#0E7C7B` / `#4DD0E1` (Teal) | Icona `✓` + doppie tacche target |
| **Warning / Usura** | `#945208` / `#F0A84B` | `#B57C00` / `#FFD166` (Ocra) | `#A63A6D` / `#F48FB1` (Rosa) | Icona triangolo `!` + tacca singola |
| **Danger / Errore** | `#A83226` / `#F07567` | `#C44900` / `#FF8A50` (Arancio) | `#B01E28` / `#FF6B6B` (Rubino) | Icona ottagono `✕` + bordo `2px` |
| **Lenti `+` / `-`** | `#9E3328` vs `#1E5B88` | `#C45A11` vs `#1B5E9E` | `#B8323B` vs `#0E7C7B` | Simboli `+` e `-` sempre espliciti |
| **Pazienza (3 fasce)** | Salvia → Ambra → Mattone | Blu → Ocra → Arancio | Teal → Rosa → Rubino | Icona espressione + tacche `33%`/`66%` |

---

## 5. Stati Interattivi, Blocchi Semantici, Motion & Classi MVP

### 5.1 Matrice Stati & Classi Utilità

- **Stati interattivi:** `:hover` (+8% luminanza su dark / -5% su light, zero layout shift), `:active` (`scale: 0.98 0.98`), `:focus` (`2px` `--border-brass`, pronto per Tastiera & Gamepad), `:disabled` / `.is-disabled` (`opacity: 0.48`), `.is-error` (`2px` danger + icona `!`/`✕`), `.is-success` (`2px` positive + icona `✓`). Target minimo cliccabile: `40px` (`44px` per CTA primarie).
- **3 Classi Semantiche di Blocco (mai solo `:disabled`):**
  - `.is-locked-limited` (*Open Phase Limited Mode*): tinta ambra morbida + `ic_lock_clock` + etichetta *"Morning / Night"*.
  - `.is-locked-funds` (*Fondi insufficienti*): tinta mattone tenue + `ic_lock_coin` + costo in danger (e rinvio chiaro a *Emergency Credit 1.2×* dove applicabile).
  - `.is-locked-progression` (*Rep Lv. insufficiente*): tinta neutra spenta + `ic_lock_star` + badge `Rep Lv. X`.
- **Classi Utilità Standard MVP:** `.is-hidden` (`display: none;`), `.is-active`, `.is-selected`, `.is-current`, `.is-done`.

### 5.2 Timing Motion & Reduced Motion

- Micro-interazioni (`hover`/`press`/`focus`): `100ms ease-out`.
- Pannelli / Tab / Toast (`opacity` + `translate` max `8px`): `160ms ease-out-cubic` in, `120ms ease-in` out.
- Barre progresso / XP / LED: `200ms ease-out`.
- **`.a11y--reduced-motion`:** `transition-duration: 0s;` globale, azzera `translate`/`scale` di ingresso, sostituisce pulse con bordo statico ad alto contrasto + badge icona fisso.

---

## 6. Architettura Spaziale, HUD Anti-Collisione, Notifiche, Scaling & World-Space

### 6.1 Griglia HUD a 6 Zone (Soluzione Worst-Case Anti-Collisione)

Eliminato `position: absolute` da `repZone`; tutte le 6 zone convivono in `.hud-safe-frame` (`max-width: 1920px; width: 100%; align-self: center;`):

1. **Top-Left (`GameHUD`, `Sort 10`):** colonna flex unica `Clock/Phase` + `repZone` (`min-width: 260px`, `max-width: 340px` / `410px` a 150%, gap `8px`).
2. **Top-Center (`GameHUD`, `Sort 10`):** Alert Stack verticale centrato (`max-width: 540px`) per `grace-warning-banner`, `early-close-banner`, `graffiti-alert`, `bouncer-alert`. Mai sovrapposto a Top-Left/Top-Right o al mirino.
3. **Top-Right (`GameHUD`, `Sort 10`):** `moneyZone` (1 riga tabellare + riga opzionale debito).
4. **Mid-Right (`OnboardingTips`, `Sort 12`, `picking-mode="Ignore"`):** `right: 20px; top: var(--hud-tips-top)` (`92/100/108/122px` per font scale → sempre ≥ `14px` sotto `moneyZone`).
5. **Bottom-Left (`Day1Checklist`, `Sort 11`, `picking-mode="Ignore"`):** spostato da `top: 238px` a **`left: 20px; bottom: 24px;`** (`width: 340px`, `max-width: 400px` a 150%) → zero collisioni matematiche con `repZone`.
6. **Bottom-Center (`DeliveryBoxHud`) & Bottom-Right (`toast-stack`, `Sort 10`):** `DeliveryBoxHud` a `bottom: 24px` (`max-width: 440px`); nuovo `toast-stack` dichiarativo in Bottom-Right (max 2 toast Tier 1 simultanei, auto-dismiss `3.0s`, sostituisce il `Debug.Log` di `ShowToastNotification`).

*Silenzio HUD:* durante stazioni L2 (`Sort 20`) e modali L3, nascondere `Day1Checklist`, `OnboardingTips`, `DeliveryBoxHud` e `cursorZone`.

### 6.2 Sistema Notifiche a 3 Tier & Equivalenti Visivi SFX (GDD §15 / §20.11)

- **Tier 1 (Ambientale — Bottom-Right Toast):** conferme non bloccanti (scatola posata, rifornimento, prezzo salvato, autosave, campanello ingresso cliente). Max 2, `3.0s`.
- **Tier 2 (Operativo — Mid-Right / Top-Center / Bottom-Center):** 11 Onboarding Tips (con badge coda `1/2` e barra countdown `2px`), Early Close `[T]`, DeliveryBox, usura testina gialla `< 35%`.
- **Tier 3 (Critico — Top-Center Stack):** *Grace Period*, *Graffiti* (`[E] Pulisci`), *Sidewalk Promoter* (`Laptop → Intel`), stress lente critico. Max 2 espansi + badge `+1`. Vietati lampeggiamenti aggressivi.
- **Equivalenti Visivi a Volume 0:** campanello porta → Tier 1 Toast con `ic_bell`; walkout → stato critico billboard + Toast uscita/Rep; stress/rottura lente → barra 3 fasce + `!` + testo azione; strike riparazione → flash bordo `200ms` (statico in Reduced Motion) + contatore `1/2`; POS/Cassa → LED *"APPROVATO ✓"* / *"RESTO ESATTO ✓"*; bark cliente → toggle *Subtitles* in `SettingsPanel`.

### 6.3 `PanelSettings`, Aspect Ratio & Budget IT (+20–30%) + 150%

- **`PanelSettings` (Screen-Space):** `Scale With Screen Size`, Reference `1920 × 1080`, **`Screen Match Mode = Expand`**.
  - `1920×1080` (16:9): `1920×1080` logico (`1.0×`).
  - `1280×720` (16:9 min-spec): `1920×1080` logico (`0.667×`, minimo `12px` caption protetto da *Atkinson*).
  - `1280×800` (16:10 Steam Deck): `1920×1200` logico (+120u verticali, zero clipping).
  - `2560×1080` / `3440×1440` (21:9 Ultrawide): HUD centrato in `.hud-safe-frame` (`max-width: 1920px`), `.modal-scrim` full-bleed `100%`.
- **Regole Anti-Overflow:** zero larghezze fisse su bottoni testuali; modali L3 con `max-height: 92%; max-width: 94%;` + header/footer fissi + `ScrollView` interno; righe dati con label sinistra `flex-grow: 1; white-space: normal;` e valore destro `flex-shrink: 0; white-space: nowrap;` in `--font-numeric`.

### 6.4 Regole World-Space UI (`WorldSpacePanelSettings.asset`)

- **`CustomerBillboard` (L0 Scuro Caldo):** rimossa la percentuale numerica nuda. Pill compatta (`160px` / `210px` espansa) con `[Icona Servizio]` + `[Barra Pazienza 10px con tacche 33%/66%]` + `[Icona Espressione]`.
  - Distanza: `0.9–5.5 m` opacità `1.0` (`RequestInfo` solo entro `3.8 m` o al bancone); `5.5–9.0 m` fade `1.0 → 0.30` in compact pill; `> 9.0 m` o `< 0.9 m` o durante `CustomerDialogue` attivo → `opacity: 0`.
  - Anti-microscopico: clamp scala `0.85×` (`1.5 m`) → `1.20×` (`5.5 m`) per garantire ≥ `68px` fisici a `1080p`.
  - Anti-overlap in coda (6–8 clienti): stagger verticale alternato (`+0.00 m` / `+0.18 m` su `head + 0.34 m`); cliente in testa a `1.0` + `RequestInfo`, coda in compact pill `0.85` (risale a `1.0` se pazienza `< 33%`).
- **`DeskRequestDisplay` (L0 Carta & Atelier):** scheda ordine cartacea sul bancone (`picking-mode="Ignore"`), visibile `0.6–3.2 m` (fade `3.2–5.0 m`), intestazione ottone, badge stock (`Disponibile ✓` / `Esaurito ✕`) ed empty state elegante (*"Bancone Accoglienza — In attesa"*).

---

## 7. Specifica delle 18 Superfici, Viewport Safe-Zone, Edge Case & SFX

### 7.1 Viewport Safe-Zone 3D nelle Stazioni L2 (`Sort Order = 20`)

- **`SnellenTestUXML`:** bottom dock (`820px`, `bottom: 20px`, `max-height: 36%`) → **≥ 64% superiore libero** su tabellone Snellen e viso cliente.
- **`LensCutterOverlay`:** bottom console (`720px`, `bottom: 20px`) + mini-card testina Top-Right (`240px`) → **≥ 60% centro/alto libero** su mandrino e lente.
- **`RepairWorkbenchOverlay`:** bottom dock (`640px`, `bottom: 20px`, `max-height: 38%`) → **≥ 62% centro/alto libero** su montatura e tappetino.
- **`CashRegisterOverlay`:** lower-center console (`680px`, `bottom: 28px`, scrim `38%`) → **≥ 45% superiore libero** su cliente e bancone.
- **`CustomerDialogue`:** lower-center card (`460px`, `bottom: 36px`) → **≥ 70% superiore libero** sul volto cliente.

### 7.2 Specifiche Sintetiche per Schermata (18/18)

1. **`TitleScreen` (`Sort 0`, Scuro Caldo):** card ancorata a sinistra (`left: 72px`, `width: 420px`) lasciando il 65% destro sul diorama 3D; *Save Summary* tabellare + pill `.bak` ambra o empty state pulito; `Continue` in Brass CTA; `Overwrite Modal` con focus iniziale su *Annulla*.
2. **`SettingsPanel` (`Sort 110`, Scuro Caldo, condiviso Title/Pause):** modale `740px` con `ScrollView` e footer fisso (`Reset Defaults` + `Back [Esc]`); sezioni attuali (*Audio*, *Controls/Camera*, *Video/Display*) + griglia pronta per *Language EN/IT*, *Accessibility* (Font Scale, Colorblind, Reduced Motion, Subtitles, Hold/Toggle) e *Keybindings*.
3. **`PauseMenu` + `Help` (`Sort 100`, Scuro Caldo):** `Main` (`390px`, `Resume` Primary), `Quit Confirmation` (`440px`, avviso chiaro su salvataggio al letto, focus su *Cancel*), `Help` (`720px`, 11 slot fissi con banda ottone *Seen* vs neutra *Unseen*).
4. **`GameHUD` (`Sort 10`, Scuro Caldo):** zero stili inline; 6 zone anti-collisione (§6.1); mirino ad **anello ottico `6px`** (si espande a `10px` ottone su interagibile) + pill prompt con `.keycap`.
5. **`Day1Checklist` (`Sort 11`, Scuro Caldo):** Bottom-Left, banda sx ottone, 4 righe fisse (*Done/Current/Pending*), fix testo Step 4 Open (*"Servi i clienti rimasti ([T] disponibile a negozio vuoto)"*).
6. **`OnboardingTips` (`Sort 12`, Scuro Caldo):** Mid-Right sotto `moneyZone`, banda sx info, badge coda FIFO (`1/2`), barra countdown `2px`.
7. **`DeliveryBoxHud` (Bottom-Center, Scuro Caldo):** importa `_variables.uss`, zero stringhe hardcoded (tutte in `UiStringKeys`), nome SKU + `×N` tabellare + keycap `[E]` e `[F]`.
8. **`SnellenTestUXML` (`Sort 20`, Scuro Caldo):** valigetta lenti inferiore; header `OD/OS` attivo vs occluso (`ic_eye_open` / `ic_eye_occluded`); pill Rx tabellare + feedback cliente; righe lenti `(+)` Rossa e `(-)` Blu con simboli espliciti e rimappatura colorblind.
9. **`LensCutterOverlay` (`Sort 20`, Scuro Caldo):** barra progresso + barra stress a 3 fasce con tacche e `!`; badge **Pazienza Cliente in Pausa** (`ic_pause_snowflake`); mini-card usura testina (`OK ✓` / `Usurata !` / `Sostituire ✕`); controlli morsetto e stato rottura/scorta.
10. **`RepairWorkbenchOverlay` (`Sort 20`, Scuro Caldo):** header con **contatore 2-strike** (`● ●`) e badge `Ultrasonic T2`; *Loose Screw* (target doppie tacche + prompt Hold/Toggle), *Bent Frame* (ago alto contrasto + `[Space]`), *Broken Arm* (3 card `[1]/[2]/[3]` con swatch materiale).
11. **`CashRegisterOverlay` (`Sort 20`, Scuro Caldo + LED):** display LED verde fosforo (`--surface-led-display` / `--state-led-text`) con scontrino 2 colonne e striscia `RICEVUTO | RESTO DOVUTO | RESTO ASSEMBLATO ✓`; **5 banconote** rettangolari distinte dalle **3 monete** arrotondate; *Smart Register*, *POS Contactless* e fascia *Impulse Rack* con bark cliente.
12. **`CustomerDialogue` (`Sort 20`, Scuro Caldo):** bordo ottone sottile; rimappatura colori rich-text in `CustomerDialogueFormatter.cs` su palette calda (`#E5B85C` Montatura, `#74B9EB` Lente, `#F0A84B` Riparazione) + keyword pill header; scelte `[1]/[2]`.
13. **`LaptopHub` (`Sort 20`, *OpticOS* — Carta & Atelier):** estrazione stili inline in `laptop_hub.uss`; Top Bar (`OpticOS`, Cassa, Debito, Rep/XP, `Chiudi [Esc]`); banner **Limited Mode** ambra in Open Phase; 5 Tab (*Price Matrix* con fascia Scontato/Equo/Caro, *Stock & Supplies* con stock combinato + card *Emergency Credit 1.2×*, *Financial Reports* a 2 colonne KPI+storico, *Rival Intel* con risoluzione Promoter attiva anche in Limited Mode e badge alert, *Shop Upgrades* con 3 classi blocco + card *Buyout Deed*).
14. **`EndOfDaySummary` (`Sort 50`, Carta & Atelier):** Giornale di Cassa (`680px`); `ShiftSummary` (con banner *Deferred Level-Up* ottone e riga *Utile Netto*) + `OvernightReport` (badge `SALVATO ✓` verde bosco, logistica mattutina, box *Avvisi Mattutini* mattone).
15. **`BuyoutEnding` (`Sort 60`, Carta & Atelier Flagship):** Atto di Acquisizione (`640px`), cornice doppia ottone, sigillo *Flagship*, statistiche carriera tabellari, box *Free Play*, CTA `Continua in Free Play` + `Menu Principale`.
16–18. **`CustomerBillboard` ×3 (L0 Scuro Caldo):** vedi §6.4.
16. **`DeskRequestDisplay` (L0 Carta & Atelier):** vedi §6.4.

### 7.3 Numeri Estremi, Empty States, Key Glyph & UI ↔ SFX

- **Numeri Estremi:** budget `11` caratteri tabellari (`-$1,250.00`, `$125,400.00`) con `white-space: nowrap; flex-shrink: 0;`. Mai troncare nomi clinici o prezzi; ellissi solo su tag secondari.
- **Empty States Obbligatori:** `TitleScreen` (nessun save), `LaptopHub > Financial Reports` (Giorno 1 mattina), `LaptopHub > Rival Intel` (quartiere tranquillo con `ic_shield_calm`), `DeskRequestDisplay` (bancone libero), `Pause > Help` (slot non scoperti).
- **Key Glyph (`.keycap`) & Prontezza Gamepad:** set canonico `[E]`, `[F]`, `[Space]`, `[T]`, `[Q]`, `[Tab]`, `[RMB]`, `[Esc]`, `[1]–[3]` via placeholder in `UiStringKeys` (pronto per swap glyph Gamepad); `:focus` `2px` ottone e `ScrollView` lineari su tutte le viste.
- **Accoppiamento UI ↔ SFX (GDD §15):** hover (tick carta/legno), click CTA (click caldo + `scale: 0.98`), click bloccato (thud morbido), Laptop open/tab (cerniera/sfogliata), Snellen (clink ottone), LensCutter (freno/stress), Repair (scatto/strike), CashRegister (cassetto/monete/POS/ricevuta), End-of-Day/Buyout (sfoglio/accordo ottone), Toast/Alert (ping/campanello/doppio tono).

---

## 8. Asset Manifest Realistico (USS-First)

### 8.1 Regole Iconografia

- **Formato:** `VectorImage` SVG (`24 × 24 px`, area attiva `20 × 20 px`), tratto *outlined chunky-geometric* `2 px`, `round` caps/joins, colore sorgente `#FFFFFF` puro (tinta applicata via USS `-unity-background-image-tint-color`).

### 8.2 MVP Art Pass (Indispensabili)

- **4 FontAsset OFL (`Dynamic`):** `Lora_Bold_ATG`, `Atkinson_Regular_ATG`, `Atkinson_Bold_ATG`, `IBMPlexMono_SemiBold_ATG`.
- **Fogli Stile:** `_variables.uss`, `_base.uss`, `GameTheme.tss`, `laptop_hub.uss` + refactor `.uss` esistenti.
- **33 SVG `VectorImage` (`24×24`):**
  - *Stato & Blocco (7):* `ic_check`, `ic_warning`, `ic_error_octagon`, `ic_info`, `ic_lock_clock`, `ic_lock_coin`, `ic_lock_star`.
  - *HUD, Fasi & Sabotaggio (9):* `ic_sun`, `ic_shop_open`, `ic_moon`, `ic_hourglass`, `ic_door_key`, `ic_spray_can`, `ic_megaphone`, `ic_bell`, `ic_box`.
  - *Clienti & World-Space (6):* `ic_srv_eye`, `ic_srv_wrench`, `ic_srv_register`, `ic_mood_calm`, `ic_mood_impatient`, `ic_mood_critical`.
  - *Stazioni & Laptop (11):* `ic_eye_open`, `ic_eye_occluded`, `ic_pause_snowflake`, `ic_blade_wear`, `ic_screw`, `ic_frame_bend`, `ic_temple_arm`, `ic_card_pos`, `ic_receipt`, `ic_eyeglasses`, `ic_shield_calm`.

### 8.3 Polish Opzionale (Post-MVP)

- Brand/Hero: `logo_boutique_emblem.svg`, `buyout_seal_brass.png`, `paper_grain_subtle.png` (`256×256` tile 3–4% opacità).
- Icone dedicate per i 5 tab *OpticOS* e i singoli upgrade (12 SVG); silhouette materiali astine e tagli cassa (6 SVG); set glyph Gamepad Xbox/DualSense/Steam Deck (12 SVG).

---

## 9. Piano di Refactoring, Guardrail Non-Regressivi & QA Visivo

### 9.1 Piano in 6 Onde Incrementali

- **Onda 0:** 4 FontAsset OFL (`Dynamic`), `_variables.uss`, `_base.uss`, `GameTheme.tss`, `PanelSettings` (`Expand`), classi root scaling/colorblind/reduced-motion.
- **Onda 1:** `GameHUD` (zero inline, 6 zone, `toast-stack`), `Day1Checklist` (Bottom-Left + fix Step 4), `OnboardingTips` (Mid-Right), `DeliveryBoxHud` (`_variables.uss` + `UiStringKeys`).
- **Onda 2:** `TitleScreen` (asimmetrico sx), `SettingsPanel`, `PauseMenu` (+ Help), `EndOfDaySummary` e `BuyoutEnding` (Carta & Atelier).
- **Onda 3:** 4 Stazioni L2 (`Snellen`, `LensCutter`, `Repair`, `CashRegister`) con Safe-Zone 3D + `CustomerDialogue` (colori caldi in `CustomerDialogueFormatter`).
- **Onda 4:** `LaptopHub` (*OpticOS*, `laptop_hub.uss`, Carta & Atelier, banner Limited Mode, 3 classi blocco, zero procedurali residui).
- **Onda 5:** World-Space (`CustomerBillboard` ×3 + `DeskRequestDisplay`), verifica finale colorblind/Reduced Motion/QA Visivo.

### 9.2 Guardrail Tecnici di Non-Regressione (Tutela 181 EditMode + 61 PlayMode)

1. **Invarianza dei `name="..."` UXML:** vietato rinominare o rimuovere qualsiasi `name` interrogato via `root.Q<T>(...)` da Presenter, Adapter o Test. Consentito aggiungere wrapper flex, classi USS e nodi icona puramente visivi mantenendo invariati `name` e tipo di controllo atteso.
2. **Invarianza `Sort Order` statici & `picking-mode`:** `Title = 0`, `GameHUD = 10`, `Day1Checklist = 11`, `OnboardingTips = 12`, `Stazioni/Laptop = 20`, `EndOfDaySummary = 50`, `BuyoutEnding = 60`, `PauseMenu = 100`, `SettingsPanel = 110`. Mantenere `picking-mode="Ignore"` su `Day1Checklist`, `OnboardingTips`, `DeskRequestDisplay` e container HUD non-interattivi.
3. **Clean Architecture:** `noEngineReferences: true` intatto su `OpticalShop.Domain`, `OpticalShop.Application`, `OpticalShop.Tests`; zero `new VisualElement` in C#; tutte le stringhe in `UiStringKeys.cs`.
4. **Integrità `UiFocusService` & `[Esc]` LIFO:** non alterare push/pop focus, lock cursore o guardie same-frame `[E]`/`[Esc]`/`[RMB]`.
5. **Asset & Scene via Editor/CLI:** nessuna modifica manuale a YAML di `.unity`, `.prefab`, `.asset`; nuovi `FontAsset` sempre in modalità `Dynamic`.
6. **Gate per Onda:** ogni onda chiude con `0` errori, `0` nuovi warning, `181/181` EditMode e `61/61` PlayMode verdi.

### 9.3 Checklist di QA Visivo (Allegato per `TEST_MATRIX.md`)

- [ ] **Multi-risoluzione:** `1920×1080`, `1280×720`, `1280×800` (16:10), `2560×1080` (21:9 con safe-area `1920px`).
- [ ] **Worst-Case IT (+20–30%) + 150%:** zero clipping CTA, zero overlap label/valore, `ScrollView` attivo sui modali L3.
- [ ] **Contrasto & Accessibilità:** WCAG AA su Light e Dark; 3 profili colorblind + pairing icona/forma verificati; `.a11y--reduced-motion` a `0` animazioni; eventi critici leggibili a volume `0`.
- [ ] **Numeri Estremi & Stati:** zero jitter tabellare (`-$1,250.00`, `$125,400.00`); verificati `:hover`, `:active`, `:focus`, `:disabled` e `.is-locked-{limited|funds|progression}`.
- [ ] **Superfici (18/18):**
  - [ ] `TitleScreen` (card sx, diorama 65% libero, `.bak` / empty state, `Overwrite` focus su *Annulla*).
  - [ ] `SettingsPanel` (condiviso Title/Pause `Sort 110`, footer fisso, cambio live scaling/colorblind).
  - [ ] `GameHUD` (zero inline, 6 zone senza collisioni con 3 alert + Grace a `720p + IT + 150%`, anello ottico, `toast-stack` max 2).
  - [ ] `Day1Checklist` (Bottom-Left `Sort 11`, zero collisione con `repZone`/`DeliveryBox`, Step 4 non ambiguo).
  - [ ] `OnboardingTips` (Mid-Right `Sort 12`, ≥ `14px` sotto `moneyZone`, coda FIFO + countdown).
  - [ ] `DeliveryBoxHud` (Bottom-Center, `_variables.uss` + `UiStringKeys`, keycap `[E]`/`[F]`).
  - [ ] `SnellenTestUXML` (≥ 64% superiore libero, `OD/OS` attivo/occluso, lenti `+`/`-` colorblind-safe).
  - [ ] `LensCutterOverlay` (≥ 60% centro libero, barra stress 3 fasce, badge *Pazienza in Pausa*, usura testina).
  - [ ] `RepairWorkbenchOverlay` (≥ 62% centro libero, contatore 2-strike, doppie tacche target, Hold/Toggle, 3 card astine, *Ultrasonic T2*).
  - [ ] `CashRegisterOverlay` (cliente visibile, LED fosforo, 5 banconote vs 3 monete, *Smart Register*, *POS*, *Impulse Rack*).
  - [ ] `CustomerDialogue` (≥ 70% libero, billboard nascosto, keyword palette calda, scelte `[1]/[2]`).
  - [ ] `LaptopHub` (*OpticOS* Carta & Atelier, zero inline, banner *Limited Mode*, 5 tab, *Emergency Credit 1.2×*, empty states Giorno 1).
  - [ ] `EndOfDaySummary` (Carta & Atelier `Sort 50`, `ShiftSummary` + *Deferred Level-Up*, `OvernightReport` + `SALVATO ✓`).
  - [ ] `BuyoutEnding` (Carta & Atelier Flagship `Sort 60`, cornice doppia ottone, stats tabellari, *Free Play*).
  - [ ] `PauseMenu` + `Help` (`Sort 100`, avviso salvataggio su Quit, 11 slot *Seen/Unseen*).
  - [ ] `CustomerBillboard` ×3 (no `%` nuda, tacche 33/66%, icone servizio/espressione, fade `5.5–9.0 m`, stagger 6–8 clienti).
  - [ ] `DeskRequestDisplay` (Carta & Atelier `picking-mode="Ignore"`, badge stock, empty state bancone libero).

  ---

## Appendice — Visual Direction & Moodboard (Non Normativo)

> **Regola vincolante:** le immagini in questa sezione fungono esclusivamente da **riferimento estetico** (*mood, temperatura cromatica, contrasto su 3D caldo, dualità Carta/Lavagna e proporzioni delle Viewport Safe-Zone*). Per widget ammessi in USS puro, token colore, etichette, stati logici, regole di accessibilità e `name` UXML **fa sempre ed esclusivamente fede il testo normativo delle sezioni precedenti**.

| Riferimento | File (`docs/design/mockups/`) | Cosa usare come riferimento visivo | Eccezioni esplicite rispetto alla specifica (da NON replicare) |
| :--- | :--- | :--- | :--- |
| **HUD & World-Space** | `01_hud_open_phase.jpeg` | Contrasto contenitori scuri caldi su negozio in legno illuminato, separazione a 6 zone perimetrali, gerarchia `Day 1 Checklist` in Bottom-Left e Toast Tier 1 in Bottom-Right. | Ignorare le etichette numeriche `33%` / `66%` sotto la barra pazienza (usare solo tacche visive + icona espressione) e mantenere il mirino ad anello compatto (`6px` / `10px`). |
| **Snellen Eye Test** | `02_station_snellen.jpeg` | Dock inferiore compatto che lascia libero il tabellone Snellen e il cliente, caldo contrasto degli accenti ottici `(+)` / `(-)` e leggibilità del feedback cliente. | Mantenere il wording esatto da `UiStringKeys` e gli stati `OD`/`OS` attivi/occlusi con pairing icona occhio aperto/sbarrato. |
| **Lens Cutter** | `03_station_lens_cutter.jpeg` | Spazio 3D centrale libero sul mandrino, badge discreto *Pazienza in Pausa* e mini-card stato testina in alto a destra. | **Non** implementare il quadrante semicircolare ad ago per lo stress: usare esclusivamente la **barra orizzontale nativa USS a 3 fasce con tacche e icona `!`**. |
| **LaptopHub (*OpticOS*)** | `04_laptop_opticos.jpeg` | Registro *Carta & Atelier* (`#F6F1E7` / `#FFFDF9`), respiro delle card, badge `POSSEDUTO ✓`, leggibilità delle cifre tabellari e cornice doppia ottone sul *Buyout Deed*. | Ignorare l'incongruenza `MORNING PHASE` + banner `MODALITÀ LIMITATA` (il banner appare solo in *Open Phase*) e i doppi stati sulla card `Smart Register` (ogni azione bloccata mostra una sola classe semantica `.is-locked-*`). |
