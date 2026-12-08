# P06-Core-UI-Mockups

- **Type:** `wayfinder:grilling`
- **Status:** Closed
- **Assignee:** Antigravity Agent

## Question

Quali sono i layout schematici (mock-up wireframe a rettangoli funzionali) per le schermate cardine del gioco: Esame Snellen, Lens Cutter & cambio testina, Banco Cassa & Registratore, HUD generale di negozio e Gestione Laptop Hub?

## Resolution

Tutti i layout sono stati definiti con struttura wireframe ASCII a blocchi funzionali e validati per immediatezza d'uso, coerenza visiva e target casual in prima persona:

### 1. HUD Generale di Negozio (Visuale FPS Esplorazione)
```
+------------------------------------------------------------------------------------+
| [REP LIV. 3] [=======>    ] 450/600 XP          FASE APERTO - 06:45 | CASSA: $1,240|
+------------------------------------------------------------------------------------+
|                                                                                    |
|                                  [ ( O ) ]                                         |
|                                   Pazienza                                         |
|                              +----------------+                                    |
|                              | NPC Cliente    |                                    |
|                              +----------------+                                    |
|                                                                                    |
|                                      +                                             |
|                                  Retino FPS                                        |
|                          [E] Interagisci con Banco                                 |
|                                                                                    |
+------------------------------------------------------------------------------------+
| OBIETTIVO: Servi il cliente al banco | Scatoloni in corsia: 2                      |
+------------------------------------------------------------------------------------+
```
- **Indicatori:** XP bar e Reputazione (in alto a sx), orologio fase e contanti (in alto a dx).
- **World-Space 3D:** Anello circolare pazienza sopra l'NPC con colore dinamico (Verde -> Giallo -> Rosso).
- **Interazione:** Reticolo con highlight outline e prompt contestuale (`[E]`, `[F]`).

---

### 2. Stazione Esame Snellen a 3 Fasi (Sfera -> Cilindro -> Asse)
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
| (Sfocatura DoF shader)        |                                                    |
+-------------------------------+----------------------------------------------------+
| [VALIGETTA LENTI SFERICHE]    | [LENTI CILINDRICHE]    | [GHIERA ASSE (0°-180°)]   |
| (+) ROSSO: [+0.50][+1.00]...  | (Rep 3+)               | Rotella Mouse / Drag:     |
| (-) BLU:   [-0.50][-1.00]...  | [ -0.25 ][ -0.50 ]...  |  <--  [ 70° ]  -->        |
+------------------------------------------------------------------------------------+
| CONTROLLI: [Click] Inserisci Lente | [E] Conferma Misura | [RMB] Esci dall'Esame   |
+------------------------------------------------------------------------------------+
```
- **Doppio Focus:** Tabellone ottotipico a sinistra (con effetto DoF shader per feedback immediato) e montatura di prova sull'NPC a destra.
- **Rastrelliera Cromaticamente Distinta:** Rosso (+) e Blu (-) a passi discreti; per astigmatici ghiera graduata a scatti di 10° con click meccanico.

---

### 3. Stazione Lens Cutter & Rack Testine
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
- **Rack Magnetico:** Click rapido per cambio testina con feedback usura immediato.
- **Stress Meter Integrato:** Barra visibile con warning rosso oltre il 75% per evitare rotture lenti.

---

### 4. Stazione Banco Cassa & Registratore (Front Desk Checkout)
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
- **Zero Attrito Matematico:** Visualizzazione esplicita di Totale, Ricevuto e Resto Dovuto.
- **Doppia Modalità:** Cassetto contanti tattile e terminale POS contactless veloce.
- **Espositore Upsell:** Accessori d'impulso acquistabili al volo dal cliente al banco.

---

### 5. Stazione Gestione Laptop Hub (Ufficio / Schermata Tabulare)
```
+------------------------------------------------------------------------------------+
| LAPTOP HUB - OPTI-SHOP OS v2.4                 CASSA: $1,240 | REP: LIV. 3 (450 XP)|
+------------------------------------------------------------------------------------+
| [ 1. LISTINO PREZZI ] | [ 2. FORNITURE/STOCK ] | [ 3. FINANZE ] | [ 4. UPGRADE ]   |
+------------------------------------------------------------------------------------+
|                                                                                    |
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
- **4 Schede Chiare:**
  1. *Listino Prezzi:* Regolazione prezzi al dettaglio, margine visualizzato, calcolo feedback di rischio abbandono.
  2. *Forniture/Stock:* Ordine scatoloni lenti/montature/accessori e ricambi testine cutter con consegna mattutina.
  3. *Finanze:* Resoconto giornaliero incassi, costi merci, mance e profitti netti.
  4. *Upgrade Negozio:* Acquisto mobili, arredi d'attesa, terminali cassa veloci e sabotaggi rivali.
- **Comandi:** `[Tab]` o click per navigare tra schede, `[Esc]` o `[Tab]` per tornare alla visuale FPS.
