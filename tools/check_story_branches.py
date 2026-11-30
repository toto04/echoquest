#!/usr/bin/env python3
"""Verify the new branch scripts, conditions and their recording assets."""
import csv
from pathlib import Path
import re
import wave

from elevenlabs_voices import ENTRY, target
from story_extract import Extractor

ROOT = Path('unity/EchoQuestTest/Assets/EchoQuest/Story')


def main():
    catalog = {}
    staging = {}
    for number, letter in [(2, 't'), (3, 'c'), (5, 'o')]:
        stem = f'capitolo_{number:02}'
        source = next((ROOT / 'Script').glob(stem + '_*.md'))
        items = Extractor(letter).run(source.read_text().splitlines())
        with (ROOT / 'Script' / (stem + '_sequenza.csv')).open() as f:
            rows = list(csv.DictReader(f))
        assert [(i.id, i.text, i.branch, i.inside) for i in items] == [(r['id'], r['testo'], r['ramo'], r['dentro_battuta']) for r in rows], stem
        assert len({i.id for i in items}) == len(items), stem
        if number in (2, 3):
            sections = list(dict.fromkeys(i.section for i in items))
            assert sections[-2:] == [letter + '06', letter + '99'], f'{stem}: new scene must lead into the epilogue'
        catalog.update({i.id: i for i in items})
        with (ROOT / 'Script' / (stem + '_regia.csv')).open() as f:
            stage = {r['id']: r for r in csv.DictReader(f) if not r['id'].startswith('#')}
        staging[number] = stage
    entries = [m.groupdict() for m in ENTRY.finditer(Path('docs/registrazioni-diramazioni.txt').read_text())]
    assert len({e['file'] for e in entries}) == len(entries)
    for entry in entries:
        expected = re.sub(r'^\[[^\]]+\]\s*', '', entry['text']).strip()
        if not entry['file'].startswith('eq_'):
            assert catalog[entry['file'][:-2]].tts == expected, entry['file']
        path = target(entry['file'])
        for audio in [path] + ([] if entry['file'].startswith('eq_') else [path.parent / '_originali' / path.name]):
            assert audio.exists() and audio.with_suffix('.wav.meta').exists(), audio
            with wave.open(str(audio)) as w:
                assert (w.getnchannels(), w.getsampwidth(), w.getframerate()) == (1, 2, 44100), audio
                assert w.getnframes() > 44100, audio
    for number, prefix in [(2, 't06'), (3, 'c06')]:
        assert staging[number][prefix + '_int_01']['scelte'] == '5=A;6=B'
        assert {i.branch for i in catalog.values() if i.section == prefix} == {'', 'A', 'B'}
    assert staging[2]['t06_int_02']['esempi'] != staging[2]['t06_int_03']['esempi']
    assert not staging[2]['t06_int_02'].get('soffio') and staging[2]['t06_int_03']['soffio']
    assert staging[3]['c06_int_01']['sblocca_evento'] == 'bonus:bell-game'
    assert staging[3]['c06_int_02']['modalita'] == 'libero'
    for id in ['c06_int_03', 'c06_int_04']:
        row = staging[3][id]
        assert row['modalita'] == 'riconosci' and row['chiedi'] == 'sempre' and row['tentativi'] == '2'
        assert not row.get('domanda_riprova') and row['prosegui'].startswith('eq_branch_bell_')
    new_concert = [i for i in catalog.values() if i.section == 'o03' and
                   (i.id.startswith('o03_maes_') and int(i.id.rsplit('_', 1)[1]) >= 10 or
                    i.id.startswith('o03_vent_') and int(i.id.rsplit('_', 1)[1]) >= 3 or
                    i.id.startswith('o03_int_') and int(i.id.rsplit('_', 1)[1]) >= 7)]
    for item in new_concert:
        gate = staging[5][item.id]['richiede_evento']
        expected = 'choice:t06_int_01:' if item.id in ['o03_vent_03', 'o03_vent_04'] else 'choice:c06_int_01:'
        assert gate.startswith(expected) and gate[-1] in 'AB', item.id
    assert staging[5]['o03_int_07']['richiede_evento'].endswith(':A')
    assert staging[5]['o03_int_10']['richiede_evento'].endswith(':B')
    assert all(r['esclude_evento'] == 'bonus:bell-game' for r in staging[5].values() if r.get('richiede_evento') == 'bonus:duet')
    for side, x in [('sinistra', -5), ('destra', 5)]:
        assert float(staging[5]['x_c02_' + side]['x']) == x
    print(f'{len(entries)} recorded lines, exclusive paths/bonuses and directional audio verified')


if __name__ == '__main__':
    main()
