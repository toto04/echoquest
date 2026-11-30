# Difficoltà estesa e duetto facoltativo

Implementazione locale sul branch `feat/dynamic-story-caregiver`.
Non introduce localizzazione inglese o collegamenti ai salvataggi caregiver.

## Difficoltà

I livelli ora coprono tutti i round musicali a eco, inclusi i turni d'attacco
a memoria e le frasi a pezzi. Restano esclusi risposte libere, gioco libero e
attività di riconoscimento/conteggio/durata: queste mantengono la regia originale.

- **Guidata:** due modelli prima della risposta, aiuto disponibile quando previsto
  dai contenuti; anche il turno a memoria offre il modello.
- **Standard:** comportamento originale della regia.
- **Sfida:** un modello; nei turni già scritti a memoria il primo tentativo resta
  senza modello. Dopo un errore si conserva il suggerimento previsto dalla regia.

Le frasi a pezzi mantengono gli stessi pezzi, note e tempi; cambia il numero di
ascolti. Le istruzioni distinguono prova a memoria e prova con modello.
Il livello viene acquisito prima della consegna: una modifica durante la risposta
non cambia il tentativo attuale. La preferenza nuova viene usata dal successivo.

## Completamenti e bonus

Un round completato registra un evento nascosto `completed:<id>`, una volta sola.
La colonna facoltativa `sblocca_evento` assegna il bonus previsto dai contenuti.
Anche una conclusione insieme al Maestro può sbloccarlo. La stessa colonna
può assegnare un evento dopo una scelta narrativa: entrambi i rami della nuova
scelta della campanella assegnano `bonus:bell-game`, senza giudizio di abilità. Avanzamenti forzati,
errori e silenzio non assegnano un completamento musicale. Nessun punteggio
viene mostrato al bambino; non ci sono penalità relazionali.

Per il duetto è sufficiente uno di questi completamenti, a qualsiasi difficoltà:

- pianoforte: `s03_int_04`;
- percussioni: `t05_int_01`;
- campanella: `c04_int_04`;
- ocarina: `f04_int_04`.

Il primo successo assegna `bonus:duet`. Ripetere lo stesso round non accumula
premi. Lo stato appartiene alla sessione; il collegamento alla persistenza dei
profili resta il punto 1 del lavoro separato sul caregiver.

## Percorso nel concerto

Il bonus si propone dopo l'appello degli strumenti, nella Scena 3, prima della
scelta dello strumento e del concerto. Tutte le righe nuove richiedono l'evento
`bonus:duet`: senza di esso il percorso originale resta invariato.

- **Sì:** il bambino suona liberamente l'ocarina con il flauto di Pan di Sbuffo,
  usando l'accompagnamento già esistente `x_f05_insieme`; segue una battuta nuova
  di Sbuffo. Non si valuta la risposta.
- **No:** il Maestro rimanda il duetto a un'altra volta.

Entrambi i rami tornano alla scelta dello strumento e allo stesso concerto e
finale originali. Se è presente `bonus:bell-game`, questo duetto generico viene
sostituito dal gioco personalizzato derivato dalla scelta della campanella:
[diramazioni e ricordi](diramazioni-storia.md). Non si accodano due inviti.
Il giro «ancora?» riparte dalla Scena 4, senza riproporre il
bonus ogni volta. Il No alla ripetizione del concerto conduce ancora ai saluti.

Le quattro battute del bonus e la nuova consegna a memoria sono registrate con
le voci italiane esistenti, in `Resources/StoryDynamics`. I testi riproducibili
sono in [registrazioni-dinamica-bonus.txt](registrazioni-dinamica-bonus.txt).
Non usare la destinazione audio italiana predefinita dello script ElevenLabs
per questi file: la destinazione è quella Resources indicata sopra.

## Verifica e limiti

Controlli logici in `tools/story_dynamics_checks.cs`; regressioni di interazione
in `tools/story_interaction_checks.cs`. `tools/story_bonus_runtime_checks.cs`
verifica in Play mode il bonus bloccato, i due rami e la riconvergenza, più le
varianti Guidata del turno a memoria delle percussioni e della ninna nanna a
pezzi, con cambio preferenza durante la risposta.

Sono ancora necessarie la valutazione delle nuove interpretazioni in cuffia,
le build desktop e la prova con controller fisico. Il salvataggio su disco,
il pannello caregiver e l'audio binaurale non vengono dichiarati completati.

## Testo suggerito per Git/PR

Commit: `feat(story): extend challenge levels and unlock an optional duet`

Titolo PR: `Difficoltà per turni a memoria e frasi a pezzi, con duetto facoltativo`

Descrizione:

> Estende i livelli di difficoltà ai round a memoria e alle frasi a pezzi,
> mantenendo invariati note e tempi e acquisendo il livello per tentativo.
> I completamenti musicali possono sbloccare un duetto opzionale con Sbuffo:
> accettare o rimandare conduce allo stesso concerto. Include cinque battute
> italiane e controlli logici e runtime. Il collegamento ai salvataggi caregiver
> e la verifica delle build desktop restano separati.
