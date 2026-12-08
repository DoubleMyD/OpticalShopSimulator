# P02-Lens-Cutter-Head-Wear

- **Type:** `wayfinder:grilling`
- **Status:** Closed
- **Assignee:** Antigravity Agent
- **Blocks:** P03-Customer-FSM-And-Memory

## Question

Come si implementa il sistema di usura delle testine di taglio del Lens Cutter, la correlazione tra tipo di materiale/lente e tipo di testina, e quali penalità (rottura lente, rallentamento, costi) scattano in caso di mancata sostituzione?

## Resolution

1. **3 Testine & Matrice Materiali:**
   - Testina Standard (Acciaio, Tier 1): Clear / Plastica (15 tagli utili, ricambio $15). Sblocco L1.
   - Testina Carburo (Rinforzata, Tier 2): Blue-Cut / Metallo (12 tagli utili, ricambio $35). Sblocco L2.
   - Testina Diamantata (Tier 3): Fotocromatiche / Acetato (10 tagli utili, ricambio $65). Sblocco L3.
2. **Feedback di Usura (Verde -> Giallo -> Rosso):**
   - 100%-50%: Taglio regolare e fischio pulito.
   - 49%-20%: Usura moderata.
   - <20% (Rosso): Stridio metallico, fumo grigio, velocità di taglio ridotta del 40%.
3. **Penalità Mancata Manutenzione / Mismatch:**
   - Tagliare a 0% di vita utile o con testina sottodimensionata (es. Standard su Acetato) alza la probabilità di rottura lente (P_shatter) al 75%.
   - In caso di shatter: la lente grezza viene distrutta con rumore di rottura, la montatura torna al giocatore; perdita di tempo e materia prima.
4. **Interazione Tactile Click:**
   - Rack magnetico 3D accanto alla macchina: click sul mandrino sgancia la testina attiva nello slot; click su una testina del rack la innesta con snap sonoro.
   - Testine di scorta ordinabili via Laptop Hub tab Forniture.
