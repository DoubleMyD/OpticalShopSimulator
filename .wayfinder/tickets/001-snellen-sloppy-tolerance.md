# P01-Decision-Snellen-Sloppy-Tolerance

- **Type:** `wayfinder:grilling`
- **Status:** Closed
- **Assignee:** Lead Designer

## Question

Come deve reagire il gioco se il giocatore blocca un valore non perfettamente calibrato durante l'esame della vista Snellen (Sfera, Cilindro o Asse)?

## Resolution

Se il giocatore blocca una lente o un valore non perfetto (ma entro la tolleranza minima di accettabilità):
1. La prescrizione generata registra i valori misurati dal giocatore.
2. Il cliente accetta comunque gli occhiali prodotti, evitando il vicolo cieco del fallimento o della frustrazione da blocco.
3. **Conseguenza economica:** Nessun bonus "Perfect Fit", e il pagamento finale dell'NPC viene ridotto in proporzione all'imprecisione della misura (rispecchiando la decisione D18 del GDD originale).

