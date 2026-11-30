# Raccontare gli strumenti a bambini ciechi

Il gioco deve funzionare anche per chi non ha mai visto. Le descrizioni non richiedono
ricordi visivi: partono da suono, materiali, parti, spazio e movimenti delle mani.
Non si chiede di chiudere gli occhi, riconoscere colori o guardare un oggetto.

Le mani restano sul controller: «immagina di seguire il bordo» è una descrizione,
non la richiesta di toccare uno strumento che il gioco non mette a disposizione.
Un termine come «rotondo» viene accompagnato dal percorso: seguire il bordo,
fare tutto il giro e tornare al punto di partenza. «Vibrare» viene spiegato come
«tremare molto in fretta». Dopo la spiegazione arriva il suono dello strumento.

## Aggiornamenti del 23 e 25 novembre 2026

- **Pianoforte, Scena 2:** la storia di Cristofori è già presente. La presentazione
  spiega cassa di legno, gambe, corde e fila di leve lisce; alcuni tasti sono rialzati.
  Si conserva il rumore del tasto fra le due parti della registrazione.
- **Tamburo, Prologo:** breve racconto dei tamburi di legno e pelle nell'antico Egitto,
  portati anche appesi al collo. Non si attribuisce a qualcuno l'invenzione del tamburo.
- **Percussioni, Scena 1:** la presentazione descrive rullante, timpano, crash e
  campanaccio attraverso materiali, corpi cavi, bordi e vibrazioni; seguono quattro
  esempi nello stesso ordine. Il timpano è uno dei quattro strumenti.
  La similitudine della fila che cammina «senza guardarsi» è sostituita da un gruppo
  che comincia a cantare in momenti diversi.
- **Campanella:** breve richiamo alle campane dell'antica Roma; manico, corpo cavo,
  apertura rivolta in basso e batacchio che colpisce la parete dall'interno.

Gli ID restano gli stessi: le battute aggiornate vengono registrate di nuovo senza
rinumerare scene o interazioni. Restano Antonio Farina per il Maestro, Corrado Noventa
per il Narratore e Luca Brasi per Sbuffo; file mono e pause elaborate dagli originali
con `tools/stretch_pauses.py`. Il capitolo 2 segue ora la famiglia delle percussioni
dal prologo all’epilogo, con lo stesso kit nei confronti, nei ricordi e nella ripresa.

## Aggiornamento del 30 novembre 2026: capitoli 4 e 5

- **Flauto dolce (capitolo 4, Scena 1):** tubo di legno lungo quanto il braccio del bambino, vuoto dentro e
  liscio; in cima una punta stretta dove si soffia; lungo il tubo una fila di buchi che le dita chiudono. È l'aria
  che trema dentro il tubo a cantare. Breve racconto del flauto d'osso di Hohle Fels («circa trentacinquemila
  anni»), senza chiamarlo il più antico. Aggancio alla scuola: «forse a scuola hai già sentito...».
- **Flauto di Pan (capitolo 4, Scena 4):** tanti tubi di canna, una pianta con il fusto vuoto dentro, legati in fila
  dal più lungo al più corto; niente buchi, si soffia sopra il bordo; i tubi lunghi fanno le note gravi, i corti le
  acute. Gli antichi Greci e il dio Pan; il mito della ninfa Siringa non si racconta.
- **Campane a vento di bambù (capitolo 5, Scena 2):** un pezzo di legno rotondo e piatto «come un sottobicchiere»,
  tubi di bambù appesi in cerchio, un pezzetto di legno nel mezzo e una piccola vela che il vento spinge «come
  spinge la tua giacca». Tubi lunghi gravi, corti acuti. Nell'antica Roma si appendevano vicino alle porte
  campanelle mosse dal vento; non se ne racconta lo scopo né la forma.
- Ogni parola nuova viene spiegata la prima volta: concerto, banda, bambù, canna.

### Fonti

- [National Geographic, «Bone Flute Is Oldest Instrument, Study Says»](https://www.nationalgeographic.com/culture/article/bone-flute-is-oldest-instrument--study-says):
  flauto di osso di grifone da Hohle Fels, cinque buchi, circa 35.000 anni (Conard e colleghi, *Nature*, 2009).
- [World History Encyclopedia, «Panpipes»](https://www.worldhistory.org/Panpipes/): tubi di canna senza buchi,
  legati; l'altezza dipende dalla lunghezza; il nome legato a Pan.
- [The Met, ornamento in bronzo appeso a un tintinnabulum](https://www.metmuseum.org/art/collection/search/255086) e
  [Archaeology Magazine, Viminacium, 2023](https://archaeology.org/news/2023/11/16/231116-serbia-roman-windchime):
  campanelle romane appese e mosse dal vento.

## Verifica delle registrazioni

Le nuove battute usano le voci originali con `eleven_v4`, stabilità 0,5 e similarità
0,75, convertite in WAV mono a 44.100 Hz. Gli originali sono conservati
in `Audio/Voice/_originali/`; gli stessi GUID degli audio riprodotti restano validi.
Le pause interne vengono allungate di 0,35 secondi quando durano almeno 0,28 secondi.

Sette controlli in Play mode con Unity 6000.6.8f1 verificano caricamento e fine delle
sei battute, più il suono del tasto fra le due parti della spiegazione del pianoforte.
I livelli di picco restano sotto 0 dBFS; il volume medio è confrontabile con le battute
vicine. La trascrizione automatica delle sei battute è stata controllata; due passaggi
poco chiari nella prima trascrizione sono stati confermati con un secondo modello.
ID e ordine degli elementi nei tre capitoli sono invariati.

## Fonti storiche

- [The Met, tamburo egizio, 664–332 a.C.](https://www.metmuseum.org/art/collection/search/552813):
  legno e pelle; strumenti di questo tipo appesi al collo e suonati con le mani.
- [The Met, campanella romana del I secolo d.C.](https://www.metmuseum.org/art/collection/search/502178):
  bronzo, uso di campane nella vita romana e possibili applicazioni agli animali.
- [The Met, timpano con corpo in rame e pelle](https://www.metmuseum.org/art/collection/search/501905).
- [The Met, collezione di strumenti musicali](https://www.metmuseum.org/departments/musical-instruments):
  pianoforte di Cristofori del 1720, costruito a Firenze.

L'ascolto con bambini ciechi e il riscontro di educatori restano necessari per valutare
comprensione, durata e parole nuove; questi testi non sono ancora validati con loro.
