# Capitoli 4 e 5: il flauto e il finale

Versione del 30 novembre 2026. Stato: **giocabili in Unity** dall'inizio alla fine, con voci, suoni, musica e
controlli in Play mode. I copioni sono ancora bozze da rivedere con il gruppo, e manca l'ascolto in cuffia.

- Copioni: `Story/Script/capitolo_04_il_flauto.md` e `Story/Script/capitolo_05_il_concerto.md`.
- Regie: `Story/Script/capitolo_04_regia.csv` e `capitolo_05_regia.csv`.
- Scene: `Story/Scenes/Capitolo4_Flauto/` (`C4_00_Prologo` … `C4_99_Epilogo`) e `Story/Scenes/Capitolo5_Concerto/`
  (`C5_00_Prologo` … `C5_99_Epilogo`); menu *EchoQuest → Rebuild Flauto Scenes* e *Rebuild Concerto Scenes*.
- Musica: `music/library/capitolo_04_flauto.yaml` e `capitolo_05_concerto.yaml`, controllate con
  `python3 -m tools.music.check` (0 errori; avvisi spiegati negli `intent`).
- Voci: `docs/registrazioni-capitoli-4-5.txt`, registrate con `tools/elevenlabs_voices.py`.
- Regole seguite: [`docs/music/`](music/README.md) e
  [strumenti-descrizioni-accessibili.md](strumenti-descrizioni-accessibili.md).

## Che cosa è stato costruito (30 novembre 2026)

- **Voci.** 73 battute del copione e 26 risposte delle interazioni, con le stesse voci e impostazioni dei
  capitoli 2 e 3 (Antonio Farina, Corrado Noventa, Luca Brasi; `eleven_v4`, stabilità 0,5, similarità 0,75).
  Le pause interne sono allungate con `tools/stretch_pauses.py`; gli originali sono in `Audio/Voice/_originali/`.
  Una trascrizione automatica (whisper) ritrova le parole del copione in tutte le battute; le parole inventate
  («sof-fiooo», «giùùù», «Fff») vanno controllate a orecchio.
