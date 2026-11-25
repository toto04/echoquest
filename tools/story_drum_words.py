#!/usr/bin/env python3
"""Place the Maestro's recorded syllables on chapter 2's 100 BPM grid.

The manifest retains the source ranges, so rerenders need no ElevenLabs request.
Only overlong syllables are compressed, with ffmpeg atempo preserving the voice's pitch.
"""
import argparse
import array
import json
from pathlib import Path
import subprocess
import shutil
import wave

SR = 48000
ROOT = Path(__file__).resolve().parents[1]
AUDIO = ROOT / 'unity/EchoQuestTest/Assets/EchoQuest/Story/Audio'


def render(entry, audio_dir=AUDIO):
    result = array.array('h', [0]) * int(1.7 * SR)
    for piece in entry['syllables']:
        duration = piece['end'] - piece['start']
        tempo = max(1, duration / piece['duration'])
        raw = subprocess.check_output([
            'ffmpeg', '-v', 'error', '-ss', str(piece['start']), '-t', str(duration),
            '-i', str(audio_dir / 'Voice/_originali' / entry['source']),
            '-af', f'atempo={tempo}', '-ac', '1', '-ar', str(SR), '-f', 's16le', '-'])
        samples = array.array('h'); samples.frombytes(raw)
        samples = samples[:int(piece['duration'] * SR)]
        peak = max(abs(x) for x in samples)
        # Remove recording silence from the attack, retaining a 3 ms consonant margin.
        first = next(i for i, x in enumerate(samples) if abs(x) >= peak * .02)
        samples = samples[max(0, first - int(.003 * SR)):]
        gain = min(.8 * 32767 / peak, 3)
        offset = round(piece['at'] * SR)
        for i, sample in enumerate(samples):
            fade = min(1, i / (SR * .003), (len(samples) - i - 1) / (SR * .008))
            result[offset + i] = round(sample * gain * max(0, fade))
    dest = audio_dir / 'Interazioni' / (entry['id'] + '.wav')
    with wave.open(str(dest), 'wb') as out:
        out.setnchannels(1); out.setsampwidth(2); out.setframerate(SR)
        out.writeframes(result.tobytes())
    for alias in entry.get('aliases', []):
        shutil.copyfile(dest, audio_dir / 'Interazioni' / (alias + '.wav'))
    return dest


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--manifest', type=Path, default=ROOT / 'music/voices/tamburo_words.json')
    args = parser.parse_args()
    for entry in json.loads(args.manifest.read_text())['words']:
        print(render(entry))
