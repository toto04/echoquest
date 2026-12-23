# EchoQuest

> **Wind:** Now I've got the music!<br>
> **Maestro Baton:** What?! Come back here at once!<br>
> **Wind:** Catch me if you can! Ffffffff!

A rude wind called Puff has walked into a concert and left with the song. You get
it back by listening, answering and playing four notes.

EchoQuest is an audio game for blind and visually impaired children, with its own
Bluetooth controller. A child never needs the screen to play. The screen is there
for whoever is helping.

![A grown-up picks the profile "robin", opens the story and resumes the piano chapter. Once the story plays, the screen shows only the chapter, its scenes and the four notes.](docs/images/start-a-story.webp)

## Play the demo

Put headphones on first. The wind moves around your head, and through speakers
you'd miss that.

Download the [2026-12-01 demo](https://github.com/toto04/echoquest/releases/tag/demo-2026-12-01)
for Windows, macOS (Apple silicon) or Linux. Each zip is about 300 MB. The builds
aren't signed, so Windows and macOS will complain the first time. The release page
says what to click.

You don't need the controller. A keyboard will do:

| Key | What it does |
|---|---|
| `1` `2` `3` `4` | the four notes: D, F, A, C |
| `Y` or `S` | yes |
| `N` | no, when there's a question |
| `Space` | pause and resume, or confirm when there's a choice to make |
| `R` | repeat the last line |
| `←` `→` | turn your head, `Home` faces forward again |
| `Backspace` | restart the scene |
| `Esc` | pause and open the menu |
| `F2` | voice guide for the menus |

Careful with `N` when nobody has asked anything: it skips the line, which is a
development shortcut, and the game stops saving that child's progress.

## The story

*Puff and the Stolen Song* has five chapters. It starts at the piano. Then you
choose between the drum and the little bell, and play the other one next. The
flute comes after both, and the concert is last. Puff remembers some of your
choices along the way.

It's narrated in Italian and English. With spoken answers turned on in the
profile's settings and a microphone, a child can say yes or no out loud. The game
recognises the word on the computer itself and sends no audio anywhere. The
buttons always work too.

Each child gets a profile with their own progress and difficulty, saved on that
computer.

## The controller

![The four note buttons D, F, A and C sit under the index, middle, ring and little finger. Yes and No sit under the thumb. Buttons and orientation go to the game over Bluetooth LE; vibration on the way back isn't finished.](docs/images/controller.svg)

This is the layout of the first hand-held prototype, built around an ESP32-C3
Super Mini. In the story the controller is called Lithos and has opinions.

To the computer it's an ordinary Bluetooth gamepad: no driver, no PIN. It also
knows which way it's pointing. The story can turn your head with it, but that's
off by default (`F1`, then *Room*).

Two development boards run the same firmware, one of them with a touch screen in
place of the buttons. All three send the same reports, so the game can't tell them
apart. Pins, pairing and tests are in [controller setup](docs/controller-setup.md).

## Where it stands

- The five chapters play from start to finish in the desktop demo.
- Bluetooth, input and orientation work. As of 1 December, the hand-held prototype
  had passed its wiring test on a breadboard but hadn't run the controller
  firmware yet.
- **Nothing vibrates yet.** The firmware accepts vibration commands and lights an
  LED or a bar on the screen. There are no motors, and the game doesn't send
  commands.

The [roadmap](docs/roadmap.md) has the details, including what nobody has tested
by hand.

## Work on it

**The firmware** needs [PlatformIO](https://platformio.org/):

```sh
cd firmware
pio run -e c3-supermini -t upload -t monitor   # the hand-held prototype
pio test -e native                             # unit tests, no board needed
```

Without `-e` you build for the Waveshare board with the touch screen.

**The game** needs Unity 6000.6.8f1. Run `tools/get_vosk.sh` once to download the
speech recognition, then add `unity/EchoQuestTest` in Unity Hub. The root of the
repository isn't a Unity project.

`F1` opens the debug panel, in the demo too. It jumps to any scene, plays the story
up to three times faster and shows the line being spoken. Jumping around or forcing
an answer also stops saving progress, so don't try it on a child's profile halfway
through the story.

![The debug panel open over the piano chapter, with playback controls, speed, the text of the current line and the list of sounds in the scene.](docs/images/debug-overlay.webp)

| Folder | What's in it |
|---|---|
| [`firmware/`](firmware/) | the controller, for ESP32-C3 and ESP32-C6 |
| [`protocol/`](protocol/hid-report.md) | the bytes the controller and the game exchange |
| [`unity/EchoQuestTest/`](unity/EchoQuestTest/) | the game, script and recordings included |
| [`music/`](music/) | sources for the battle music and the instruments |
| [`tools/`](tools/) | the [controller probe](tools/hid_probe.py), audio pipelines, demo builds |
| [`docs/`](docs/README.md) | the idea, the architecture, the chapters. Partly in Italian |

If you work with a coding agent, [`CLAUDE.md`](CLAUDE.md) is what it should read
first.
