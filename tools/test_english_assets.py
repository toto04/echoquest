import csv
import io
import re
from pathlib import Path
import unittest
from english_assets import ROOT, MANIFEST
from elevenlabs_voices import ENTRY, voice_for
from english_audio import SR, syllables, fit


class EnglishAssets(unittest.TestCase):
    def test_manifest_covers_all_narrative_and_inline_sound_parts(self):
        rows = list(csv.DictReader(io.StringIO(MANIFEST.read_text())))
        by_id = {row['id']: row for row in rows}
        self.assertEqual(len(rows), len(by_id))
        targets = [row['target'] for row in rows if row['status'] == 'to_record']
        self.assertEqual(len(targets), len(set(targets)))
        script = ROOT / 'unity/EchoQuestTest/Assets/EchoQuest/Story/Script'
        for path in script.glob('*_sequenza.csv'):
            lines = list(csv.DictReader(io.StringIO(path.read_text())))
            for row in lines:
                if row['tipo'] == 'voce':
                    self.assertIn(row['id'], by_id)
                    self.assertTrue(by_id[row['id']]['english_tts'])
                parent = row.get('dentro_battuta')
                if parent:
                    count = sum(1 for line in lines if line.get('dentro_battuta') == parent)
                    parts = [r for r in rows if r['id'].startswith(parent+'_p')]
                    self.assertEqual(len(parts), count+1, parent)

    def test_manifest_covers_interaction_prompts_and_retry_acceptance(self):
        rows = list(csv.DictReader(io.StringIO(MANIFEST.read_text())))
        targets = {Path(row['target']).stem for row in rows}
        self.assertIn('eq_s01_extra_25_riproviamo', targets)
        script = ROOT / 'unity/EchoQuestTest/Assets/EchoQuest/Story/Script'
        for path in script.glob('*_regia.csv'):
            for row in csv.DictReader(io.StringIO(path.read_text())):
                for column in ['consegna','successo','riprova','domanda_riprova','prosegui','attesa_no','senza_soffio','aiuto']:
                    for id in re.findall(r'\beq_\w+', row.get(column) or ''):
                        self.assertIn(id,targets,id)

    def test_script_contains_exactly_the_recordable_entries(self):
        rows = list(csv.DictReader(io.StringIO(MANIFEST.read_text())))
        entries = list(ENTRY.finditer((ROOT/'docs/english/recording-script.txt').read_text()))
        self.assertEqual(len(entries), sum(row['status']=='to_record' for row in rows))
        for entry in entries:
            voice_for(entry['who'])
            self.assertNotIn('Tocco',entry['text'])
            self.assertNotIn('Sbuffo',entry['text'])
            self.assertNotIn('Maestro Battuta',entry['text'])

    def test_syllable_alignment_rejects_unsplit_recordings(self):
        with self.assertRaises(ValueError):
            syllables([.2]*SR, 2)
        sound = [.2]*int(.2*SR)
        parts = syllables(sound + [0]*int(.3*SR) + sound,2)
        self.assertEqual(len(parts),2)
        self.assertLessEqual(len(fit(parts[0],.25)),round(.25*SR))


if __name__ == '__main__':
    unittest.main()
