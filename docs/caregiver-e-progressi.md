# Area caregiver, progressi e scelta dei capitoli

30 novembre 2026. **Implementato nel working tree; verifica su build e dispositivi reali ancora da completare.**
Completa il piano di [storie e capitoli](storie-e-capitoli.md), che resta la fonte per
la struttura narrativa.

## Stato e lavoro rimanente

Sono presenti profili locali, preferenze voce e testo grande, checkpoint di inizio scena,
prerequisiti dei cinque strumenti, riprese e repliche, menu viola/albicocca e schermata
«In ascolto». I controlli automatici registrati coprono 65 casi su modello, salvataggi
e catalogo e 20 in Play mode, inclusi pausa/ripresa ed esclusione dei comandi dev dai progressi.

Prima di considerare pronta la versione per l'uso:

- Produrre build desktop aggiornate con la pipeline esistente e provarle fuori dall'Editor;
  i test in Play mode non verificano l'avvio di una build distribuita.
- Provare con Narrator su Windows e VoiceOver su macOS il percorso completo senza mouse:
  primo profilo, preferenze, scelta capitolo, avvio e pausa. Su Linux verificare la guida
  vocale locale, inclusa l'indicazione quando il sintetizzatore manca.
- Verificare con controller fisico, microfono e cuffie l'intero percorso narrativo,
  entrambi gli ordini tamburo/campanella, riavvio dell'app e ripresa di una replica.
- Completare la revisione dei casi di errore: un profilo recuperato dal backup è oggi
  consultabile in sola lettura e il ripristino del file richiede ancora un intervento esterno.
- Il catalogo supporta più storie, ma la schermata mostra attualmente la prima. Il selettore
  fra storie e il quaderno delle canzoni restano un incremento successivo.

## Decisioni confermate

- **Gioco e audio sul PC:** il PC esegue EchoQuest in Unity; le cuffie sono collegate
  al PC, con cavo oppure Bluetooth.
- **ESP32-C6 come controller fisico:** pulsanti, movimento e vibrazione, collegato
  al PC via Bluetooth. Il gioco non viene trasferito sull'ESP.
- **Area caregiver desktop:** integrata nell'app esistente sullo stesso PC del gioco.
- **Più profili locali:** ciascun bambino conserva progressi, scelte e impostazioni propri.
- **Modalità dev e build desktop da preservare:** mantenere gli strumenti di sviluppo
  attuali e verificare che il progetto continui a compilare e produrre le build desktop.

La precedente interpretazione di un gioco autonomo sull'ESP è superata dal chiarimento
dell'utente: Unity rimane il motore del gioco anche quando si usa il controller fisico.

## Obiettivo e stato attuale

Il caregiver prepara il gioco e sceglie le modalità adatte al bambino. Il bambino
può continuare la propria avventura, scegliere un capitolo disponibile e rigiocare
quelli completati. Progressi e impostazioni sopravvivono alla chiusura del gioco.

Situazione precedente all'implementazione (contesto del piano):

- Il gioco è già in Unity, con pipeline di build desktop Linux/macOS/Windows.
- Il piano narrativo prevede storie, capitoli per strumento e scene interne ai capitoli.
- `StoryPlayer.PlayedChapters` è un insieme statico: si perde alla chiusura e viene
  aggiornato all'avvio del capitolo, non al suo completamento.
- Registro del pianoforte e destinazione del prossimo capitolo sono anch'essi statici.
- Le risposte vocali Sì/No esistono nel pannello di debug, con riconoscimento locale
  desktop. I pulsanti restano disponibili. Vedi [risposte a voce](risposte-a-voce.md).
- Il soffio reale nel microfono del controller è ancora da implementare.
- Il pannello di debug permette salti e avanzamenti forzati: non può certificare
  automaticamente che il bambino abbia completato un capitolo.

## Granularità e ripresa

1. **Granularità confermata:** i capitoli selezionabili corrispondono agli strumenti;
   le scene interne sono punti di ripresa, selezionabili anche durante l’ascolto dopo
   la richiesta successiva descritta sotto.
