# Continuità e ripetizioni fra capitoli

Revisione del 30 novembre 2026 sul branch `feat/dynamic-story-caregiver`.
Copioni italiani e registrazioni aggiornati nei cinque capitoli. Il dettaglio
pronto per ElevenLabs è in
[registrazioni-continuita-capitoli.txt](registrazioni-continuita-capitoli.txt):
31 battute con gli attori già usati (Antonio Farina, Corrado Noventa, Luca Brasi),
modello `eleven_v4`, stabilità 0,5 e similarità 0,75.

## Che cosa cambia

- **Pianoforte → capitolo successivo.** La fine della Scena 1 accompagna al
  pianoforte senza annunciarne più volte la presentazione. L'epilogo non
  ricomincia il riassunto dell'intera avventura e non saluta come se il viaggio
  fosse finito. La descrizione accessibile del pianoforte rimane nella Scena 2.
- **Percussioni.** Il prologo segue il suono da sinistra, senza ripetere la
  spiegazione del ruolo delle percussioni che arriva nella Scena 1. Restano
  storia, materiali e distinzione dei quattro timbri. Quando il vento si unisce
  al ritmo, il Maestro riconosce quel momento senza dichiarare che nessuno
  abbia mai suonato con Sbuffo: la campanella potrebbe essere già stata visitata.
- **Campanella.** Il prologo colloca lo strumento; la spiegazione della domanda
  senza risposta resta al Maestro. La risposta a Sbuffo prosegue l'amicizia,
  senza ripartire ogni volta dall'ipotesi che il vento voglia soltanto ascolto.
- **Ocarina.** Il Maestro ricorda il passo condiviso e le risposte musicali dei
  capitoli precedenti, invece di negare che siano avvenuti. Il duetto è un
  passo avanti: si suona insieme senza contendersi la canzone. Sbuffo sa già
  suonare il flauto di Pan e ora teme di soffiare troppo forte in orchestra;
  non dice più di non avere uno strumento dopo averlo appena suonato.
- **Ocarina → concerto.** Invito, epilogo e prologo parlano del concerto che
  sta per ricominciare, senza passare da «domani» a «oggi» in poche battute.
  Sbuffo racconta le finestre chiuse come il passato precedente all'incontro,
  ricordando anche la musica fatta insieme. Le campane a vento sono una nuova
  possibilità per il suo soffio, non il suo primo strumento in assoluto.
- **Inviti finali.** Sì continua al prossimo capitolo; No permette di fermarsi.
  Le battute e le indicazioni dei copioni non promettono più un menu o un
  quaderno delle canzoni che non sono implementati in questo ramo. L'interfaccia
  caregiver e il salvataggio rimangono nel relativo lavoro separato.

Rimangono i richiami musicali che servono a riconoscere la canzone e le istruzioni
quando cambia l'associazione fra dita e strumenti. Le descrizioni storiche e
accessibili restano. Gli esercizi, la difficoltà, i bonus e il finale comune
seguono la regia esistente.

## File e rigenerazione

I cinque Markdown in `Story/Script/` rimangono la fonte del copione. I rispettivi
quattro CSV vengono rigenerati con `tools/story_extract.py`, usando le lettere
`t`, `c`, `f`, `o` per i capitoli successivi al primo.

Le 31 voci sono WAV PCM16 mono a 44.100 Hz; i nuovi originali sono in
`Story/Audio/Voice/_originali/`. Solo le otto battute del Narratore ricevono
l'allungamento delle pause interne, applicato dai nuovi originali. I GUID dei
file riprodotti rimangono gli stessi. Tutti i 544 elementi conservano ID,
sezione, ramo e collocazione degli audio dentro le battute: non è necessario
ricreare le scene né spostare riferimenti ai clip. La regia non cambia.

Per rigenerare le voci, usare questo elenco aggiornato per i 31 ID; gli elenchi
di registrazione precedenti documentano le versioni anteriori delle battute.

L'epilogo del capitolo 2 (`t99_narr_01`) è stato registrato di nuovo il
30 novembre 2026: «Il galoppo **delle percussioni** si unisce…». La versione
precedente non nominava più il gruppo strumentale, che il capitolo presenta
nel prologo e richiama in chiusura (`tools/test_story_drum_audio.py`). Stessa
voce del Narratore; pause ricalcolate dal nuovo originale; trascrizione
corrispondente al copione.

## Verifiche

- `python3 tools/check_story_continuity.py`: corrispondenza Markdown/CSV dei
  544 elementi; testi di registrazione coerenti con il copione; 31 voci e
  relativi originali/metadata presenti, mono a 44.100 Hz.
- Controllo WAV: 31 file non muti, nessun campione saturato. Confrontato il
  livello del parlato con le rispettive registrazioni precedenti, senza
  introdurre correzioni del mixer.
- Trascrizione automatica delle nuove battute e ricontrollo dei passaggi dubbi
  con un secondo modello. Non equivale a un ascolto del tono da parte di una
  persona.
- Unity: 151 controlli delle interazioni e 32 delle dinamiche passati; quattro
  test Python del trattamento delle pause passati.
- `StoryContinuityRuntimeChecks.Run`: 20 controlli in Play mode sui percorsi
  C1 → C2 → C3 → C4 → C5 e C1 → C3 → C2 → C4 → C5, con caricamento reale delle
  scene e inviti degli epiloghi. Verificati anche No negli epiloghi C2/C3/C4
  e la disponibilità del binaurale dopo i passaggi. Gli esercizi vengono
  saltati esplicitamente: questo non è un playtest integrale.

Il comando runtime iniziale ha superato il limite CLI di 30 secondi lasciando
il controllo in esecuzione; il risultato finale è stato poi verificato:
`20 continuity runtime checks passed`, Console senza errori. Per rieseguirlo
usare un limite sufficiente:

```sh
UNITY_PROJECT_PATH="$PWD/unity/EchoQuestTest" unity command script.run \
  --file "$PWD/tools/story_continuity_runtime_checks.cs" \
  --entry StoryContinuityRuntimeChecks.Run --timeout 180
```

Restano l'ascolto in cuffia dei raccordi, la valutazione dei toni e il percorso
integrale con il controller. Non sono state rigenerate build desktop per questa
revisione di contenuti; la build Linux del binaurale è quella precedente.
Restano inoltre aperti i due vecchi timeout sulla Scena 1 e sull'attacco del
tamburo: i nuovi controlli dei raccordi non li sostituiscono.

## Testo per la revisione

Branch esistente: `feat/dynamic-story-caregiver`.

Commit suggerito: `fix(story): smooth chapter transitions and Sbuffo continuity`

Titolo PR suggerito: `Improve chapter continuity and re-record Italian dialogue`

Descrizione pronta:

> Raccordi più brevi nei cinque capitoli e progressione di Sbuffo coerente con
> gli incontri precedenti, in entrambi gli ordini percussioni/campanella.
> Corretta la continuità del flauto di Pan e dell'invito al concerto; rimossi
> riferimenti a menu e quaderni non disponibili nel ramo. Include 31 nuove
> registrazioni con gli attori esistenti, originali e CSV aggiornati.
>
> Verifiche: 544 identità narrative conservate, corrispondenza copione/voci,
> controlli WAV e trascrizioni, 203 controlli C# e quattro test delle pause
> passati. Ascolto in cuffia e percorso completo con controller ancora da fare.

Revisione verificata e preparata per il commit richiesto. I commit del binaurale
sono stati pubblicati prima di iniziarla; non è stata creata alcuna PR.
