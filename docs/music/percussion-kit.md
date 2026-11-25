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
La spazializzazione del prologo resta parte del racconto. Le chiamate strumentali
sono rigenerate con i timbri dei pulsanti; non si alza indiscriminatamente il master.

## Voce e ritmo

Il Maestro pronuncia le sillabe da solo durante le dimostrazioni, sulla base musicale:
nessun colpo della chiamata si sovrappone alla voce. Le percussioni si sentono quando
il bambino risponde e nella replica strumentale. Anche l'aiuto dopo due errori usa
la voce senza la chiamata strumentale sovrapposta.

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

`tools/test_story_drum_audio.py` controlla presenza e margine dei quattro colpi, attacchi
delle sillabe e spazio prima del TOC. La verifica di presenza fallisce sui vecchi quattro
campioni e passa sui nuovi. `TamburoRuntimeChecks.RunWordTiming` controlla la partenza
sulla griglia, il feedback e l'assenza di percussioni sotto le sillabe; `RunHelpVoiceOnly`
controlla la stessa separazione nell'aiuto della sfida. Il timbro preferito e il volume
percepito vanno confermati in ascolto sul dispositivo usato dal bambino.

Verifica locale completata: 10 controlli di voce/griglia/feedback, 2 sull’aiuto senza
chiamata sovrapposta e 5 sul flusso della Scena 3; i sei test sugli asset passano.
Il checker dei 13 brani non segnala errori e conserva l’avviso W8 già presente sulla
somiglianza di contorno fra colibrì e la sua variante su due pulsanti.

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

Dopo la revisione completa del racconto passano anche i 27 controlli delle Scene 1,
4 e 5 (8 + 11 + 8). Tutti i 78 elementi del capitolo hanno gli audio richiesti;
le 38 battute del copione coincidono con il foglio di registrazione e hanno file mono.
I controlli tecnici non sostituiscono l’ascolto completo con bambini ed educatori.

`test_examples_match_button_audio_and_playback` confronta il colpo degli undici
esempi con il pulsante e verifica volume e regia senza effetti spaziali.
`TamburoRuntimeChecks.RunExampleSound` confronta in Play mode volume,
spazializzazione, riverbero e filtro dei sei esempi narrativi con il feedback reale
dell’indice.

Verifica della correzione degli esempi: 7 test sugli asset e 6 confronti
delle impostazioni effettive in Play mode superati.
