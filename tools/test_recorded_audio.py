"""Contracts for the recorded source bank and natural foreground sounds."""
import hashlib
import math
import unittest
import wave

from music import recorded


def correlation(a, b):
    return sum(x * y for x, y in zip(a, b)) / math.sqrt(sum(x * x for x in a) * sum(y * y for y in b))


class RecordedAudioChecks(unittest.TestCase):
    def test_source_bank_is_licensed_and_unchanged(self):
        entries = recorded.manifest()
        self.assertEqual(len(entries), 35)
        for entry in entries:
            with self.subTest(sample=entry['id']):
                path = recorded.ROOT / (entry['id'] + '.wav')
                self.assertEqual(hashlib.sha256(path.read_bytes()).hexdigest(), entry['sha256'])
                self.assertEqual(entry['license'], 'CC0-1.0')
                self.assertTrue(entry['creator'])
                self.assertTrue(entry['url'].startswith('https://'))
                with wave.open(str(path)) as stream:
                    self.assertEqual((stream.getnchannels(), stream.getsampwidth(), stream.getframerate()), (1, 2, 48000))
                self.assertGreater(sum(v * v for v in recorded.read(entry['id'])), 0, 'Source must contain audio before level matching')

    def test_piano_uses_the_recorded_waveform(self):
        sound = recorded.piano(recorded.frequency('D3'), 1, .6)
        original = recorded.read('piano_D3')
        self.assertEqual(len(sound), 48000)
        self.assertGreater(correlation(sound[100:45000], original[100:45000]), .99999)

    def test_applause_preserves_a_continuous_crowd(self):
        sound = recorded.applause(5)
        original = recorded.read('applause_19')
        self.assertEqual(len(sound), 240000)
        self.assertGreater(correlation(sound[6000:210000], original[6000:210000]), .99999)

    def test_bell_duration_does_not_change_its_attack(self):
        long = recorded.bell(recorded.frequency('D5'), 3, .8)
        short = recorded.bell(recorded.frequency('D5'), 3, .8, damp=.3)
        self.assertEqual(long[:4800], short[:4800])
        self.assertLess(len(short), len(long))

    def test_ocarina_holds_a_sustained_note(self):
        sound = recorded.ocarina(recorded.frequency('D4'), 3, .8)
        tail = sound[2*48000:int(2.8*48000)]
        self.assertGreater(math.sqrt(sum(v*v for v in tail) / len(tail)), .025)


if __name__ == '__main__':
    unittest.main()