2. **Comportamento implementato:** ripresa dall'inizio della scena, con stato narrativo
   salvato al suo ingresso. Le scelte della replica non sovrascrivono il percorso principale.

Le sezioni seguenti conservano i requisiti e le tappe del piano; lo stato di verifica
è riepilogato sopra e non implica che le prove manuali siano già concluse.

## Comportamento proposto

### Flussi

1. Il caregiver apre l'area dedicata, crea o seleziona il profilo locale, controlla
   controller e microfono e imposta le modalità. Avvia quindi il menu del bambino.
2. Il bambino sceglie «Continua» oppure una storia e un capitolo. Il menu è utilizzabile
   tramite audio, tastiera, mouse o lettore di schermo; l'adulto ha anche una
   rappresentazione a schermo. Il controller serve solo a giocare: il menu lo ignora
   (decisione del 2 dicembre 2026, dopo la prova con il prototipo ESP32-C3).
3. Un capitolo bloccato spiega cosa manca per sbloccarlo. Un capitolo in corso offre
   «Riprendi» e «Ricomincia»; uno completato offre «Rigioca».
4. Alla pausa o all'uscita il gioco conserva l'ultimo punto di ripresa valido.
   Dopo il riavvio ripete il contesto necessario e la consegna dell'esercizio.
5. Aprire l'area caregiver durante una sessione mette in pausa audio e microfono.
   Il cambio profilo avviene dopo aver salvato e chiuso la sessione corrente.

### Requisiti e criteri di accettazione

| ID | Proposta | Prova che la dimostra |
|---|---|---|
| CP-01 | Preferenza «Risposte Sì/No a voce» persistente; voce disattivata = nessun ascolto. Narratore sempre udibile. Pulsanti sempre disponibili. | Disattivare, chiudere, riaprire e rispondere con pulsanti; nessuna cattura microfono. |
| CP-02 | Preferenza richiesta distinta dalla disponibilità reale del microfono. Problemi spiegati al caregiver senza impedire il gioco. | Microfono assente/permesso negato: indicazione chiara, domanda risolvibile con pulsanti. |
| CP-03 | Stati: bloccato, disponibile, in corso, completato. Entrare in un capitolo non equivale a completarlo. | Avviare e interrompere il pianoforte: tamburo e campanella restano bloccati. |
| CP-04 | Prerequisiti basati sui capitoli completati, secondo il piano narrativo esistente. | Pianoforte completato apre tamburo e campanella; uno solo dei due non apre il flauto; entrambi lo aprono; flauto apre concerto. |
| CP-05 | Ripresa da un punto stabile all'inizio di scena o esercizio, con consegna e stato narrativo coerenti. | Interrompere durante parlato, scelta e prova ritmica; riavviare senza saltare attività né perdere le scelte già consolidate. |
| CP-06 | Rigiocare non cancella completamenti o sblocchi. Conservare separatamente l'eventuale tentativo di replica in corso. | Completare, rigiocare e interrompere: il capitolo rimane completato e i successivi disponibili. |
| CP-07 | Menu audio e selezione a schermo applicano le stesse regole. Nessun bisogno di leggere lo schermo per giocare. | Percorso completo con schermo non consultato: continua, seleziona, ascolta un blocco, rigioca. |
| CP-08 | Profili locali con progressi, scelte e preferenze separati. | Creare due profili con lo stesso soprannome ma ID distinti; alternarli e riaprire: nessun trasferimento di progressi o preferenze. |
| CP-09 | Errore di salvataggio visibile; recupero senza cancellazione silenziosa dei progressi. | Simulare file corrotto e scrittura fallita; verificare recupero backup e segnalazione. |
| CP-10 | Modalità dev attuale, strumenti di debug e build desktop restano funzionanti. | Eseguire i controlli runtime pertinenti, provare i comandi dev attuali e costruire i profili desktop con la pipeline esistente; verificare anche il percorso con controller fisico. |

