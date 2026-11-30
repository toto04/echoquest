#!/usr/bin/env python3
"""Check Markdown/CSV/recording consistency for the cross-chapter continuity revision."""
import csv
from pathlib import Path
import re
import wave

from elevenlabs_voices import ENTRY, target
from story_extract import Extractor

ROOT = Path('unity/EchoQuestTest/Assets/EchoQuest/Story')


def main():
    voices = {}
    total = 0
    for chapter, letter in [(1, ''), (2, 't'), (3, 'c'), (4, 'f'), (5, 'o')]:
        stem = f'capitolo_{chapter:02}'
        source = next((ROOT / 'Script').glob(stem + '_*.md'))
        items = Extractor(letter).run(source.read_text().splitlines())
        with (ROOT / 'Script' / (stem + '_sequenza.csv')).open() as f:
            rows = list(csv.DictReader(f))
        authored = [(i.id, i.section, i.branch, i.kind, i.character, i.text, i.inside, i.line) for i in items]
        generated = [(r['id'], r['sezione'], r['ramo'], r['tipo'], r['personaggio'], r['testo'], r['dentro_battuta'], int(r['riga_copione'])) for r in rows]
        assert authored == generated, f'{stem}: generated sequence differs from Markdown'
        assert len({i.id for i in items}) == len(items), f'{stem}: duplicate IDs'
        voices.update({i.id: i for i in items if i.kind == 'voce'})
        with (ROOT / 'Script' / (stem + '_voci.csv')).open() as f:
            voice_rows = list(csv.DictReader(f))
        assert len(voice_rows) == sum(i.kind == 'voce' for i in items), f'{stem}: voice catalog count'
        total += len(items)
    entries = [m.groupdict() for m in ENTRY.finditer(Path('docs/registrazioni-continuita-capitoli.txt').read_text())]
    assert entries, 'No recording instructions found'
    seen = set()
    for entry in entries:
        file_id = entry['file']
        assert file_id not in seen, f'Duplicate recording: {file_id}'
        seen.add(file_id)
        story_id = file_id.rsplit('_', 1)[0]
        expected = re.sub(r'^\[[^\]]+\]\s*', '', entry['text']).strip()
        assert voices[story_id].tts == expected, f'{file_id}: recording text differs from story'
        path = target(file_id)
        original = path.parent / '_originali' / path.name
        for recording in [path, original]:
            assert recording.exists(), f'Missing recording: {recording}'
            assert recording.with_suffix(recording.suffix + '.meta').exists(), f'Missing Unity metadata: {recording}'
            with wave.open(str(recording)) as audio:
                assert audio.getnchannels() == 1 and audio.getframerate() == 44100 and audio.getsampwidth() == 2, f'{recording}: expected mono PCM16 at 44.1 kHz'
                assert audio.getnframes() > 44100, f'{recording}: empty or truncated recording'
    print(f'{total} story items match Markdown; {len(entries)} revised lines match TTS instructions and mono recordings with originals/metadata')


if __name__ == '__main__':
    main()
