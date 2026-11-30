#!/usr/bin/env python3
"""Compare PCM16 stereo captures from BinauralWindProbe (HRTF and ordinary stereo).

The probe uses s04_sfx_06.wav. Its first four audible wind bursts are the
fixed front/right/back/left positions. Ignore short trailing breaths and the
later orbit. Signal checks cannot establish perceived rear localization.
"""
import argparse
import array
import bisect
import cmath
import json
import math
import sys
import wave


def fft(samples):
    """In-place radix-2 FFT, keeping this verification tool dependency-free."""
    n = len(samples)
    j = 0
    for i in range(1, n):
        bit = n >> 1
        while j & bit:
            j ^= bit
            bit >>= 1
        j ^= bit
        if i < j:
            samples[i], samples[j] = samples[j], samples[i]
    size = 2
    while size <= n:
        root = cmath.exp(-2j * math.pi / size)
        for start in range(0, n, size):
            factor = 1
            for j in range(start, start + size // 2):
                right = factor * samples[j + size // 2]
                left = samples[j]
                samples[j], samples[j + size // 2] = left + right, left - right
                factor *= root
        size *= 2
    return samples


def analyze(path):
    with wave.open(str(path)) as source:
        if source.getnchannels() != 2 or source.getsampwidth() != 2:
            raise ValueError('Expected PCM16 stereo capture')
        rate = source.getframerate()
        data = array.array('h', source.readframes(source.getnframes()))
    if sys.byteorder != 'little':
        data.byteswap()
    peak = max(map(abs, data), default=0)
    if not 0 < peak < 32767:
        raise ValueError('Capture is silent or clipped')
    # Detect long bursts independently of frame delays in the Editor.
    block = rate // 100
    bursts = []
    start = None
    last = 0
    for frame in range(0, len(data) // 2 - block, block):
        power = sum(x * x for x in data[frame * 2:(frame + block) * 2]) / (2 * block)
        if power > 10:
            if start is None:
                start = frame
            last = frame + block
        elif start is not None and frame - last > rate * .2:
            if last - start > rate * .6:
                bursts.append(start)
            start = None
    if len(bursts) < 4:
        raise ValueError('Expected at least four fixed-direction wind bursts')
    measurements = []
    n = 2048
    for onset in bursts[:4]:
        # Octave bands keep front/back notches from cancelling inside a broad treble band.
        edges = [250, 500, 1000, 2000, 4000, 8000, 16000]
        power = [0.] * 8
        left_power = right_power = 0
        for frame in range(onset + int(.12 * rate), onset + int(.72 * rate) - n, n):
            left = data[frame * 2:(frame + n) * 2:2]
            right = data[frame * 2 + 1:(frame + n) * 2:2]
            left_power += sum(x * x for x in left)
            right_power += sum(x * x for x in right)
            spectrum = fft([(l + r) * .5 * (.5 - .5 * math.cos(2 * math.pi * i / (n - 1)))
                            for i, (l, r) in enumerate(zip(left, right))])
            for k in range(1, n // 2):
                frequency = k * rate / n
                band = bisect.bisect_right(edges, frequency)
                power[band] += abs(spectrum[k]) ** 2
        total = sum(power)
        measurements.append({
            'onset_seconds': round(onset / rate, 3),
            'left_minus_right_db': 10 * math.log10((left_power + 1) / (right_power + 1)),
            'normalized_bands_db': [10 * math.log10((x + 1) / (total + 1)) for x in power],
        })
    difference = max(abs(a - b) for a, b in zip(measurements[0]['normalized_bands_db'][:7], measurements[2]['normalized_bands_db'][:7]))
    return {'file': str(path), 'band_edges_hz': edges, 'front_back_spectral_difference_db': difference, 'directions': measurements}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('binaural')
    parser.add_argument('stereo')
    args = parser.parse_args()
    binaural, stereo = analyze(args.binaural), analyze(args.stereo)
    if stereo['front_back_spectral_difference_db'] > .5:
        raise ValueError('Stereo control differs front/back: check capture and burst alignment')
    if binaural['front_back_spectral_difference_db'] < 1:
        raise ValueError('No clear front/back HRTF spectral difference')
    if binaural['directions'][1]['left_minus_right_db'] > -3 or binaural['directions'][3]['left_minus_right_db'] < 3:
        raise ValueError('Binaural left/right directions are missing or reversed')
    print(json.dumps({'passed': True, 'binaural': binaural, 'stereo': stereo}, indent=2))


if __name__ == '__main__':
    main()