Le modalità «con soffio» e movimento avranno impostazioni soltanto quando disponibili.
Lingua, mix audio avanzato e report per terapeuti richiedono un proprio ambito.
La richiesta successiva del 30 novembre aggiunge difficoltà modificabile durante il
gioco e conseguenze narrative: vedere [il piano dedicato](scelte-difficolta-audio-spaziale.md).
Quel documento estende questo piano, senza indicare le nuove funzioni come già implementate.
Per la prima versione si propone di lasciare fuori account, cloud, controllo remoto,
sblocco manuale dei capitoli e cancellazione dei profili dall'interfaccia.

## Proposta tecnica

### Responsabilità e dati

- **PC:** esecuzione Unity, riproduzione audio nelle cuffie collegate al PC, area
  caregiver, archivio locale dei profili e relativi salvataggi. Il microfono usato per
  le risposte Sì/No resta quello supportato dall'integrazione desktop attuale.
- **Controller ESP32-C6:** firmware per input, movimento e vibrazione. Questa funzione
  non richiede di spostare storie, profili, audio o riconoscimento vocale sul controller.
- **Dispositivi e preferenze:** collegamento controller e uscita audio appartengono al PC;
  la preferenza «Risposte Sì/No a voce» appartiene al profilo del bambino.
- **Profili:** ID locale stabile generato dall'app, distinto dal soprannome visualizzato;
  creazione e selezione nell'area caregiver. Il nome non identifica il file di salvataggio.
  Primo avvio senza profili: crearne uno prima di iniziare il percorso del bambino.
- **Catalogo delle storie:** ID stabili di storia e capitolo, contenuti e scena di ingresso,
  prerequisiti, punti di ripresa espliciti. Nessuna rinomina degli ID audio esistenti.
  Validazione di ID duplicati, riferimenti mancanti e cicli fra prerequisiti.
- **Progressi persistenti:** versione del formato; ID profilo; preferenze;
  capitoli completati; checkpoint per capitolo; ultima attività; scelte narrative già
  consolidate e strumenti/pezzi ottenuti. Non registrare voce o trascrizioni nei salvataggi.
- **Sessione di gioco:** tentativo corrente, ramo narrativo e scelte provvisorie.
  Il checkpoint include lo stato necessario a riascoltare la consegna senza ricostruire
  suoni già terminati. Una replica può cambiare le proprie scelte senza sovrascrivere
  le scelte consolidate del percorso principale: politica proposta da confermare.
- **Regole di progressione:** funzione comune a menu, area caregiver e passaggi automatici.
  Disponibilità calcolata dal catalogo e dai completamenti, senza salvare un secondo
  elenco di sblocchi che potrebbe diventare incoerente.
- **Lettore esistente:** mantiene audio e interazioni; segnala punti di ripresa e fine
  effettiva del capitolo. Il coordinamento della progressione usa tali segnali.
  I salti di debug non assegnano completamenti al profilo del bambino.
- **Modalità dev:** mantenere overlay, avvio delle scene e input di prova attuali;
  usare uno stato di sessione di test separato dai salvataggi dei bambini. Aprire una
  scena o forzare un risultato dal debug non deve scrivere nei loro progressi. Il
  gioco avviato dal percorso caregiver utilizza invece il profilo locale selezionato.

### Salvataggio e recupero

Proposta: un file JSON locale per profilo, con gli strumenti già disponibili in Unity, senza nuove
dipendenze né server. Usare `Application.persistentDataPath` con identità dell'app stabile;
la [documentazione Unity](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/application/persistentdatapath)
descrive la cartella persistente e le differenze tra piattaforme. La documentazione è
stata consultata tramite Context7; il servizio ha segnalato documentazione corrente,
senza garantire un'istantanea specifica della versione 6000.6.

