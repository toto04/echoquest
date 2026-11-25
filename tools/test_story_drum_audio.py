"""Asset regressions for audible button hits and spoken words on the beat.
Run: python3 tools/test_story_drum_audio.py [--audio-dir PATH]
"""
import argparse
import csv
import array
import math
from pathlib import Path
import unittest
import wave

DEFAULT = Path(__file__).resolve().parents[1] / 'unity/EchoQuestTest/Assets/EchoQuest/Story/Audio'
parser = argparse.ArgumentParser(); parser.add_argument('--audio-dir', type=Path, default=DEFAULT)
args, remaining = parser.parse_known_args()


def read(path):
    with wave.open(str(path)) as f:
        assert f.getnchannels() == 1 and f.getsampwidth() == 2, path
        rate = f.getframerate(); samples = array.array('h', f.readframes(f.getnframes()))
    return rate, samples


def rms(samples):
    return math.sqrt(sum(x*x for x in samples) / len(samples)) / 32768


class DrumAudioChecks(unittest.TestCase):
    def test_buttons_are_present_over_the_backing(self):
        levels = []
        for note in ['re', 'fa', 'la', 'do']:
            with self.subTest(button=note):
                rate, data = read(args.audio_dir / 'Sfx' / f'x_t01_tamburo_{note}.wav')
                level = rms(data[:round(.15 * rate)]); levels.append(level)
                self.assertGreaterEqual(level, .2, 'The attack must stand out above the practice bed')
                self.assertLessEqual(max(abs(x) for x in data), round(.9 * 32768), 'Retain headroom')
        self.assertGreater(levels[0], max(levels[1:]), 'The snare is the most present button')

    def test_introduction_demonstrates_all_four_instruments(self):
        rate, data = read(args.audio_dir / 'Sfx/t01_sfx_01.wav')
        for at in [0, 1.1, 2.2, 3.3]:
            with self.subTest(introduction_onset=at):
                start = round(at * rate)
                self.assertGreater(rms(data[start:start+round(.15*rate)]), .15, 'Four clear, separate examples')

    def test_before_and_after_use_the_button_snare(self):
        rate, button = read(args.audio_dir / 'Sfx/x_t01_tamburo_re.wav')
        _, regular = read(args.audio_dir / 'Sfx/x_t01_regolare.wav')
        _, stumbling = read(args.audio_dir / 'Sfx/x_t01_inciampa.wav')
        count = round(.15 * rate)
        self.assertEqual(regular[:count], stumbling[:count], 'Only timing may change between examples')
        a, b = button[:count], regular[:count]
        correlation = sum(x*y for x,y in zip(a,b)) / math.sqrt(sum(x*x for x in a) * sum(y*y for y in b))
        self.assertGreater(correlation, .999, 'The demonstration must use the current button snare')

    def test_examples_match_button_audio_and_playback(self):
        ids = ['t01_sfx_01', 't01_sfx_02', 't01_sfx_03', 'x_t01_regolare',
               'x_t01_inciampa', 't02_sfx_01', 't02_sfx_02', 't02_sfx_03',
               'x_t02_tempo_80', 'x_t02_tempo_100', 'x_t02_tempo_130']
        rate, button = read(args.audio_dir / 'Sfx/x_t01_tamburo_re.wav')
        with (args.audio_dir.parent / 'Script/capitolo_02_regia.csv').open() as f:
            staging = {r['id']: r for r in csv.DictReader(f)}
        for name in ids:
            with self.subTest(example=name):
                _, example = read(args.audio_dir / 'Sfx' / f'{name}.wav')
                count = round(.4 * rate)  # Before the next stroke, including the fastest 130 BPM example.
                self.assertEqual(button[:count], example[:count], 'Same stroke and gain as the index')
                row = staging[name]
                for column in ['x', 'y', 'z', 'a_x', 'a_y', 'a_z', 'filtro_hz']:
                    self.assertEqual(row[column], '', 'Direct sound without distance, reverb or filtering')
                self.assertEqual(float(row['volume']), float(staging['x_t01_tamburo_re']['volume']))

    def test_buttons_stand_above_their_beds_in_every_chapter(self):
        for prefix, suffixes, bed in [
            ('x_piano_', ['re_grave', 'fa_grave', 'la_grave', 'do_grave', 're_acuto', 'fa_acuto', 'la_acuto', 'do_acuto'], 'x_s03_base_l0_grave'),
            ('x_t01_tamburo_', ['re', 'fa', 'la', 'do'], 'x_t03_allenamento_l0'),
            ('x_c01_campanella_', ['re', 'fa', 'la', 'do'], 'x_c03_allenamento_l0')]:
            rate, backing = read(args.audio_dir / 'Sfx' / (bed + '.wav'))
            bed_level = rms(backing[:round(.15 * rate)]) * .4
            for suffix in suffixes:
                with self.subTest(button=prefix+suffix):
                    rate, hit = read(args.audio_dir / 'Sfx' / (prefix+suffix+'.wav'))
                    level = rms(hit[:round(.15*rate)])
                    self.assertGreaterEqual(level, .16)
                    self.assertGreaterEqual(level, 2.8 * bed_level, 'About 9 dB above the backing attack')
                    self.assertLessEqual(max(abs(x) for x in hit), round(.86*32768))

    def test_story_calls_the_group_percussions(self):
        with (args.audio_dir.parent / 'Script/capitolo_02_voci.csv').open() as f:
            voices = {r['id']: r['testo_tts'].lower() for r in csv.DictReader(f)}
        self.assertIn('percussioni', voices['t00_maes_01'])
        self.assertIn('percussioni', voices['t99_narr_01'])
        self.assertIn('rullante', voices['t01_maes_05'])
        for text in voices.values():
            self.assertNotIn('crash', text, 'Use piatto in the Italian narration')
            self.assertNotIn('cowbell', text, 'Use campanaccio in the Italian narration')
            self.assertNotIn('il nostro è un timpano', text)

    def test_bell_duration_comparison_keeps_the_same_attack(self):
        rate, long = read(args.audio_dir / 'Sfx/x_c01_lungo.wav')
        _, short = read(args.audio_dir / 'Sfx/x_c01_corto.wav')
        self.assertEqual(long[:round(.1*rate)], short[:round(.1*rate)])
        self.assertGreater(len(long), 4 * len(short))

    def test_instructions_describe_the_single_spoken_model(self):
        with (args.audio_dir.parent / 'Script/capitolo_02_voci.csv').open() as f:
            voices = {r['id']: r['testo_tts'].lower() for r in csv.DictReader(f)}
        for id in ['t03_maes_01', 't03_maes_02', 't03_maes_03']:
            text = voices[id]
            self.assertIn('una volta', text)
            self.assertIn('rullante', text)
            self.assertNotIn('due volte', text)
        with (args.audio_dir.parent / 'Script/capitolo_02_regia.csv').open() as f:
            rows = {r['id']: r for r in csv.DictReader(f)}
        self.assertEqual(rows['t04_int_05']['aiuto'], '', 'Do not suggest colibri over the gallop')

    def test_cowbell_is_a_recording(self):
        source = args.audio_dir / 'Sfx/_originali/v_cowbell_acoustic_v3.wav'
        rate, raw = read(source)
        self.assertGreater(len(raw), round(.7 * rate), 'Retain the original acoustic recording')
        _, played = read(args.audio_dir / 'Sfx/x_t01_tamburo_do.wav')
        self.assertGreater(rms(played[:round(.15*rate)]), .2)

    def test_spoken_syllables_start_on_the_call_grid(self):
        for name, times in [('mela', [0, .6]), ('colibri', [0, .3, .6]), ('tartaruga', [0, .3, .6, 1.2])]:
            rate, data = read(args.audio_dir / 'Interazioni' / f'eq_t03_word_{name}.wav')
            for at in times:
                with self.subTest(word=name, onset=at):
                    start = round(at * rate)
                    self.assertGreater(rms(data[start:start+round(.04*rate)]), .002, 'Audible consonant at the grid onset')
                    if at:
                        self.assertLessEqual(max(abs(x) for x in data[start-round(.015*rate):start-round(.005*rate)]), 1, 'No syllable ahead of its beat')
            self.assertLess(len(data) / rate, 1.8, 'Leave the TOC beat free')


if __name__ == '__main__':
    unittest.main(argv=['test_story_drum_audio', *remaining])
