# Scene alternative e ricordi di Sbuffo

Incremento italiano sul branch `feat/dynamic-story-caregiver`.

## Ambito e decisioni

Due scelte nuove creano scene diverse, poi tornano al viaggio principale:

- Percussioni, Scena 6: Sì lascia cominciare Sbuffo; No fa cominciare il bambino.
  Nel primo percorso si ascolta un soffio e si risponde liberamente; nel secondo
  i soffi cercano il passo del bambino, usando il comportamento adattivo esistente.
- Campanella, Scena 6: Sì inventa un saluto musicale libero; No propone due
  nascondigli sonori, a sinistra e a destra. Entrambe le attività sono sostenute
  dal Maestro, senza assegnare giudizi relazionali agli errori.
- Concerto, Scena 3: Sbuffo ricorda chi aveva cominciato nelle percussioni.
  La scelta della campanella rende disponibile un bonus diverso: un saluto
  con le campane di bambù oppure un nuovo nascondino della campanella.
  Ciascun bonus si può accettare con Sì o saltare con No. Il concerto e il
  finale rimangono comuni, anche se non esiste uno storico delle nuove scelte.

Le scelte restano eventi nascosti `choice:<id>:<ramo>`. Non si introducono
punteggi, classifiche, etichette buono/cattivo o nuovi formati di salvataggio.
La scelta della campanella assegna `bonus:bell-game` tramite la colonna
`sblocca_evento`, ora supportata anche dalle scelte. Il bonus personalizzato
sostituisce il duetto generico: al concerto non si accodano due inviti.
Lo stato e le condizioni usano `StoryDynamics` e la regia esistenti. Nessuna
nuova dipendenza. Il collegamento ai profili caregiver rimane un altro lavoro.

Le nuove sezioni t06/c06 precedono gli epiloghi e non rinumerano gli ID
esistenti. Le aggiunte del concerto sono in fondo alla Scena 3, prima della
scelta dello strumento. Ogni gruppo condizionato filtra anche interazioni e
convergenze; se lo storico manca, si ascolta il percorso originale.

## Audio

Stessi attori e impostazioni ElevenLabs della storia. Tutte le battute nuove
vengono registrate; nessuna riga viene consegnata con una voce segnaposto.
Le attività riusano accompagnamenti, percussioni, campanelle e campane a vento
già presenti. Il breve soffio di apertura riusa il campione di Sbuffo già
impiegato nel capitolo 2. Non si compone musica nuova.

## Criteri di verifica

- Ogni ramo ha battute proprie e almeno un'attività realmente diversa;
  non si ascoltano le righe del ramo escluso.
- La scelta aspetta un Sì/No; silenzio e pulsanti musicali non scelgono un ramo.
- I ricordi tardivi corrispondono al ramo effettivamente scelto; senza evento
  non si inventa un ricordo. Cambiare scelta sostituisce il vecchio evento.
- I due bonus esclusivi si possono accettare o saltare; tutti raggiungono
  la stessa scelta dello strumento e lo stesso finale.
- Errori, silenzio o salti di sviluppo non vengono presentati come bravura o
  cattiveria del bambino. La prova di localizzazione dà una risposta chiara
  anche quando il bambino non indovina dopo due tentativi.
- Voci, originali e metadata presenti; copioni, CSV e regia coerenti; vecchi ID
  conservati. Verifica runtime di rami, ricordi, assenza di storico e uscite.

La prova in cuffia dei nuovi dialoghi e quella completa con controller restano
necessarie per valutare interpretazioni, direzioni, durata e comfort.

## Verifiche eseguite

- 586 elementi nei copioni aggiornati; i 544 elementi precedenti conservano
  testo, ID, ramo e audio interni. Nessun rinumeramento delle battute esistenti.
- `tools/check_story_branches.py` verifica copione/CSV, voci e originali,
  esclusività dei bonus, domande dopo gli esempi e posizioni destra/sinistra.
  Passa anche il controllo della precedente revisione di continuità.
