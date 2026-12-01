# Recorded sounds

This bank supplies the piano, ocarina, hand chimes and solo claps used by
`tools/music/recorded.py`. Audiences are continuous recordings of actual applause,
rather than random overlaps of individual claps. Runtime assets remain mono 48 kHz
PCM16 WAVs in the Unity story audio folder; this source bank is outside `Assets`.

All 35 recordings are CC0. `manifest.json` records every original URL, author,
source name, converted-file SHA-256 and the pinned VCSL revision.

- [VCSL](https://github.com/sgossner/VCSL/tree/c1ea7bcc3c7309650ab0da9d15c9cd1fbc4a4c7e),
  Versilian Studios: Kawai grand piano sustains, Typical ocarina, solo claps and
  hand chimes. The chime filenames describe an octave below the audible pitch;
  the manifest records their audible pitch so the button notes remain D F A C.
- [Applause: 150 People](https://bigsoundbank.com/applause-150-people-s0019.html),
  Joseph Sardin, BigSoundBank sound 0019: concert audience.
- [Applause #1](https://bigsoundbank.com/applause-1-s2363.html), Dorian Clair,
  BigSoundBank sound 2363: smaller indoor audience.

`LICENSE-CC0.txt` contains the CC0 dedication supplied by VCSL. BigSoundBank's
source pages also dedicate these recordings to CC0.

The renderer trims leading silence and resamples the nearest recorded note with
linear interpolation. It retains natural attacks and tails, applies short release
fades and matches foreground levels without clipping. Bells receive moderate
compression before level matching; short and long examples share the same attack.
Piano detuning and pitch sag remain available for the story's out-of-tune piano.
High piano buttons use a -1.8 dBFS peak target to preserve their audible body; the
other piano buttons retain -4 dBFS. Musical grids and note selections are unchanged.

Some stylised backing and comic sounds (strings, brass, pan flute and synthesized
percussion lanes) remain procedural. Chapter 2's playable percussion already uses
recorded instruments and is retained.

To regenerate the source bank, download each manifest URL and run:

```sh
ffmpeg -i original.wav -ac 1 -ar 48000 -c:a pcm_s16le converted.wav
```

Compare the converted file's SHA-256 with the manifest. Different ffmpeg versions
may change WAV metadata; the committed recordings are the reference inputs.
To regenerate game cues, use `tools/story_placeholder_sfx.py` with the existing
Sonniss/Kenney source cache as documented in the story README, then run
`python3 tools/english_audio.py` to refresh English musical overlays.
