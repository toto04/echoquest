# Scelte persistenti, difficoltà e vento attorno al giocatore

30 novembre 2026. Piano di prodotto e integrazione, non implementato.
Si aggiunge a [caregiver e progressi](caregiver-e-progressi.md) e alla
[localizzazione italiano/inglese](italiano-inglese.md).

## Richieste e decisioni confermate

- Il vento deve girare attorno al giocatore e passare anche dietro.
- Alcune scelte devono cambiare ciò che accade dopo: scene, dialoghi e bonus.
- I valori che guidano queste conseguenze sono **nascosti**, non punti mostrati
  al bambino e non giudizi di bambino buono o cattivo.
- I percorsi si separano in scene diverse e **riconvergono sul finale comune**.
- Il caregiver sceglie la difficoltà dall'app desktop e può cambiarla durante
  la partita. Rimangono validi PC con Unity, cuffie sul PC e controller BLE.

Le regole di dettaglio sotto sono proposte progettuali, distinte dalle decisioni
confermate. La difficoltà entra ora nell'ambito caregiver: non è più esclusa,
come nel documento precedente prima di questa richiesta. Non sono richiesti
un'app mobile separata, controllo remoto o modifiche al protocollo HID.

## Realtà del codice

`SpatialSource` abilita `spatialBlend = 1`, attenuazione e riverbero; il movimento
è un'interpolazione rettilinea tra `Position` e `MoveTo`. In AudioManager non è
selezionato un plugin spatializer e il codice non abilita `AudioSource.spatialize`.
La posizione può essere dietro al listener, ma questo non dimostra che il suono
sia percepibile come posteriore in normali cuffie stereo.

`BranchChoice` sceglie un ramo A/B locale ed è reimpostato passando alla sezione
successiva. Da solo non conserva conseguenze narrative fra scene o sessioni.
Il salvataggio per profilo e l'area caregiver sono ancora pianificati.
Esistono già esercizi, aiuti e turni di sfida su cui costruire varianti graduate;
la velocità di debug non è una modalità di difficoltà.

## Vento che gira attorno

Proposta: una traiettoria circolare o un arco attorno a un centro fissato alla
posizione iniziale del listener, con raggio, durata, angolo iniziale e verso
espliciti nella regia. Niente movimento improvviso né passaggio attraverso la
testa. Pausa e ripresa congelano e riprendono la traiettoria senza salti.
Il percorso segue il tempo del gioco come i movimenti esistenti.

Per il davanti/dietro occorre verificare una resa binaurale HRTF. Unity espone
`AudioSource.spatialize`, che richiede un plugin selezionato nel progetto;
`spatialBlend` da solo non equivale a questa funzione.
Fonte ufficiale consultata tramite Context7 per Unity 6000.6:
[AudioSource.spatialize](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/audiosource/spatialize).

Prima di scegliere una dipendenza, eseguire una prova tecnica isolata in cuffia
su Linux, Windows e macOS: licenza redistribuibile, binari compatibili con i
profili desktop attuali, sorgenti mono e costo audio sostenibile. Non promettere
riconoscimento davanti/dietro identico per ogni persona. Se la resa non è buona,
non sostituirla con un semplice pan stereo chiamandolo audio posteriore.

La voce del Narratore resta stabile e non spazializzata. Il vento può ruotare;
le istruzioni essenziali restano intelligibili. Proposta caregiver: disabilitare
la rotazione mantenendo vento e storia udibili. Il controller tenuto in mano non
misura la testa: non attivare automaticamente `headFollowsController` come se
fosse tracciamento della testa.

## Stato narrativo e conseguenze

Separare due dimensioni, senza un unico punteggio globale:

- **Relazione con il personaggio:** eventi come ascoltare Sbuffo o scegliere di
  suonare con lui. Usare nomi interni come fiducia/collaborazione, non bontà.
- **Progressi musicali per abilità:** ritmo, memoria, durata e riconoscimento.
  Registrare cosa è stato completato e quali aiuti erano attivi. Non interpretare
  il livello scelto dal caregiver come misura del valore o della bravura del bambino.

