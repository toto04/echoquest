# Strumenti in primo piano

Pianoforte, percussioni e campanella devono essere distinguibili sia quando suona il
bambino sia negli esempi e nei frammenti della storia. Le basi accompagnano il
protagonista e lasciano udibili gli attacchi; non si alza il volume generale.

Nelle tre regie `primo_piano=si` identifica i pulsanti, le chiamate, le risposte e i
frammenti strumentali da ascoltare. Il suono conserva posizione e movimento stereo,
ma non perde volume né acuti per la distanza e non riceve il riverbero della sala.
Resta presente durante le spiegazioni. Ambienti, passi, voci e allontanamenti
esplicitamente narrati conservano il trattamento spaziale precedente.
In particolare, nel gioco della campanella sinistra/destra e il movimento rimangono
spaziali. I confronti piano/forte mantengono il loro rapporto dinamico e lungo/corto
usa lo stesso attacco: cambia solo la durata.

I pulsanti suonano con volume di regia 1. Le basi di allenamento, gioco e suono libero
sono a 0,4; i rapporti fra gli strati già composti restano invariati. Le chiamate
delle percussioni passano da 0,7 a 1. Il pianoforte premuto passa da −8 a −4 dBFS
come picco del file. La campanella usa gli stessi campioni acustici, con compressione
moderata e bilanciamento dell'attacco prima del taglio lungo/corto. Le sue chiamate
usano questo stesso trattamento; non cambia la nota né il ritmo.

Nei ricordi e nelle riprese dei capitoli 2–3 la parte del pianoforte e dell'orchestra
lascia spazio alle percussioni o alla campanella. Le differenze intenzionali del
racconto, come la domanda triste più piano e gli effetti di memoria, restano.

Per le parole del capitolo 2: sillabe una volta, ritmo suonato una volta, TOC,
risposta del bambino. La voce non suona insieme ai colpi. I tentativi successivi
ripropongono lo strumento; il colibrì non viene scandito di nuovo quando cambia
timbro e non viene usato come suggerimento del galoppo. Il racconto presenta una
famiglia di percussioni e nomina rullante, timpano, piatto e campanaccio.

Verifiche riproducibili:

- `python3 tools/test_story_drum_audio.py`: attacchi, margine rispetto alla base,
  campioni coerenti, sillabe sulla griglia e consegne del racconto.
- `StoryMixRuntimeChecks.Run()` in `tools/story_mix_runtime_checks.cs`: i quattro
  pulsanti nei tre capitoli, rapporto con le basi, esempi spaziali e campanella in
  movimento.
- `TamburoRuntimeChecks.RunWordDemonstrations()`, `RunWordTiming()` e
  `RunBattleInstrumentOnly()`: sequenza degli esempi e ripetizioni.

Le misure proteggono dagli abbassamenti accidentali; il bilanciamento percepito deve
ancora essere ascoltato con le cuffie o gli altoparlanti effettivamente usati.

Verifica locale del 25 novembre: 10 test sugli asset, 46 controlli del mix nei tre
capitoli, 6 sulla dimostrazione e sul nuovo tentativo, 12 sulle tre parole e la
variante a due timbri, 11 sulla sfida completa con errori e modalità insieme:
tutti superati. I 54 brani delle tre librerie non hanno errori; restano i due
avvisi W8 già presenti sul contorno di frasi simili. I 75 WAV modificati sono
mono PCM16, non vuoti e senza campioni al limite di clipping.