- **Suoni veri.** Il flauto è un'ocarina registrata (dal 30 novembre 2026: il flauto dolce era troppo acuto e forte) e le campane a vento sono un balafon di legno,
  tutti e due dalla [Versilian Community Sample Library](https://github.com/sgossner/VCSL) (CC0). I campioni sono
  in `~/.cache/echoquest-sfx/vcsl` e, convertiti, in `mono/` con il prefisso `v_`. Si rigenerano con:

  ```sh
  python3 tools/story_placeholder_sfx.py ~/.cache/echoquest-sfx/mono unity/EchoQuestTest/Assets/EchoQuest/Story/Audio/Sfx \
    f00 f01 f02 f03 f04 f05 f99 o00 o01 o02 o03 o04 o05 o99
  ```
- **Note tenute.** Una riga di regia con `tenuta` = `si` fa durare il suono di un pulsante finché il pulsante resta
  premuto; quando lo si lascia, si ferma con una sfumatura breve. Vale per il pianoforte in tutto il gioco, per la
  campanella nel concerto e per il flauto; le percussioni no. I tasti del pianoforte ora suonano fino a 4 secondi.
- **Modalità e colonne nuove** (regole in `StoryInteractionRules.cs`, controlli in `tools/story_interaction_checks.cs`):
  - `tenuta`: tenere una nota (`pulsante`) per `durata` secondi, mentre il Maestro conta (`esempi`);
  - `durate` su un'eco o una sfida: la lunghezza scritta di ogni nota; una nota lunga vale se dura almeno due
    terzi, alla velocità del bambino. Le note corte non si valutano;
  - `durata` su un `colpo`: la nota finale va suonata sul quattro e tenuta;
  - `senza_soffio`: la registrazione da usare quando il soffio è spento (`StoryPlayer.BreathInput`, per ora sempre
    spento: non c'è ancora il microfono);
  - `strumento` su una scelta: il prefisso dei suoni dei pulsanti per `{strumento}` in `suono_pulsante` (il concerto);
  - `vai_a` su una scelta: si continua da un altro elemento (il concerto: «la suoniamo ancora?»);
  - `capitolo_dopo` accetta più scene separate da `|`: vince il primo capitolo non ancora giocato. Gli epiloghi del
    tamburo e della campanella portano all'altro strumento, oppure al flauto se l'altro è già stato giocato; il
    flauto porta al concerto.
- **Capitolo 1.** Dopo la prima nota della Scena 2 il Maestro spiega le note tenute
  (`eq_s02_extra_05_nota_tenuta`, al posto di `eq_s02_extra_01_nota_tua`); da lì il pianoforte tiene la nota.
- **Controlli in Play mode** in `tools/story_flauto_runtime_checks.cs` (`FlautoRuntimeChecks.RunAll`): audio dei due
  capitoli, nota tenuta e variante senza soffio, eco con note lunghe, sfida con i cambi di base, nota finale,
  passaggi di capitolo, campane a vento, «chi suona?», concerto con la scelta dello strumento e «ancora?»,
  pianoforte tenuto nel capitolo 1.

**Differenze rispetto alle bozze.** Nel turno 2 della sfida non c'è l'aiuto parlato «lun-gooo»; il suono libero con
Sbuffo non abbassa il suo flauto quando il bambino suona; il colpo finale del concerto è un suono libero senza
giudizio; la scelta dello strumento non ripete le possibilità dopo dieci secondi di silenzio; il livello extra non si
ripete a pezzi. I copioni sono stati corretti di conseguenza.

## Decisioni prese (30 novembre 2026)

1. **Note tenute.** Se tieni premuto il pulsante, la nota continua; quando lo lasci, si ferma. Vale per
   il pianoforte sempre, anche nel capitolo 1, e poi per campanella e flauto. Le percussioni danno un
   colpo solo.
2. **Il flauto si suona soffiando e premendo.** Il pulsante sceglie la nota, il soffio la fa suonare.
   - **Il controller avrà un microfono.**
   - Il gioco deve funzionare anche senza microfono. Un adulto sceglie nelle impostazioni «con soffio»
     o «senza soffio»; senza soffio, la nota suona finché il pulsante resta premuto.
   - La simulazione e la demo usano «senza soffio».
3. **Capitolo 4, il flauto: è il capitolo del recupero.** Si apre solo dopo i capitoli del tamburo e
   della campanella.
4. **Capitolo 5, il finale.** Si apre solo dopo il capitolo 4.
   - Sbuffo racconta che cosa gli è successo e che cosa non gli va bene, diventa amico ed entra
     nell'orchestra.
   - Sbuffo suona le **campane a vento di bambù**: il legno le distingue dal metallo della campanella.
   - Il bambino sceglie uno strumento e suona liberamente nella canzone, insieme a tutti.

## Com'è fatto il gioco

| | Capitolo 4: il flauto | Capitolo 5: il concerto |
|---|---|---|
| Che cosa si impara | note lunghe e corte, il soffio | niente di nuovo: è la festa finale |
| Interazioni | 17 (con il livello extra) | 10, più le ripetizioni del concerto |
| Stadi | 0 → 3, extra 4 | solo suono libero e riconoscimento |
| Pezzo di canzone | battute 5-6 (la testa che ritorna) | tutta la canzone, due volte |
| Centro | Fa negli allenamenti, Re nella sfida, poi Fa | Fa |
| Modalità nuove | `tenuta`, eco con durate, nota tenuta a tempo, soffio | `riconosci` con quattro risposte, suono libero lungo una canzone, colpo senza giudizio |

- **Che cosa ha rubato Sbuffo.** Al flauto Sbuffo ha rubato il **fiato**: le note escono corte e tronche.
  Il bambino lo restituisce tenendo le note.
- **Gli indizi su Sbuffo.** Il capitolo 4 unisce i due indizi dei capitoli 2 e 3 (nessuno ha mai suonato
  con lui, nessuno gli ha mai risposto), e il bambino suona insieme a Sbuffo per la prima volta. Il
  capitolo 5 lascia raccontare a Sbuffo il resto: «tutti chiudono le finestre», «per tutti sono solo
  rumore», voleva essere ascoltato.
- **Il concerto.** Prima un appello, in cui ogni strumento suona il suo pezzo con il suo dito, e un gioco
  «chi suona?». Poi la scelta dello strumento con quattro dita e la canzone intera due volte. La seconda
  volta i pezzi di tutti gli strumenti si sovrappongono. Alla fine il colpo finale di tutti, e la
  domanda «la suoniamo ancora, con un altro strumento?».

## Note tenute nel capitolo 1

- **Comportamento.** Il pianoforte tiene la nota finché il pulsante resta premuto, in tutto il gioco.
- **Dove si spiega.** Nella **Scena 2 del capitolo 1**, subito dopo che il bambino ha suonato il
  pianoforte con l'indice per la prima volta. Serve una battuta in più del Maestro (Antonio Farina,
  stesse impostazioni), per esempio: «E se tieni premuto il pulsante, la nota continua a cantare.
  Quando lo lasci, si ferma. Prova!». Poi qualche secondo di suono libero.
  - Si aggiunge senza rinumerare gli ID esistenti.
  - Le interazioni del capitolo 1 continuano a valutare solo quando si preme, quindi tenere una nota
    non diventa mai un errore.
- **Cosa cambia nel codice.**
  - Oggi lo `StoryPlayer` registra solo quando un pulsante viene premuto (`CaptureInteractionInput` in
    `StoryPlayer.Interactions.cs`). Deve registrare anche il rilascio.
  - I suoni dei pulsanti devono continuare finché il pulsante resta premuto: servono campioni di
    pianoforte che si possano tenere a lungo (con un loop, o abbastanza lunghi) e una sfumatura breve al
    rilascio.
  - La regola nuova `tenuta` e le eco con durate (capitolo 4) vanno in `StoryInteractionRules.cs`, con i
    loro controlli.

## Domande aperte

### Microfono e controller

- **Come arriva il soffio all'host?** Proposta: il controller misura da solo quanto forte è il soffio e
  manda un solo byte nel report di ingresso. Lo streaming audio via Bluetooth non serve.
  - È un cambio del descrittore HID: va aggiornato `protocol/hid-report.md`, aumentati PID e versione,
    e bisogna accoppiare di nuovo il controller (vedi `CLAUDE.md`).
  - Da decidere quando si sceglie il microfono.
- **La soglia del soffio** va calibrata con i bambini. Il soffio non deve scattare con la voce del
  bambino, con quella del Maestro che esce dagli altoparlanti, o con il rumore della stanza.

### Capitolo 4

- 17 interazioni sono meno delle 22 del tamburo e delle 27 della campanella: ne servono altre? Le
  proposte sono nelle note del copione.
- Nella battuta 6 della canzone il primo Re è lungo come nella canzone, oppure si allunga per il
  flauto? Va deciso quando si scrive `music/library/capitolo_04_flauto.yaml`.
- Le soglie di durata (una nota lunga vale se tenuta per due terzi; nella `tenuta` mezzo movimento di
  margine) sono valori di partenza.

### Capitolo 5

- **Il concerto senza giudizio** deve far sentire che il bambino conta: il suo strumento un po' più
  forte e al centro? Va provato.
- **Le campane a vento:** con quale altezza? Re3-Do4 o senza altezza precisa? Nella seconda volta del
  concerto non devono occupare il registro del bambino.
- **I bambini più piccoli** si ricordano la scelta con quattro dita dopo l'appello?

## Prossimi passi

1. Revisione dei copioni con il gruppo, e ascolto completo in cuffia con il controller.
2. Prove con i bambini: le soglie delle note lunghe (due terzi, un secondo e mezzo per la `tenuta`), il concerto
   senza giudizio, la scelta con quattro dita.
3. Il microfono sul controller: hardware, firmware e protocollo (il livello del soffio su un asse di riserva, vedi
   [storie-e-capitoli.md](storie-e-capitoli.md)), poi `StoryPlayer.BreathInput` e un'impostazione per un adulto.
4. Il menu, il salvataggio dei progressi e le storie a pacchetti ([storie-e-capitoli.md](storie-e-capitoli.md)).
