# P03-Customer-FSM-And-Memory

- **Type:** `wayfinder:grilling`
- **Status:** Closed
- **Assignee:** Antigravity Agent
- **Blocks:** P04-Customer-Price-Sensitivity

## Question

Quali sono gli stati finiti (FSM) del cliente, quali dati interni persistono nella sua memoria (pazienza, prescrizione, budget, tolleranza attesa) e quali informazioni esterne dell'ambiente di gioco percepisce durante la sua visita?

## Resolution

1. **Memoria Interna & Archetipi Cliente:**
   - 3 Archetipi:
     - Risparmiatore: budget rigido (<=1.15x suggerito), pazienza alta (decadimento 1.4 u/s).
     - Professionista/Frettoloso: budget alto (<=1.80x suggerito), pazienza breve (decadimento 2.8 u/s).
     - Standard: valori medi (<=1.35x suggerito, decadimento 2.0 u/s).
   - Dati memorizzati: tipo di richiesta (CustomerRequest), misurazioni OD/OS, flag PerfectFit, budget effettivo, contante posato sul banco.
2. **Percezione Esterna:**
   - Ricerca e stato poltrone libere nel lobby.
   - Listino prezzi attivo nel Laptop Hub per la verifica di conformità con il budget.
   - Moltiplicatori ambientali: graffiti esterni (1.5x) e scatoloni in corsia (1.2x).
   - Orologio di chiusura negozio e fine finestra di grazia (60 sec).
3. **Macchina a Stati Finiti (7 Stati):**
   - SpawnState -> LobbyQueueState (seduto o in piedi) -> FrontDeskOrderState -> [SnellenExamState se esame necessario] -> WaitingForGlassesState (o RepairState) -> CheckoutCashRegisterState (cassa integrata al banco) -> ExitSatisfiedState / ExitAngryState.