- Le 27 nuove registrazioni sono PCM16 mono a 44.100 Hz, non mute e senza
  saturazione. Le 25 voci della storia hanno i rispettivi originali; le due
  spiegazioni dei lati sono in Audio/Interazioni. Trascrizioni controllate,
  comprese le parole finali. Non è una valutazione umana del tono.
- Le scene sono generate tramite Unity: due nuove scene e rigenerazione dei
  capitoli 2, 3 e 5 per includere tutti gli audio. Metadata esistenti conservati.
- `StoryBranchesRuntimeChecks.Run`: 133 controlli passati sui quattro incroci
  percussioni/campanella, con accettazione e rifiuto del bonus per ciascuno,
  più il percorso senza storico. Verificati anche silenzio alla scelta,
  pulsanti estranei, gioco libero senza note, soffi adattivi, errori e relativa
  spiegazione, ritorno alla scelta comune dello strumento.

La prima prova ha evidenziato un errore del controllo quando ricaricava la
stessa scena: conservava il vecchio player. Il test ora aspetta `sceneLoaded`.
La verifica completa ha superato il limite CLI di 300 secondi ed è continuata
in background; il risultato finale è stato verificato esplicitamente:
`133 branch runtime checks passed`, senza errore registrato dal controllo.
Per eseguirla con attesa sufficiente usare `--timeout 600`.

- `StoryBranchesRuntimeChecks.RunState`: 10 controlli passati su sostituzione
  del ramo, unicità del bonus, snapshot serializzato, notifica completa al
  coordinatore del profilo e isolamento degli avanzamenti di sviluppo.
- Regressioni: 9 controlli del precedente duetto passati, 151 interazioni e
  32 dinamiche passati. Totale di questa verifica: **335 controlli C#**.
  Passati anche i quattro test Python delle pause.
- Build Linux completa riuscita: 37 scene, zero errori e zero avvisi nel report
  di questa build. Entrambe le nuove scene e tutte le 27 voci sono nel player,
  insieme a librerie binaurali e licenze; gli originali non sono inclusi.
  Le impostazioni temporanee della build sono ripristinate.

## Revisione e limiti

Rivisti i due sorgenti modificati (`StoryPlayer.Dynamics.cs` e il builder), i
nuovi copioni e la regia, i due strumenti di controllo e la documentazione.
I CSV, le scene e i metadata sono verificati attraverso parser, builder e
riferimenti Unity; i WAV tramite formato, livelli, trascrizioni e runtime.
Non emergono problemi sostanziali nella revisione. Non vengono introdotti
API pubbliche di rete, autenticazione, database, servizi o dipendenze nuovi.
Le modifiche allo stato sono in memoria e riusano gli eventi già serializzabili.

Restano da provare interpretazioni e comfort in cuffia, controller/microfono
fisici e player Windows/macOS. La build Linux riuscita non certifica questi
aspetti. Il collegamento al ramo caregiver deve includere anche le due nuove
sezioni nel catalogo dei checkpoint e conservare gli eventi delle scelte.

## Testo per la revisione

Branch esistente: `feat/dynamic-story-caregiver`.

Commit suggerito: `feat(story): add branching scenes and personalized concert bonuses`

Titolo PR suggerito: `Add playable story branches, delayed memories and voiced bonuses`

Descrizione pronta:

> Aggiunge due scene con scelte fra attività diverse nelle percussioni e nella
> campanella. Sbuffo ricorda la scelta delle percussioni al concerto; la scelta
> della campanella sblocca un saluto con il bambù oppure un nascondino sonoro,
> entrambi rimandabili. Il gioco personalizzato sostituisce il duetto generico
> quando disponibile, mantenendo un unico invito e lo stesso finale.
> Include 27 registrazioni italiane con gli attori esistenti, regia, scene e
> controlli. I 544 elementi precedenti mantengono le proprie identità e battute.
>
> Verifiche: 335 controlli C#, quattro test Python, corrispondenza copioni/voci,
> controlli audio e build Linux completa con 37 scene riusciti. Restano ascolto
> in cuffia, dispositivi fisici e Windows/macOS; persistenza caregiver separata.

Modifiche lasciate nel working tree per la revisione. Nessun commit, push,
PR, merge o deploy eseguito per questo incremento.
