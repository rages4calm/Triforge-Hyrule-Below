"""A small band: every sound of the tower's own songs is made here, from sines and noise. No samples, nothing borrowed."""
import numpy as np
from functools import lru_cache
from scipy.signal import lfilter, butter, sosfilt, fftconvolve

SR = 44100
STEPS = dict(C=0, D=2, E=4, F=5, G=7, A=9, B=11)
rng = np.random.default_rng(1101)


def midi(name):
    n, k = STEPS[name[0]], 1
    while name[k] in '#b':
        n += 1 if name[k] == '#' else -1
        k += 1
    return n + 12 * (int(name[k:]) + 1)


def hz(m): return 440 * 2 ** ((m - 69) / 12)


def filt(x, kind, f, order=2): return sosfilt(butter(order, np.array(f) / (SR / 2), kind, output='sos'), x)


def env(n, attack, release, decay=None, sustain=1.0):
    t = np.arange(n) / SR
    e = np.minimum(1, t / max(attack, 1e-4))
    if decay:
        e *= sustain + (1 - sustain) * np.exp(-t / decay)
    r = min(n, int(release * SR))
    e[n - r:] *= np.linspace(1, 0, r) ** 1.5
    return e


def tone(f, n, shape, dark, vib=0.0, rate=5.5, delay=.18, most=36):
    """Harmonics k with loudness shape(k) * exp(-k * dark(t)): bright and dull without a filter, and nothing folds back."""
    t = np.arange(n) / SR
    bend = vib * np.sin(2 * np.pi * rate * t) * np.clip((t - delay) / .25, 0, 1)
    phase = 2 * np.pi * np.cumsum(f * 2 ** (bend / 12)) / SR
    d = dark(t) if callable(dark) else np.full(n, dark)
    out = np.zeros(n)
    for k in range(1, most):
        if f * k > 15000:
            break
        a = shape(k)
        if a:
            out += a * np.exp(-k * d) * np.sin(k * phase + k * k * .7)
    return out


def saw(k): return 1 / k
def odd(k): return (1 if k % 2 else .12) / k


def pluck(f, n, bright, damp):
    """A string that is plucked (Karplus and Strong)."""
    period = SR / f
    N = int(period - .5)
    # the string's own dullness: half and half, but less of it high up, or a high string would be dead at once
    q = .25 * min(1, (700 / f) ** 3)
    s = .5 - np.sqrt(.25 - q)
    w = 2 * np.pi / period
    real = N + np.arctan2(s * np.sin(w), 1 - s + s * np.cos(w)) / w
    burst = rng.uniform(-1, 1, N)
    burst = burst - np.roll(burst, max(1, int(N * .18)))     # plucked near the bridge
    burst = lfilter([bright], [1, bright - 1], burst)
    x = np.zeros(int(n * real / period) + 8)
    x[:N] = burst[:min(N, len(x))]
    a = np.zeros(N + 2)
    a[0], a[N], a[N + 1] = 1, -damp * (1 - s), -damp * s
    y = lfilter([1], a, x)
    return np.interp(np.arange(n) * real / period, np.arange(len(y)), y)


