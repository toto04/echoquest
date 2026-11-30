# Stato dell'incremento: dinamica e revisione audio

30 novembre 2026. Branch `feat/dynamic-story-caregiver`, worktree separato.
La localizzazione inglese non fa parte di questo incremento.

## Implementato

- Stato serializzabile per scelte ed eventi nascosti, conservato fra scene nella
  sessione. Condizioni `richiede_evento` e `esclude_evento` nella regia.
- Due battute italiane alternative nel prologo delle percussioni ricordano la
  risposta alla domanda su Sbuffo del capitolo 1. Il percorso poi riconverge.
- Guidata/Standard/Sfida, selezionabili nel debug; snapshot all'inizio del
  tentativo, con consegne audio. Le varianti comprendono echi, turni a memoria
  e frasi a pezzi: cambiano numero di ascolti e disponibilità dell'aiuto, senza
  cambiare note o tempo. Risposte libere e altre modalità mantengono la regia
  originale.
- Orbita del vento nel concerto e Steam Audio HRTF integrato; segnale e build
  Linux verificati. Percezione posteriore e Windows/macOS ancora da provare:
  [binaurale](audio-binaurale.md).
- Isolamento dello stato associato a un profilo quando si usano i salti debug.
- Revisione audio e copioni descritta in [ascolto-2026-11-30.md](ascolto-2026-11-30.md).

## Da completare

1. Collegare `BindDynamics`, `DynamicsChanged` e lo stato serializzabile ai profili,
   checkpoint e salvataggi del ramo caregiver. Non esiste ancora persistenza su
   disco in questo ramo. Verificare ripresa, repliche e cambio profilo senza
   contaminazioni, compreso l'uso dei comandi di sviluppo.
2. Esporre difficoltà e movimento nell'area caregiver, con pausa del gioco e
   applicazione al tentativo successivo. La selezione nel debug non sostituisce
   l'interfaccia caregiver. Estendere le varianti ad altri esercizi solo con
   esempi audio e consegne coerenti.
3. Scrivere altre scene divergenti, conseguenze ritardate e bonus opzionali.
   Oggi ci sono uno stato comune e una prima coppia di battute condizionate,
   non l'intera progressione narrativa prevista. Un duetto facoltativo nel concerto
   è ora sbloccabile dai completamenti musicali: [dettagli](difficolta-e-bonus.md).
   Finale principale comune.
4. Completare le prove del binaurale in cuffia e sui player Windows/macOS.
   Plugin, licenze e build Linux sono integrati e verificati; il controllo
   del segnale non sostituisce la localizzazione percepita da chi ascolta.
5. Ascoltare in cuffia la [revisione di continuità](continuita-capitoli.md):
   31 battute riscritte e registrate; entrambi gli ordini dei capitoli 2/3 e
   gli arresti con No verificati in Play mode. Restano due controlli runtime
   precedentemente scaduti (Scena 1 e attacco del tamburo), senza attribuire il
   timeout all'Editor come causa accertata prima di una nuova prova.
6. Verificare build desktop e percorso completo con controller e cuffie.

## Verifiche rieseguite prima dei commit

Compilazione Unity riuscita; 151 controlli interazioni, 25 dinamica, 10 audio
percussioni superati. Controllate 71 partiture: zero errori e sei avvisi già
presenti. I controlli Play mode precedenti e i loro limiti sono nel resoconto
ascolto; non sono stati rieseguiti integralmente per il commit.
I controlli whitespace sui sorgenti passano; scene, metadata Unity e CSV
rigenerati contengono spazi/terminatori prodotti dai rispettivi serializer.
