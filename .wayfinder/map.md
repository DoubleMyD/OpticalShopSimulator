# Map: Redesign GDD Optical Shop Simulator (Casual Audience)

## Destination

Un Game Design Document aggiornato e completo (o addendum formale al GDD_2) che specifica in dettaglio, per un pubblico casual, tutte le 5 aree chiave identificate:
1. Esame della vista Snellen a 3 fasi (Sfera, Cilindro, Asse)
2. Lens Cutter con consumo/usura testina e sostituzione
3. Customer AI: stati FSM, memoria interna, percezione esterna e modello di sensibilità al prezzo
4. Meccanica del registratore di cassa e pagamento manuale
5. UI Mock-up schematici delle schermate e stazioni chiave

## Notes

- **Target Audience:** Giocatori casual di simulatori gestionali/commerciali in prima persona.
- **Principi guida:** Tattilità, chiarezza visiva immediata, assenza di punizioni frustranti o formule matematiche complesse a carico del giocatore.
- **Skills da consultare:** `brainstorming`, `architecture-patterns`.
- **Regola Wayfinder:** Risolvere una decisione alla volta lungo la frontiera.

## Decisions so far

- [P01-Decision-Snellen-Sloppy-Tolerance](tickets/001-snellen-sloppy-tolerance.md): Se il giocatore blocca una lente non perfetta, il cliente accetta comunque gli occhiali ma con pagamento ridotto e senza bonus Perfect Fit.
- [P01-Snellen-3-Phases-Detailed-Flow](tickets/002-snellen-detailed-flow.md): Sequenza Trial Frame: OD poi OS. Sfera via valigetta (+/-) con feedback Snellen e battute NPC; per astigmatici (Rep 3+) Cilindro su Astigmatic Dial e Asse con ghiera rotante a scatti di 10° e click meccanico.
- [P02-Lens-Cutter-Head-Wear](tickets/003-lens-cutter-head-wear.md): 3 testine (Standard, Carburo, Diamante) abbinate ai 3 Tier; usura visibile con LED e stridio; 75% rischio shatter lente a usura zero o mismatch; cambio rapido click su rack 3D.
- [P03-Customer-FSM-And-Memory](tickets/004-customer-fsm-and-memory.md): 3 Archetipi (Risparmiatore, Professionista, Standard) con budget e pazienza dedicati; sensori ambientali (sedute, graffiti, scatoloni, listino); FSM a 7 stati con cassa integrata al banco.
- [P04-Customer-Price-Sensitivity](tickets/005-customer-price-sensitivity.md): Matrice a 4 fasce di prezzo con gate di verifica immediato al banco (Super Affare +15 pazienza/+5 XP, Equo, Rincaro −15% pazienza/no mancia, Fuori Budget walkout a −5 XP); accessori gestiti come upsell d'impulso se $\le P_{\text{sug}}$.
- [P05-Cash-Register-Mechanics](tickets/006-cash-register-mechanics.md): Doppia modalità Contanti (~70%) e Carta Contactless (~30%); display LED con resto dovuto esplicito; prelievo tattile monete/banconote e stampa scontrino; upgrade negozio dedicati.
- [P06-Core-UI-Mockups](tickets/007-core-ui-mockups.md): Layout completi wireframe ASCII per HUD FPS, Esame Snellen a 3 fasi, Lens Cutter & rack testine, Banco Cassa & Registratore e Gestione Laptop Hub a 4 schede.
- [P07-Service-Time-Balancing](tickets/008-service-time-balancing.md): Throughput orario di 10-15 clienti/giorno su ciclo 8 minuti; tempi medi 28s (Rep 1-2) e 40s (Rep 3+); cap a 4 clienti contemporanei per azzerare lo stress da coda.
- [P08-Audio-SFX-Feedback-Loop](tickets/009-audio-sfx-feedback-loop.md): Mappatura completa SoundDef e canali mixer per feedback tattili (click lenti, ghiera asse, ronzio/stridio cutter, Ka-ching cassa, bip POS, campanella e borbottii).

## Frontier (Takeable Now)

*(Nessun ticket aperto: la frontiera ha raggiunto la Destination!)*

## Blocked Tickets

*(Nessun ticket bloccato)*

## Not yet specified

*(Tutti gli elementi della mappa sono stati specificati e risolti)*

## Out of scope

- Simulazione medica/oftalmologica realistica (calcoli diottrici manuali, formule fisiche ottiche).
- Mini-giochi basati su riflessi twitch/action che contrastino con la natura rilassante del genere casual simulator.
