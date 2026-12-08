# P08-Audio-SFX-Feedback-Loop

- **Type:** `wayfinder:research`
- **Status:** Closed
- **Assignee:** Antigravity Agent

## Question

Quali sono i feedback sonori essenziali (suoni fisici tattili, jingle di conferma, alert di errore e usura) necessari per comunicare chiaramente lo stato delle 5 stazioni chiave senza sovraccaricare l'interfaccia a schermo?

## Resolution

Tutti i feedback sonori sono stati mappati sull'architettura ScriptableObject esistente (`SoundDef`) e indirizzati attraverso i canali del mixer di Unity (`SFX_Stations`, `SFX_UI`, `SFX_Ambience`, `Voice_NPC`):

### 1. Stazione Esame Snellen (Routing: `SFX_Stations/Snellen`)
- `SoundDef_TrialLens_Insert`: Click plastico/metallico secco all'inserimento della lente nel Trial Frame.
- `SoundDef_TrialLens_Remove`: Click inverso di estrazione.
- `SoundDef_AxisDial_Detent`: Scatto meccanico della rotella graduata a scatti discreti di 10°.
- `SoundDef_Focus_PerfectTone`: Jingle armonico/cristallino a frequenza pura che risuona solo quando la combinazione è un *Perfect Fit* (indizio sonoro immediato senza guardare i numeri).
- `SoundDef_OccluderSlide`: Fruscio dello scorrimento meccanico dell'occlusore da OD a OS.
- `SoundDef_Voice_Feedback`: Voce borbottata / gibberish dell'NPC modulata per pitch (alto = contento/nitido, basso = deluso/sfocato).

---

### 2. Stazione Lens Cutter & Testine (Routing: `SFX_Stations/Cutter`)
- `SoundDef_Cutter_HeadSnap`: Snap magnetico/meccanico solido per aggancio e sgancio della testina dal rack 3D.
- `SoundDef_Cutter_Hum_Optimal`: Ronzio fluido e pulito del mandrino di taglio ad alta velocità (testina affilata e adatta al materiale).
- `SoundDef_Cutter_Screech_Worn`: Stridio acuto da attrito metallico che compare quando la testina è usurata (<20%) o sottodimensionata per il materiale (es. Plastica su Acetato).
- `SoundDef_Cutter_StressWarning`: Battito/pulsazione d'allarme ritmata quando lo stress supera il 75%.
- `SoundDef_Cutter_Shatter`: Fracasso sonoro di vetro infranto e stop brusco del motore (lente distrutta).
- `SoundDef_Cutter_Complete`: "Ping!" cristallino di completamento taglio con sfogo pneumatico di apertura camera.

---

### 3. Customer AI & Reazioni di Prezzo (Routing: `Voice_NPC` / `SFX_Ambience`)
- `SoundDef_DoorBell_Chime`: Campanella all'ingresso all'apertura porta quando entra un cliente.
- `SoundDef_Customer_Grumble`: Sbuffo/borbottio di scontento quando il prezzo al banco è maggiorato o la pazienza cala.
- `SoundDef_Customer_HappyChirp`: Verso allegro ed esclamativo quando il prezzo è un "Super Affare" o alla consegna degli occhiali.
- `SoundDef_Angry_Walkout`: Passo rapido pesante e porta sbattuta quando un cliente se ne va per rabbia o fuori budget.

---

### 4. Banco Cassa & Registratore (Routing: `SFX_Stations/CashRegister`)
- `SoundDef_Cash_Drop`: Tintinnio di monete e fruscio di banconote posate dal cliente sul piattino.
- `SoundDef_CashDrawer_KaChing`: Scatto a molla e campana metallica d'apertura del cassetto portamonete (*"KA-CHING!"*).
- `SoundDef_Coin_Pick`: Tintinnio squillante al click su uno scomparto moneta.
- `SoundDef_Bill_Pick`: Fruscio cartaceo al click su uno scomparto banconota.
- `SoundDef_POS_Beep`: "Bip" elettronico ad alta frequenza del terminale contactless per carta approvata.
- `SoundDef_Receipt_Print`: Ronzio meccanico ritmato *"bzz-bzz-tik"* della stampante termica.
- `SoundDef_Register_Buzzer`: Breve suono sordo di errore se si tenta di chiudere la transazione con resto insufficiente.

---

### 5. Laptop Hub & Ufficio (Routing: `SFX_UI`)
- `SoundDef_Laptop_KeyClick`: Click tattile da digitazione su tastiera.
- `SoundDef_Order_Sent`: "Whoosh" elettronico di conferma invio ordine forniture.
- `SoundDef_DailySummary_Stamp`: Timbro sonoro sordo ("Thump!") di validazione del bilancio giornaliero alla chiusura negozio.