@lru_cache(maxsize=4000)
def note(inst, m, dur):
    f = hz(m)
    def N(extra): return int((dur + extra) * SR)
    if inst == 'bass':
        n = N(.05)
        return tone(f, n, saw, lambda t: .12 + .5 * (1 - np.exp(-t / .12)), most=24) * env(n, .003, .05, .5, .55) * .9
    if inst == 'tuba':
        n = N(.06)
        return tone(f, n, saw, lambda t: .35 + .5 * np.exp(-t / .03), most=16) * env(n, .018, .06, .25, .6) * 1.3
    if inst == 'brass':
        n = N(.08)
        dark = lambda t: .10 + .5 * np.exp(-t / .035) + .05 * t
        return sum(tone(f * d, n, saw, dark, .12) for d in (.997, 1, 1.0035)) * env(n, .012, .08, .3, .7) * .36
    if inst == 'strings':
        n = N(.30)
        return sum(tone(f * d, n, saw, .16, .18, 5.1 + i * .3, .05, 24) for i, d in enumerate((.993, .998, 1.003, 1.008))) * env(n, .06, .3) * .26
    if inst == 'fiddle':
        n = N(.06)
        return tone(f, n, lambda k: 1 / k ** .85, .10 + max(0, f - 600) / 3000, .22, 6.1, .08) * env(n, .025, .06, .2, .8) * .5
    if inst == 'clarinet':
        n = N(.08)
        return tone(f, n, odd, .12, .10, 5) * env(n, .03, .08) * .8
    if inst == 'bassoon':
        n = N(.07)
        return tone(f, n, lambda k: (.5, 1, .9, .5, .35, .2, .15, .1)[k - 1] if k < 9 else 0, .03, .08, 5) * env(n, .025, .07) * .42
    if inst == 'flute':
        n = N(.12)
        air = filt(rng.normal(0, .05, n), 'bandpass', (f * .9, min(f * 2.4, 15000)))
        return (tone(f, n, lambda k: (1, .32, .10, .04)[k - 1] if k < 5 else 0, 0, .2, 5.2) + air) * env(n, .05, .12) * .75
    if inst == 'whistle':
        n = N(.08)
        t = np.arange(n) / SR
        scoop = -1.2 * np.exp(-t / .025) + .22 * np.sin(2 * np.pi * 6 * t) * np.clip((t - .12) / .2, 0, 1)
        return (np.sin(2 * np.pi * np.cumsum(f * 2 ** (scoop / 12)) / SR) + filt(rng.normal(0, .03, n), 'bandpass', (f * .8, f * 1.3))) * env(n, .02, .08) * .7
    if inst in ('epiano', 'vibes', 'marimba'):
        ratio, depth, fade, ring = dict(epiano=(1, 1.6, .5, .9), vibes=(4, .35, .15, 1.6), marimba=(4, .7, .03, .22))[inst]
        n = N(.35)
        t = np.arange(n) / SR
        x = np.sin(2 * np.pi * f * t + depth * np.exp(-t / fade) * np.sin(2 * np.pi * f * ratio * t))
        if inst == 'vibes':
            x *= 1 - .3 * np.sin(2 * np.pi * 5 * t) ** 2
        return x * np.exp(-t / ring) * env(n, .003, .3) * .75
    if inst == 'organ':
        n = N(.05)
        return tone(f, n, lambda k: {1: 1, 2: .7, 3: .5, 4: .35, 6: .2, 8: .15}.get(k, 0), 0, .1, 6.4, 0) * env(n, .01, .05) * .35
    if inst == 'banjo':
        n = N(.25)
        x = pluck(f, n, .92, .991)
        return (filt(x, 'highpass', 300) + .7 * filt(x, 'bandpass', (700, 1900))) * env(n, .001, .15) * 1.0
    if inst == 'harpsi':
        n = N(.18)
        return (pluck(f, n, .97, .997) + .5 * pluck(f * 2, n, .97, .996)) * env(n, .001, .14) * .7
    if inst == 'guitar':
        n = N(.10)
        return pluck(f, n, .55, .994) * env(n, .001, .09) * 1.2
    if inst == 'clav':
        n = N(.03)
        t = np.arange(n) / SR
        return filt(tone(f, n, lambda k: 1 / k ** .7 * abs(np.sin(k * .55)), .05), 'bandpass', (500, 2600), 1) * np.exp(-t / .13) * env(n, .002, .03) * 1.1
    if inst == 'twang':      # an electric guitar by the sea: bright, with a tremolo on it
        n = N(.30)
        t = np.arange(n) / SR
        x = pluck(f, n, .86, .9972)
        x = np.tanh(1.8 * (x + .5 * filt(x, 'bandpass', (900, 2600)))) / 1.8
        return x * (1 - .22 * np.sin(2 * np.pi * 7 * t) ** 2) * env(n, .001, .22) * 1.1
    if inst == 'theremin':   # nobody touches it; it slides into every note
        n = N(.10)
        t = np.arange(n) / SR
        bend = -2.2 * np.exp(-t / .06) + .45 * np.sin(2 * np.pi * 5.6 * t) * np.clip((t - .10) / .2, 0, 1)
        p = 2 * np.pi * np.cumsum(f * 2 ** (bend / 12)) / SR
        return (np.sin(p) + .22 * np.sin(2 * p) + .10 * np.sin(3 * p)) * env(n, .05, .10) * .62
    raise KeyError(inst)