Salvare a ogni checkpoint, scelta consolidata, completamento e modifica preferenze;
non affidarsi soltanto alla chiusura dell'app. Scrivere prima un temporaneo, validarlo,
conservare una copia valida precedente e sostituire il file principale con una procedura
verificata su ciascun OS target. Un solo processo scrivente per profilo nella prima versione.
Un salvataggio fallito mantiene lo stato in memoria e segnala che non è ancora persistito.

File assente: primo avvio. File corrotto: conservarlo, tentare backup, spiegare il problema
se non recuperabile senza inizializzare silenziosamente un nuovo percorso. Versione futura
sconosciuta: non sovrascrivere. Migrazioni future esplicite e provate su copie del file.
Gli stati statici attuali non sono un salvataggio da migrare; nessuna lettura retroattiva
di una vecchia sessione già chiusa. Aggiornamenti ai contenuti conservano gli ID e validano
i checkpoint: se un punto non esiste più, ripresa dall'inizio del capitolo con avviso.

### Integrazione nel repository

- `Scripts/Story/StoryPlayer.cs`: oggi contiene avvio, fine, `PlayedChapters`, registro
  e scelta del prossimo capitolo; è il principale punto di integrazione.
- `StoryPlayer.Control.cs`: offre salti e ripartenze; verificare ripristino dello stato
  narrativo e dei letti sonori prima di riusarlo per i checkpoint.
- `StoryPlayer.Voice.cs` e `VoiceAnswers.cs`: collegamento fra preferenza persistente e
  disponibilità effettiva, senza esporre dettagli tecnici nel flusso del bambino.
- `Editor/StorySceneBuilder.cs`: leggere il catalogo al posto della lista capitoli manuale;
  aggiornare il builder, non modificare direttamente le scene generate.
- `Scripts/DebugUi/`: resta uno strumento di sviluppo; l'area caregiver espone azioni
  comprensibili, senza salti arbitrari o avanzamenti forzati.

La scelta concreta dei controlli grafici dell'area caregiver va verificata sui target
con tastiera e tecnologie assistive; non serve scegliere un nuovo framework per il piano.
Le scene e il percorso dev esistenti devono restare avviabili; l'introduzione del menu
caregiver non deve imporre la creazione di un profilo per provare una scena in sviluppo.
Non modificare il protocollo HID per aggiungere salvataggi che risiedono già sul PC.

### Nuovo profilo e preferenze

Dopo il nome, il nuovo profilo viene salvato con i valori predefiniti e una pagina pone
due domande (Sì/No): risposte Sì/No a voce e testo più grande. Si cambiano poi solo da
Impostazioni; uscire con Esc conserva i valori predefiniti. Il testo più grande segue il
profilo (`largeText`) e non compare più nella pagina dei profili.
La guida vocale del menu è spenta di default: F2 la accende (scelta ricordata sul
computer), F3 rilegge sempre la schermata; all'apertura un solo avviso dice di premere F2.

### Durante il gioco

Con "Inizia", "Riprendi" o "Continua" resta la schermata viola «In ascolto», con capitolo,
sezione attuale e navigazione delle scene. La frase esplicativa sulle cuffie è stata rimossa.
Il pulsante «Torna indietro» nell’header riapre la scelta degli strumenti mettendo
in pausa il gioco; «Riprendi dalla pausa» continua dal punto esatto solo finché la
sessione resta invariata. Il controller continua a servire il gioco; Tab e Invio raggiungono card e controlli, Esc apre il menu in pausa.
Spazio e frecce della tastiera non rispondono anche al gioco quando il focus è su un controllo della navigazione. I salti di debug restano separati dai progressi.

### Pausa e riapertura

La ripresa dal punto esatto esiste solo in memoria, dopo una semplice pausa nella stessa
sessione. Chiudere l’app, scegliere un profilo (anche lo stesso), avviare un capitolo o
modificare le preferenze del profilo esclude la ripresa della vecchia pausa.

