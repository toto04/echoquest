# Versione inglese di EchoQuest

La scelta **Italiano / English** è disponibile prima di scegliere un profilo,
nelle impostazioni e nel pannello di sviluppo. Vale per il computer e viene
ricordata al prossimo avvio. Tastiera, controller e guida vocale del menu usano
lo stesso percorso di selezione.

La localizzazione comprende i cinque capitoli, le nuove diramazioni, il duetto
facoltativo, istruzioni, domande, riprove, difficoltà e varianti senza soffio.
I nomi inglesi sono **Maestro Baton**, **Puff** e **Lithos**. L'interfaccia e la
guida vocale seguono la lingua scelta. Le musiche senza parole restano condivise.

Cambiare lingua riavvia la scena corrente. Se il menu l'aveva messa in pausa,
la pausa resta attiva. Le voci precedenti vengono fermate, il riconoscitore
vocale viene sostituito e i risultati delle risposte precedenti sono invalidati.
La scelta non cambia i progressi o la difficoltà del bambino.

## Copione e audio

- `recording-manifest.csv`: 452 testi inglesi; 442 registrazioni, nove testi
  parent di riferimento per le parti separate e un alias audio.
- `recording-script.txt`: generato dal manifest; contiene solo le 442
  registrazioni da sintetizzare, con ID, voce e testo fra separatori.
- `Resources/en/story-texts.json`: testi narrativi caricati dal gioco, generati
  dallo stesso manifest. Gli ID e le regie rimangono condivisi con l'italiano.
- Le registrazioni sono in `Story/Audio/en/` e `Resources/en/`. Sono state
  sintetizzate con le tre voci esistenti e `eleven_v4`, stabilità 0,5 e
  similarità 0,75. La narrazione del Maestro usa l'ocarina presente nel gioco.
- Nove cue derivati sostituiscono conteggi italiani e l'interiezione del
  Maestro nella caduta. L'alias della parola ritmica riusa l'audio già montato.
  I clip di gioco inglesi sono quindi 452, oltre agli originali conservati.

Le parole ritmiche sono **apple**, **butterfly**, **caterpillar**, rispettivamente
di due, tre e quattro sillabe. I conteggi e le sillabe sono montati sul ritmo
esistente a 100 BPM; il tempo spontaneo del TTS non determina il gioco.
Apple è registrata con pronuncia naturale e divisa sulla chiusura della p.
Le altre due parole sono registrate con pause fra sillabe, poi ricomposte.
Gli originali restano nelle cartelle `_originali`; le registrazioni sostituite
o di riferimento sono in `_references`. Il builder esclude entrambe.

Le parti narrative separate preservano gli esempi sonori dentro le frasi.
Le pause del Narratore sono allungate con la pipeline già usata per l'italiano.
Non viene usata una voce italiana per sostituire una registrazione inglese
mancante: i controlli di copertura segnalano il file da aggiungere.

## Ricostruzione

Dalla radice del repository:

```sh
python3 tools/english_assets.py
python3 tools/elevenlabs_voices.py docs/english/recording-script.txt --lang en --dry-run
# Con ELEVENLABS_API_KEY nell'ambiente, per sintetizzare i file mancanti:
python3 tools/elevenlabs_voices.py docs/english/recording-script.txt --lang en --jobs 3
python3 tools/english_assets.py --archive-reference-audio
python3 tools/english_audio.py
python3 tools/stretch_pauses.py --voice-dir unity/EchoQuestTest/Assets/EchoQuest/Story/Audio/en/Voice --originals-dir unity/EchoQuestTest/Assets/EchoQuest/Story/Audio/en/Voice/_originali --chars narr
python3 tools/english_assets.py --check-audio
bash tools/get_vosk.sh
```

Infine eseguire **EchoQuest / Rebuild Story Scenes** nell'Editor per aggiornare
i riferimenti serializzati. Non modificare direttamente i file delle scene.
Le generazioni riprendono saltando i file presenti. Per cambiare una battuta
conservare il vecchio originale e rigenerare esplicitamente quella battuta.

Il modello inglese offline è `vosk-model-small-en-us-0.15`; quello italiano
rimane separato. Entrambi sono installati da `tools/get_vosk.sh` e ignorati da
Git. I pulsanti restano disponibili quando manca il modello o il microfono.
Fonte dei modelli e licenze: https://alphacephei.com/vosk/models.

## Verifiche e limiti

I controlli sono in `tools/test_english_assets.py`, `tools/test_elevenlabs_voices.py`
e `tools/language_checks.cs`. Quest'ultimo verifica testi, prompt delle regie,
varianti senza soffio, risposte vocali, selettore e cambi di lingua in pausa,
compresi cambi ripetuti nello stesso frame. Usa profili temporanei.

Il controllo italiano documenta un segnaposto preesistente: `p00_vent_01`
(`Ffffffffff...`) non ha una registrazione italiana, come indicato nel CSV
`voci`. La versione inglese ha la propria registrazione.

La pronuncia delle voci, il comfort in cuffia e l'uso da parte di bambini
richiedono una prova d'ascolto umana. La verifica del riconoscitore con campioni
sintetizzati non sostituisce una prova con microfono reale. Le voci di sistema
per il menu devono essere disponibili sul sistema operativo; Windows e macOS
richiedono una verifica sui rispettivi dispositivi.
