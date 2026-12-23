# EchoQuest documentation

Start here if you are new to the project, human or AI.

| Document | What it covers |
|---|---|
| [vision.md](vision.md) | The idea: who EchoQuest is for, what the game and controller are meant to be, guiding principles, and what is still undecided |
| [architecture.md](architecture.md) | How the pieces fit together: controller hardware, firmware, BLE HID protocol, host tools, Unity. Includes the design decisions and why we made them |
| [roadmap.md](roadmap.md) | Where the project is now, what's been verified, and what comes next |
| [controller-setup.md](controller-setup.md) | Supported boards, flashing, wiring, pairing, manual hardware tests, troubleshooting |
| [unity-test-scene.md](unity-test-scene.md) | The next milestone: a small Unity scene to try the controller end to end, and how it will be built |
| [scena1-interattiva.md](scena1-interattiva.md) | Five approved Scene 1 changes, reuse of existing recordings, new voice lines and gameplay verification |
| [capitoli-2-3.md](capitoli-2-3.md), [capitoli-4-5.md](capitoli-4-5.md) | Chapters 2-5 of the story: the drum, the bell, the flute and the final concert; interaction ladders, decisions and open questions |
| [diramazioni-storia.md](diramazioni-storia.md) | Scene alternative, ricordi delle scelte e bonus personalizzati con le nuove voci italiane |
| [continuita-capitoli.md](continuita-capitoli.md) | Raccordi narrativi, progressione di Sbuffo, registrazioni e verifiche dei due ordini di viaggio |
| [audio-binaurale.md](audio-binaurale.md) | Steam Audio HRTF, configurazione, licenze e prova del vento in cuffia |
| [scelte-difficolta-audio-spaziale.md](scelte-difficolta-audio-spaziale.md) | Scelte con conseguenze, dialoghi e bonus nascosti, difficoltà caregiver e vento attorno al giocatore |
| [english/](english/README.md) | Copione inglese dei cinque capitoli, manifest delle battute e prompt bilingui |
| [risposte-a-voce.md](risposte-a-voce.md) | Risposte Sì/No offline con il microfono del computer, preparazione e limiti |
| [storie-e-capitoli.md](storie-e-capitoli.md) | Plan for an expandable game: several stories, each with its chapters, an audio menu, saved progress, new instruments (maracas) |
| [caregiver-e-progressi.md](caregiver-e-progressi.md) | Piano: Unity e area caregiver sul PC, controller ESP32-C6, profili locali, ripresa, sblocchi e repliche; conservazione modalità dev e build desktop |
| [demo/](demo/README.md) | Plan for the shareable demo: current state of the Unity project, automated web build, debug UI and demo shell, with task lists |
| [hardware-prototype-c3.md](hardware-prototype-c3.md) | First hand-held controller prototype (ESP32-C3 Super Mini, MPU-6050, 6 buttons, INMP441): decisions, pin map, wiring diagram, the serial wiring test, and what is open for later prototypes |
| [development-workflow.md](development-workflow.md) | How we work: AI-assisted development with Claude Code, PlatformIO and the Unity CLI, and the rules for changes |
| [music/](music/README.md) | Music composition guidelines for battles: the fixed four-note palette, writing calls and backing loops, the battle cue sheet, the snippet format and checks for AI agents, a worked example, and open questions |

Reference material that lives elsewhere in the repo:

- [`../README.md`](../README.md): what EchoQuest is, the demo and its keys, quick start.
- [`../protocol/hid-report.md`](../protocol/hid-report.md): **single source of truth** for the HID report byte layout.
- [`../CLAUDE.md`](../CLAUDE.md): short operating instructions for AI coding agents (layout, commands, conventions).