@lru_cache(maxsize=100)
def hit(kind):
    def T(s): return np.arange(int(s * SR)) / SR
    def noise(t): return np.random.default_rng(len(kind) * 77 + ord(kind[0])).normal(0, 1, len(t))
    if kind == 'kick':
        t = T(.32)
        return (np.sin(2 * np.pi * (48 * t + 5.2 * (1 - np.exp(-t / .028)))) * np.exp(-t / .11) + .25 * np.exp(-t / .003) * noise(t)) * 1.1
    if kind == 'snare':
        t = T(.28)
        return .55 * np.sin(2 * np.pi * (180 * t + 2 * (1 - np.exp(-t / .02)))) * np.exp(-t / .06) + .5 * filt(noise(t), 'highpass', 1500) * np.exp(-t / .075)
    if kind == 'brush':
        t = T(.2)
        return .35 * filt(noise(t), 'bandpass', (2500, 9000)) * np.minimum(1, t / .015) * np.exp(-t / .05)
    if kind == 'clap':
        t = T(.3)
        e = sum(np.where(t >= d, np.exp(-(t - d) / r), 0) for d, r in ((0, .006), (.011, .006), (.022, .09)))
        return .75 * filt(noise(t), 'bandpass', (900, 4200)) * e
    if kind == 'hat':
        t = T(.07)
        return .30 * filt(noise(t), 'highpass', 7500) * np.exp(-t / .016)
    if kind == 'open':
        t = T(.26)
        return .30 * filt(noise(t), 'highpass', 6500) * np.exp(-t / .09) * np.clip((.24 - t) / .06, 0, 1)
    if kind == 'crash':
        t = T(1.6)
        return .32 * filt(noise(t), 'highpass', 4000) * np.exp(-t / .5)
    if kind in ('tomh', 'tomm', 'toml'):
        t = T(.34)
        f = dict(tomh=190, tomm=140, toml=98)[kind]
        return .9 * np.sin(2 * np.pi * (f * t + 1.6 * (1 - np.exp(-t / .03)))) * np.exp(-t / .12)
    if kind == 'cowbell':
        t = T(.22)
        return .28 * (np.sign(np.sin(2 * np.pi * 562 * t)) + np.sign(np.sin(2 * np.pi * 845 * t))) * np.exp(-t / .055)
    if kind in ('block', 'blockh'):
        t = T(.09)
        return .8 * np.sin(2 * np.pi * (820 if kind == 'block' else 1130) * t) * np.exp(-t / .018)
    if kind == 'shaker':
        t = T(.09)
        return .22 * filt(noise(t), 'bandpass', (5000, 12000)) * np.sin(np.pi * t / .09) ** 2
    if kind == 'key':        # a typewriter's key
        t = T(.06)
        return .8 * filt(noise(t), 'bandpass', (1500, 5000)) * np.exp(-t / .006) + .4 * np.sin(2 * np.pi * 310 * t) * np.exp(-t / .012)
    if kind == 'bell':       # its bell, at the end of the line; and a till's
        t = T(1.1)
        return .30 * (np.sin(2 * np.pi * 2093 * t) + .6 * np.sin(2 * np.pi * 5650 * t) * np.exp(-t / .15)) * np.exp(-t / .35)
    if kind == 'ratchet':    # its carriage, on the way back
        t = T(.32)
        return .5 * filt(noise(t), 'bandpass', (1200, 4500)) * (((t * 62) % 1) < .22) * np.clip((.32 - t) / .05, 0, 1)
    if kind == 'coin':
        t = T(.4)
        return .16 * (np.sin(2 * np.pi * 3130 * t) + np.sin(2 * np.pi * 4270 * t) + .6 * np.sin(2 * np.pi * 6810 * t)) * np.exp(-t / .07)
    if kind == 'bok':        # somebody in the back row has an opinion
        t = T(.13)
        f = 420 + 380 * np.sin(np.pi * np.minimum(1, t / .10)) ** 2
        p = 2 * np.pi * np.cumsum(f) / SR
        return .55 * (np.sin(p) + .5 * np.sin(2 * p) + .4 * np.sin(3 * p)) * np.sin(np.pi * t / .13) ** .7
    if kind == 'bagawk':     # ... and stands up to say it
        t = T(.5)
        f = 430 + 90 * np.clip(t / .12, 0, 1) + 430 * np.clip((t - .12) / .1, 0, 1) - 330 * np.clip((t - .26) / .24, 0, 1)
        p = 2 * np.pi * np.cumsum(f) / SR + .5 * np.sin(2 * np.pi * 31 * t)
        return .5 * (np.sin(p) + .5 * np.sin(2 * p) + .35 * np.sin(3 * p) + .15 * np.sin(4 * p)) * np.minimum(1, t / .02) * np.clip((.5 - t) / .2, 0, 1) * (.55 + .45 * np.clip((t - .1) / .05, 0, 1))
    if kind == 'stroke':     # one push over the carpet
        t = T(.42)
        return .30 * filt(noise(t), 'bandpass', (700, 3200), 1) * np.sin(np.pi * t / .42) ** 2
    raise KeyError(kind)


