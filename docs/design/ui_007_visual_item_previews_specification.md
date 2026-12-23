# UI-007 — Visual Item Previews & Iconography Specification

**Status:** Approved Design (Ready for Implementation)  
**Baseline:** `main` @ `[v0.5-ui-ux-overhaul-complete]` (190/190 EditMode, 61/61 PlayMode, 0 compile errors, 0 project/USS warnings)  
**Parent Design SSoT:** `docs/design/ui_ux_design_art_direction_specification.md`  
**Related Docs:** `optical_shop_simulator_master_gdd_v5_2_personas_audit.md`, `STATUS.md`, `TEST_MATRIX.md`, `DECISIONS.md`, `AGENTS.md`, `UNITY_DEVELOPMENT_WORKFLOW.md`

---

## 1. Understanding Summary

* **Obiettivo:** aggiungere anteprime visive e icone editoriali 1:1 per ogni SKU retail, testina, stazione, upgrade, arredo/decorazione e servizio del catalogo di *Optical Shop Simulator*, così che il giocatore riconosca a colpo d'occhio cosa sta acquistando, prezzando, trasportando, stoccando o consegnando.
* **Valore per le Personas:**
  * **Giulia:** riconoscimento rilassante e immediato di montature, lenti e accessori senza dover rileggere ogni etichetta.
  * **Davide:** scansione rapida di *Stock & Supplies*, *Price Matrix* e *Shop Upgrades* senza rumore visivo o sovraccarico numerico.
  * **Chiara:** coerenza editoriale *Warm Artisanal Eyewear Atelier* tra registro *Carta & Atelier* e *Noce Scuro & Ottone*.
  * **Anti-Persona (Luca):** zero effetti arcade, glow eccessivi o badge rumorosi sovrapposti alle miniature.
* **Perimetro Superfici UI (Core Operativo — 6 superfici):**
  1. `LaptopHub` → `Stock & Supplies` (`LaptopStockCard.uxml`)
  2. `LaptopHub` → `Price Matrix` (`LaptopPriceRow.uxml`)
  3. `LaptopHub` → `Shop Upgrades` (`LaptopUpgradeCard.uxml`)
  4. `DeskRequestDisplay.uxml` (scheda ordine bancone, World-Space non interattivo)
  5. `DeliveryBoxHud.uxml` (scatola trasportata)
  6. `CashRegisterOverlay.uxml` (sezione *Impulse Rack*)
* **Vincoli Architetturali Non Negoziabili:**
  * `"noEngineReferences": true` preservato su `OpticalShop.Domain.asmdef`, `OpticalShop.Application.asmdef` e `OpticalShop.Tests.asmdef`.
  * UI 100% dichiarativa in UXML/USS (zero `new VisualElement`, zero stili inline `style="..."` o `style.display`, uso esclusivo di `UIConstants.HiddenClass` `.is-hidden`, tag `<Style src="..." />` path-only senza `?fileID`/`&guid`, solo proprietà USS native di Unity 6000.4).
  * Invarianza dei `name="..."` UXML esistenti, `Sort Order` statici da Inspector (mai mutati a runtime) e `picking-mode="Ignore"` preservato integralmente su `DeskRequestDisplay` e sui nodi icona non interattivi.
  * Riutilizzo diretto di `SGlassesItemDefinition.uiSprite` e `SFurnitureItemDefinition.uiSprite` come Single Source of Truth senza duplicazioni.
  * Zero edit YAML grezzi su `.unity`, `.prefab`, `.asset` (ogni modifica ad asset/scene passa esclusivamente da Unity Inspector / `unity-cli`).
* **Non-Obiettivi Espliciti (Out of Scope per `UI-007`):**
  * Produzione, acquisto o sostituzione dei modelli 3D definitivi di occhiali, accessori o mobili.
  * Implementazione dell'Editor Thumbnail Baker 3D (rimandata a quando i modelli 3D definitivi saranno pronti).
  * Aggiunta di miniature su `CustomerDialogue`, `CustomerBillboard` e `Rival Intel`.
  * Modifiche alla logica economica, ai prezzi, al catalogo o al gameplay.

---

## 2. Assumptions & Non-Functional Requirements (NFR)

