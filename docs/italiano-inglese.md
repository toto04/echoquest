# Italiano e inglese

Implementazione del 1 dicembre 2026. La scelta persistente Italiano / English
è nel menu dei profili, nelle impostazioni e nel pannello di sviluppo.
La lingua si applica ai cinque capitoli, alle diramazioni, ai prompt,
all'interfaccia, alla guida vocale del menu e alle risposte yes/no offline.
Lithos mantiene lo stesso nome; gli altri nomi inglesi sono Maestro Baton e Puff.

Il cambio lingua ferma la riproduzione precedente e riavvia la scena, mantenendo
la pausa quando il menu è aperto. Il vecchio riconoscitore è disabilitato subito,
anche con cambi rapidi nello stesso frame. Le risposte della vecchia finestra
vocale vengono scartate. I progressi e le preferenze del profilo sono condivisi.

Gli ID di storia e regia rimangono identici. Il builder mantiene riferimenti
separati per gli audio inglesi; effetti e musiche senza parole sono condivisi.
Registrazioni e Resources inglesi sono caricati solo per la lingua inglese,
senza ripiego su voci italiane. I testi vengono dallo stesso manifest usato
per sintetizzare le voci. I conteggi parlati e le parole ritmiche sono montati
sugli attacchi originali a 100 BPM, con originali conservati.

Vosk usa un modello per lingua. Una risposta conta soltanto quando il
riconoscitore vincolato e quello libero concordano. Mancanza del modello,
silenzio e parole estranee non impediscono di usare i pulsanti.

Copione, pipeline, verifiche e limiti: [english/README.md](english/README.md).
