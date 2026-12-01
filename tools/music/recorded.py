"""Recorded foreground instruments and crowds, mono 48 kHz. See music/samples/README.md."""
from array import array
from functools import lru_cache
import json
import math
from pathlib import Path
import re
import subprocess
import wave

SR = 48000
ROOT = Path(__file__).resolve().parents[2] / "music/samples"


def frequency(note):
    match = re.fullmatch(r"([A-G])(#|b)?(-?\d)", note)
    pitch = "C D EF G A B".index(match[1]) + {None: 0, "#": 1, "b": -1}[match[2]]
    return 440 * 2 ** ((pitch + 12 * (int(match[3]) + 1) - 69) / 12)


@lru_cache(maxsize=1)
def manifest():
    return json.loads((ROOT / "manifest.json").read_text())["samples"]


def trim(samples):
    peak = max(map(abs, samples))
    onset = next(i for i, value in enumerate(samples) if abs(value) > .015 * peak)
    return samples[max(0, onset - 48):]


@lru_cache(maxsize=None)
def read(identifier):
    with wave.open(str(ROOT / (identifier + ".wav"))) as stream:
        assert (stream.getnchannels(), stream.getsampwidth(), stream.getframerate()) == (1, 2, SR)
        samples = array("h", stream.readframes(stream.getnframes()))
    return trim([value / 32768 for value in samples])


@lru_cache(maxsize=None)
def bell_recording(identifier):
    # Bring the ringing body forward without clipping the mallet transient.
    raw = subprocess.check_output([
        "ffmpeg", "-v", "error", "-i", str(ROOT / (identifier + ".wav")),
        "-af", "acompressor=threshold=0.04:ratio=3:attack=0.2:release=80",
        "-ac", "1", "-ar", str(SR), "-f", "s16le", "-"])
    return trim([value / 32768 for value in array("h", raw)])


def fade(samples, attack=0, release=0):
    for i in range(min(len(samples), int(attack * SR))):
        samples[i] *= i / (attack * SR)
    for i in range(min(len(samples), int(release * SR))):
        samples[-1 - i] *= i / (release * SR)
    return samples


def level(samples, target, ceiling=.84):
    window = samples[:int(.15 * SR)]
    rms = math.sqrt(sum(v * v for v in window) / len(window))
    gain = min(target / max(rms, 1e-9), ceiling / max(max(map(abs, samples)), 1e-9))
    return [v * gain for v in samples]


@lru_cache(maxsize=256)
def pitched(instrument, freq, seconds, cents=0, sag=0, wobble=0):
    sources = [entry for entry in manifest() if entry["instrument"] == instrument]
    entry = min(sources, key=lambda item: abs(math.log(freq / frequency(item["note"]))))
    source = bell_recording(entry["id"]) if instrument == "bell" else read(entry["id"])
    ratio = freq / frequency(entry["note"])
    out = []
    position = 0.0
    for i in range(round(seconds * SR)):
        index = int(position)
        fraction = position - index
        out.append(source[index] + (source[index + 1] - source[index]) * fraction if index + 1 < len(source) else 0.0)
        time = i / SR
        bend = cents + sag * min(1, time) + wobble * math.sin(2 * math.pi * 3.2 * time)
        position += ratio * 2 ** (bend / 1200)
    return tuple(out)


def piano(freq, dur=2, vel=.7, damp=None, cents=0, sag=0, wobble=0):
    samples = list(pitched("piano", freq, dur, cents, sag, wobble))
    if damp is not None:
        for i in range(int(damp * SR), len(samples)):
            samples[i] *= math.exp(-(i / SR - damp) / .04)
    return fade(level(samples, .30 * vel), .001, .03)


def ocarina(freq, dur, vel=.5, staccato=False):
    length = .13 if staccato else dur
    samples = list(pitched("ocarina", freq, length + .15))
    return level(fade(samples, .008, .15), .13 * vel)


def bell(freq, dur=3, vel=.7, damp=None):
    # Normalise the uncut attack so long/short examples differ only in duration.
    samples = level(list(pitched("bell", freq, max(3, dur) + .6)), .25 * vel)
    stop, release = (damp, .06) if damp is not None else (dur, .6)
    return fade(samples[:round((stop + release) * SR)], 0, release)


def clap(variant=0):
    return fade(level(list(read(f"clap_{variant % 4 + 1}")), .16, .7), 0, .08)


def applause(seconds, small=False):
    samples = list(read("applause_2363" if small else "applause_19")[:round(seconds * SR)])
    if len(samples) != round(seconds * SR):
        raise ValueError("Audience recording is too short")
    return fade(level(samples, .09 if small else .16, .65), .12, .45)
