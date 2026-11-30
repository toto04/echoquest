# Italiano e inglese: piano di localizzazione

Stato: pianificazione, 30 novembre 2026. Richiesta: rendere selezionabili italiano
e inglese per tutti e cinque i capitoli. L'italiano esistente resta disponibile.

## Evidenze

- I cinque capitoli hanno sequenze CSV, regie condivise e audio indicizzati per ID.
- `StorySceneBuilder` assegna i clip alle scene; `StoryPlayer.IndexClips` usa il nome
  del file come chiave. Due audio con lo stesso nome in cartelle diverse oggi si
  sovrascriverebbero nell'indice: la selezione deve precedere l'indicizzazione.
- Non esiste ancora il menu audio generale pianificato in `storie-e-capitoli.md`.
- Le voci attuali sono Antonio Farina (Maestro), Corrado Noventa (Narratore),
  Luca Brasi (Vento). Sono stati generati tre campioni inglesi con gli stessi
  voice ID e `eleven_v4`; la generazione è riuscita. Accento e qualità non sono
  ancora stati valutati da un ascoltatore.
- ElevenLabs consente l'uso delle voci nelle lingue supportate, ma avverte del
  possibile mantenimento dell'accento originale:
  https://elevenlabs.io/docs/help-center/troubleshooting/why-does-my-voice-change-accent-or-language

## Comportamento proposto

Scelta persistente Italiano/English prima dell'avvio della storia. La scelta
si deve poter compiere con controller e tastiera, con istruzioni parlate nelle
due lingue; un controllo nel pannello debug permette la selezione all'adulto.
Cambiare lingua durante una scena la riavvia nella nuova lingua, dopo aver
fermato audio, microfono e risultati in coda. Non serve duplicare le scene.

La lingua riguarda narrazione, istruzioni, domande, risposte, varianti senza
soffio, richiesta di ripetere e conteggi parlati incorporati nelle musiche.
Musiche prive di parole, effetti, ID e regole di gioco si condividono.
Istruzioni per le dita e nomi delle note richiedono un adattamento coerente,
non una traduzione meccanica. Le descrizioni restano adatte a bambini ciechi.

## Passi e verifiche

1. **Voci e lessico.** Ascoltare i tre campioni; stabilire se mantenere le voci,
   l'accento desiderato e i nomi inglesi dei personaggi. Non registrare tutto il
   copione prima di questa scelta. Preparare un glossario di strumenti, dita,
   note e comandi; contare caratteri e varianti da sintetizzare.
2. **Selezione e una scena completa.** Conservare ID e regia; aggiungere testi
   inglesi e riferimenti audio separati per lingua, filtrati prima degli indici.
   Aggiungere selezione parlata persistente, poi verificare una scena con una
   domanda, un ramo, una ripetizione e una variante senza soffio in entrambe
   le lingue. Nessun ripiego silenzioso su audio italiano in una scena inglese:
   la copertura incompleta impedisce di dichiarare pronta quella lingua.
3. **Cinque capitoli.** Tradurre i copioni mantenendo ID, rami e azioni; generare
   i CSV con la pipeline esistente. Estendere lo strumento ElevenLabs con una
   destinazione e un manifest per lingua, evitando di sovrascrivere l'italiano.
   Registrare per lotti riprendibili, poi adattare pause e conteggi musicali.
   Verificare copertura delle battute e corrispondenza fra testo, speaker e ID.
4. **Yes/No offline.** Installare un modello inglese separato, selezionato con
   la lingua, e riconoscere yes/no con lo stesso percorso dei pulsanti. Scartare
   risultati della lingua precedente. Testare risposte valide, estranee, silenzio,
   pause, cambio lingua e modello mancante. Pulsanti sempre funzionanti.
5. **Verifica completa.** Compilazione Unity; controlli di riferimenti mancanti,
   copertura audio, rami, transizioni fra capitoli e conteggi sul beat in entrambe
   le lingue. Prove di ascolto con un anglofono e prove reali al microfono.

## Copione inglese preparato

La bozza completa e il manifest di registrazione sono in [english/](english/README.md):
390 registrazioni inglesi, piu tre prompt italiani per il selettore bilingue.
I nuovi testi non sono ancora stati sintetizzati o collegati alle scene.

## Decisioni ancora aperte

- Accettabilità delle tre voci inglesi e preferenza d'accento.
- Nomi dei personaggi in inglese, da fissare prima della registrazione estesa.

Non sono ancora implementati selettore, traduzioni complete o modello vocale
inglese. I campioni sono prove, non audio già collegati al gioco. Nessuna nuova
dipendenza di localizzazione è necessaria per questa struttura.
