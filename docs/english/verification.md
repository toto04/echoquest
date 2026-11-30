# Verifica della versione inglese — 1 dicembre 2026

Implementazione disponibile nel checkout di lavoro `/tmp/echoquest-dynamic-story`.
La cartella principale e la cronologia Git non sono state modificate da questa
ripresa. Nessun nuovo commit, push, pull request, merge o deploy.

## Risultato

Selezione persistente Italiano/English nel menu profili, nelle impostazioni e
nel pannello di sviluppo. Traduzione dell'interfaccia, della narrazione, delle
istruzioni e delle risposte dei cinque capitoli; incluse diramazioni e varianti
senza soffio. Nomi inglesi: Maestro Baton, Puff, Lithos.

442 registrazioni sintetizzate con le tre voci esistenti. Nove cue derivati e un
alias portano a 452 clip inglesi utilizzati dal gioco: 439 riferimenti per scena
e 13 prompt in Resources. Sono conservati anche gli originali di montaggio.
Le scene mantengono gli ID e le regie condivise. Il cambio lingua riavvia la
scena, mantiene la pausa del menu e scarta le risposte vocali precedenti.

## Controlli eseguiti

- `python3 -m unittest discover -s tools -p 'test_*.py'`: **20 test passati**.
- `python3 tools/english_assets.py --check-audio`: **zero registrazioni mancanti**.
- Dry run ElevenLabs: **442 voci, zero file da registrare**.
- `tools/language_checks.cs`: **1.607 verifiche audio bilingui**, **623 verifiche
  su testi/regole**, **15 verifiche in Play mode**, tutte passate. Le prove
  comprendono selettore, pausa, arresto dell'audio vecchio, invalidazione delle
  risposte e cambi lingua rapidi nello stesso frame.
- Controlli preesistenti di profili, salvataggi, catalogo, progressi, interazioni
  e dinamiche: **284 verifiche passate** (67 + 13 + 21 + 151 + 32).
- `check_story_branches.py`: 27 battute, percorsi esclusivi e audio direzionali
  verificati. `check_story_continuity.py`: 586 elementi e 31 battute aggiornate
  coerenti con le fonti italiane.
- Tutte le **37 scene** rigenerate dal builder hanno i 439 riferimenti inglesi
  completi, senza riferimenti inglesi negli array italiani.
- Le nove sillabe inglesi hanno audio presente sugli attacchi previsti; i tre
  esempi durano 1,7 s. I conteggi usano la griglia a 100 BPM.
- Modello Vosk inglese caricato dalla libreria nativa; campioni temporanei
  ElevenLabs «Yes» e «No» riconosciuti da entrambi i riconoscitori. «Maybe»
  restituisce `[unk]` nel vincolato e `maybe` nel libero, quindi non è accettato.
- Build Linux locale con `bash tools/build_demo.sh linux --allow-dirty`:
  **Success**, Unity 6000.6.8f1. L'archivio include i modelli italiano e inglese.
- `git diff --check` per sorgenti e documentazione: passato. Il controllo
  completo segnala gli spazi che Unity serializza dopo campi vuoti `m_Name:`
  nelle scene rigenerate; i file YAML non sono stati corretti manualmente.

Archivio locale: `Builds/demo/echoquest_demo_linux_2026-12-01.zip` (circa 286 MB).
Il file BUILD_INFO indica correttamente la presenza di modifiche non committate.

I runner temporanei usati per eseguire i controlli in batch sono stati rimossi
dagli Assets. Le verifiche riutilizzabili rimangono in `tools/language_checks.cs`,
secondo il formato degli altri controlli del repository.

## Revisione del diff

Revisione con il workflow `find-bugs` su selezione e persistenza della lingua,
indicizzazione e riferimenti audio, testi, flusso di pausa, code del
riconoscitore, processi della guida vocale, generatori e installazione dei modelli.
Sono stati controllati anche manifest, tabelle generate e riferimenti delle scene.

La revisione ha individuato e corretto il caso di cambi lingua ripetuti nello
stesso frame: `Destroy` è differito, quindi viene disabilitato ogni vecchio
riconoscitore prima di crearne uno nuovo. Il test runtime conserva la regressione.
Il controllo di integrazione ha inoltre individuato e fatto aggiungere i prompt
brevi del primo capitolo assenti dal vecchio inventario inglese.

Checklist: injection e gestione segreti controllate (testo TTS passato come
argomento o base64, nessuna chiave nei file); limiti delle code e invalidazione
controllati; persistenza dei progressi preservata; nessun nuovo endpoint web,
SQL, autenticazione, autorizzazione, cookie, CSRF, XSS o primitiva crittografica.
Queste ultime categorie non sono applicabili al diff locale. I percorsi audio
sono determinati da ID del manifest, non da input del giocatore.

## Limiti verificabili soltanto su dispositivo

- Ascolto umano dell'inglese, della pronuncia dei nomi e del comfort in cuffia.
- Microfono reale, voce di un bambino, rumore della stanza e controller fisico.
- Esecuzione nativa su Windows/macOS e disponibilità delle voci di sistema.
  La selezione per lingua di Windows segue l'API documentata:
  https://learn.microsoft.com/en-us/dotnet/api/system.speech.synthesis.speechsynthesizer.selectvoicebyhints
- Nell'italiano rimane il segnaposto non verbale preesistente `p00_vent_01`
  («Ffffffffff...»), dichiarato «da registrare» nel CSV originale. Il controllo
  lo segnala esplicitamente; non esclude altri file mancanti. L'inglese ha il
  proprio audio per questa battuta.

Questi limiti non sono stati presentati come prove superate.

## Suggerimenti per la revisione Git

Branch suggerito: `feat/english-localisation`

Conventional Commit suggerito: `feat: localize EchoQuest in English`

Titolo PR suggerito: `Add complete English localisation for EchoQuest`

Descrizione pronta da copiare:

```markdown
Aggiunge la scelta persistente Italiano/English nel menu, nei settings e nei
controlli di sviluppo. Localizza i cinque capitoli, le diramazioni, i prompt e
l'interfaccia, con 442 registrazioni e cue parlati montati sulla griglia musicale.
Lithos mantiene il proprio nome; i nomi inglesi degli altri personaggi sono
Maestro Baton e Puff.

Il cambio lingua riavvia la scena mantenendo l'eventuale pausa e invalidando le
vecchie risposte vocali. I modelli Vosk sono separati per lingua; gli asset e i
progressi italiani rimangono disponibili. Non aggiunge dipendenze di localizzazione.

Verifica: 20 test Python, 1.607 controlli audio, 623 controlli di testi/regole,
15 controlli runtime e 284 controlli preesistenti passati; 37 scene rigenerate;
build Linux riuscita. Restano da effettuare ascolto umano, prova con microfono e
controller reali ed esecuzione su Windows/macOS. È documentato il segnaposto
italiano non verbale preesistente p00_vent_01.
```
