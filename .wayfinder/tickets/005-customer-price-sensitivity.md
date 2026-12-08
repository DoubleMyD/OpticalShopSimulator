# P04-Customer-Price-Sensitivity

- **Type:** `wayfinder:grilling`
- **Status:** Closed
- **Assignee:** Antigravity Agent
- **Blocks:** P05-Cash-Register-Mechanics

## Question

Come reagisce formalmente il cliente casual alle variazioni di prezzo dei listini applicate dal giocatore nel Laptop Hub (probabilità di acquisto, reazioni emotive, impatto sulla pazienza e sulla reputazione del negozio)?

## Resolution

1. **Momento di Valutazione (Pre-Service Gate al Front Desk):**
   - La verifica del prezzo avviene istantaneamente al bancone (`FrontDeskOrderState`) non appena il cliente formula la richiesta di occhiali.
   - Se il prezzo totale impostato a listino (Montatura + Lente) supera il budget massimo dell'archetipo (*Risparmiatore* $1.15\times$, *Standard* $1.35\times$, *Professionista* $1.80\times$ rispetto al prezzo consigliato $P_{\text{sug}}$), il cliente rifiuta subito l'ordine ed esce (`ExitAngryState`).
   - Lo slot del banco viene liberato immediatamente senza sprecare tempo su esami o taglio lenti; la penalità di reputazione è minima (−5 XP invece dei −15 XP da abbandono per pazienza esaurita).

2. **Matrice delle 4 Fasce di Prezzo & Feedback Emotivo:**
   - **Super Affare ($P < 0.90 \times P_{\text{sug}}$):** Accettazione entusiasta con emote Cuori / `$$$` verde (*"Prezzo incredibile! Lo prendo al volo!"*). Recupero istantaneo di +15 punti di pazienza; bonus reputazione +5 XP a fine servizio.
   - **Prezzo Equo ($0.90 \le P \le 1.00 \times P_{\text{sug}}$):** Accettazione tranquilla con smile verde (*"Prezzo onesto e trasparente"*). Nessuna variazione su pazienza o XP base (+10 XP standard).
   - **Rincaro Accettato ($1.00 \times P_{\text{sug}} < P \le \text{Budget Max}$):** Accettazione con brontolio ed emote goccia di sudore (*"Un po' caro rispetto ad altri negozi..."*). Penalità secca immediata del −15% sulla barra di pazienza residua; vendita a prezzo maggiorato garantita, ma nessun bonus mancia anche in caso di Perfect Fit.
   - **Fuori Budget ($P > \text{Budget Max}$):** Rifiuto istantaneo con faccina rossa furiosa (*"Che furto! Me ne vado!"*), uscita immediata e −5 XP.

3. **Accessori come Upsell al Banco Cassa:**
   - Gli accessori (spray, panni microfibra, custodie) non bloccano mai l'ordine principale e non generano rabbia.
   - Logica semplice casual: se l'accessorio esposto/offerto ha un prezzo di listino $\le P_{\text{sug}}$, il cliente ha una probabilità fissa (40%) di aggiungerlo spontaneamente come acquisto d'impulso allo scontrino finale; se il prezzo è $> P_{\text{sug}}$, il cliente ignora semplicemente l'upsell senza lamentele.