Il file salva la scena e il suo stato narrativo d’ingresso, senza posizione audio o
progresso interno all’esercizio. Dopo una riapertura, la scena salvata ricomincia dall’inizio.
Il menu distingue «Riprendi dalla pausa» da «Riparti dalla scena», indicando quale scena
viene rigiocata. Le azioni sulle card dei capitoli ripartono sempre dall’inizio della
scena salvata; «Ricomincia» torna all’inizio dell’intero capitolo.

`tools/pause_resume_checks.cs` copre 13 controlli sulla pausa a narrazione già iniziata,
sul mantenimento della posizione audio, sull’invalidazione dopo cambi di preferenze e
profilo e sulla ripartenza dallo stato d’ingresso dopo caricamento del salvataggio.

### Scene selezionabili durante l'ascolto

Richiesta del 30 novembre: aggiungere nella schermata viola una sequenza compatta di
card in alto a destra e passaggio automatico dopo cinque secondi dalla fine della scena.
Le frecce sono state rimosse su richiesta: la navigazione usa direttamente le card. **Implementato nel branch caregiver.**

Comportamento:

- Le card compatte mostrano Intro, numeri ed Epilogo, senza ripetere «Scena» o il
  titolo «Le scene». Conservano lo stato testuale e i nomi completi per lo screen reader.
  Card e timer stanno nella stessa schermata. La selezione attuale è evidente anche senza colore.
- Nel primo percorso sono selezionabili la scena attuale e quelle già raggiunte;
  le future restano bloccate. Un capitolo completato permette di rigiocare
  qualsiasi sua scena. Selezionare una card riparte dall’inizio della scena.
- La card successiva si abilita quando la scena termina naturalmente, comprese le
  interazioni. Per una scena rigiocata è possibile andare anche a una scena successiva
  già raggiunta. Selezionare una card non assegna completamenti.
- Alla fine della scena appare «Prossima scena tra 5 secondi», con
  «Resta qui»; la card successiva è selezionabile. Alla fine dell’Epilogo è disponibile
  «Termina capitolo». Il conto alla rovescia riguarda il passaggio alla
  scena successiva, non il tempo a disposizione per rispondere agli esercizi.
- «Resta qui» cancella l’automatismo; la card successiva resta disponibile. Pausa, apertura del menu,
  cambio scena, perdita del focus dell'app o interazione con i controlli fermano il
  conto alla rovescia. Le impostazioni del profilo permettono di disattivare l'automatismo.
- Tastiera e screen reader accedono a titoli, stati e azioni. Un solo annuncio di fine
  scena, senza leggere ogni secondo né sovrapporsi alla narrazione. I tasti musicali e
  i pulsanti del controller continuano ad appartenere al gioco durante le interazioni.
- Nell'ultima scena del capitolo non si inventa una destinazione: si conserva la
  progressione narrativa e il ritorno al menu già previsti.

Le scene raggiunte/completate e gli stati al loro ingresso sono salvati separatamente.
Le azioni usano la sessione del profilo, senza chiamare `SetSection`/`JumpTo` del debug.
Il formato è ora alla versione 2: il caricamento ricostruisce i progressi dei profili
versione 1 dal checkpoint e dai capitoli completati. Al primo salvataggio viene conservato
anche il file originale con suffisso `.json.v1`, indipendente dalla copia `.bak` rotante.
La versione 3 aggiunge `dynamics`: scelte della storia, eventi nascosti (bonus
sbloccati, round completati), difficoltà delle sfide musicali e movimento del vento.
Un file versione 2 riceve uno stato vuoto con il comportamento originale (Standard,
vento in movimento) e viene conservato come `.json.v2`, leggibile dalle build precedenti.
All'avvio di un capitolo lo stato del profilo è collegato alla storia; ogni scelta o
bonus sbloccato viene salvato subito. Un salto di sviluppo, il cambio profilo o la fine
della sessione scollegano lo stato: il gioco continua su una copia che non tocca il file.
Difficoltà («Guidata», «Standard», «Sfida») e «Vento che gira attorno» sono nelle
Impostazioni del profilo; cambiarle durante una pausa non impedisce la ripresa esatta e
vale dal tentativo successivo. Controlli: `tools/caregiver_dynamics_checks.cs`.
L'opzione del passaggio automatico è per profilo e si trova sia nella schermata di ascolto
sia nelle Impostazioni. Durante l’ascolto è una riga raggruppata sotto le card, con
etichetta «Continua la storia», stato visibile («Alla prossima scena dopo 5 secondi» /
«Scegli tu quando continuare») e pulsante con icona a orologio, tooltip ed etichetta accessibile. Il cambio
non ricrea la pagina e non mostra un avviso di salvataggio riuscito. La fine dell'epilogo assegna il completamento del capitolo prima
di attendere la scelta o il timer di conclusione.

