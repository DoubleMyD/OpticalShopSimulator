# GDD Addendum: Casual Audience Redesign & Core Gameplay Enhancements

> **Documento:** Addendum Formale al Game Design Document (`GDD_2_OpticalShopSimulator.md`)  
> **Versione:** 1.0  
> **Target Audience:** Giocatori di simulatori gestionali/commerciali in prima persona in cerca di un loop gratificante, tattile e rilassante (*Supermarket Simulator*, *Gas Station Simulator*, *TCG Card Shop Simulator*).  
> **Principi Guida:** Tattilità fisica, chiarezza visiva istantanea, zero calcoli mentali a carico del giocatore, assenza di vicoli ciechi o punizioni punitive da fallimento bloccante.

---

## 1. Esame della Vista Snellen a 3 Fasi (Trial Frame Flow)

### 1.1 Filosofia & Allineamento Casual
L'esame della vista abbandona ogni formula matematica ottica a favore di un minigioco visivo e sonoro altamente soddisfacente. Il flusso si divide in 3 passaggi sequenziali (Sfera $\rightarrow$ Cilindro $\rightarrow$ Asse) eseguiti prima sull'**Occhio Destro (OD)** e poi sull'**Occhio Sinistro (OS)**.

### 1.2 Flusso Operativo Passo-Passo
1. **Accoglienza & Trial Frame:**
   - L'NPC si accomoda sulla poltrona d'esame indossando un Trial Frame (occhialone di prova regolabile).
   - L'Occhio Sinistro (OS) parte coperto da un occlusore nero opaco (`SoundDef_OccluderSlide`). Si esamina prima l'Occhio Destro (OD).
2. **Fase 1: Regolazione Sfera (OD e OS):**
   - L'NPC fornisce un'indicazione iniziale chiara (*"Da lontano vedo tutto appannato"* oppure *"Non riesco a leggere da vicino"*).
   - Il giocatore seleziona le lenti dalla valigetta a scomparti cromatici:
     - **Rosso (+):** Lenti convergenti a passi discreti (+0.50, +1.00, +1.50, ecc.).
     - **Blu (-):** Lenti divergenti a passi discreti (-0.50, -1.00, -1.50, ecc.).
   - Uno shader Depth of Field (DoF) sfuoca o rende nitido il tabellone ottotipico Snellen in tempo reale.
   - L'NPC reagisce ad ogni inserimento con un feedback comprensibile (*"Molto peggio!"*, *"Migliorato, ma serve più forte"*, *"Perfetto!"*).
   - Tasto `[E]` per confermare la Sfera.
3. **Fase 2: Regolazione Cilindro (Solo per clienti astigmatici, Reputazione 3+):**
   - Il tabellone ottotipico ruota mostrando l'**Astigmatic Clock Dial** (quadrante a 12 ore con linee a raggiera).
   - L'astigmatismo causa sdoppiamento asimmetrico: alcune linee appaiono più marcate e altre sbiadite.
   - Il giocatore inserisce una lente cilindrica dalla rastrelliera inferiore finché tutte le linee del quadrante risultano ugualmente nere e uniformi.
   - Tasto `[E]` per confermare il Cilindro.
4. **Fase 3: Allineamento Asse (Solo per clienti astigmatici, Reputazione 3+):**
   - Sul Trial Frame compare una ghiera graduata da 0° a 180°.
   - Con la rotella del mouse o trascinando con il puntatore, il giocatore ruota la lente a scatti discreti di 10° con un chiaro scatto meccanico (`SoundDef_AxisDial_Detent`).
   - All'allineamento con l'asse corretto ($\pm 5^\circ$), la minima aberrazione residua scompare e risuona il jingle armonico `SoundDef_Focus_PerfectTone`.
   - Tasto `[E]` per confermare l'Asse.
5. **Transizione OD $\rightarrow$ OS e Completamento:**
   - L'occlusore scivola sull'occhio destro; si ripete la procedura per l'occhio sinistro (valori generati simili ma indipendenti).
   - Al completamento viene generata la prescrizione virtuale su `CustomerRequest`.

### 1.3 Regola di Tolleranza "Sloppy Fit"
- Se il giocatore conferma un valore leggermente impreciso ma accettabile:
  - Il cliente **non abbandona** il negozio e **non si arrabbia**.
  - La prescrizione registra i valori effettivamente misurati.
  - Al momento del pagamento finale il cliente accetta gli occhiali, ma **non concede il bonus Perfect Fit (+50% mancia/XP)** e applica una decurtazione economica sul prezzo concordato. Nessun vicolo cieco o soft-lock per il giocatore casual.