* **Performance & Allocazioni:** lookup $O(1)$ da dizionario pre-indicizzato una sola volta al bootstrap (`GameCompositionRoot`); zero istanziazioni di `VisualElement` o allocazioni per-frame durante i refresh UI; ~38 `Sprite` PNG `256×256` compressi con impatto VRAM trascurabile.
* **Estensibilità & Ponte Futuro 3D:** la UI consuma esclusivamente `Sprite` risolti da un resolver unificato. Quando in futuro esisteranno i modelli 3D definitivi, sostituire le icone 2D di montature, accessori o arredi con render 3D baked PNG richiederà un puro swap di asset `Sprite` senza alcuna modifica a UXML, USS o C#.
* **Affidabilità & Fallback:** qualunque chiave `null`, vuota, sconosciuta o priva di sprite assegnato risolve sempre verso `fallbackSprite` (mai `null`, zero `NullReferenceException` sia a runtime sia nei test EditMode headless).
* **Accessibilità & Multi-Aspect:** leggibilità garantita sia su *Carta & Atelier* (`#FFFDF9`) sia su *Noce Scuro* (`#26201B`), distinzione non affidata al solo colore (simboli ottici interni per le 3 lenti + badge/bordi USS esterni per Tier e stati di blocco), compatibilità con `.theme--cb-{default|deuteranopia|protanopia|tritanopia}` e tenuta layout fino a `.font-scale--150` su `1920×1080`, `1280×720`, `1280×800` e `2560×1080`.
* **Manutenibilità:** nessuna duplicazione tra `SItemCatalog.asset`, `SFurnitureItemDefinition` e il catalogo icone UI; verifica automatica della copertura 100% via test EditMode.

---

## 3. Decision Log

| ID | Decisione | Alternative Considerate | Motivazione |
| :--- | :--- | :--- | :--- |
| **D-UI007-1** | **Pipeline 2D Editoriale disaccoppiata in `UI-007`** (*Ink & Brass* 100% 2D ora, ponte pulito per futuro swap 3D baked) | Baker 3D immediato sui prefab prototipali; bloccare `UI-007` fino alla produzione 3D | I prefab correnti usano primitive di prototipo e la maggior parte degli arredi non ha ancora mesh 3D; disaccoppiare sblocca subito una UI coerente senza lavoro a vuoto. |
| **D-UI007-2** | **Perimetro Core Operativo** (`LaptopHub` Stock/Price/Upgrades + `DeskRequestDisplay` + `DeliveryBoxHud` + `CashRegisterOverlay` Impulse Rack) | Esteso (`CustomerDialogue` + `CustomerBillboard`); Minimale (solo Laptop + Desk) | Massimizza la leggibilità dove il giocatore acquista, stocca e consegna oggetti reali, evitando rumore visivo in World-Space lontano. |
| **D-UI007-3** | **Simboli ottici interni per le 3 lenti + Tier/stato delegati a USS** | Miniatura pura senza simboli interni; badge Tier disegnati nel PNG | Garantisce distinzione colorblind-safe immediata tra *Clear*, *Blue-Cut* e *Photochromic* mantenendo gli asset puliti e riutilizzabili. |
| **D-UI007-4** | **Asset su sfondo trasparente + cornice USS Dual-Register (`.item-thumb-frame`)** | Medaglione opaco avorio integrato nel PNG | Integrazione nativa con i token `_variables.uss`, supporto automatico a Light/Dark e ai profili `.theme--cb-*`. |
| **D-UI007-5** | **Pipeline unica `Sprite` (`256×256` PNG RGBA) + riutilizzo `uiSprite` SSoT** | `VectorImage` SVG monocromatici tintati via USS; Dual-Type (`Sprite` + `VectorImage`) | Riutilizza i campi `uiSprite` esistenti, evita over-engineering (YAGNI), permette 2–3 toni *Ink & Brass* per distinguere materiali/testine e rende lo swap 3D futuro a costo zero. |

---

## 4. Final Design

### 4.1 Inventario Completo (38 `Sprite`), Chiavi Canoniche & Art Direction

**Regola di Naming:** per tutte le voci già presenti in `CatalogRegistry` / `SItemCatalog.asset` / upgrade definitions, la chiave icona coincide **1:1** con `ItemId` / `UpgradeId`. Solo i servizi/riparazioni e il fallback usano chiavi dedicate in `UiIconKeys.cs`.