La prima versione può usare eventi e condizioni, senza numeri arbitrari:
`ha_ascoltato_sbuffo`, `ha_suonato_con_sbuffo`, `ha_completato_eco_ritmico`.
I conteggi nascosti, se necessari per una condizione successiva, si derivano dagli
eventi unici. Una singola scelta ripetuta non deve accumulare punti all'infinito.

Una scelta A/B può avere un effetto immediato e uno successivo. Il secondo legge
lo stato persistente, non la lettera dell'ultimo ramo. Ogni scelta ha un ID
stabile, alternative definite e conseguenze esplicite. Il copione specifica
esattamente dove i due percorsi tornano insieme. Niente generazione di dialoghi
in tempo reale: tutte le varianti sono scritte, tradotte e registrate.

**Esempio proposto:** dopo «Perché non ascoltate me?», scegliere di fermarsi ad
ascoltare Sbuffo apre una breve scena con la sua domanda musicale; proseguire
con gli strumenti apre una scena diversa con il Maestro. Nel capitolo seguente
Sbuffo può ricordare che lo hai ascoltato, oppure imparare a fidarsi attraverso
una nuova occasione. Entrambi i percorsi raggiungono il concerto comune.
Questo esempio richiede un aggiornamento del copione: non è una diramazione
nuova da dedurre automaticamente dalle risposte già presenti.

**Bonus proposti:** dialogo aggiuntivo, duetto con Sbuffo o variazione facoltativa
di una frase già conosciuta. Distinguere questi bonus dagli strumenti e capitoli
principali. Non aggiungere blocchi al percorso educativo esistente senza una
nuova decisione di prodotto. Un No, una risposta non capita o il silenzio non
assegnano automaticamente una penalità relazionale. Il silenzio non è una scelta.

## Difficoltà modificabile dal caregiver

Proposta iniziale: **Guidata, Standard, Sfida**, per profilo. Standard conserva il
comportamento attuale, così si può verificare che la migrazione non lo cambi.
Tre livelli globali prima di eventuali impostazioni separate per abilità.

- Guidata: più ascolti della stessa frase e accompagnamento d'aiuto; eventuale
  frase più breve deve avere un proprio esempio audio e una propria valutazione.
- Standard: frasi, ascolti, aiuti e valutazione attualmente previsti dalle regie.
- Sfida: meno ripetizioni iniziali e passaggi di memoria più frequenti; frasi
  aggiuntive soltanto se composte e validate per lo stadio musicale pertinente.

Non aumentare semplicemente la velocità, non cambiare le quattro note, non
stringere indiscriminatamente i tempi di risposta. La durata delle note richieste,
il pattern ascoltato e quello valutato devono sempre coincidere. La musica segue
le linee guida esistenti; la difficoltà non richiede di cambiare l'intero brano.
Per ogni esercizio dichiarare i tre profili; se manca una variante, il caregiver
vede che quell'esercizio mantiene Standard, senza una modifica fittizia.

**Cambio durante la partita:** aprire l'area caregiver mette in pausa audio e
microfono, come già proposto nel piano caregiver. La nuova preferenza si salva
subito, ma il tentativo corrente conserva le regole con cui è iniziato. Alla
prova successiva si presenta la nuova consegna e si applica il nuovo livello.
Per prova successiva si intende un nuovo tentativo completo, inclusi esempio e
consegna, non il mezzo di una frase. Mostrare all'adulto livello richiesto e
livello effettivo; nessun errore retroattivo né azzeramento dei progressi.

La difficoltà non cambia da sola per effetto di scelte narrative o valori di
relazione. Nessuna progressione adattiva automatica in questa prima proposta.
L'esito conserva il livello effettivo e gli aiuti della prova, senza graduatorie
fra bambini e senza usare i tentativi assistiti come penalità per i dialoghi.

## Integrazione tecnica proposta

- Il profilo del piano caregiver contiene preferenze e progressi persistenti.
  Aggiungere versione del contenuto, scelte per ID, eventi narrativi unici,
  risultati per abilità e preferenza di difficoltà. Non salvare registrazioni
  o trascrizioni del microfono per realizzare questi requisiti.
