# Capitolo 2: percussioni e sillabe a tempo

Scelta del 25 novembre 2026: nel capitolo ritmico i quattro pulsanti si distinguono
per timbro. Indice = rullante, medio = timpano, anulare = piatto, mignolo = campanaccio. Il rullante è il suono principale, con un attacco più presente.
Pianoforte e campanella conservano la loro mappa delle altezze.

Gli ID `x_t01_tamburo_re/fa/la/do` e le note della griglia restano alias dei quattro
pulsanti. Gli esercizi verificano gli stessi pulsanti e gli stessi intervalli temporali;
nel capitolo 2 non rappresentano più quattro timpani accordati. Le spiegazioni del
Maestro sono state registrate nuovamente per presentare la palette reale. La prima
battuta descrive tutti e quattro gli strumenti; seguono quattro colpi separati nello
stesso ordine. La presentazione non identifica il gruppo con un solo timpano.

## Mix

I vecchi attacchi nei primi 150 ms avevano RMS tra 0,074 e 0,120; la base di allenamento
arrivava a circa 0,14 nello stesso intervallo. Il feedback poteva quindi essere coperto.
Il nuovo rullante è circa 0,24, gli altri pulsanti circa 0,22, con picchi sotto 0,9.
I pulsanti e gli esempi didattici delle Scene 1–2 restano al centro, senza
attenuazione per distanza, riverbero o filtro. Le presentazioni e i confronti
usano il colpo dell’indice con identica dinamica e volume; cambia solo il tempo.
Il prologo mantiene la direzione del suono; il rullante resta in primo piano. Le chiamate strumentali
sono rigenerate con i timbri dei pulsanti; non si alza indiscriminatamente il master.

## Voce e ritmo

Per ogni parola nuova il Maestro pronuncia le sillabe una sola volta, sulla base
musicale e senza colpi sovrapposti. Nella battuta successiva il rullante suona il
ritmo una volta, poi arriva il TOC e risponde il bambino. I tentativi successivi
usano solo il modello strumentale. La variante piatto/rullante non ripete colibrì:
la parola è già stata presentata. La sfida e il galoppo usano esempi strumentali;
non viene sovrapposto un suggerimento di colibrì al galoppo.

Le tre consegne del Maestro sono registrate nuovamente con la stessa voce.
Il programma ricorda le parole già presentate fino al riavvio o a un salto esplicito
della riproduzione. Il pulsante Ripeti può quindi far riascoltare la spiegazione.

A 100 BPM gli attacchi sono: mela 0 / 0,6 s; colibrì 0 / 0,3 / 0,6 s;
tartaruga 0 / 0,3 / 0,6 / 1,2 s. Le sillabe sono estratte con gli allineamenti di
ElevenLabs e montate sulla griglia; quelle troppo lunghe sono compresse con `atempo`,
senza cambiare l'altezza della voce. Si lascia libero il TOC sul quarto movimento.
`music/voices/tamburo_words.json` conserva gli intervalli sorgente. Per rigenerare:

```sh
python3 tools/story_drum_words.py
python3 tools/test_story_drum_audio.py
```

I file sorgente sono in `Audio/Voice/_originali/`. Voce Antonio Farina, modello
`eleven_v4`, stabilità 0,5 e similarità 0,75, come le altre registrazioni del Maestro.

## Registrazioni acustiche e sorgenti

Il rullante sintetico è stato sostituito da una registrazione acustica, con cordiera,
dalla [Versilian Community Sample Library](https://github.com/sgossner/VCSL), licenza CC0:
`Membranophones/Struck Membranophones/Snare Drum, Modern 1/Snare2_HitSN_v7_rr1_Mid.wav`.
La copia mono a 48 kHz è in `Audio/Sfx/_originali/v_snare_modern_v7.wav`.
Si applicano compressione dinamica, taglio del silenzio iniziale e bilanciamento del livello;
non si usa il saturatore delle percussioni sintetiche sul rullante.
Anche piatto e campanaccio sono registrazioni acustiche VCSL (CC0), senza oscillatori
sintetici né trasposizione dell'altezza:

- `Clash Cymbals 1/cymbal_crash1_mf1.wav` → `v_cymbal_acoustic_mf1.wav`;
- `Cowbells/Cowbell1_Normal_v3_rr1_Mid.wav` → `v_cowbell_acoustic_v3.wav`.

Le copie mono a 48 kHz sono in `Audio/Sfx/_originali/`. Si applica compressione
dinamica per tenere gli attacchi presenti nel mix. Il timpano proviene dalla stessa
libreria. Tutti e quattro i pulsanti usano quindi strumenti acustici registrati.
`tools/story_placeholder_sfx.py` rigenera i campioni e le frasi della palette.

## Verifiche

`tools/test_story_drum_audio.py` verifica gli attacchi dei pulsanti nei tre capitoli,
il margine rispetto alla base, gli undici esempi del rullante, il copione e la griglia
delle sillabe. I casi nuovi sono stati verificati anche prima della correzione:
fallivano l'esempio strumentale dopo la voce e tre attacchi delle campanelle.

`RunWordDemonstrations` verifica modello parlato, modello suonato e tentativo
successivo senza ripetere le sillabe. `RunWordTiming` controlla le tre parole e
la variante a due timbri; `RunBattleInstrumentOnly` controlla il modello dopo due
errori. Le sorgenti programmate possono avere `isPlaying=true` prima dell'attacco:
i controlli sulle sovrapposizioni verificano anche l'avanzamento dei campioni.

Il mix comune e le prove nei tre capitoli sono descritti in
[strumenti-in-primo-piano.md](strumenti-in-primo-piano.md).

## Coerenza del racconto

Il capitolo segue la famiglia delle percussioni dal prologo all'epilogo. Il tamburo
conosciuto nel capitolo 1 viene presentato come un membro della famiglia. Rullante
e timpano hanno pelli tese; piatto e campanaccio sono corpi di metallo. Nel parlato
italiano si usano «piatto» e «campanaccio». Sbuffo scompiglia il ritmo, non il timbro.

I confronti regolare/irregolare e lento/veloce usano lo stesso campione di rullante,
allo stesso livello: cambiano solo gli attacchi. Il ricordo del galoppo, le chiamate,
la ripresa e il finale usano il kit attuale. Il confronto con il galoppo rovesciato
viene eseguito sullo stesso kit; Sbuffo può suonare da solo il suo flauto di Pan,
come stabilisce il personaggio. Il suggerimento del turno da memoria riprende il
ritmo del pianoforte sul kit, e il colpo finale fa suonare insieme i quattro strumenti.

La revisione precedente del racconto era stata verificata con 27 controlli delle Scene 1,
4 e 5 (8 + 11 + 8). Tutti i 78 elementi del capitolo hanno gli audio richiesti;
le 38 battute del copione coincidono con il foglio di registrazione e hanno file mono.
I controlli tecnici non sostituiscono l’ascolto completo con bambini ed educatori.

`test_examples_match_button_audio_and_playback` confronta il colpo degli undici
esempi con il pulsante e verifica volume e regia senza effetti spaziali.
`TamburoRuntimeChecks.RunExampleSound` confronta in Play mode volume,
spazializzazione, riverbero e filtro dei sei esempi narrativi con il feedback reale
dell’indice.

La correzione precedente degli esempi era stata verificata con 7 test sugli asset e
6 confronti delle impostazioni effettive in Play mode.