Controlli in `tools/scene_navigation_checks.cs`:
21 casi su timer, progressione e migrazione e 25 in Play mode sulla navigazione,
compresi ingombri dei controlli, testo grande e pulsante a icona.
Coprono: blocco delle scene future; fine naturale e sblocco; selezione manuale
senza doppio passaggio al termine del timer; cancellazione del timer; pausa e focus;
riavvio e ripresa; replica senza perdita di sblocchi; navigazione accessibile senza
interferenze con gli input degli esercizi; percorso dev invariato.

### Elenco dei capitoli

Il numero nel cerchio è la tappa (1 + la tappa del prerequisito più profondo), non
l'ordine nel catalogo. I capitoli sulla stessa tappa sono strade parallele e stanno
affiancati, sotto la scritta "il bambino sceglie da quale cominciare": oggi il tamburo e
la campanella, entrambi tappa 2. Nelle finestre strette tornano uno sotto l'altro.

### Aspetto del menu

Il menu (`Resources/Caregiver/menu.uss`, `Scripts/Caregiver/MenuDecor.cs`) riprende
l'illustrazione di EchoQuest: fondo prugna notte `#1f0c22`, testo crema `#fbf3e6`,
accento albicocca `#f6a26b` per le azioni principali, nastri ondulati in basso, note
Re/Fa/Do/La (decorazioni fuori dalla gerarchia di accessibilità). Il logo in alto mette
ogni lettera sotto la sua cella braille: "Echo" in crema, "Quest" in albicocca con la Q
sottolineata; il lettore di schermo lo annuncia come titolo "EchoQuest". Contrasti sul fondo: crema 16:1, lilla `#dcc9dc` 9:1, albicocca 8,6:1;
prugna su albicocca 8,6:1. Il focus è un bordo crema di 3 px. Lo stato di ogni capitolo
è sempre scritto, il colore non è mai l'unica informazione.
Font in `Resources/Caregiver/Fonts/`, licenza SIL OFL 1.1 (file `OFL-*.txt` accanto):
Bricolage Grotesque ExtraBold per i titoli, Atkinson Hyperlegible Next per il testo,
scelto per la leggibilità anche di chi assiste con ipovisione.

I testi riprendono la presentazione "EchoQuest · Demo Madness": "La storia è nelle tue
mani" e "Ascolta. Scegli. Suona." corrispondono alla prima slide; "Una nota. Poi
un’orchestra." traduce "One note. Then an orchestra." della slide 9. Nelle schermate
operative si usano titoli e istruzioni: "Chi gioca oggi?", "Nuovo profilo", "Impostazioni".
Sono rimosse frasi generiche come "Ogni bambino ha il suo percorso", "Il primo viaggio
comincia da un nome" e "Al suo ritmo".

Il salvataggio delle preferenze viene confermato da un toast compatto, senza modificare
le dimensioni della pagina. Scompare dopo quattro secondi; un nuovo salvataggio rinnova
la durata. Non riceve il focus e non intercetta i clic. La guida vocale aggiunge la conferma
all’annuncio del controllo modificato; con un lettore nativo usa una notifica accessibile.
Gli errori di salvataggio restano avvisi persistenti e non usano il timer del toast.
`tools/toast_checks.cs` verifica ingombro, focus, scadenza, ripetizione e gestione degli errori.


