# Risposte Sì/No a voce

Nelle domande Sì/No, nei confronti e nella scelta di riprovare, il bambino può
usare i pulsanti oppure dire «sì» o «no» al microfono del computer.
I pulsanti rimangono disponibili. Le scelte fra note non usano la voce.

Il pannello di debug della storia offre «Risposte a voce (Sì/No)» e mostra lo
stato del microfono. Il microfono si ferma durante le voci della storia e in
pausa. Un risultato relativo a una domanda già conclusa viene scartato.

## Preparazione desktop

Eseguire `tools/get_vosk.sh` prima di aprire Unity o costruire la demo.
Scarica le librerie Vosk e il modello italiano piccolo 0.22, esclusi da Git:
nessuna registrazione viene inviata a un servizio esterno. Il riconoscimento
avviene in memoria sul computer. Il log diagnostico contiene il testo riconosciuto.

L'integrazione riguarda Linux e Windows x86_64 e macOS; le librerie per ogni
piattaforma sono configurate automaticamente dall'importer Unity. WebGL e
microfono del controller non sono supportati. Se modello, libreria o microfono
mancano, si continua con i pulsanti. La cattura richiede 16 kHz mono.
Su macOS consentire l'accesso al microfono quando richiesto.

Vosk interpreta ogni frase due volte, con vocabolario limitato e libero.
Si accettano solo risultati coerenti; parole sconosciute o risultati incerti
lasciano la domanda in attesa. Questo filtro riduce i falsi positivi, senza
eliminarli: occorre provare con voci reali di bambini e nell'ambiente d'uso.
Le prove sintetiche precedenti non dimostrano l'affidabilità con bambini.

## Risposta non capita

Quando una frase rilevata dal microfono non viene riconosciuta come Sì/No,
il personaggio che ha parlato per ultimo chiede: «Non ho sentito bene,
potresti ripetere?». Le registrazioni sono disponibili per Maestro Battuta,
Narratore e Vento/Sbuffo, con le stesse voci della storia. Il silenzio non
produce frasi da riconoscere. Un rumore sufficientemente forte può comunque
attivare il rilevatore: la distinzione fra voce e rumore resta da calibrare.
Durante il messaggio il microfono si ferma, i pulsanti continuano a funzionare.
La richiesta non viene ripetuta prima di tre secondi dalla fine della precedente.
Il copione è in `registrazioni-risposte-a-voce.txt`.

## Verifica manuale

- Attendere una domanda; dire sì, poi provare no su una nuova domanda.
- Premere un pulsante mentre il riconoscimento è in corso: una risposta tardiva
  non deve rispondere alla domanda successiva.
- Provare pausa, cambio scena, microfono assente e impostazione disattivata.
- Provare parole diverse, rumore e diffusori: nessuna risposta dovrebbe scattare.
- Ripetere su Windows e macOS prima di distribuire le relative build.

Fonti: [Vosk](https://alphacephei.com/vosk/),
[modelli e licenze](https://alphacephei.com/vosk/models),
[Microphone.Start Unity 6000.6](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/microphone/start).
