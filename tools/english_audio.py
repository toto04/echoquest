#!/usr/bin/env python3
"""Align English syllables and counted cues to the existing 100 BPM grid.

Keeps original English recordings under _originali. Musical finales retain the
shared orchestral ending; only their three counted beats are rebuilt.
"""
import argparse
import math
import array
from pathlib import Path
import shutil
import subprocess
import sys
import wave

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT))
from tools.music import synth

AUDIO = ROOT / 'unity/EchoQuestTest/Assets/EchoQuest/Story/Audio'
SR = synth.SR
BEAT = .6


def read(path):
    raw = subprocess.check_output(['ffmpeg', '-v', 'error', '-i', str(path),
                                   '-ac', '1', '-ar', str(SR), '-f', 's16le', '-'])
    return [v / 32768 for v in array.array('h', raw)]


def write(path, samples):
    path.parent.mkdir(parents=True, exist_ok=True)
    peak = max((abs(v) for v in samples), default=0)
    gain = min(1, .9 / peak) if peak else 1
    pcm = array.array('h', (round(max(-1, min(1, v * gain)) * 32767) for v in samples))
    with wave.open(str(path), 'wb') as out:
        out.setnchannels(1); out.setsampwidth(2); out.setframerate(SR)
        out.writeframes(pcm.tobytes())


def trim(samples):
    peak = max(abs(v) for v in samples)
    if peak < .001:
        raise ValueError('Silent recording')
    audible = [i for i, v in enumerate(samples) if abs(v) > peak * .025]
    return samples[max(0, audible[0]-round(.003*SR)):audible[-1]+round(.03*SR)]


def fit(samples, duration):
    samples = trim(samples)
    if len(samples) <= round(duration * SR):
        return samples
    raw = array.array('h', (round(v * 32767) for v in samples)).tobytes()
    tempo = len(samples) / (SR * duration)
    # atempo preserves pitch. Chain factors for recordings longer than twice the slot.
    factors = []
    while tempo > 2:
        factors.append('atempo=2'); tempo /= 2
    factors.append(f'atempo={tempo}')
    raw = subprocess.check_output(['ffmpeg','-v','error','-f','s16le','-ar',str(SR),'-ac','1','-i','-',
                                   '-af',','.join(factors),'-f','s16le','-'],input=raw)
    return [v/32768 for v in array.array('h',raw)][:round(duration*SR)]


def original(path):
    dest = path.parent / '_originali' / path.name
    if not dest.exists():
        dest.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(path, dest)
    return dest


def syllables(samples, count):
    frame = round(.01 * SR)
    env = [max(abs(v) for v in samples[i:i+frame]) for i in range(0,len(samples),frame)]
    limit = max(env) * .04
    spans = []
    start = end = None
    for i, value in enumerate(env + [0]*20):
        if value > limit:
            if start is None: start = i
            end = i
        elif start is not None and i-end >= 12:
            spans.append(samples[start*frame:(end+1)*frame]); start = None
    if len(spans) != count:
        raise ValueError(f'Expected {count} separated syllables, heard {len(spans)}. Re-record with clearer gaps.')
    return spans


def apple_syllables(samples):
    # The unvoiced p closure separates /ae/ from /əl/ in a natural recording of "apple".
    samples = trim(samples)
    width = round(.02*SR)
    low, high = round(.12*SR), len(samples)-round(.12*SR)
    if high <= low:
        raise ValueError('Apple recording is too short to align safely')
    cut = min(range(low, high, round(.005*SR)),
              key=lambda at: sum(v*v for v in samples[at:at+width])) + width//2
    quiet = max(abs(v) for v in samples[cut-width//2:cut+width//2])
    if quiet > max(abs(v) for v in samples)*.3:
        raise ValueError('No clear p closure in apple: review the recording before aligning it')
    return [samples[:cut], samples[cut:]]


def replace_interjection(audio, interaction, out):
    # The original cue mixed this exact voice file at 1.15 s. Its voice-only
    # interval identifies the normalisation gain, so the existing Foley is retained.
    old = read(audio / 'Interazioni/eq_s01_extra_24_ops.wav')
    cue = read(audio / 'Sfx/s01_sfx_26.wav')
    offset = round(1.15*SR)
    a, b = round(.65*SR), round(.95*SR)
    energy = sum(v*v for v in old[a:b])
    if energy < .001:
        raise ValueError('Original interjection cannot be identified safely')
    gain = sum(old[i]*cue[offset+i] for i in range(a,b))/energy
    residual = math.sqrt(sum((cue[offset+i]-gain*old[i])**2 for i in range(a,b))/(b-a))
    if not .01 < gain < 2 or residual > .005:
        raise ValueError('Original interjection no longer matches the Foley cue')
    for i, value in enumerate(old):
        cue[offset+i] -= gain*value
    synth.mix(cue, read(interaction/'eq_s01_extra_24_ops.wav'),1.15,gain)
    write(out/'s01_sfx_26.wav',cue)


def render(audio=AUDIO):
    interaction = audio / 'en/Interazioni'
    words = [fit(read(original(interaction / f'eq_count_{word}.wav')), .5)
             for word in ('one','two','three','four')]
    out = audio / 'en/Sfx'
    replace_interjection(audio, interaction, out)
    # Reuse the first wooden baton hit, without a spoken word.
    baton = read(audio / 'Sfx/x_s01_maestro.wav')[:round(.2*SR)]
    for i, word in enumerate(words, 1): write(out / f'x_t02_conta_{i}.wav', word)
    for name in ('x_t05_bacchetta','x_c05_bacchetta','x_f01_conta','x_o05_finale'):
        n = 4 if name == 'x_f01_conta' else 3
        samples = synth.silence(4*BEAT+.8 if name == 'x_f01_conta' else 2.6)
        for i in range(n):
            at = i * BEAT
            synth.mix(samples, words[i], at)
            if name != 'x_f01_conta': synth.mix(samples, baton, at, .9)
            if name != 'x_t05_bacchetta':
                synth.mix(samples, synth.pizz(87.307 if i%2==0 else 130.813, .5, .35), at)
        if name == 'x_o05_finale':
            # Original voice stops before beat four. Preserve the wordless finale from that beat onwards.
            ending = read(audio / 'Sfx/x_o05_finale.wav')[round(3*BEAT*SR):]
            samples = samples[:round(3*BEAT*SR)] + ending
        write(out / (name+'.wav'), samples)
    count_path = interaction / 'eq_s03_extra_02_conteggio.wav'
    original(count_path)
    count = synth.silence(4*BEAT+.3)
    for i, word in enumerate(words[:3] + [fit(read(interaction/'eq_count_go.wav'),.5)]):
        synth.mix(count, word, i*BEAT)
    write(count_path, count)
    for id, onsets in [('eq_t03_word_mela',[0,.6]), ('eq_t03_word_colibri',[0,.3,.6]),
                       ('eq_t03_word_tartaruga',[0,.3,.6,1.2])]:
        path = interaction / (id+'.wav')
        source = read(original(path))
        parts = apple_syllables(source) if id == 'eq_t03_word_mela' else syllables(source,len(onsets))
        samples = synth.silence(1.7)
        for i,(part,at) in enumerate(zip(parts,onsets)):
            slot = (onsets[i+1] if i+1<len(onsets) else 1.7)-at-.025
            synth.mix(samples,fit(part,slot),at)
        write(path,samples)
    shutil.copyfile(interaction/'eq_t03_word_colibri.wav',interaction/'eq_t04_extra_02_colibri.wav')


if __name__ == '__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--audio-dir',type=Path,default=AUDIO)
    args=parser.parse_args()
    render(args.audio_dir)