### Tema chiaro e scuro

In Impostazioni, "Aspetto" offre Sistema, Chiaro e Scuro (`MenuTheme`, scelta salvata per il
computer come "Riduci movimento"). Sistema legge il desktop: Windows `AppsUseLightTheme`,
macOS `AppleInterfaceStyle`, Linux `gsettings` (`color-scheme`, poi il nome del tema GTK);
finché la risposta non arriva resta lo scuro. Il tema chiaro riprende la versione light della
presentazione (`deck-light.html`): carta `#fbf5ee`, testo prugna `#2a1430`, accento viola
`#7b55a0`, note pastello (Re `#f6a16f`, Fa `#f3d3a8`, Do `#b98bb0`, La `#e4d0df`) e onde a
linee sottili invece delle fasce piene. Contrasti sulla carta: testo 15,6:1, lilla 7,4:1,
viola 5,3:1; carta su viola 5,3:1 (6,7:1 in hover). Il tema chiaro ridefinisce le stesse
variabili USS sotto `.echoquest.light`; le onde leggono i loro colori da `.waves` e
`.light .waves`. Controlli: `tools/menu_theme_checks.cs`.
### Impaginazione e scorrimento

Header, contenuto e footer appartengono allo stesso documento: quando la pagina è
lunga scorrono insieme. Il footer resta in fondo quando il contenuto entra nella finestra,
senza coprire campi o pulsanti.

La schermata profili desktop ha spazi ridotti e il campo del nome accanto a «Crea profilo».
Mostra fino a quattro profili in una griglia 2×2, senza paginazione. Con quattro profili
il form lascia posto all’indicazione del limite; `ProfileStore.Create` rifiuta il quinto
profilo prima di scrivere file. Eventuali profili già esistenti oltre il limite vengono
conservati e restano selezionabili; non è possibile crearne altri.

`tools/profile_layout_checks.cs` verifica che il form e tutti i profili entrino senza
scorrere in tre dimensioni logiche del pannello (1460×680, 1280×720, 1440×900), con testo
normale e grande e da zero a quattro profili. Controlla anche il form al raggiungimento
del limite, la selezione dei profili, il bordo inferiore del footer e lo scorrimento di
header e footer. I controlli del modello coprono il blocco della quinta creazione e il
caricamento senza cancellazione di profili precedenti oltre il limite. Le finestre strette
mantengono la disposizione verticale e lo scorrimento quando necessario alla leggibilità.

### Fondo delle Impostazioni

Un pannello raccoglie tre righe separate: Controller, Microfono e Cuffie. Ogni riga ha
nome, stato e istruzioni pertinenti. Controller e microfono si aggiornano senza ricreare
la pagina; per le cuffie si indica come collegarle al PC, senza dichiarare una connessione
che l’app non verifica. F3 include anche gli stati e le indicazioni dei dispositivi.

La parte finale, separata da una linea, associa il messaggio sulla ripresa al pulsante
"Torna indietro". In una finestra stretta la colonna dei dettagli e il pulsante passano
sotto i rispettivi titoli. `tools/settings_layout_checks.cs` verifica aggiornamento degli
stati, guida vocale, ritorno al menu e impaginazione normale/stretta con testo grande.

### Animazioni e riduzione del movimento

Le note decorative oscillano lentamente con fasi diverse, mantenendo le lettere dritte:
spostamento orizzontale massimo 2 px, verticale massimo 5 px, periodi da 6,2 a 7,85 secondi.
Si animano soltanto le trasformazioni, senza modificare l'impaginazione. In background,
quando nascoste o durante la pausa del gioco, il movimento si ferma senza recuperare
il tempo trascorso al rientro.

