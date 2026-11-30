# Copione inglese per ElevenLabs

Bozza completa del 30 novembre 2026, da rivedere prima della registrazione.

- `recording-script.txt`: 390 registrazioni inglesi, numerate, con nome file,
  personaggio e solo il testo da pronunciare fra separatori `-----`.
- `recording-manifest.csv`: 397 righe con ID logico, capitolo, personaggio,
  voice ID attuale, fonte, italiano, inglese, destinazione e note di montaggio.
  Sei righe sono testi completi di riferimento per battute divise in parti;
  una è un alias da riutilizzare. Restano 390 registrazioni distinte.
- `language-selector-it.txt`: 3 nuovi prompt italiani per la scelta bilingue.

Le 390 registrazioni inglesi comprendono 325 battute del Maestro, 24 del
Narratore e 41 di Sbuffo. Circa 52 mila caratteri di testo TTS, tag inclusi:
è un conteggio del testo, non una stima del costo o dei crediti ElevenLabs.

## Scelte della bozza

Inglese semplice per bambini, con grafia britannica. I nomi Maestro Battuta,
Sbuffo e Lithos rimangono quelli italiani, in attesa di una scelta definitiva.
Le tre voci restano quelle dei campioni già generati: Antonio Farina, Corrado
Noventa e Luca Brasi. «Voce lontana» è il Maestro, non un quarto attore.
Per le domande Sì/No si parla di Yes/No. La presentazione spiega la risposta
vocale solo quando la funzione è attiva. Le scelte fra note continuano a usare
le dita previste dal copione, senza convertirle in domande yes/no.

Le descrizioni degli strumenti usano materiali, forme, movimenti e suoni.
Non chiedono di guardare né presuppongono ricordi visivi. Le informazioni
storiche derivano dal copione italiano; questa traduzione non costituisce una
nuova verifica delle fonti storiche.

## Ritmo e montaggio

- `mela` diventa **apple**, due sillabe.
- `colibrì` diventa **butterfly**, tre sillabe.
- `tartaruga` diventa **caterpillar**, quattro sillabe.
- `sof-fiooo` diventa **blow... slooow**, due sillabe, corta e lunga.
- `su... giù` diventa **up... down**. Il segnale TOC si chiama **TOCK**;
  il ritmo della bacchetta è **TAP, TAP... TOCK**.
- Do, La, Fa vengono detti **C, A, F**. Non cambia l'altezza delle note.

Registrare le sillabe chiaramente e montarle sugli attacchi esistenti a 100 BPM;
non fidarsi della cadenza spontanea del TTS. I manifest temporali italiani
contengono intervalli di taglio validi solo per i file italiani: vanno rifatti
per gli audio inglesi. Il manifest inglese annota i nuovi attacchi richiesti.
`eq_t04_extra_02_colibri` riusa `eq_t03_word_colibri`.

Il conteggio completo e le parole isolate One, Two, Three, Four, Go sono
intenzionali: le parole isolate servono per il montaggio preciso dei segnali
musicali. I conteggi italiani già incorporati negli Sfx devono essere rimontati
in inglese. La musica senza parole rimane condivisa.

Le battute con suffisso `_p1`, `_p2` ecc. restano separate per inserire gli
esempi sonori fra una parte e l'altra. I testi parent sono solo riferimento.
Una sola take inglese `_a` è prevista; non occorre duplicare ogni frase in `_b`.

## Copertura e limiti

La bozza copre tutte le 382 voci distinte inventariate nei cinque CSV `voci`,
negli elenchi `registrazioni-*.txt` riconosciuti dal formato corrente, nel CSV
interattivo di scena 1 e negli inviti/riprova separati. Le regie non richiamano
ID `eq_` di consegna, successo, riprova, domanda o variante senza soffio assenti
dal manifest. Sono incluse tutte le 263 righe dei CSV narrativi.

A queste si aggiungono 15 righe: due nuovi equivalenti inglesi per gli inviti
Lithos già presenti solo come audio, tre parole ritmiche montate, tre prompt
inglesi del selettore, due messaggi sulla disponibilità della risposta vocale,
e cinque parole isolate per il conteggio. Per i due equivalenti Lithos non è
stata ricostruita una trascrizione italiana: le righe sono indicate come nuove
formulazioni, non come traduzioni verificate dell'audio esistente.

Le varianti con e senza soffio sono entrambe previste. Le prime vanno attivate
solo quando la funzione esiste. I riferimenti al menu e al quaderno delle
canzoni sono conservati dal copione italiano: il loro sviluppo è distinto
dalla scrittura e registrazione di queste battute.

## Prima di generare

Rivedere nomi, pronuncia delle voci e inglese con un ascoltatore anglofono.
Nessuno dei file nuovi è stato sintetizzato in questa fase.

**Non eseguire ancora `tools/elevenlabs_voices.py` su questo copione.** Il tool
attuale usa la destinazione italiana e salta file omonimi già presenti.
La cartella `Audio/en/` nel manifest è una destinazione proposta, ancora da
supportare nel tool e nel gioco. Conservare gli ID logici evita di duplicare
le regie, ma occorre separare le lingue prima dell'indicizzazione dei clip.
