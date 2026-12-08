# P01-Snellen-3-Phases-Detailed-Flow

- **Type:** `wayfinder:grilling`
- **Status:** Closed
- **Assignee:** Antigravity Agent
- **Blocks:** P02-Lens-Cutter-Head-Wear

## Question

Come si articola nei dettagli il flusso operativo a 3 fasi dell'esame della vista (Sfera -> Cilindro -> Asse) per OD e OS, inclusi controlli input, feedback visivi/sonori, tolleranze di punteggio e progressione tra livelli?

## Resolution

1. **Trial Frame & Valigetta a rastrelliera:** L'esame si svolge in prima persona davanti all'NPC dotato di Trial Frame con occlusore. La valigetta ha scomparti cromatici ben distinti: Rosso (+) e Blu (-) a passi discreti (0.50 D / 1.00 D).
2. **Fase 1 (Sfera):** L'NPC fornisce un indizio iniziale ("Vedo male da lontano"). Inserendo la lente, il tabellone Snellen sfoca o si nitidizza. L'NPC reagisce subito con battute di feedback comprensibili ("Peggiorato", "Meglio, ma serve più forte", "Troppo forte", "Perfetto"). Conferma con `[E]`.
3. **Fase 2 (Cilindro - solo Rep 3+):** Il tabellone ruota mostrando l'Astigmatic Clock Dial a 12 ore con linee sdoppiate. Il giocatore inserisce una lente cilindrica dalla rastrelliera inferiore finché tutte le linee appaiono ugualmente nere e uniformi. Conferma con `[E]`.
4. **Fase 3 (Asse - solo Rep 3+):** Ghiera graduata 0°-180°. Con mouse wheel o drag si ruota la lente a scatti di 10° con click meccanici. All'allineamento con l'angolo corretto (±5°), la distorsione scompare del tutto e l'NPC esulta. Conferma con `[E]`.
5. **OD -> OS & Chiusura:** Completato l'occhio destro, l'occlusore scivola a sinistra e si ripete OS con valori vicini. A fine test viene generata la prescrizione virtuale `CustomerRequest` (con flag `PERFECT FIT` se entrambi gli occhi sono centrati al 100%, premiando con +50% mancia/XP).