---

## 2. Lens Cutter: Usura Testine & Manutenzione

### 2.1 Matrice Testine & Materiali Lente

| Tipo Testina | Tier Sblocco | Materiale Compatibile | Tagli Utili | Costo Ricambio Laptop Hub |
| :--- | :--- | :--- | :--- | :--- |
| **Testina Standard (Acciaio)** | Livello 1 (Iniziale) | Clear / Montature Plastica | 15 tagli | $15.00 |
| **Testina Carburo (Rinforzata)**| Livello 2 (Rep 2+) | Blue-Cut / Montature Metallo | 12 tagli | $35.00 |
| **Testina Diamantata** | Livello 3 (Rep 3+) | Photochromic / Montature Acetato | 10 tagli | $65.00 |

### 2.2 Ciclo di Vita, Allarme Usura & Rischio Shatter (Rottura)
- **100% – 50% di vita utile:** Taglio fluido, ronzio pulito del motore (`SoundDef_Cutter_Hum_Optimal`), barra stress contenuta.
- **49% – 20% di vita utile:** Usura moderata; indicatore LED giallo sul mandrino.
- **< 20% di vita utile (Stato Critico):**
  - Spia LED rossa lampeggiante.
  - Forte stridio acuto metallico (`SoundDef_Cutter_Screech_Worn`).
  - Velocità di taglio ridotta del 40% (richiede più tempo di mantenimento al banco).
- **Penalità Mancata Manutenzione / Mismatch Testina:**
  - Se il giocatore taglia a 0% di usura o con testina sottodimensionata (es. Testina Standard su lente Acetato Tier 3), la probabilità di rottura lente (**$P_{\text{shatter}}$**) sale istantaneamente al **75%**.
  - **In caso di Shatter:** boato di vetro infranto (`SoundDef_Cutter_Shatter`), la lente grezza va distrutta (perdita economica del costo materia prima), mentre la montatura torna intatta nel vassoio.

### 2.3 Rack Magnetico 3D per Sostituzione Rapida
- Accanto al Lens Cutter è fissato un rack magnetico da banco con gli slot per le testine.
- **Interazione ad un click:** Cliccando sul mandrino della macchina la testina esausta viene espulsa nello slot vuoto del rack; cliccando su una testina nuova del rack, essa si innesta con un solido snap metallico (`SoundDef_Cutter_HeadSnap`).
- Le testine di scorta si ordinano dal Laptop Hub e arrivano negli scatoloni mattutini.

---

## 3. Customer AI: FSM, Memoria & Sensibilità al Prezzo

### 3.1 I 3 Archetipi Cliente

| Archetipo | Moltiplicatore Budget Max ($P_{\text{sug}}$) | Decadimento Pazienza Base | Comportamento Distintivo |
| :--- | :--- | :--- | :--- |
| **Risparmiatore** | $\le 1.15\times$ | $1.4\text{ unità/sec}$ (Molto paziente) | Controlla attentamente i prezzi; rifiuta rincari anche modesti; attende volentieri seduto. |
| **Standard** | $\le 1.35\times$ | $2.0\text{ unità/sec}$ (Equilibrato) | Tollerante sui tempi; accetta rincari moderati con lievi brontolii; lascia buone mance. |
| **Professionista** | $\le 1.80\times$ | $2.8\text{ unità/sec}$ (Frettoloso) | Budget elevato; compra sempre lenti top tier; richiede servizio celere al banco. |

### 3.2 FSM a 7 Stati del Cliente
```
[SpawnState]
     │
     ▼
[LobbyQueueState] ◄── Se libero, si siede (pazienza rallentata a 1.0 u/s)
     │
     ▼
[FrontDeskOrderState] ◄── Verifica Listino Prezzo vs Budget Archetipo
     ├── Se Prezzo > Budget ──► [ExitAngryState] (Rifiuto immediato, -5 XP)
     │
     ▼
[SnellenExamState] ◄── Se richiesta lente da vista (OD/OS)
     │
     ▼
[WaitingForGlassesState] ◄── Pazienza CONGELATA mentre il player taglia la lente
     │
     ▼
[CheckoutCashRegisterState] ◄── Pagamento Contanti o POS + Upsell Accessori
     │
     ▼
[ExitSatisfiedState] ◄── Incasso vendite + Mance + Reputazione XP
```

