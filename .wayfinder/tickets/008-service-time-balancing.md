# P07-Service-Time-Balancing

- **Type:** `wayfinder:task`
- **Status:** Closed
- **Assignee:** Antigravity Agent

## Question

Qual è il bilanciamento matematico del throughput clienti (durata fase aperta ~8-10 min vs durata media di ogni ciclo completo: accoglienza + Snellen + cutter + cassa) per assicurare un ritmo gratificante per il pubblico casual senza generare colli di bottiglia o code frustranti?

## Resolution

### 1. Durata delle Singole Attività per Tipologia di Richiesta

| Tipologia Richiesta | Flusso Operativo | Durata Stimata | Frequenza Rep 1-2 | Frequenza Rep 3+ |
| :--- | :--- | :--- | :--- | :--- |
| **Tipo A: Frame / Sunglasses** | Prelievo da scaffale -> Consegna vassoio -> Cassa | 10 - 15 s | 30% | 20% |
| **Tipo B: Riparazione Banco** | Mini-game riparazione (astina/nasello) -> Cassa | 15 - 20 s | 25% | 20% |
| **Tipo C: Occhiali Sfera Base** | Banco (prezzo) -> Snellen Sfera (OD/OS) -> Cutter -> Cassa | 35 - 45 s | 45% | 35% |
| **Tipo D: Occhiali Astigmatici** | Banco -> Snellen 3 fasi (Sfera/Cil/Asse) -> Cambio testina -> Cutter -> Cassa | 50 - 65 s | 0% (bloccato) | 25% |

- **Tempo Medio Ponderato per Cliente ($T_{\text{medio}}$):**
  - **Reputazione Livello 1-2:** $\approx 28\text{ secondi}$
  - **Reputazione Livello 3+:** $\approx 40\text{ secondi}$

---

### 2. Parametri della Fase Aperta (Open Shop Phase)

- **Durata Fase Aperta:** $480\text{ secondi}$ ($8\text{ minuti real-time}$) + Finestra di grazia di $60\text{ secondi}$ a orologio zero.
- **Clienti Target Serviti al Giorno:**
  - **Livello 1-2:** **12 - 15 clienti / giorno** (ritmo tranquillo, apprendimento stazioni).
  - **Livello 3+:** **10 - 13 clienti / giorno** (volume leggermente inferiore ma ordini più complessi e a margini quadruplicati: montature in metallo/acetato e lenti fotocromatiche).

---

### 3. Regole di Spacing, Spawn e Store Capacity (Anti-Frustrazione Casual)

1. **Cap Massimo di Contemporaneità (Store Hard Cap):**
   - Nel negozio possono essere presenti contemporaneamente al massimo **4 clienti** (1 servito al banco + fino a 3 in lobby).
   - Lo spawn si mette **automaticamente in pausa** se il negozio ha 4 clienti all'interno, evitando code interminabili e frustranti perdite di reputazione.
2. **Intervallo di Spawn Dinamico ($S_{\text{interval}}$):**
   - **Livello 1:** Spawn ogni $35 - 45\text{ secondi}$ (cadenza regolare).
   - **Livello 2:** Spawn ogni $30 - 40\text{ secondi}$.
   - **Livello 3+:** Spawn ogni $35 - 50\text{ secondi}$ (per dare respiro durante le misurazioni dell'asse astigmatico).
3. **Pazienza & Ergonomia Sedute:**
   - Clienti seduti: decadimento a $1.0\text{ u/s}$ ($100\text{ secondi}$ di autonomia).
   - Con 2 o 3 sedute collocate nel lobby dal giocatore, i clienti in attesa non rischiano mai l'esaurimento della pazienza durante il ciclo di servizio di chi li precede ($28 - 45\text{ secondi}$).
   - In `WaitingForGlassesState` la pazienza è congelata, azzerando lo stress del giocatore mentre opera al Cutter.

---

### 4. Proiezione Economica Giornaliera

- **Rep 1 (Start):** 12-14 clienti x scontrino medio ~$55 = **~$700 lordi** (Utile netto giornaliero ~$450).
- **Rep 3 (Mid Game):** 11-13 clienti x scontrino medio ~$150 + mance Perfect Fit = **~$1,800 lordi** (Utile netto giornaliero ~$1,200).
- **Rep 5 (End Game):** 10-12 clienti x scontrino medio ~$260 + mance = **~$2,800+ lordi** (Utile netto giornaliero ~$1,900), fornendo il flusso di cassa necessario per acquisire l'atto notarile del negozio rivale.
