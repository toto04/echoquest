import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

import elevenlabs_voices as voices


class RecordingTargets(unittest.TestCase):
    def test_languages_have_separate_destinations(self):
        with patch.object(voices, 'LANG', 'it'):
            italian = voices.target('p00_narr_01_a')
        with patch.object(voices, 'LANG', 'en'):
            english = voices.target('p00_narr_01_a')
        self.assertEqual(italian, voices.AUDIO / 'Voice/p00_narr_01_a.wav')
        self.assertEqual(english, voices.AUDIO / 'en/Voice/p00_narr_01_a.wav')

    def test_resource_prompts_keep_their_resource_folder(self):
        with tempfile.TemporaryDirectory() as directory:
            root = Path(directory)
            (root / 'VoiceAnswers').mkdir()
            (root / 'VoiceAnswers/eq_ripeti_maestro.wav').touch()
            with patch.object(voices, 'RESOURCES', root), patch.object(voices, 'LANG', 'en'):
                self.assertEqual(voices.target('eq_ripeti_maestro'),
                                 root / 'en/VoiceAnswers/eq_ripeti_maestro.wav')
                self.assertEqual(voices.target('eq_example'),
                                 voices.AUDIO / 'en/Interazioni/eq_example.wav')


if __name__ == '__main__':
    unittest.main()