La riduzione del movimento del sistema prevale sempre sull'impostazione dell'app.
Windows usa `SPI_GETCLIENTAREAANIMATION`; macOS legge
`NSWorkspace.accessibilityDisplayShouldReduceMotion`; Linux legge la preferenza GTK/GNOME
`org.gnome.desktop.interface enable-animations`, senza modificarla. Su desktop Linux che
non la espongono, o se la lettura non riesce, le decorazioni restano ferme.
La preferenza viene riletta ogni due secondi e al ritorno nell'app; la lettura Linux
avviene fuori dal thread di gioco ed è limitata a un secondo.

«Riduci movimento» nelle Impostazioni, oppure F4 già dal primo avvio, permette di
fermare le decorazioni indipendentemente dal sistema. La scelta è ricordata sul computer.
In modalità ridotta non c'è oscillazione né ridimensionamento dei pulsanti alla pressione;
restano il focus visibile e i cambi di colore. La preferenza viene verificata prima
di avviare qualsiasi movimento, quindi il primo fotogramma è statico.

Fonti: [Windows](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-systemparametersinfow),
[macOS](https://developer.apple.com/documentation/appkit/nsworkspace/accessibilitydisplayshouldreducemotion).
La chiave Linux è documentata nello schema installato `org.gnome.desktop.interface.gschema.xml`.
Controlli isolati in `tools/menu_motion_checks.cs`; le letture native Windows e macOS
richiedono ancora una prova sui rispettivi sistemi.

## Tappe di implementazione proposte

Le tappe dipendono in ordine dalla precedente. Prima della prima tappa: risolvere le
scelte aperte e confermare la semantica di ripresa e replica. Nessuna stima temporale.

1. **Una sessione sopravvive al riavvio.** Definire formato e checkpoint espliciti;
   creare e selezionare profili locali, collegare pianoforte, scelte e impostazione voce
   al salvataggio del profilo. Separare subito le sessioni dev dai progressi dei bambini.
   Verifica CP-01, CP-02, CP-05, CP-08, CP-09 e il percorso dev di CP-10 con controlli C#
   e Play mode nello stile di `tools/story_*_checks.cs`.
   Finita quando la ripresa funziona dopo chiusura reale e gli errori non cancellano dati.
2. **Percorso completo con sblocchi e repliche.** Introdurre catalogo e regole comuni;
   integrare tutti i capitoli, fine effettiva e passaggi automatici; togliere la dipendenza
   da `PlayedChapters` per decidere la progressione. Verifica CP-03, CP-04, CP-06 e catalogo
   invalido; completamenti idempotenti e salti debug senza premi. Finita quando entrambi
   gli ordini tamburo/campanella portano correttamente al finale anche tra sessioni diverse.
3. **Area caregiver utilizzabile.** Creazione e selezione profili, stato dispositivi, voce Sì/No,
   progressi, riprendi/ricomincia/rigioca e pausa durante la gestione. Testare CP-01, CP-02,
   CP-06, CP-08 con mouse, tastiera e verifica dell'accessibilità sui target.
   Finita quando un adulto può preparare e avviare la sessione senza Inspector o debug UI.
4. **Menu audio e verifica completa.** Collegare «Continua», storie e capitoli alle stesse
   regole; scrivere e registrare le nuove consegne audio, riutilizzando il materiale
   disponibile. Verificare CP-07 e l'intero percorso su build desktop reali con cuffie
   e controller; ripetere i controlli runtime esistenti degli strumenti coinvolti.
   Verificare CP-10 con la pipeline `tools/build_demo.sh` e i profili desktop esistenti,
   senza pubblicazione. Controllare anche cuffie collegate al PC via cavo e Bluetooth.
   Finita quando la selezione e la ripresa funzionano senza consultare lo schermo.

Primo incremento dimostrabile: creare due profili, impostare voce Sì/No diversamente,
giocare una parte del pianoforte con uno, chiudere e riaprire ritrovando preferenze,
scelte e punto di ripresa separati; avviare una scena in dev senza modificare i profili.
Questo incremento è implementato; le verifiche esterne ancora necessarie sono elencate
all'inizio del documento.