@lru_cache(maxsize=100)
def struck(kind):
    """The same with a soft end, so that nothing ticks where the sound is cut."""
    x = hit(kind).copy()
    x[-600:] *= np.linspace(1, 0, 600)
    return x


CHORDS = {'': (0, 4, 7), 'm': (0, 3, 7), '7': (0, 4, 7, 10), 'm7': (0, 3, 7, 10), 'maj7': (0, 4, 7, 11), 'm9': (0, 3, 7, 10, 14),
          '9': (0, 4, 7, 10, 14), '13': (0, 4, 10, 14, 21), '6': (0, 4, 7, 9), 'm6': (0, 3, 7, 9), 'dim': (0, 3, 6, 9), 'm7b5': (0, 3, 6, 10), '7b9': (0, 4, 7, 10, 13)}


def chord(name, low):
    """Its notes, packed together from the note low upwards; in the rich ones the root is left to the bass."""
    k = 2 if len(name) > 1 and name[1] in '#b' else 1
    root = midi(name[:k] + '0')
    return sorted(low + (root + s - low) % 12 for s in CHORDS[name[k:]] if s or name[k:] not in ('maj7', 'm9', '9', '13', '7b9'))


def root(name, low):
    k = 2 if len(name) > 1 and name[1] in '#b' else 1
    return low + (midi(name[:k] + '0') - low) % 12


def fifth(name): return CHORDS[name[2 if len(name) > 1 and name[1] in '#b' else 1:]][2] if '13' not in name else 7