### 3.3 Matrice di Sensibilità al Prezzo (Pre-Service Gate al Banco)
La conformità del prezzo viene verificata **subito al bancone** prima di iniziare l'esame o il taglio lenti:
- **Super Affare ($P < 0.90 \times P_{\text{sug}}$):** Emote cuori / `$$$` verde; ripristino di +15 punti pazienza; bonus +5 XP a fine vendita.
- **Prezzo Equo ($0.90 \le P \le 1.00 \times P_{\text{sug}}$):** Smile verde; vendita standard (+10 XP).
- **Rincaro Accettato ($1.00 \times P_{\text{sug}} < P \le \text{Budget Max}$):** Emote goccia di sudore; penalità secca del −15% alla pazienza residua; vendita garantita al prezzo alto, ma **nessuna mancia** concessa.
- **Fuori Budget ($P > \text{Budget Max}$):** Emote rossa furiosa; rifiuto immediato e uscita (`ExitAngryState`) con malus ridotto (−5 XP invece di −15 XP).
- **Accessori come Upsell Semplificato:** Se l'accessorio ha prezzo di listino $\le P_{\text{sug}}$, il cliente ha una probabilità base del 40% di aggiungerlo spontaneamente al conto finale alla cassa; se $> P_{\text{sug}}$, viene ignorato senza malus.

---

## 4. Stazione Banco Cassa & Registratore

### 4.1 Meccanica a Doppio Canale
- **Contanti (~70% delle transazioni):** Interazione tattile al registratore.
- **Carta / Contactless POS (~30% delle transazioni):** Il cliente allunga la carta; il POS integrato mostra l'importo. Un click sul tasto verde di conferma emette il "bip" (`SoundDef_POS_Beep`) e conclude la transazione in 2 secondi.

### 4.2 Flusso Operativo Contanti (Zero Attrito Matematico)
1. Gli occhiali finiti vengono posati nel vassoio di consegna.
2. Il cliente poggia banconote e monete sul piatto cassa (`SoundDef_Cash_Drop`).
3. Click sul denaro per incassarlo: il cassetto si apre con un iconico *"KA-CHING!"* meccanico (`SoundDef_CashDrawer_KaChing`).
4. **Display a LED Verdi:** Mostra chiaramente:
   - `TOTALE: $XX.XX`
   - `RICEVUTO: $XX.XX`
   - `RESTO DOVUTO: $XX.XX` (calcolato e visibile istantaneamente; nessun calcolo mentale richiesto).
5. **Prelievo Tattile del Resto:**
   - Click sinistro sui tagli nel cassetto ($50, $20, $10, $5, $1 | 50¢, 25¢, 10¢) per comporre il resto.
   - Click destro per rimuovere un taglio errato.
   - Se il resto dato è insufficiente, il cliente chiede con gentilezza la differenza senza abbandonare il negozio.
6. **Stampa Scontrino:** Raggiunto il resto esatto, il pulsante *"Stampa Scontrino"* lampeggia verde; click per stampare con rumore termico (`SoundDef_Receipt_Print`) e congedare il cliente soddisfatto.

---

## 5. Mock-Up Schematici delle Interfacce Chiave

### 5.1 HUD Generale di Negozio (Visuale FPS)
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

### 5.2 Stazione Esame Snellen a 3 Fasi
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

### 5.3 Stazione Lens Cutter & Rack Testine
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

### 5.4 Stazione Banco Cassa & Registratore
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

### 5.5 Stazione Gestione Laptop Hub
```
+------------------------------------------------------------------------------------+
| LAPTOP HUB - OPTI-SHOP OS v2.4                 CASSA: $1,240 | REP: LIV. 3 (450 XP)|
+------------------------------------------------------------------------------------+
| [ 1. LISTINO PREZZI ] | [ 2. FORNITURE/STOCK ] | [ 3. FINANZE ] | [ 4. UPGRADE ]   |
+------------------------------------------------------------------------------------+
| TAB ATTIVO: LISTINO PREZZI ARTICOLI (Prezzi al pubblico)                           |
|                                                                                    |
| Categoria     Articolo          Costo Base   Prezzo Consigl.  Tuo Listino  Margine |
| ---------------------------------------------------------------------------------- |
| Montature     Plastica (T1)       $15.00         $45.00       [  $45.00  ] +$30.00 |
| Montature     Metallo (T2)        $35.00         $85.00       [  $85.00  ] +$50.00 |
| Montature     Acetato (T3)        $60.00        $160.00       [ $160.00  ]+$100.00 |
| Lenti         Clear (T1)          $10.00         $30.00       [  $32.00  ] +$22.00 |
| Lenti         Blue-Cut (T2)       $20.00         $55.00       [  $55.00  ] +$35.00 |
| Accessori     Spray Pulizia        $3.50         $12.00       [  $12.00  ]  +$8.50 |
|                                                                                    |
| [FEEDBACK DI MERCATO]: "Prezzi nella norma. Rischio abbandono clienti: BASSO (0%)" |
|                                                                                    |
+------------------------------------------------------------------------------------+
| [SALVA MODIFICHE LISTINO]    | [FORNITURE: Ordina Testine Cutter/Scatoloni Stock]  |
| CONTROLLI: [Tab] Cambia Scheda | [Esc/Tab] Chiudi Laptop                           |
+------------------------------------------------------------------------------------+
```

