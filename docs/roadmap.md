# Roadmap and status

Last updated: 2026-12-01.

## Where we are

### Done

| Area | What exists | How it's verified |
|---|---|---|
| Firmware: BLE HID gamepad | Bonded HID-over-GATT gamepad on NimBLE, input report (buttons, hat, yaw/pitch/roll), vendor haptic output report, haptics stop on disconnect, bond clearing | Builds with no warnings; native unit tests; **confirmed working on hardware** (pairing, `hid_probe.py monitor` and `haptic`) |
| Protocol v1.0 | [`protocol/hid-report.md`](../protocol/hid-report.md), 98-byte descriptor, PID `0x0001` | Native tests check that descriptor bit counts match the report sizes; probe self-test |
| Host probe tool | `tools/hid_probe.py`: list, monitor, haptic, descriptor, selftest | Self-test passes; used against real hardware |
| DevKitC-1 profile | 8 GPIO buttons, 4-way hat, `FakeImu`, RGB LED haptic stand-in | Hardware-tested |
| Unity test scene | `unity/EchoQuestTest` (Unity 6000.6.8f1): custom Input System layout for the controller, a critter that mirrors orientation, A = colour, B = hop | Runs in the Editor with the real controller on macOS; decoded values checked against raw report bytes |
| ESP32-C3 Super Mini profile (hand-held prototype 1) | 6 GPIO buttons (first-edge debounce), MPU-6050 with Mahony fusion, LED haptic stub; wiring test in `firmware/hwtest/c3-supermini` | Wiring test passed on the breadboard; firmware builds, not yet tested on the board |
| Waveshare ESP32-C6-Touch-LCD-1.47 profile | Real QMI8658A IMU with Mahony fusion, LCD status screen, 2 touch buttons, default env | Builds; orientation signs unit-tested. Hardware checklist in [controller setup](controller-setup.md#imu-axes-check-once-per-board-design) |

### Known gaps and things to check on hardware

- **Waveshare board checklist** (from [controller setup](controller-setup.md)): IMU axis signs
  (`IMU_AXIS_MAP`), touch-to-screen mapping, LCD colours and orientation, and
  whether the BOOT button is GPIO 9 or 8.
- **Yaw can drift during motion** (no magnetometer). At rest it is held and the
  gyro bias re-learned (fixed 2026-11-04: before that, yaw crept steadily even at
  rest). Revisit when the game's use of yaw is known.
- **Haptics are a stub.** No motor driver yet; the stub logs, toggles a GPIO and
  shows a bar on the LCD. Pattern IDs 1–255 are reserved but play as constant.
- **VID/PID are in the pid.codes test range.** A real PID is needed before any
  distribution.
- **Unity test scene: signs and feel not yet confirmed by hand** (see
  [unity-test-scene.md](unity-test-scene.md#done-when)).

## Next milestones

### 1. Unity test scene (done, pending hand check)

A small, playful Unity scene that proves the controller works end to end
inside Unity: an object that rotates with the controller's orientation and
reacts to the two buttons. Details: [unity-test-scene.md](unity-test-scene.md).

Exit criteria:
- [x] The controller is detected by the Unity Input System on macOS. Windows not tried yet.
- [x] Buttons and yaw/pitch/roll decode with the correct scale.
- [ ] Signs confirmed by hand (turning right turns the critter right, and so on).
- [x] Findings about how Unity exposes the device are written down
  ([unity-test-scene.md](unity-test-scene.md#how-unity-sees-the-controller-findings-2026-11-04-macos)).

### 2. Haptics from Unity

Send output report ID 2 from Unity (through the Input System if it can send
HID output reports on our platforms, otherwise through a small native or
hidapi-based plugin). Unity reports `outputReportSize 9` for the device, as
documented, which is a good sign. Exit: a Unity button press makes the controller's haptic
stub fire, as `hid_probe.py haptic` does today.

### 3. Unity input layer for the game

A reusable C# module that mirrors `protocol/hid-report.md`, growing out of the
test scene's `EchoQuestController` layout: device detection,
decoded state (buttons, orientation in degrees), yaw recentering, haptic
commands, and connection/disconnection events that the game can turn into sound.

### 4. Real haptics hardware

Choose motors and a driver, implement a `HapticDriver` for them, and define
the first vibration patterns (pattern IDs 1+). Keep the disconnect failsafe.

### 4b. Hand-held controller prototype: ESP32-C3 Super Mini (wiring agreed 2026-12-01)

USB-powered, one-hand controller: 4 note buttons, Yes/No under the thumb, MPU-6050, INMP441 microphone
wired but unused, no haptics. Decisions, pin map and open questions: [hardware-prototype-c3.md](hardware-prototype-c3.md).

- [x] Choose parts, agree the pin map and wiring diagram.
- [x] Serial wiring test (`firmware/hwtest/c3-supermini/`): pin levels, shorts, I2C, IMU, mic, guided button test. Builds with no warnings.
- [x] Run the wiring test on the breadboard: all checks pass (2026-12-01).
- [ ] Run it again after soldering.
- [x] Controller firmware (env `c3-supermini`): `BOARD_C3_SUPERMINI` profile, MPU-6050 driver on a shared `FusedImu`, first-edge debouncer, immediate button reports, LED haptic stub. Builds with no warnings; native tests pass.
- [ ] Test it on the board: pairing, `hid_probe.py monitor`, Unity.
- [ ] Agree the rest pose, set `IMU_AXIS_MAP` with the axis wizard, check the signs.
- [ ] Before a closed enclosure: erase pairings with a button combination (BOOT won't be reachable).

### 5. Game prototype

Once the game design questions in [vision.md](vision.md#open-questions) are
answered: a first playable audio-only prototype.

### Scene 1 participation (implemented 2026-11-11; listening check pending)

The user approved the five Scene 1 changes: teach Lithos earlier, repeat two
rhythms, answer the rhythm comparison, press at the missing note, and answer
the Maestro's request for help. The optional Intro interaction is outside this scope.
The player now supports confirmation, rhythm comparison, rhythm reproduction
and a scheduled missing-note exercise. These are wired into the 93-item Scene 1; Yes/No use the thumb controls, separate from notes.

- [x] Inspect the current sequence and identify reusable recordings.
- [x] Prepare the implementation plan and 11 new lines, all with Antonio Farina.
- [x] Import the [received lines](audio-da-completare-scena1.md) and shorten repeated button instructions.
- [x] Separate note keys 1–4 from Yes/No (Y/N); leave physical thumb mapping unassigned until hardware testing.
- [x] Map the thumb buttons to HID 5 (Yes) and 6 (No), as wired on the ESP32-C3 prototype.
- [x] Implement interaction timing, retries and input handling, with pure-rule and Play-mode checks.
- [x] Edit script/audio, regenerate CSVs/scenes and complete both final branches in Play tests.
- [ ] Verify the complete flow in headphones with the controller.

See [scena1-interattiva.md](scena1-interattiva.md) for behavior, audio texts,
implementation decisions and acceptance checks. The current story has 93 items and has passed both route checks. Full listening and physical controller checks remain.

### Scenes 2 and 3: the piano and the first battle (implemented 2026-11-17; listening check pending)

Scenes 2-5 of the script were rewritten for more frequent interaction, following
`docs/music/`. Scenes 2 and 3 are now playable in Unity with all their voices,
sounds and music; the chapter's scenes load one after another.

- [x] Voices for Scenes 2-3 (ElevenLabs, same voices and settings as before).
- [x] Music as grid specs in `music/library/capitolo_01.yaml`, checked by
  `tools/music/check.py` (palette, forbidden notes, call register, call warnings) and
  rendered by `tools/music`; Scene 2-3 sounds from `tools/story_placeholder_sfx.py`.
- [x] Scene 2: the index plays the piano, piano/forte (answer Yes), the register choice
  with index/middle (whole button set one octave down or up), the Maestro's rhythm on the piano.
- [x] Scene 3: the first battle against Sbuffo (06-worked-example.md): count-in, a loop that
  never stops, long exchanges with the TOC cue, layers that grow with success, comic taunt
  on failure, an answer round where the child plays the stolen F, fanfare on the bar line.
- [x] Rule checks (80) and Play-mode checks of both scenes; Scene 1 checks still pass.
- [ ] Listen in headphones; tune levels and the synthesised placeholder instruments
  (FluidSynth and a GeneralUser GS bank would replace them, 05-format-and-pipeline.md).
- [x] Scene 4 playable: voices, sounds, free play (`libero`), the Sbuffo question (2026-11-18).
- [x] No more timed presses in a silence (too hard): Scene 1 compares memory and today's piano,
  Scene 3's round 3 is the documented echo La... Fa-Re, the epilogue repeats TA... TA-TA (2026-11-18).
- [x] Intro and Scene 1 voices: pauses no longer split words; two lines re-recorded (2026-11-18).
- [x] Scene 5 and the epilogue playable (2026-11-19): voices (items 56-70), the tamburo on the
  left and the campanella on the right (index / middle choice, the register is kept), the
  epilogue's last TA... TA-TA exchange as free play (nothing counted, silence is fine), the
  Maestro's laugh and the whole song fading out. The chapter now plays from the Intro to the epilogue.
- [x] The chapter plays without breaks: sections follow one another in the same Unity scene (no scene
  load); the debug overlay picks a scene and can stop at its end (2026-11-19).
- [x] Four instruments, one per finger: the campanella replaces the prologue's triangle, the flauto
  is announced in the epilogue as the last stage (2026-11-19).

See [scena2-3-interattive.md](scena2-3-interattive.md).

### Chapters 2 and 3: the tamburo and the campanella (scripts written 2026-11-19; to review)

One chapter per instrument; the Scene 5 choice decides which comes first, and each works in either
order. Both climb from stage 0 to stage 3 with an optional stage-4 extra level, with more interactions
than all of chapter 1. Plan, interaction ladder, menu and what to build: [capitoli-2-3.md](capitoli-2-3.md).

- [x] Scripts (`capitolo_02_il_tamburo.md`, `capitolo_03_la_campanella.md`) and music specs
  (`music/library/capitolo_02_tamburo.yaml`, `capitolo_03_campanella.yaml`, 0 checker errors).
- [ ] Team review of the scripts and the open questions in capitoli-2-3.md.
- [ ] Chapter ids in the extractor, audio menu, saved progress, the songbook.
- [ ] New interaction modes (battito, riconosci, conta, risposta libera, colpo) and battle features
  (short exchanges, help loop, loop changes, attack round, recovered-instrument layers).
- [x] Voices (115 lines with ElevenLabs, `docs/registrazioni-capitoli-2-3.txt`) and sounds: the tamburo and
  the campanella are real CC0 recordings (VCSL timpani and hand bells) tuned to the button pitches;
  ids carry the chapter letter (`tools/story_extract.py --section-letter`) (2026-11-19).
- [x] Chapter 2 (tamburo) playable in Unity from the Prologo to the Epilogo (2026-11-23): regia, scenes in
  `Story/Scenes/Capitolo2_Tamburo`, new interaction modes (`battito`, `eco`, `colpo`, attack round, short exchanges,
  loop changes), Play-mode checks in `tools/story_tamburo_runtime_checks.cs`; chapter 1 goes on into it
  when the child picks the drum.
- [x] Regia, Unity scenes and Play-mode checks for chapter 3 (campanella) (2026-11-23, see below).

### Chapters 4 and 5: the flute and the finale (playable in Unity 2026-11-30; listening check pending)

Chapter 4 (flauto) recovers the last piece of the song and opens after both chapter 2 and chapter 3.
Chapter 5 is the finale: Sbuffo becomes a friend, explains himself, joins the orchestra on bamboo wind chimes,
and the child picks an instrument and plays freely in the song with everyone. New mechanics: held notes
(also on chapter 1's piano) and blowing into a microphone while pressing the buttons (a "no blowing" setting
holds notes with the button; the simulation uses it). Details: [capitoli-4-5.md](capitoli-4-5.md).

- [x] Decisions and draft scripts: `capitolo_04_il_flauto.md`, `capitolo_05_il_concerto.md`.
- [x] Music specs (`music/library/capitolo_04_flauto.yaml`, `capitolo_05_concerto.yaml`, 0 checker errors).
- [x] Voices (99 lines with ElevenLabs, `tools/elevenlabs_voices.py`), sounds (real CC0 ocarina and balafon from
  VCSL), regia, Unity scenes, new interaction modes (`tenuta`, `durate`, `durata` on colpo, `senza_soffio`,
  `strumento`, `vai_a`) and Play-mode checks (`tools/story_flauto_runtime_checks.cs`).
- [x] Held notes in chapter 1 (piano keys last while held; the Maestro explains it in Scene 2).
- [ ] Team review of the scripts; full headphone listening with the controller; playtests.
- [ ] Breath level on the controller (microphone, firmware, report axis), then the breath setting.

### Stories and chapters: an expandable game (agreed 2026-11-30; after chapters 4-5)

The game becomes a set of stories, each with its own chapters: story 1 is today's story with Sbuffo
(piano, drum, bell, flute, the concert), story 2 "Alla scoperta della musica" visits new instruments, one
chapter each (first: maracas, played by shaking the controller). Audio-only menu, saved progress, a
shared songbook, longer ID prefixes. Plan: [storie-e-capitoli.md](storie-e-capitoli.md).

- [ ] Story packages, saved progress, two-level audio menu; move chapters 1-5 into story 1.
- [x] Implement the [caregiver and progress core](caregiver-e-progressi.md): separate local child profiles, preferences, section checkpoints, instrument prerequisites and replays, purple caregiver UI and playing screen. Unity game and audio remain on PC; ESP32-C6 remains the Bluetooth controller; direct development playback is preserved.
- [ ] Verify the caregiver flow in fresh desktop builds, with native screen readers and the physical controller. Complete the full story with restarts and both drum/bell orders; improve recovery of damaged saves. See the plan's remaining-work section.
- [x] Add compact numbered scene cards and a cancellable five-second transition with an accessible icon toggle to the purple playing screen. Normal navigation preserves progress; unfinished scenes block the next step; version-one saves migrate with an original-file backup. See [scene navigation](caregiver-e-progressi.md#scene-selezionabili-durante-lascolto).
- [ ] Shake level (and breath level) on the spare report axes; maracas chapter.

### Shareable web demo (planned 2026-11-16; debug overlay started 2026-11-17)

A demo that tutors and designers can open from a link: an automated Web build
of the Unity project and a debug UI for trying everything by mouse. The survey,
the plan, the open decisions and the task lists are in
[demo/](demo/README.md).

- [x] Survey the Unity project and write the plan.
- [ ] Decide hosting, audio visibility, where the build runs, and how reverb is handled on the Web.
- [ ] Web spike: build once, test audio and input in a browser (W-01 to W-04).
- [ ] Demo shell: first scene, click-to-start, menu (S-01 to S-04).
- [ ] Web-ready runtime and automated build and deploy (W-05 to W-14).
- [ ] Debug UI (D-01 to D-13). First version works in the Editor: seven tabs,
  mouse-driven, 17 new Play-mode checks, all older checks still pass. Open:
  timing strip, key map, build stamp, a walkthrough by hand.

### Repository cleanup (completed 2026-11-12)

Keep runtime behavior, HID reports, story IDs, audio sources and existing local
changes intact. Remove files only after checking references and build inputs.

- [x] Remove the empty root Unity project and generated solution. The project
  remains in `unity/EchoQuestTest`; ignore rules prevent accidental root imports.
- [x] Remove the template scene and build entry. Preserve referenced render/input
  assets, audio originals and the local recovery scene.
- [x] Remove two unread fields, two unused synthesizers, duplicated WAV helpers
  and redundant comments. Later-section choices and hardware profiles remain.
- [x] Remove nine unloadable test subassets from the volume profile and seven
  obsolete renderer references through Unity. Preserve the 19 active volume
  components, renderer masks, render modes, stencil and SSAO settings.
- [x] Verify Unity compilation, 50 rule/configuration checks, 34 interaction
  checks, paused-audio regression and all three Scene 1 routes. Verify 22 native
  firmware tests, probe self-test and three Python audio tests. The 45 generated
  Scene 1 WAVs and four generated CSVs remain byte-identical.
- [x] Resolve all remaining scene/material/render-pipeline references and
  preserve the 93-item Scene 1 with 194 audio clips.

No dependency, firmware behavior or architecture changes. ESP32 target builds
were not rerun: the changed firmware lines are comments only; native tests pass.

### Later

- Controller form factor, battery and power management, and how battery state
  is shown to a blind player.
- A custom PCB as a new `BOARD_*` profile.
- Possibly a magnetometer for absolute heading, if the game needs it.
- A real USB VID/PID allocation.

### Chapter 3: the bell (2026-11-23; listening check pending)

Seven scenes, existing recordings and bell sounds, listening/counting games, question/answer
exchanges, free answers and the optional 3/4 lullaby are wired into the story. Chapter 1's
bell choice opens chapter 3; the instrument epilogues offer the other unplayed chapter.
See [chapter implementation notes](capitoli-2-3.md). Stereo settings, persistent progress,
full headphone listening and controller/child playtests remain pending.

### Chapter 2 percussion and spoken rhythm (2026-11-25)

Four contrasting button sounds (acoustic snare, timpani, crash, cowbell), stronger
feedback, and spoken syllables aligned to the 100 BPM call grid. Each new word is
spoken once, followed by an instrumental model; retries and the two-timbre variation
do not repeat the spoken word. The three Maestro instructions have matching recordings.
Across all three chapters, button sounds and foreground instrument examples lead
the quieter backing, retaining the bell’s directional listening games. See
[foreground instrument mix](music/strumenti-in-primo-piano.md).
See [percussion kit and checks](music/percussion-kit.md).

### Binaural wind (2026-11-30; headphone listening pending)

Steam Audio Unity 4.8.1 is integrated into story 3D sources with bilinear HRTF
interpolation and stereo output. The narrator stays centered. An isolated wind
probe compares four fixed directions and a full orbit against ordinary stereo;
headphone perception and Windows/macOS execution still need human verification.
See [configuration and listening procedure](audio-binaurale.md).

### Chapter continuity revision (2026-11-30; headphone listening pending)

Revised 31 Italian lines across all five chapters and re-recorded them with the
existing ElevenLabs cast. Shorter handoffs preserve instrument discoveries;
Sbuffo remembers earlier exchanges and his Pan flute. Epilogue No options stop
the chapter without promising an unavailable menu. Both 2→3 and 3→2 routes
reach chapter 4 and the concert; see [changes and checks](continuita-capitoli.md).

### Branching scenes and delayed memories (2026-11-30)

Percussion and bell each have a new scene with two distinct activities. Choices
use hidden session events, which Sbuffo remembers before the concert. The bell
choice replaces the generic optional duet with either a bamboo greeting or a
directional bell game; both can be skipped and reach the common concert.
Includes 27 Italian recordings with the existing cast.
See [scope, audio and checks](diramazioni-storia.md).

### Caregiver profiles and dynamic story integrated (2026-11-30)

The caregiver profiles now own the story state (profile format 3): choices,
unlocked bonuses, challenge difficulty and wind motion survive restarts and stay
separate per child. Development jumps work on a copy. Difficulty and wind motion
are profile settings. The checkpoint catalog includes the two new branch scenes.
See [caregiver and progress](caregiver-e-progressi.md).

### English localisation (2026-12-01)

Italian/English selection is available before profile selection, in settings
and in development controls. Includes all five chapters, branches, difficulty
prompts, no-breath variants, English narrative text and system menu speech.
The English cast uses Maestro Baton, Puff and Lithos. Separate Vosk models
recognise Italian sì/no and English yes/no; changing language invalidates old
answers and restarts the scene while preserving a menu pause.
English recording and beat-alignment pipelines retain the Italian assets.
See [recordings, checks and listening limits](english/README.md).

### Recorded foreground sounds and applause (2026-12-01)

Piano, ocarina and hand-chime recordings now share one offline sampler across
buttons, examples and orchestral cues. Solo claps retain their natural decay;
small and concert audiences use continuous CC0 recordings instead of overlapping
random claps. Includes 35 documented source recordings and 256 updated game WAVs,
including the English finale. Playable percussion, narration and musical grids
retain their existing contracts.

Verification: 25 Python tests passed; 71 music specs checked with zero errors and
six existing warnings; English audit found zero missing recordings; Unity
6000.6.8f1 imported and decoded all 256 changed clips. Source hashes, format,
foreground levels, duration comparisons and clipping were checked. Full subjective
headphone listening remains pending. Some stylised backing and comic effects
remain procedural. See [sources and rendering](../music/samples/README.md).
