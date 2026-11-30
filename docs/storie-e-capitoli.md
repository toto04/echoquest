# Storie e capitoli: un gioco che si può allargare

Versione del 30 novembre 2026. Stato: **idea approvata, non ancora costruita**. I capitoli 4 e 5 si fanno
prima, con il sistema di oggi; questo piano si costruisce subito dopo.

La bozza [Area caregiver, progressi e scelta dei capitoli](caregiver-e-progressi.md)
approfondisce impostazioni, ripresa, sblocchi e repliche. Confermati: gioco Unity e
area caregiver sul PC, cuffie collegate al PC, controller fisico ESP32-C6 via Bluetooth
e più profili locali separati. Modalità dev e build desktop esistenti vanno preservate.

## L'idea

Il gioco diventa una raccolta di **storie**. Ogni storia contiene i suoi **capitoli**. Aggiungere uno
strumento nuovo deve voler dire aggiungere un capitolo, senza toccare il resto.

```
App
├── Storia 1: «Sbuffo e la canzone rubata» (titolo provvisorio)
│   ├── Il pianoforte      (sempre aperto)
│   ├── Il tamburo         ┐ dopo il pianoforte, in qualsiasi ordine
│   ├── La campanella      ┘
│   ├── Il flauto          (dopo tamburo e campanella)
│   └── Il concerto        (dopo il flauto: il finale)
└── Storia 2: «Alla scoperta della musica» (titolo provvisorio)
    ├── Le maracas
    └── ...un capitolo per ogni nuovo strumento
```

- **Storia 1** è quella di oggi, con Sbuffo e la canzone rubata.
- **Storia 2** è un viaggio per conoscere strumenti nuovi, un capitolo per strumento. Non c'è un cattivo
  da battere. Ogni capitolo racconta com'è fatto lo strumento, da dove viene, come suona e come si suona.
  I capitoli sono indipendenti e si possono aggiungere uno alla volta.
- **Ogni capitolo resta educativo.** Ogni strumento si spiega attraverso i materiali e il modo di
  suonarlo, con una piccola notizia storica che abbia una fonte. Nessun riferimento visivo (vedi
  [strumenti-descrizioni-accessibili.md](strumenti-descrizioni-accessibili.md)).

## Il menu (solo audio)

- Il Maestro elenca le storie, poi i capitoli della storia scelta. Si sceglie con le dita, come nelle
  scelte della storia.
- **Capitoli chiusi.** Un capitolo non ancora aperto viene annunciato con quello che serve per aprirlo
  («Il flauto ti aspetta dopo il tamburo e la campanella»).
- **Progressi.** Il gioco salva capitoli finiti, scelte importanti (il registro del pianoforte, l'ordine
  di tamburo e campanella) e il quaderno delle canzoni, e li ricorda tra una sessione e l'altra.
- **Il quaderno delle canzoni** è comune a tutte le storie: ogni pezzo ritrovato e ogni strumento
  conosciuto si può riascoltare e suonare.
- Le proposte di battute per il menu in [capitoli-2-3.md](capitoli-2-3.md#il-menu-solo-audio) vanno
  riviste per due livelli: prima la storia, poi il capitolo.

## Cosa cambia nel codice (da progettare nei dettagli)

| Oggi | Domani |
|---|---|
| I capitoli sono un elenco scritto a mano in `Editor/StorySceneBuilder.cs` | Ogni storia è un **pacchetto** con un file che elenca i capitoli, le cartelle, le scene e le regole per aprirli. Il costruttore delle scene legge i pacchetti |
| I passaggi tra capitoli stanno nella colonna `capitolo_dopo` delle regie | Le regole di apertura stanno nel pacchetto. La regia dice solo «fine del capitolo» o «vai al menu» |
| I capitoli giocati sono ricordati solo finché il gioco resta aperto (`StoryPlayer.PlayedChapters`) | Salvataggio persistente dei progressi |
| Ogni capitolo ha **una lettera** negli ID (`p`, `s`, `e` per il capitolo 1; `t`, `c`, `f`, `o`). Le lettere sono 26 per tutte le storie insieme | Un prefisso più lungo per storia e capitolo (per esempio `s2_mar_01_maes_02`). Gli ID dei capitoli già registrati restano come sono, così nessun file audio va rinominato |
| Non c'è menu | Menu audio a due livelli |

Lo `StoryPlayer`, le modalità di interazione, la regia e il formato della musica restano gli stessi:
cambia solo come i capitoli vengono elencati, collegati e salvati.

## Strumenti con il movimento: le maracas

- Le **maracas** si suonano **scuotendo** il controller, che ha un sensore di movimento (IMU con giroscopio).
- **Che cosa manda il controller.** Il report di ingresso ha già tre assi di riserva (`Rx`, `Ry`, `Rz`)
  che oggi mandano sempre 0 (`protocol/hid-report.md`). Uno può portare **quanto forte si scuote**, un
  altro **quanto forte si soffia** nel microfono per il flauto.
  - Il descrittore non cambia, quindi probabilmente non serve riaccoppiare il controller.
  - Va verificato con le regole del protocollo: anche dare un significato a un asse finora vuoto
    potrebbe richiedere di aumentare la versione.
- **Dalle ricerche** (`reports/Audio rhythm game music design.md`): il movimento va usato per azioni
  brevi e grezze («scuoti adesso», «scuoti tante volte», più forte o più piano), mai per ritmi precisi.
  Va sempre accompagnato da un suono immediato.
- **Alternativa con i pulsanti.** Serve anche qui un'alternativa per chi non riesce a scuotere, come per
  il soffio: tenere premuto un pulsante.

## Prossimi passi

1. Finire i capitoli 4 e 5 con il sistema di oggi.
2. Progettare nei dettagli il pacchetto delle storie, il salvataggio e il menu, poi spostare dentro i
   capitoli 1-5.
3. Scrivere il primo capitolo della Storia 2 (le maracas), insieme all'asse dello scuotimento nel
   firmware.