| Categoria | Q.tà | Chiavi Canoniche | Sorgente SSoT | Note Visive (*Ink & Brass Editorial*) |
| :--- | :---: | :--- | :--- | :--- |
| **Montature Retail (6)** | 6 | 6 `itemId` in `SItemCatalog.asset` (*Plastic Square/Round*, *Metal Square/Aviator*, *Acetate Square/Round*) | `SGlassesItemDefinition.uiSprite` | 6 silhouette immediatamente distinguibili (Square vs Round vs Aviator) + resa materiale differenziata (plastica opaca calda, metallo sottile ottone/acciaio, acetato tartarugato/spesso). |
| **Lenti Retail (3)** | 3 | 3 `itemId` in `SItemCatalog.asset` (*Clear*, *Blue-Cut*, *Photochromic*) | `SGlassesItemDefinition.uiSprite` | Sagoma lente ottica + **simbolo interno colorblind-safe**: riflesso diagonale pulito (*Clear*), onda/schermo (*Blue-Cut*), mezzo sole / mezza luna (*Photochromic*). |
| **Accessori Impulso (3)** | 3 | `acc_microfiber`, `acc_spray`, `acc_case` | `SGlassesItemDefinition.uiSprite` | Panno piegato con cucitura, flacone spray con ugello, custodia rigida a conchiglia semiaperta. |
| **Testine & Speciali (4)** | 4 | `testina_steel`, `testina_carbide`, `testina_diamond`, `buyout_deed` | `UiItemIconCatalog.entries` | Testine con pattern/materiale crescente (acciaio, carburo brunito, punta sfaccettata diamante); pergamena/sigillo in cera e ottone per `buyout_deed`. |
| **Stazioni & Upgrade (17)** | 17 | ID autorevoli di: 3 stazioni (*Cutter T2/T3*, *Repair Bench T2*), 5 efficienza (*Auto-Phoropter*, *Smart Register*, *Auto-Feed Clamp*, *Digital Refractor*, *Order Tablet*), 3 capacità (*Lounge*, *Luxury Sofa*, *Extra Shelf*), 6 decorazioni/fixture | `SFurnitureItemDefinition.uiSprite` (dove presente) → fallback `UiItemIconCatalog.entries` | Stile coerente da catalogo d'atelier (viste 3/4 isometriche pulite per mobili/stazioni, icone strumentali per upgrade di efficienza). |
| **Servizi & Riparazioni (4)** | 4 | `service_optical_rx`, `service_repair_screw`, `service_repair_bent`, `service_repair_arm` | `UiItemIconCatalog.entries` | Tavola Snellen / lente di prova (*Optical Rx*), cacciavite + vite (*Loose Screw*), pinza + ponte (*Bent Frame*), astina + cerniera (*Broken Arm*). |
| **Fallback (1)** | 1 | `item_fallback` | `UiItemIconCatalog.fallbackSprite` | Silhouette neutra pacco/occhiali di emergenza, obbligatoriamente valorizzata. |

**Specifiche Tecniche Asset (`Assets/UI/Icons/Items/`):**

* **Formato:** PNG RGBA `256×256` su sfondo 100% trasparente; safe padding `24px` su tutti i lati (soggetto centrato in `208×208`).
* **Import Settings Unity:** `Texture Type = Sprite (2D and UI)`, `Sprite Mode = Single`, `Generate Mip Maps = Off`, `Filter Mode = Bilinear`, `Alpha Is Transparency = On`, compressione standard senza artefatti sui contorni.
* **Regola Dual-Register Safe:** tratto esterno caldo `#2C221A` + **riempimenti interni opachi caldi** (avorio `#EFE6D5`, ottone `#D6A54B`, legni/metalli satinati) e sottile rim-highlight caldo, così l'icona non affoga né su `#FFFDF9` (*Carta*) né su `#26201B` (*Noce Scuro*).
* **Pulizia Icona:** nessun testo, nessun badge `T1/T2/T3`, nessun lucchetto o prezzo disegnato nell'immagine.

---

### 4.2 Architettura Clean, Contratti & Flusso Dati

    [OpticalShop.Application (noEngineReferences: true)]
      ├── UiIconKeys.cs                     (chiavi canoniche service_*, buyout_deed, item_fallback)
      └── ViewModels / Presenters           (passano solo string ItemId / UpgradeId / IconKey)
                │
                ▼ (dipendenza unidirezionale: Adapters -> Application)
    [OpticalShop.Adapters (Unity-aware)]
      ├── UiItemIconCatalog.cs              (ScriptableObject: SItemCatalog + SFurniture[] + entries + fallbackSprite)
      ├── UiItemIconResolver.cs             (servizio puro adapter: Dictionary<string, Sprite> O(1) case-insensitive)
      ├── GameCompositionRoot.cs            (istanzia UiItemIconResolver una volta e lo inietta nei ViewAdapter)
      └── 6 ViewAdapter / View              (legano <ui:Image>.sprite = resolver.Resolve(key))

