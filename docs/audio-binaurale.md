# Vento binaurale

Steam Audio Unity **4.8.1** applica una HRTF alle sorgenti 3D della storia.
Le orbite già descritte nello staging attraversano davanti, destra, dietro e
sinistra dell'ascoltatore. Il narratore resta una sorgente 2D centrale.
L'interpolazione bilineare evita salti fra le direzioni del vento.
Distanza, riverbero e abbassamento sotto le voci restano gestiti da EchoQuest;
non sono attivate simulazioni aggiuntive di geometria, occlusione o riflessioni.
L'opzione caregiver per fermare il movimento del vento rimane disponibile.

## Configurazione e distribuzione

Il plugin ufficiale, incluse le librerie native, è incluso in
`Assets/Plugins/SteamAudio` (circa 275 MB non compressi, pacchetto completo). Le impostazioni del progetto selezionano
**Steam Audio Spatializer** e l'uscita **Stereo**. Il menu
**EchoQuest → Audio → Configure Binaural Audio** ripristina queste impostazioni.
Il controllo prima delle build desktop rifiuta una configurazione senza HRTF
oppure con uscita diversa da stereo.

Fonte e aggiornamenti:

- [Release ufficiale 4.8.1](https://github.com/ValveSoftware/steam-audio/releases/tag/v4.8.1)
- [Guida Unity ufficiale](https://valvesoftware.github.io/steam-audio/doc/unity/getting-started.html)
- [Parametri della sorgente](https://valvesoftware.github.io/steam-audio/doc/unity/source.html)
- Archivio: `steamaudio_unity_4.8.1.zip`
- SHA256: `9b7e3689561670e6b4b8e0c579a2d951bb4a0589f7d46c23bc9df923d62940f0`

`python3 tools/get_steam_audio.py` scarica l'archivio ufficiale, verifica il checksum
prima di estrarre e restituisce il percorso del `.unitypackage` da importare
nell'Editor. `--archive /percorso/archivio.zip` permette di verificare un download
esistente. L'importazione standard aggiunge `STEAMAUDIO_ENABLED` alle piattaforme
supportate. Sono richiesti anche i riferimenti `SteamAudioUnity` negli asmdef.
Il nostro asset di impostazioni imposta esplicitamente una lista SOFA vuota:
il plugin appena importato la crea nulla, ma all'avvio ne legge la lunghezza.

Le licenze Apache 2.0 e le notifiche dei componenti/HRTF di terze parti sono in
[`Assets/StreamingAssets/Legal`](../unity/EchoQuestTest/Assets/StreamingAssets/Legal/),
così vengono incluse nei player distribuiti. I binari macOS contengono x86_64 e
arm64; Windows e macOS devono ancora essere eseguiti e ascoltati sui dispositivi.

## Prova ripetibile in cuffia

1. Fermare Play e aprire **EchoQuest → Audio → Open Binaural Wind Test**.
   La scena temporanea non modifica le scene della storia.
2. Collegare cuffie stereo, volume moderato, disattivare mono e altri effetti
   surround del sistema operativo. Avviare Play senza sospendere l'Editor.
3. Si sente la stessa registrazione mono, allo stesso volume e distanza:
   davanti (0–3 s), destra (3–6 s), dietro (6–9 s), sinistra (9–12 s), con tempi nominali.
   Seguono 12 secondi di orbita davanti → destra → dietro → sinistra → davanti.
   Il file del vento contiene pause; non è un rumore continuo.
4. La registrazione dopo lo spatializer viene salvata in `Recordings/`.
   Controllare che non ci siano errori nella Console. Le chiamate CLI durante
   la prova possono bloccare fotogrammi e allungare i segmenti: attendere che
   la registrazione termini prima di interrogare l'Editor.
5. Per il controllo stereo, fermare Play, togliere `binaural` dal componente
   `BinauralWindProbe` e ripetere. Le traiettorie e il clip restano identici.

La misura del segnale può confermare che davanti e dietro ricevono filtri
HRTF diversi. Non dimostra che ogni ascoltatore distingua il retro: la HRTF
predefinita non è personalizzata e la localizzazione dipende anche da cuffie e
anatomia. Rimangono da verificare l'ascolto con i bambini/caregiver e il mix
completo nelle scene, in particolare intelligibilità delle voci e comfort.

Per confrontare due acquisizioni del probe:

```sh
python3 tools/check_binaural_audio.py /percorso/binaurale.wav /percorso/stereo.wav
```

Il controllo individua i quattro soffi iniziali, confronta lo spettro in bande
di ottava e verifica il verso destra/sinistra; rifiuta registrazioni mute o
saturate. Non sostituisce la prova percettiva.

## Verifiche effettuate (Linux, Unity 6000.6.8f1)

- Compilazione Editor riuscita; 151 controlli interazioni, 32 dinamiche e
  12 controlli binaurali runtime passati (`tools/story_*checks.cs`). Questi
  ultimi verificano anche i parametri accettati dal renderer nativo e il
  bypass del narratore.
- Due registrazioni dopo il listener: il controllo stereo ha differenza
  spettrale davanti/dietro di 0.00 dB; la HRTF arriva a 4.11 dB fra le bande
  normalizzate. Destra e sinistra hanno circa 9 dB di differenza fra le orecchie,
  con segno corretto. Nessuna saturazione. Il dato descrive il segnale,
  non una misura della localizzazione percepita.
- Build Linux di prova della scena C5_03 riuscita, senza errori; 16 warning
  CS0618 per API Unity deprecate nel codice ufficiale del plugin. Le librerie
  `libphonon.so` e `libaudioplugin_phonon.so` e le licenze sono presenti nel player.
  Avvio batch di 10 secondi: `Loaded HRTF: default.`, senza eccezioni.
- Provato il cambio scena e l'avvio del vento `o01_sfx_03` nella scena C5_01.
- Download ufficiale verificato con SHA256; un archivio corrotto viene rifiutato
  prima dell'estrazione. Controllate anche FFT con vettori noti, sintassi Python
  e assenza di errori whitespace nel diff.

Non sono stati eseguiti build completi di tutti i capitoli, player Windows/macOS,
verifiche WebGL/mobile o ascolti da parte di bambini e caregiver.

## Testo per la revisione

Branch di lavoro esistente: `feat/dynamic-story-caregiver`.

Commit suggerito: `feat(audio): integrate binaural wind with Steam Audio HRTF`

Titolo PR suggerito: `Integrate binaural wind and headphone verification`

Descrizione pronta:

> Il vento e le altre sorgenti 3D usano Steam Audio 4.8.1 con HRTF e
> interpolazione bilineare, così il passaggio dietro l'ascoltatore riceve filtri
> diversi dal fronte. Il narratore resta centrale. Include configurazione
> stereo, librerie native e licenze, controllo delle build desktop e una prova
> ripetibile nelle quattro direzioni con confronto stereo.
>
> Verifica: 195 controlli C# passati, confronto dei WAV e build Linux di una
> scena riusciti; avvio del player con HRTF caricata. Rimangono ascolto in cuffia,
> mix completo e prove Windows/macOS. Il plugin emette 16 warning CS0618 su
> Unity 6000.6.8f1.

Commit e push vengono eseguiti soltanto su richiesta esplicita.
