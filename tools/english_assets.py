#!/usr/bin/env python3
"""Build the English recording script and runtime text table from the reviewed manifest."""
import argparse
import csv
import io
import json
from pathlib import Path
import re
import shutil

ROOT = Path(__file__).resolve().parents[1]
MANIFEST = ROOT / 'docs/english/recording-manifest.csv'
RESOURCES = ROOT / 'unity/EchoQuestTest/Assets/EchoQuest/Resources/en'


def generate():
    rows = list(csv.DictReader(io.StringIO(MANIFEST.read_text(encoding='utf-8'))))
    script = ['EchoQuest — English recording script',
              'Maestro Baton, Puff and Lithos. Use --lang en. Only separator contents are spoken.', '']
    entries = []
    texts = []
    seen = set()
    for row in rows:
        text = row['english_tts'].strip()
        if not text:
            raise ValueError('Missing translation: ' + row['id'])
        if row['id'] in seen:
            raise ValueError('Duplicate translation: ' + row['id'])
        seen.add(row['id'])
        texts.append({'id': row['id'], 'text': re.sub(r'\[[^]]*\]', '', text).strip()})
        if row['status'] != 'to_record':
            continue
        filename = Path(row['target']).stem
        entries.append((filename, row['speaker'], text))
        script.extend([f'{len(entries)}. {filename}.mp3 — {row["speaker"]}', '-----', text, '-----', ''])
    (ROOT / 'docs/english/recording-script.txt').write_text('\n'.join(script), encoding='utf-8')
    RESOURCES.mkdir(parents=True, exist_ok=True)
    (RESOURCES / 'story-texts.json').write_text(json.dumps({'entries': texts}, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')
    return rows, entries


def missing_audio(rows):
    assets = ROOT / 'unity/EchoQuestTest/Assets/EchoQuest'
    missing = []
    for row in rows:
        if row['status'] in ('to_record', 'alias'):
            path = assets / ('Story/' + row['target'] if row['target'].startswith('Audio/') else row['target'])
            if not path.is_file():
                missing.append(row['id'])
    for name in ['s01_sfx_26', 'x_t02_conta_1', 'x_t02_conta_2', 'x_t02_conta_3', 'x_t02_conta_4',
                 'x_t05_bacchetta', 'x_c05_bacchetta', 'x_f01_conta', 'x_o05_finale']:
        if not (assets / 'Story/Audio/en/Sfx' / (name+'.wav')).is_file():
            missing.append(name)
    return missing


def archive_references(rows):
    assets = ROOT / 'unity/EchoQuestTest/Assets/EchoQuest'
    for row in rows:
        if row['status'] != 'reference_only':
            continue
        path = assets / ('Story/' + row['target'])
        if path.is_file():
            archive = path.parent / '_references' / path.name
            archive.parent.mkdir(parents=True, exist_ok=True)
            if archive.exists():
                raise FileExistsError(archive)
            shutil.move(path, archive)
            meta = Path(str(path)+'.meta')
            if meta.is_file():
                shutil.move(meta, Path(str(archive)+'.meta'))


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--check-audio', action='store_true')
    parser.add_argument('--archive-reference-audio', action='store_true')
    args = parser.parse_args()
    rows, entries = generate()
    print(f'{len(rows)} translated entries; {len(entries)} recordings')
    if args.archive_reference_audio:
        archive_references(rows)
    if args.check_audio:
        missing = missing_audio(rows)
        print(f'{len(missing)} missing recordings')
        if missing:
            print('\n'.join(missing))
            raise SystemExit(1)
