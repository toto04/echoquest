#!/usr/bin/env python3
"""Record the voice lines of a registrazioni-*.txt file with the ElevenLabs API.

The file lists one entry per recording:

    12. f01_maes_02_a.mp3 — Maestro Battuta — optional description
    -----
    [warm] The text to say, with an optional ElevenLabs audio tag in square brackets.
    -----

With --lang en (docs/english/recording-script.txt) the same names go under Audio/en/ and Resources/en/.

Story lines (f01_maes_02_a) go to Audio/Voice, interaction lines (eq_...) to Audio/Interazioni, as
16-bit mono WAV at 44.1 kHz, like the earlier recordings. Files that already exist are skipped, so the
script can be run again after adding lines; --force records them again. Afterwards run
tools/stretch_pauses.py on the new story lines, as for the other chapters.

Voices and settings are the ones used for the whole story (Story/README.md): Maestro Battuta = Antonio
Farina, Narratore = Corrado Noventa, Vento (Sbuffo) = Luca Brasi; stability 0.5, similarity 0.75.

Usage (from the repo root; the key is read from the environment, never from the command line):
    ELEVENLABS_API_KEY=... python3 tools/elevenlabs_voices.py docs/registrazioni-capitoli-4-5.txt [--only 'f01_*'] [--dry-run]
"""
from __future__ import annotations

import argparse
from concurrent.futures import ThreadPoolExecutor
import fnmatch
import json
import os
import re
import subprocess
import sys
import tempfile
import urllib.error
import urllib.request
from pathlib import Path

AUDIO = Path("unity/EchoQuestTest/Assets/EchoQuest/Story/Audio")
VOICES = {
    "maestro": "uScy1bXtKz8vPzfdFsFw",   # Antonio Farina - Expressive and Warm
    "narratore": "J098KweijcPPrlgo1irz",  # Corrado Noventa - Mature, Deep and Rough
    "vento": "rgL0xVDlz05Kid06YUgx",      # Luca Brasi - Deep, Profound and Low (Sbuffo)
}
ENTRY = re.compile(r"^\d+\.\s+(?P<file>[\w]+)\.mp3\s+—\s+(?P<who>[^—\n]+?)\s*(?:—[^\n]*)?\n-----\n(?P<text>.*?)\n-----", re.M | re.S)


def voice_for(who: str) -> str:
    key = who.lower()
    for name, voice in VOICES.items():
        if key.startswith(name):
            return voice
    raise SystemExit(f"unknown character: {who}")


RESOURCES = Path("unity/EchoQuestTest/Assets/EchoQuest/Resources")
LANG = "it"


def target(file_id: str) -> Path:
    """Where a recording goes. English files keep the Italian names under an en/ folder; lines the
    game loads from Resources (StoryDynamics, VoiceAnswers) go to Resources/en/<folder>."""
    if LANG == "it":
        return AUDIO / ("Interazioni" if file_id.startswith("eq_") else "Voice") / f"{file_id}.wav"
    for folder in (RESOURCES / name for name in ("StoryDynamics", "VoiceAnswers")):
        if folder.is_dir() and (folder / f"{file_id}.wav").exists():
            return RESOURCES / LANG / folder.name / f"{file_id}.wav"
    return AUDIO / LANG / ("Interazioni" if file_id.startswith("eq_") else "Voice") / f"{file_id}.wav"


def synthesize(key: str, voice: str, text: str, model: str) -> bytes:
    body = json.dumps({
        "text": text, "model_id": model,
        "voice_settings": {"stability": 0.5, "similarity_boost": 0.75},
    }).encode()
    req = urllib.request.Request(
        f"https://api.elevenlabs.io/v1/text-to-speech/{voice}?output_format=mp3_44100_128",
        data=body, headers={"xi-api-key": key, "Content-Type": "application/json", "Accept": "audio/mpeg"})
    try:
        with urllib.request.urlopen(req, timeout=180) as resp:
            return resp.read()
    except urllib.error.HTTPError as e:
        raise SystemExit(f"ElevenLabs error {e.code}: {e.read().decode(errors='replace')[:400]}")


def to_wav(mp3: bytes, path: Path) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.NamedTemporaryFile(prefix="_tts_", suffix=".wav", dir=path.parent, delete=False) as pending:
        temporary = Path(pending.name)
    try:
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "mp3", "-i", "-", "-ac", "1", "-ar", "44100",
                        "-sample_fmt", "s16", str(temporary)], input=mp3, check=True)
        temporary.replace(path)
    finally:
        temporary.unlink(missing_ok=True)


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("script", type=Path)
    ap.add_argument("--only", action="append", default=[], help="glob on the file id (repeatable)")
    ap.add_argument("--force", action="store_true", help="record again files that already exist")
    ap.add_argument("--model", default="eleven_v4")
    ap.add_argument("--dry-run", action="store_true")
    ap.add_argument("--jobs", type=int, choices=range(1, 4), default=1, help="Concurrent recordings (1-3)")
    ap.add_argument("--lang", default="it", choices=["it", "en"],
                    help="en: record the English script into Audio/en and Resources/en, keeping the Italian files")
    args = ap.parse_args()
    global LANG
    LANG = args.lang
    entries = [m.groupdict() for m in ENTRY.finditer(args.script.read_text(encoding="utf-8"))]
    todo = [e for e in entries
            if (not args.only or any(fnmatch.fnmatch(e["file"], g) for g in args.only))
            and (args.force or not target(e["file"]).exists())]
    chars = sum(len(e["text"]) for e in todo)
    print(f"{len(entries)} entries, {len(todo)} to record ({chars} characters)")
    if args.dry_run:
        for e in todo:
            print(f"  {e['file']:40s} {e['who']:18s} {str(target(e['file'])):70s} {e['text'][:50]}")
        return 0
    key = os.environ.get("ELEVENLABS_API_KEY", "").strip()
    if not key:
        raise SystemExit("set ELEVENLABS_API_KEY")
    def record(entry):
        path = target(entry["file"])
        to_wav(synthesize(key, voice_for(entry["who"]), entry["text"].strip(), args.model), path)
        return path

    with ThreadPoolExecutor(max_workers=args.jobs) as executor:
        for start in range(0, len(todo), args.jobs):
            # Bound each batch so an API failure cannot drain credits on queued work.
            futures = [executor.submit(record, entry) for entry in todo[start:start + args.jobs]]
            for k, future in enumerate(futures, start + 1):
                print(f"[{k}/{len(todo)}] {future.result()}", flush=True)
    return 0


if __name__ == "__main__":
    sys.exit(main())