* **Ordine di Precedenza del Resolver (`UiItemIconResolver.Resolve(string key)`):**
  1. `SItemCatalog` (`SGlassesItemDefinition.itemId` → `uiSprite`, se non nullo)
  2. `SFurnitureItemDefinition[]` (ID arredo → `uiSprite`, se non nullo)
  3. `UiItemIconCatalog.entries` (`key` → `sprite`, se non nullo)
  4. `UiItemIconCatalog.fallbackSprite` (garantito non nullo)
* **Error Handling:**
  * Chiave `null`, vuota o whitespace → restituisce `fallbackSprite` senza eccezioni.
  * Chiave sconosciuta o sprite mancante → restituisce `fallbackSprite` e, solo in `#if UNITY_EDITOR`, emette al massimo un `Debug.LogWarning` deduplicato per chiave (`HashSet<string>`).
  * In ambiente test headless dove `UiItemIconResolver` non viene iniettato, i ViewAdapter restano null-safe e non lanciano eccezioni.

---

### 4.3 Layout Superfici UI, Componente USS & Edge Cases

**Componente USS Condiviso (`Assets/UI/Styles/Components/item_thumbnails.uss`):**

* `.item-thumb-frame`: `flex-shrink: 0; align-items: center; justify-content: center; border-radius: var(--radius-sm); border-width: var(--border-thin); padding: var(--space-1);`
* **Varianti Taglia:**
  * `.item-thumb-frame--xs`: `24px × 24px` (`padding: 2px; border-radius: var(--radius-xs);`)
  * `.item-thumb-frame--sm`: `32px × 32px`
  * `.item-thumb-frame--md`: `48px × 48px`
  * `.item-thumb-frame--lg`: `56px × 56px`
* **Varianti Registro:**
  * Default / `.surface-paper .item-thumb-frame`: `background-color: var(--surface-paper-muted); border-color: var(--border-paper-subtle);`
  * `.surface-dark .item-thumb-frame` (o `.item-thumb-frame--dark`): `background-color: var(--surface-panel-elevated); border-color: var(--border-dark-subtle);`
  * `.item-thumb-frame--flagship`: `border-color: var(--border-brass); border-width: var(--border-medium); background-color: var(--tint-brass-light);` (usata per `buyout_deed`).
* **Immagine Interna (`.item-thumb-img`):** `<ui:Image scale-mode="scale-to-fit" picking-mode="Ignore" class="item-thumb-img" />` con `width: 100%; height: 100%;` e binding C# tramite proprietà `.sprite` (zero `style.backgroundImage` inline).

**Mappatura delle 6 Superfici (tutti i `name="..."` esistenti restano invariati):**

| Superficie UXML | Registro | Taglia Cornice | Chiave Risolta | Note Specifiche & Guardrail |
| :--- | :--- | :---: | :--- | :--- |
| `LaptopStockCard.uxml` | *Carta & Atelier* | `48×48px` (`--md`) | `ItemId` | A sinistra del blocco titolo/scorte; negli stati `.is-locked-*` eredita l'opacità della card. |
| `LaptopUpgradeCard.uxml` | *Carta & Atelier* | `48×48px` (`--md`) / `56×56px` (`--lg` per `buyout_deed`) | `UpgradeId` / `buyout_deed` | Accanto a titolo e descrizione; classe `--flagship` solo per `buyout_deed`. |
| `LaptopPriceRow.uxml` | *Carta & Atelier* | `32×32px` (`--sm`) | `ItemId` | Davanti al nome SKU nella colonna 1; `flex-shrink: 0` per proteggere le colonne numeriche. |
| `DeskRequestDisplay.uxml` | *Carta & Atelier* (World-Space) | `24×24px` (`--xs`) | `ItemId` / `service_*` | Agganciato allo slot `.desk-item-icon`; preservare `picking-mode="Ignore"` su 100% dei nodi. |
| `DeliveryBoxHud.uxml` | *Noce Scuro* | `40×40px` (variante dedicata o `--md` compatta) | `ItemId` | Affianca il nome oggetto nella scatola trasportata; nascosto via `.is-hidden` a scatola vuota. |
| `CashRegisterOverlay.uxml` | *Noce Scuro* | `28×28px` | `InventoryPoolRules.GetImpulseItemIdForSlot(i)` | 3 `<ui:Image>` dichiarativi accanto ai 3 slot dell'*Impulse Rack*. |