- Le condizioni narrative si valutano con regole dichiarative di eventi e
  prerequisiti, senza codice eseguibile nei copioni. Ogni variante ha priorità
  esplicita e una versione base quando nessuna condizione è soddisfatta.
- Al checkpoint si consolidano insieme scelta e relativi eventi. Riprendere
  o riascoltare non applica la conseguenza una seconda volta. La politica delle
  repliche del piano caregiver resta da confermare: proposta, stato separato
  per la replica e percorso principale conservato.
- All'inizio del tentativo si risolve una configurazione immutabile della
  difficoltà. Lo stesso oggetto alimenta esempio, aiuti e giudizio del tentativo.
  Il cambio preferenza invalida gli input vocali sospesi all'apertura della
  pausa, senza cambiare i requisiti del tentativo già iniziato.
- `StoryData` e regia: aggiungere riferimenti alle condizioni narrative e alle
  varianti di esercizio senza rinominare gli ID delle registrazioni esistenti.
  Il builder valida riferimenti e riconvergenze, senza duplicare tutte le scene.
- `StoryPlayer` mantiene il ramo locale, ma legge conseguenze dal contesto della
  storia e pubblica eventi solo nei checkpoint previsti. Debug e `ForcePass`
  non devono scrivere nei profili dei bambini né assegnare bonus reali.
- `SpatialSource` riceve la traiettoria e l'eventuale spatializer verificato;
  il movimento rettilineo resta il default delle regie esistenti.
- Area caregiver: difficoltà e preferenza di rotazione con stato effettivo,
  impostazioni per profilo e applicazione alla ripresa. Preservare avvio diretto
  delle scene in sviluppo e pipeline build desktop.

## Tappe e criteri di accettazione

1. **Prova audio isolata**, indipendente dai salvataggi. Percorso davanti,
   destra, dietro, sinistra con punti temporali noti; prove di ascolto in cuffia
   e controlli di pausa/ripresa, volume e compilazione sui tre desktop. La scelta
   dello spatializer è un risultato di questa prova, non una dipendenza già decisa.
2. **Stato persistente**, dopo il nucleo profili/checkpoint del piano caregiver.
   Una scelta di prova sopravvive al riavvio; due profili non si contaminano;
   ripetere la battuta non duplica eventi. La modalità dev non altera il profilo.
3. **Una diramazione completa**, dopo la revisione dei relativi copioni IT/EN:
   scelta, due scene, conseguenza in una scena successiva e riconvergenza.
   Verificare entrambi i percorsi dal medesimo stato iniziale e la versione base
   senza eventi precedenti. Il concerto rimane raggiungibile in entrambi i casi.
4. **Tre livelli su una sfida ritmica**, con menu caregiver. Per ciascun livello
   l'esempio deve superare il proprio giudizio; una risposta incompatibile deve
   fallire. Cambiare livello durante parlato, esempio, risposta e pausa: quello
   corrente non muta; il successivo usa preferenza e consegna nuove. Verificare
   che la velocità di debug non alteri la preferenza del profilo.
5. **Estensione ai cinque capitoli** dopo la prova verticale: elenco esplicito
   delle varianti per esercizio, dialoghi/bonus con condizioni e copertura audio
   inglese/italiana. Controllare che nessun ramo termini senza riconvergenza,
   nessun bonus diventi prerequisito involontario e nessun audio mancante cambi
   silenziosamente lingua. Eseguire verifiche Unity, copioni, musica e build.

## Decisioni ancora da chiudere

Restano proposte, non regole già approvate: i tre nomi/livelli di difficoltà,
l'applicazione al tentativo successivo, i dettagli degli sblocchi bonus e la
politica delle repliche. Restano inoltre aperti i dettagli caregiver già elencati
nel suo piano. I numeri delle soglie musicali e il plugin HRTF non si scelgono
senza le rispettive prove. Questo documento non rende pronta l'implementazione
completa; la prima attività tecnica indipendente è la prova audio isolata.