class Song:
    only = None      # (one part alone, for check.py)

    def __init__(self, bpm, bars, beats=4, swing=0.0, up=0):
        self.beat, self.beats, self.swing, self.up = 60 / bpm, beats, swing, up
        self.length = round(bars * beats * self.beat * SR)
        self.dry = np.zeros((self.length + 4 * SR, 2))
        self.wet = np.zeros_like(self.dry)
        self.log, self.plan, self.role = [], [], None

    def at(self, b):
        """Seconds of a beat; with swing the second eighth comes late."""
        whole, part = divmod(b + 1e-9, 1)
        s = self.swing
        return (whole + (part * (1 + s) if part <= .5 else .5 * (1 + s) + (part - .5) * (1 - s))) * self.beat

    def chord_at(self, b):
        c = self.plan[int(b // self.beats) % len(self.plan)].split('/')      # ('Gm7/C7': half a bar each)
        return c[int(b % self.beats / self.beats * len(c))]

    def put(self, x, b, vol, pan=0.0, room=.15):
        i = int(self.at(b) * SR)
        lr = np.array([np.cos((pan + 1) * np.pi / 4), np.sin((pan + 1) * np.pi / 4)]) * vol
        n = min(len(x), len(self.dry) - i)
        self.dry[i:i + n] += x[:n, None] * lr
        self.wet[i:i + n] += x[:n, None] * lr * room

    def play(self, inst, m, b, dur, vol, pan=0.0, room=.15):
        role = self.role or ('bass' if inst in ('bass', 'tuba') or m < 48 else 'comp')
        self.log.append((role, inst, m + self.up, b, dur))
        if self.only in (None, role):
            self.put(note(inst, m + self.up, round((self.at(b + dur) - self.at(b)) * .94, 4)), b, vol, pan, room)

    def drum(self, kind, b, vol=1.0, pan=0.0, room=.08):
        if self.only in (None, 'drum'):
            self.put(struck(kind), b, vol, pan, room)

    def tune(self, inst, bar, text, vol, pan=0.0, room=.25, shift=0):
        """'D5/1 r/.5 F5/.5 | ...': notes and their beats, bar by bar (each must be full)."""
        self.role = 'tune'
        for k, part in enumerate(text.split('|')):
            b = (bar + k) * self.beats
            for word in part.split():
                name, long = word.split('/')
                if name != 'r':
                    for one in name.split('+'):
                        self.play(inst, midi(one) + shift, b, float(long), vol, pan, room)
                b += float(long)
            assert abs(b - (bar + k + 1) * self.beats) < 1e-6, (part, b - (bar + k) * self.beats)
        self.role = None

    def beats_of(self, bar, bars, row, kind, vol=1.0, pan=0.0):
        """'x..x': one bar in equal steps; X is louder, o is soft."""
        row = row.replace(' ', '')
        for k in range(bars):
            for i, c in enumerate(row):
                if c != '.':
                    self.drum(kind, (bar + k) * self.beats + i * self.beats / len(row), vol * dict(x=1, X=1.35, o=.5)[c], pan)

    def mix(self, level=.10, long=.9):
        """With a room around it, wound up into a loop (what still rings at the end is heard at the beginning)."""
        t = np.arange(int(long * SR)) / SR
        ir = np.random.default_rng(5).normal(0, 1, (len(t), 2)) * np.exp(-t / (long / 5))[:, None]
        ir = filt(ir.T, 'bandpass', (250, 6500), 1).T / 28
        wet = np.stack([fftconvolve(self.wet[:, c], ir[:, c])[:len(self.dry)] for c in (0, 1)], 1)
        x = self.dry + wet
        y = x[:self.length].copy()
        rest = x[self.length:]
        y[:len(rest)] += rest
        return master(y, level)


def master(y, level=.10):
    for c in (0, 1):
        y[:, c] = filt(np.concatenate([y[-SR:, c], y[:, c]]), 'highpass', 32)[SR:]
    y = y * level / np.sqrt(np.mean(y ** 2))
    y = np.where(np.abs(y) > .4, np.sign(y) * (.4 + .35 * np.tanh((np.abs(y) - .4) / .35)), y)      # (only the tops are rounded)
    return y * level / np.sqrt(np.mean(y ** 2))