**Edge Cases Critici Coperti:**

* **Slot fissi riciclati (`LaptopHub` e `DeskRequestDisplay`):** ogni ciclo di `Render()` sovrascrive esplicitamente `.sprite` sugli slot visibili e imposta `.sprite = null` sugli slot nascosti (`.is-hidden`) per evitare miniature fantasma tra cambi tab/ordine.
* **Responsive & `.font-scale--150`:** tutte le cornici hanno `flex-shrink: 0` e dimensioni fisse in `px`, evitando deformazioni o collisioni con i campi numerici di `Price Matrix` su `1280×720`, `1280×800`, `1920×1080` e `2560×1080`.
* **Igiene UXML:** ogni `<Style src="..." />` aggiunto deve usare percorsi path-only (`project://database/Assets/UI/Styles/Components/item_thumbnails.uss`), zero entità `&` non escapate e zero proprietà CSS non native Unity 6 (`gap:`, `backdrop-filter`, `display: grid`, `::before`/`::after`).

---

### 4.4 Strategia di Test, Rischi & Piano di Implementazione Atomico

**Test Automatici Richiesti:**

1. **`UiItemIconResolverTests.cs` (`OpticalShop.Adapters.Tests`, EditMode):**
   * Verifica precedenza `SItemCatalog` → `SFurnitureItemDefinition` → `entries` → `fallbackSprite`.
   * Verifica comportamento null/empty/unknown key → `fallbackSprite` senza eccezioni.
   * Verifica integrità degli asset reali (`SItemCatalog.asset` + `UiItemIconCatalog.asset`): tutte le 37 chiavi canoniche risolvono verso uno `Sprite` non-nullo distinto da `fallbackSprite` e nessuno SKU punta più al placeholder legacy.
2. **Estensioni ViewAdapter / Non-Regressione (EditMode + PlayMode):**
   * Verifica binding `.sprite` su `LaptopHub` (3 tab), `DeskRequestDisplay`, `DeliveryBoxHud` e `CashRegisterOverlay`, inclusa la pulizia `.sprite = null` su slot nascosti e la conservazione di `picking-mode="Ignore"` su `DeskRequestDisplay`.
   * Baseline obbligatoria: `0` errori, `0` warning, **≥ 190/190 EditMode** e **≥ 61/61 PlayMode** verdi.

**Rischio Principale & Mitigazione:**

* *Rischio:* leggibilità ridotta di tratti scuri o lenti chiare sulle superfici *Noce Scuro* (`DeliveryBoxHud`, `CashRegisterOverlay`).
* *Mitigazione:* validare prima un **lotto pilota di 4 icone campione** (1 montatura scura, 1 lente *Clear*, 1 accessorio, 1 servizio) su entrambi i registri Light/Dark prima di generare tutte le 38 icone.

**Piano di Implementazione Atomico (4 Micro-Step):**

1. **Step 1 — Contratti, Catalogo & Resolver:** `UiIconKeys.cs` (`Application`), `UiItemIconCatalog.cs` + `UiItemIconResolver.cs` (`Adapters`), wiring in `GameCompositionRoot.cs` + `UiItemIconResolverTests.cs` (parte logica).
2. **Step 2 — Asset 2D (Pilota 4 icone → Set completo 38 PNG) & Cablaggio SSoT:** creazione/import in `Assets/UI/Icons/Items/`, validazione contrasto Light/Dark sul lotto pilota, poi cablaggio di `SItemCatalog.asset`, `SFurnitureItemDefinition` e `Assets/Data/UI/UiItemIconCatalog.asset` esclusivamente via `unity-cli` / Unity Inspector + test integrità asset reali.
3. **Step 3 — Superfici `LaptopHub`:** `item_thumbnails.uss`, aggiornamento dichiarativo di `LaptopStockCard.uxml`, `LaptopPriceRow.uxml` e `LaptopUpgradeCard.uxml` + binding nei 3 Tab ViewAdapter + verifica EditMode/PlayMode.
4. **Step 4 — Bancone, Logistica, Cassa & QA Visivo:** aggiornamento `DeskRequestDisplay`, `DeliveryBoxHud` e `CashRegisterOverlay` (*Impulse Rack*), QA visivo su `1920×1080` / `1280×720` / `1280×800` / `2560×1080` a `.font-scale--150` e `.theme--cb-*`, aggiornamento `STATUS.md` e `TEST_MATRIX.md`.
