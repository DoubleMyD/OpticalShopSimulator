# P05-Cash-Register-Mechanics

- **Type:** `wayfinder:grilling`
- **Status:** Closed
- **Assignee:** Antigravity Agent
- **Blocks:** P06-Core-UI-Mockups

## Question

Come si svolge l'interazione manuale al registratore di cassa (raccolta banconote/monete del cliente, digitazione importo/resto, stampa scontrino e consegna) per risultare piacevole, ritmata e non noiosa?

## Resolution

1. **Doppia Modalità di Pagamento:**
   - **Contanti (~70% delle transazioni):** Interazione tattile completa con cassetto portamonete, scomparti banconote/monete e conteggio resto.
   - **Carta di Credito / Contactless POS (~30% delle transazioni):** Il cliente allunga la carta; il POS integrato sul bancone visualizza l'importo. Un click di conferma attiva il bip audio e la transazione si chiude in 2-3 secondi, offrendo un momento di respiro e ritmo rapido quando c'è coda.

2. **Flusso Contanti & Zero Attrito Matematico:**
   - Il cliente posa il denaro sul piattino cassa con sonoro metallico/carta.
   - Il click sul denaro apre il cassetto con un iconico *"KA-CHING / DING!"* meccanico.
   - Il display a LED verdi mostra chiaramente: **Totale**, **Ricevuto** e **Resto Dovuto** (es. `$15.00`) già calcolato, eliminando ogni calcolo mentale a carico del giocatore casual.
   - Il giocatore clicca sui tagli nel cassetto ($50, $20, $10, $5, $1 | 50¢, 25¢, 10¢); ogni click preleva e aggiorna il totale del resto preparato. Click destro per correggere un pezzo errato.
   - Se il resto è insufficiente, il cliente segnala con cortesia la cifra mancante senza abbandonare subito la cassa; se il resto è in eccesso, viene incassato con perdita economica per il giocatore.

3. **Stampa Scontrino & Chiusura:**
   - Raggiunto il resto esatto, il pulsante **"Stampa Scontrino"** lampeggia verde.
   - Click per stampare con animazione sonora *"bzz-bzz-tik"*.
   - Il cliente ritira scontrino, occhiali e resto, saluta ed entra in `ExitSatisfiedState`.

4. **Progressione & Upgrade Cassa nel Laptop Hub:**
   - Possibilità di acquistare migliorie al negozio:
     - *Terminale POS Wireless / Veloce:* Aumenta la percentuale di clienti paganti con carta (fino al 50%).
     - *Erogatore Resto Automatico (Smart Register):* Automatizza l'espulsione delle monete riducendo i click manuali per l'endgame ad alto volume.
