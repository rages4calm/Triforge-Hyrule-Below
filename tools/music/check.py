"""Reads the songs as a strict teacher would: python check.py [name ...]. Notes against chords, bass, ranges, and how loud the tune is over the band."""
import sys
import numpy as np
import band, songs
from band import SR, CHORDS, midi, filt

NAMES = 'C C# D Eb E F F# G Ab A Bb B'.split()
def nm(m): return NAMES[m % 12] + str(m // 12 - 1)


def tones(c):
    k = 2 if len(c) > 1 and c[1] in '#b' else 1
    return {(midi(c[:k] + '0') + s) % 12 for s in CHORDS[c[k:]]}, midi(c[:k] + '0') % 12


def score(name):
    made = []
    class Spy(band.Song):
        def __init__(self, *a, **k): super().__init__(*a, **k); made.append(self)
        def mix(self, *a, **k): return np.random.default_rng(0).normal(0, .1, (self.length, 2))
    songs.Song, old = Spy, songs.Song
    try: songs.SONGS[name]()
    finally: songs.Song = old
    s = made[0]
    print(f'== {name}: {60 / s.beat:.1f} bpm, {s.length / SR:.2f} s, {len(s.plan)} bars')
    tune = sorted((e for e in s.log if e[0] == 'tune'), key=lambda e: e[3])
    for role, inst, m, b, dur in s.log:
        # the chord under most of the note
        c = s.chord_at(b + min(dur, 1) / 2)
        ch, r = tones(c)
        p, bar, on = (m - s.up) % 12, int(b // s.beats), b % s.beats
        if role == 'bass' and p not in ch and dur >= .3:
            print(f'  bass {inst} bar {bar} beat {on:g}: {nm(m - s.up)} not in {c}')
        if role == 'comp' and p not in ch:
            print(f'  comp {inst} bar {bar} beat {on:g}: {nm(m - s.up)} not in {c}')
        if role == 'tune' and p not in ch:
            rub = [q for q in ch if (p - q) % 12 in (1, 11)]
            if rub and (dur >= .75 or on % 1 == 0 and dur >= .5):
                print(f'  tune {inst} bar {bar} beat {on:g} ({dur:g}): {nm(m - s.up)} rubs {[NAMES[q] for q in rub]} of {c}')
            elif dur >= 1:
                print(f'  (tune {inst} bar {bar} beat {on:g} ({dur:g}): {nm(m - s.up)} is outside {c}, no rub)')
    for i, x in enumerate(tune):       # two tunes at once
        for y in tune[i + 1:]:
            if y[3] >= x[3] + x[4]: continue
            both = min(x[3] + x[4], y[3] + y[4]) - y[3]
            if both >= .5 and (x[2] - y[2]) % 12 in (1, 11):
                print(f'  two tunes bar {int(y[3] // s.beats)} beat {y[3] % s.beats:g}: {x[1]} {nm(x[2] - s.up)} / {y[1]} {nm(y[2] - s.up)} for {both:g}')
    for inst in sorted({e[1] for e in tune}):
        ms = [e[2] for e in tune if e[1] == inst]
        print(f'  range {inst}: {nm(min(ms))} - {nm(max(ms))} ({band.hz(max(ms)):.0f} Hz)')


def stems(name):
    keep = band.master, songs.phone
    band.master = lambda y, level=.1: y
    songs.phone = lambda y: filt(filt(y.mean(1), 'highpass', 330, 3), 'lowpass', 3300, 4)
    got = {}
    try:
        for role in ('tune', 'comp', 'bass', 'drum'):
            band.Song.only = role
            songs.RAW = True
            got[role] = songs.SONGS[name]()
    finally:
        band.Song.only = None; songs.RAW = False
        band.master, songs.phone = keep
    n = SR // 2
    def lev(x): return 10 * np.log10(np.mean(x ** 2) + 1e-12)
    B = {r: filt(y.T, 'bandpass', (400, 3000)).T for r, y in got.items()}
    rest = sum(B[r] for r in ('comp', 'bass', 'drum'))
    over = []
    for i in range(0, len(rest) - n, n):
        if lev(B['tune'][i:i + n]) > lev(B['tune']) - 8:
            over.append(lev(B['tune'][i:i + n]) - lev(rest[i:i + n]))
    print(f'  {name} levels rel. to all:', {r: round(lev(y) - lev(sum(got.values())), 1) for r, y in got.items()},
          f'| tune over band 400-3000 Hz: median {np.median(over):.1f} dB, low 10% {np.percentile(over, 10):.1f}, high 10% {np.percentile(over, 90):.1f}')


if __name__ == '__main__':
    for name in [a for a in sys.argv[1:] if a[0] != '-'] or [n for n in songs.SONGS if n != 'tidy_bag']:
        score(name)
        if '-s' not in sys.argv: stems(name)