---

## 6. Bilanciamento Tempi di Servizio & Throughput

### 6.1 Tempi di Servizio per Richiesta
- **Tipo A (Montatura fashion / occhiali da sole):** 10–15 s
- **Tipo B (Riparazione al banco):** 15–20 s
- **Tipo C (Occhiali Sfera base):** 35–45 s
- **Tipo D (Occhiali Astigmatici 3 fasi):** 50–65 s
- **Tempo Medio Ponderato per Cliente:** $\approx 28\text{ s}$ a inizio gioco; $\approx 40\text{ s}$ nelle fasi avanzate.

### 6.2 Regole di Flusso della Fase Aperta (480 Secondi / 8 Minuti)
- **Target Clienti Serviti al Giorno:**
  - **Rep 1-2:** 12–15 clienti / giorno.
  - **Rep 3+:** 10–13 clienti / giorno (margini unitari molto più alti).
- **Store Hard Cap:** Massimo **4 clienti presenti contemporaneamente** nel negozio. Se il limite viene raggiunto, lo spawn di nuovi clienti viene congelato per evitare sovraffollamento e walkout ingiusti.
- **Sedute nel Lobby:** I clienti seduti godono di oltre 100 secondi di pazienza residua, garantendo che nessuno abbandoni il negozio durante il tempo di servizio del cliente precedente.

---

## 7. Matrice Feedback Audio & SoundDef

| ID SoundDef ScriptableObject | Canale Audio Mixer | Trigger Event | Tipo di Suono |
| :--- | :--- | :--- | :--- |
| `SoundDef_TrialLens_Insert` | `SFX_Stations/Snellen` | Inserimento lente nel Trial Frame | Click plastico/metallico deciso |
| `SoundDef_AxisDial_Detent` | `SFX_Stations/Snellen` | Scatto rotazione ghiera asse (10°) | Scatto meccanico a ruota dentata |
| `SoundDef_Focus_PerfectTone`| `SFX_Stations/Snellen` | Allineamento perfetto prescrizione | Jingle armonico cristallino |
| `SoundDef_Cutter_HeadSnap` | `SFX_Stations/Cutter` | Sostituzione testina su mandrino | Snap magnetico solido |
| `SoundDef_Cutter_Hum_Optimal`| `SFX_Stations/Cutter`| Taglio con testina efficiente | Ronzio continuo fluido e pulito |
| `SoundDef_Cutter_Screech_Worn`|`SFX_Stations/Cutter`| Taglio con testina <20% o mismatch | Stridio metallico acuto da attrito |
| `SoundDef_Cutter_Shatter` | `SFX_Stations/Cutter` | Rottura lente a stress critico | Fracasso secco di vetro infranto |
| `SoundDef_DoorBell_Chime` | `SFX_Ambience` | Ingresso nuovo cliente dal portone | Campanella da bottega classica |
| `SoundDef_CashDrawer_KaChing`|`SFX_Stations/CashRegister`| Incasso contanti al banco | Apertura a scatto *"KA-CHING!"* |
| `SoundDef_Coin_Pick` / `Bill_Pick`|`SFX_Stations/CashRegister`| Prelievo tagli dal cassetto | Tintinnio moneta / fruscio banconota |
| `SoundDef_POS_Beep` | `SFX_Stations/CashRegister`| Pagamento con carta contactless | Bip elettronico di approvazione |
| `SoundDef_Receipt_Print` | `SFX_Stations/CashRegister`| Completamento transazione | Sibilo ritmato stampante termica |
| `SoundDef_Order_Sent` | `SFX_UI` | Ordine forniture dal Laptop Hub | Whoosh di conferma invio |

