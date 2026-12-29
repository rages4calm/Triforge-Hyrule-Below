"""The songs of the tower's own bosses. All tunes are ours, written for this mod. python songs.py [name ...] writes Content/Music/*.ogg"""
import sys, pathlib
import numpy as np
import soundfile as sf
from band import *

QUIET = 10 ** (-4 / 20)      # -24 dB on the whole, like the tracks of the music packs: the fight's own sounds must stay on top
RAW = False      # (check.py wants the music without the telephone's interruptions)
OUT = pathlib.Path(__file__).resolve().parents[2] / 'Content' / 'Music'


def disco():
    """Saturday Knight. 112.5 beats a minute: one beat is 32 of the game's frames, the fight dances to the same clock."""
    s = Song(112.5, 32)
    A, B = 'Dm9 Dm9 Bbmaj7 C13 Dm9 Dm9 Gm9 A7b9'.split(), 'Gm9 Gm9 Dm9 Dm9 Ebmaj7 Ebmaj7 A7b9 A7'.split()
    plan = A + B + A + ['Dm9'] * 4 + ['Bbmaj7', 'C13', 'A7b9', 'A7']
    s.plan = plan
    for bar, c in enumerate(plan):
        b, pause, stop = bar * 4, 24 <= bar < 28, bar == 31
        low, next_ = root(c, 33), root(plan[(bar + 1) % 32], 33)
        for k in range(4):
            s.play('bass', low, b + k, .42, .52)
            s.play('bass', low + (fifth(c) if k == 2 else 12), b + k + .5, .30, .44)
        s.play('bass', next_ + (1 if next_ < low else -1), b + 3.75, .22, .40)
        v = chord(c, 57)
        for i, x in enumerate('x..x..x.x..x.xx.' if bar % 2 else 'x..x..x...x.x.x.'):
            if x == 'x' and not (stop and i > 4):
                for m in v[-3:]:
                    s.play('clav', m, b + i / 4, .14, .17, .45, .1)
        if not pause:
            for m in v:
                s.play('epiano', m, b + .5, .9, .10, -.4)
                if not stop:
                    s.play('epiano', m, b + 2.5, 1.1, .10, -.4)
        if 8 <= bar < 16 or bar >= 28:
            for m in chord(c, 62):
                s.play('strings', m, b, 1.5 if stop else 3.9, .085, -.2, .4)
        for k in range(4):
            s.drum('kick', b + k, .85)
            s.drum('hat', b + k, .5, .25)
            s.drum('hat', b + k + .25, .35, .25)
            s.drum('open', b + k + .5, .85, .25)
            s.drum('hat', b + k + .75, .4, .25)
        s.drum('clap', b + 1, .7); s.drum('clap', b + 3, .7)
        s.drum('snare', b + 1, .35); s.drum('snare', b + 3, .35)
        if pause:
            s.beats_of(bar, 1, 'x.x. xx.x .x.x x.xx', 'cowbell', .30, -.35)
            s.beats_of(bar, 1, 'x..x ..x. ..x. .x..', 'block', .5, .3); s.beats_of(bar, 1, '..x. .x.. .x.. x.x.', 'blockh', .4, .3)     # (he rides in)
    # a fanfare that has been to a nightclub
    call = 'D5/.5 r/.25 D5/.25 D5/.5 A4/.5 F5/.75 E5/.25 D5/1 | r/.5 A5/.5 r/.5 G5/.5 F5/.25 E5/.25 r/.5 C5/1'
    first = call + ' | D5/.5 r/.25 D5/.25 D5/.5 Bb4/.5 F5/.75 E5/.25 D5/1 | r/.5 G5/.5 r/.5 A5/.5 G5/.25 E5/.25 r/.5 D5/1'
    second = call + ' | Bb5/.5 r/.25 Bb5/.25 Bb5/.5 G5/.5 D5/.75 F5/.25 G5/1 | r/.5 G5/.5 r/.5 E5/.5 C#5/.25 E5/.25 r/.5 A4/1'
    for bar in (0, 16):
        s.tune('brass', bar, first, .42, .1)
        s.tune('brass', bar + 4, second, .42, .1)
    # the second time the electric piano answers him from the bar
    s.tune('vibes', 16, 'r/4 | r/3 A5/.25 C6/.25 A5/.25 F5/.25 | r/4 | r/3 G5/.25 A5/.25 G5/.25 E5/.25 | r/4 | r/3 A5/.25 C6/.25 A5/.25 F5/.25 | r/4', .30, -.45, .3)
    # the strings take the middle part; they run up before it, as strings in a disco must
    s.tune('strings', 7, 'r/2 A4/.25 Bb4/.25 C#5/.25 D5/.25 E5/.25 F5/.25 G5/.25 A5/.25', .30, -.1, .4)
    s.tune('strings', 8, 'Bb5/1.5 A5/.5 G5/1 D5/1 | F5/2.5 D5/.5 F5/.5 G5/.5 | A5/1.5 G5/.5 F5/1 C5/1 | E5/1 D5/2 r/1 | '
           'G5/1.5 F5/.5 Eb5/1 Bb4/1 | D5/1.5 Eb5/.5 G5/1 Bb5/1 | C#5/1 E5/1 G5/1 Bb5/1 | A5/2 r/.5 A5/.5 G5/.5 E5/.5', .42, -.1, .4)
    s.tune('brass', 9, 'r/2.5 D5/.25 r/.25 D5/.5 r/.5 | r/4 | r/3 A4/.25 A4/.25 D5/.5', .22, .35)
    # the horse alone; a flute asks, the trombones answer
    s.tune('flute', 24, 'r/.5 D6/.25 r/.25 C6/.25 D6/.25 r/.5 A5/.5 r/1.5 | r/4 | r/.5 D6/.25 r/.25 C6/.25 D6/.25 r/.5 F6/.5 r/1.5 | r/4', .26, .4, .4)
    s.tune('brass', 25, 'r/.5 D4/.25 r/.25 C4/.25 D4/.25 r/.5 A3/.5 r/.5 C4/.5 D4/.5 | r/4 | r/.5 D4/.25 r/.25 F4/.25 D4/.25 r/.5 A4/.5 r/.5 C5/.5 D5/.5', .32, -.2)
    s.tune('brass', 28, 'D5+F5/.5 r/1 D5+F5/.5 r/.5 D5+F5/1 r/.5 | E5+G5/.5 r/1 E5+G5/.5 r/.5 E5+G5/1 r/.5 | '
           'C#5+G5/.5 r/.5 E5+Bb5/.5 r/.5 C#5+G5/.5 r/.5 E5+Bb5/.5 r/.5 | A4+C#5+E5/.5 r/3.5', .30, .1)
    for i, k in enumerate(('tomh', 'tomh', 'tomm', 'tomm', 'toml', 'toml', 'toml', 'toml')):
        s.drum(k, 31 * 4 + 2 + i / 4, .7, .5 - i * .14)
    s.drum('crash', 0, .8, -.3); s.drum('crash', 32, .7, .3); s.drum('crash', 64, .8, -.3)
    return s.mix()


def phone(y, wow=.0022, sr=SR):
    """What is left of music when it comes out of a receiver, from a tape somebody bought in 1987."""
    n = len(y)
    t = np.arange(n) / sr
    turns = max(1, round(n / sr * .55)), max(1, round(n / sr * 3.7))      # (whole turns: the loop stays whole)
    late = wow * sr * (np.sin(2 * np.pi * turns[0] * t * sr / n) + .22 * np.sin(2 * np.pi * turns[1] * t * sr / n))
    x = np.interp((np.arange(n) + late) % n, np.arange(n), y.mean(1))
    x = np.concatenate([x[-sr:], x])
    x = filt(filt(x, 'highpass', 330, 3), 'lowpass', 3300, 4)
    x = np.tanh(x * 5.5) / 5.5
    return x[sr:]


def mumble(say, sr=SR):
    """Somebody at the other end, behind a door: 'say' is a list of (when, how long, pitch, vowel from, vowel to)."""
    y = np.zeros(int(2 * sr))
    for at, long, f, v0, v1 in say:
        n = int(long * sr)
        u = np.arange(n) / n
        p = 2 * np.pi * np.cumsum(f * (1.06 - .12 * u)) / sr
        x = np.zeros(n)
        for k in range(1, 26):
            vowel = v0 + (v1 - v0) * u
            x += np.sin(k * p + k * k * .7) * (np.exp(-((k * f - vowel) / 170) ** 2) + .4 * np.exp(-((k * f - 2.4 * vowel) / 260) ** 2) + .1 / k)
        i = int(at * sr)
        y[i:i + n] += x * np.sin(np.pi * u) ** .6
    return y


def hold(late=False):
    """The Front Desk: hold music. Whenever the tune is about to arrive somewhere, it is interrupted, and begins again."""
    s = Song(148 if late else 118, 32, up=1 if late else 0)
    s.plan = 'Fmaj7 Dm7 Gm7 C7 Am7 Dm7 Gm7 C7 Fmaj7 F7 Bbmaj7 Bbm6 Am7 D7b9 Gm7/C7 C7'.split() * 2
    for bar in range(32):
        if bar % 16 == 15:
            continue
        b, again = bar * 4, bar >= 16
        for half, c in enumerate(s.plan[bar].split('/') * (1 if '/' in s.plan[bar] else 2)):
            low = root(c, 36)
            s.play('guitar', low if half == 0 or '/' in s.plan[bar] else low + 7, b + half * 2, 1.4, .55)
            s.play('guitar', low + 7 if half == 0 else low, b + half * 2 + 1.5, .5, .45)
        for x in ((0, 1.5, 3) if bar % 2 == 0 else (1, 2.5, 3.5)):
            for m in chord(s.chord_at(b + x), 55):
                s.play('epiano', m, b + x, .45, .16, -.2)
        for half in (0, 2):
            for m in chord(s.chord_at(b + half), 60):
                s.play('strings', m, b + half, 1.9, .05, .2, .5)
        s.beats_of(bar, 1, 'xoxoxoxo', 'shaker', .9)
        s.beats_of(bar, 1, 'x..x..x.' if bar % 2 == 0 else '..x.x...', 'block', .22)
        s.beats_of(bar, 1, 'x...x...', 'kick', .35)
    air = ('C5/1.5 A4/.5 C5/1 E5/1 | D5/3 r/1 | Bb4/1.5 G4/.5 Bb4/1 D5/1 | C5/3 r/1 | '
           'E5/1.5 C5/.5 E5/1 G5/1 | F5/2 E5/1 D5/1 | Bb4/1 D5/1 F5/1 A5/1 | G5/3 r/1 | '
           'A5/1.5 G5/.5 E5/1 C5/1 | Eb5/2 D5/1 C5/1 | D5/1.5 F5/.5 A5/1 F5/1 | G5/2 F5/1 Db5/1 | '
           'C5/1.5 E5/.5 G5/1 E5/1 | F#5/2 Eb5/1 D5/1 | Bb4/1 D5/1 E5/1 G5/1')
    s.tune('flute', 0, air, .55, 0, .4)
    s.tune('vibes', 1, 'r/2 A5/.5 G5/.5 F5/.5 D5/.5 | r/4 | r/2 G5/.5 F5/.5 E5/.5 C5/.5 | r/4 | r/4 | r/4 | r/2 C6/.5 Bb5/.5 G5/.5 E5/.5', .30, .3, .4)
    # once more, with feeling: a clarinet has it now, and the flute has ideas
    s.tune('clarinet', 16, air, .50, 0, .4)
    s.tune('flute', 17, 'r/1.5 F5/.5 A5/.5 C6/.5 A5/.5 F5/.5 | r/4 | r/1.5 E5/.5 G5/.5 Bb5/.5 G5/.5 E5/.5 | r/4 | r/4 | r/4 | r/1.5 E5/.5 G5/.5 C6/.5 Bb5/.5 G5/.5', .34, .3, .4)
    y = s.mix()
    if RAW:
        return phone(y)
    y = phone(y)
    y *= .10 / np.sqrt(np.mean(y ** 2))
    # where it would arrive: a click, two chimes as if somebody were coming, and somebody who is not coming
    pace = .75 if late else 1
    words = [[(.0, .13, 150, 420, 620), (.17, .11, 165, 600, 450), (.32, .24, 140, 420, 700), (.62, .30, 120, 650, 380)],
             [(.0, .12, 150, 420, 620), (.15, .12, 150, 600, 450), (.30, .12, 158, 420, 650), (.48, .36, 175, 500, 760)]]
    for turn, bar in enumerate((15, 31)):
        cut, end = int(bar * 4 * s.beat * SR), int((bar + 1) * 4 * s.beat * SR)
        gap = np.zeros(end - cut)
        old = y[cut:end] * np.exp(-np.arange(end - cut) / (SR * .004))
        def add(x, at, vol):
            i = int(at * pace * SR)
            x = x[:len(gap) - i]
            gap[i:i + len(x)] += x * vol
        add(filt(hit('key'), 'lowpass', 3300), .0, .12)
        add(filt(note('vibes', 79 + s.up, .3), 'lowpass', 3300), .14, .22)
        add(filt(note('vibes', 75 + s.up, .5), 'lowpass', 3300), .46, .22)
        talk = filt(filt(mumble([(a * pace, l * pace, f * (1.12 if late else 1), p, q) for a, l, f, p, q in words[turn]]), 'highpass', 330, 2), 'lowpass', 2400, 3)
        add(talk * .10 / np.sqrt(np.mean(talk[np.abs(talk) > .01] ** 2)), .92, 1)
        k = int(.06 * SR)
        gap[-k:] *= np.linspace(1, 0, k) ** 1.5
        y[cut:end] = old + gap
        k = 400          # the tape starts again from nothing
        start = end % len(y)
        y[start:start + k] *= np.linspace(0, 1, k)
        old[-k:] = 0
    y[-400:] *= np.linspace(1, 0, 400)
    y = np.stack([y, y], 1)
    return y * .10 / np.sqrt(np.mean(y ** 2))


def audit(fat=False):
    """Count Taxula: a waltz for one harpsichord and one typewriter. Once he has all the rupees it is a march of the well fed."""
    s = Song(126 if fat else 144, 32, 3, up=-2 if fat else 0)
    plan = 'Dm Dm Gm Gm A7 A7 Dm A7 Dm D7 Gm Gm Dm A7 Dm Dm F C7 F F Gm Dm A7 A7 Bb Bb Gm Edim Dm A7 Dm A7'.split()
    s.plan = plan
    for bar, c in enumerate(plan):
        b = bar * 3
        if bar == 15:       # everybody waits while he does one long sum
            s.play('tuba' if fat else 'bassoon', root(c, 38), b, .4, .5, -.1)
            s.beats_of(bar, 1, '..xxxxxxx...', 'key', 1.0, .3)
            s.drum('bell', b + 2.25, .55, .35); s.drum('ratchet', b + 2.4, .5, .3)
            if fat:
                for i in range(7):
                    s.drum('coin', b + .5 + i / 4, .6, -.6 + i * .2)
            continue
        s.play('tuba' if fat else 'bassoon', root(c, 38) if bar % 2 == 0 else root(c, 38) - 5 if c[1:] not in ('7', 'dim') else root(c, 38), b, .8, .55 if fat else .5, -.1)
        for k in (1, 2):
            for m in chord(c, 57)[:4]:
                s.play('harpsi', m, b + k, .5, .34, -.35)
            if fat:
                s.drum('coin', b + k, .7, .5 if k == 1 else -.5)
        if fat:
            s.drum('kick', b, .5); s.beats_of(bar, 1, '.xx', 'brush', .6)
        # he types on, whatever happens; every fourth line is full
        s.beats_of(bar, 1, ('x.xx.x', 'xx.x.x', 'x.x.xx', 'xxx...')[bar % 4], 'key', .42, .3)
        if bar % 4 == 3:
            s.drum('bell', b + 1.5, .55, .35); s.drum('ratchet', b + 2, .5, .3)
    voice = 'bassoon' if fat else 'clarinet'
    down = -12 if fat else 0
    s.tune(voice, 0, 'D5/2 A4/1 | F5/1.5 E5/.5 D5/1 | Bb4/2 D5/1 | G5/3 | A5/1 G5/1 E5/1 | C#5/1.5 D5/.5 E5/1 | F5/1 E5/1 D5/1 | C#5/2 r/1 | '
           'D5/2 A4/1 | F#5/1.5 A5/.5 C6/1 | Bb5/1.5 A5/.5 G5/1 | D5/3 | F5/1 E5/1 D5/1 | E5/1 C#5/1 A4/1 | D5/3 | r/3', .50 if fat else .42, .1, .3, down)
    s.tune('strings' if not fat else 'brass', 16, 'A5/2 F5/1 | E5/1.5 F5/.5 G5/1 | C5/2 F5/1 | A5/3 | Bb5/1.5 A5/.5 G5/1 | F5/1 E5/1 D5/1 | E5/1.5 F5/.5 E5/1 | C#5/3 | '
           'D5/2 F5/1 | Bb5/2 A5/1 | G5/1.5 F5/.5 E5/1 | Bb4/1 C#5/1 E5/1 | F5/1 E5/1 D5/1 | A4/1 B4/1 C#5/1 | D5/3 | r/3', .34 if not fat else .30, .1, .4, down)
    s.tune('harpsi', 14, 'D5/.5 F5/.5 A5/.5 D6/.5 A5/.5 F5/.5', .30, -.3)
    s.tune('harpsi', 30, 'D6/.5 A5/.5 F5/.5 D5/.5 A4/.5 F4/.5 | A4/.5 C#5/.5 E5/.5 G5/.5 A5/1', .30, -.3)
    # under the second part somebody sighs
    s.tune('clarinet' if not fat else 'bassoon', 16, 'C5/3 | Bb4/3 | A4/3 | C5/3 | D5/1.5 C5/.5 Bb4/1 | A4/3 | G4/3 | A4/3 | '
           'F4/3 | D5/3 | Bb4/3 | G4/3 | A4/3 | G4/3 | F4/3', .20, -.35, .3, down)
    if fat:       # and his belly has the last word of every line
        s.tune('tuba', 3, 'r/1 G2/.5 A2/.5 Bb2/1 | r/3 | r/3 | r/3 | A2/1 G2/.5 F2/.5 E2/1', .5, .2)
        s.tune('tuba', 19, 'r/1 F2/.5 G2/.5 A2/1 | r/3 | r/3 | r/3 | A2/1 G2/.5 F2/.5 E2/1', .5, .2)
    if not fat:   # what the harpsichord thinks while the clarinet complains
        s.tune('harpsi', 3, 'r/1 D6/.5 Bb5/.5 G5/.5 D5/.5 | r/3 | r/3 | r/3 | A5/.5 G5/.5 E5/.5 C#5/.5 A4/1', .24, .35)
        s.tune('harpsi', 19, 'r/1 F5/.5 A5/.5 C6/.5 F6/.5 | r/3 | r/3 | r/3 | A5/.5 G5/.5 E5/.5 C#5/.5 A4/1', .24, .35)
    return s.mix(.10)


def hen(bare=False):
    """Mother Cluck: a two-step for banjo, tuba and disapproval. When the feathers are gone it is a chase."""
    s = Song(176 if bare else 124, 32, swing=.0 if bare else .18, up=2 if bare else 0)
    A, B = 'G G C G G Em A7 D7 G G7 C Am G D7 G G'.split(), 'Em Em B7 B7 C G A7 D7 Em Em C C G D7 G D7'.split()
    s.plan = plan = A + B
    for bar, c in enumerate(plan):
        b, stop = bar * 4, bar % 16 == 15
        low = root(c, 31)
        if stop:            # one chord, silence, and a word from the hen
            s.play('tuba', low, b, .5, .62); s.drum('kick', b, .6); s.drum('snare', b, .4)
            for m in chord(c, 55):
                s.play('guitar', m, b, .3, .3, -.45)
            for x, v in ((1, .5), (1.5, .4), (2, .55)):
                s.drum('bok', b + x, v, .2)
            s.drum('bagawk', b + 2.5, .8, .2)
            continue
        for k, m in ((0, low), (2, low + 7 if low + 7 < 45 else low - 5)):
            s.play('tuba', m, b + k, .7, .62)
        v = chord(c, 55)
        for k in (1, 3):
            for m in v:
                s.play('guitar', m, b + k, .3, .16, -.45)
            s.drum('brush', b + k, .9 if bare else .7, .1)
        s.drum('kick', b, .4); s.drum('kick', b + 2, .4)
        # the roll: three fingers, eight notes, and the high string always comes back
        hi, top = chord(c, 62), chord(c, 67)[-1]
        for i, p in enumerate((0, 2, 9, 1, 0, 9, 2, 1) if bar % 2 == 0 else (1, 0, 2, 9, 1, 2, 0, 9)):
            s.play('banjo', top if p == 9 else hi[p], b + i / 2, .45, .34 if i % 4 == 0 else .25, .4)
        if bare:
            s.beats_of(bar, 1, 'xoxoxoxo xoxoxoxo', 'hat', .35, .2)
            s.beats_of(bar, 1, 'x..x..x.', 'blockh', .28, -.4)
        elif bar % 4 == 3:
            s.drum('block', b + 2, .45, -.4); s.drum('blockh', b + 2.5, .45, -.4)
        if bar % 8 == 7:
            s.drum('bok', b + 2, .55, .3); s.drum('bok', b + 2.5, .4, .3); s.drum('bok', b + 3, .8, .3)
    a = ('B4/.5 D5/.5 G5/.5 r/.5 F#5/.5 G5/.5 D5/1 | B4/.5 r/.5 B4/.5 A4/.5 G4/1 r/1 | C5/.5 E5/.5 A5/.5 r/.5 G5/.5 A5/.5 E5/1 | D5/1 B4/.5 D5/.5 G5/1 r/1 | '
         'B5/.5 r/.5 A5/.5 G5/.5 F#5/.5 G5/.5 D5/1 | E5/.5 G5/.5 B5/.5 G5/.5 E5/1 r/1 | C#5/.5 E5/.5 G5/.5 E5/.5 A5/.5 G5/.5 E5/.5 C#5/.5 | D5/.5 r/.5 D5/.5 r/.5 D5/1 r/1 | '
         'B4/.5 D5/.5 G5/.5 r/.5 F#5/.5 G5/.5 D5/1 | F5/.5 r/.5 D5/.5 B4/.5 G4/1 r/1 | C5/.5 E5/.5 G5/.5 C6/.5 B5/.5 A5/.5 G5/.5 E5/.5 | A5/1 E5/.5 C5/.5 A4/1 r/1 | '
         'D5/.5 G5/.5 B5/.5 G5/.5 D5/.5 B4/.5 G4/.5 B4/.5 | A4/.5 C5/.5 F#5/.5 A5/.5 F#5/.5 D5/.5 C5/.5 A4/.5 | G4/.5 r/.5 G5/.5 r/.5 G4/1 r/1 | r/4')
    b_ = ('E5/1.5 F#5/.5 G5/1 B5/1 | G5/.5 F#5/.5 E5/1 B4/1 r/1 | D#5/1.5 E5/.5 F#5/1 A5/1 | F#5/.5 D#5/.5 B4/1 r/2 | '
          'E5/1 G5/.5 E5/.5 C5/1 E5/1 | D5/1 G5/.5 D5/.5 B4/1 D5/1 | C#5/.5 A4/.5 C#5/.5 E5/.5 G5/1 E5/1 | F#5/.5 r/.5 A5/.5 r/.5 D5/1 r/1 | '
          'E5/1.5 F#5/.5 G5/1 B5/1 | G5/.5 F#5/.5 E5/1 B4/1 r/1 | C5/.5 E5/.5 G5/.5 E5/.5 C6/1 G5/1 | A5/.5 G5/.5 E5/.5 C5/.5 E5/1 r/1 | '
          'D5/.5 G5/.5 B5/.5 G5/.5 D5/.5 G5/.5 B4/.5 D5/.5 | C5/.5 D5/.5 F#5/.5 A5/.5 C6/.5 A5/.5 F#5/.5 D5/.5 | G5/.5 r/.5 D5/.5 r/.5 G4/1 r/1 | r/4')
    for bar, text in ((1, 'r/2.5 D4/.5 B3/.5 A3/.5'), (3, 'r/3 B3/.5 G3/.5'), (5, 'r/3 G3/.5 E3/.5'), (9, 'r/2.5 F3/.5 D3/.5 B2/.5'), (11, 'r/3 C4/.5 A3/.5'),
                      (17, 'r/2.5 B3/.5 G3/.5 E3/.5'), (19, 'r/2 F#4/.5 D#4/.5 B3/1'), (25, 'r/2.5 B3/.5 G3/.5 E3/.5'), (27, 'r/3 E4/.5 C4/.5')):
        s.tune('bassoon', bar, text, .45, .3)      # (the cock has something to say too, but not much)
    s.tune('fiddle' if bare else 'clarinet', 0, a, .56 if bare else .40, -.1, .25)
    s.tune('fiddle', 16, b_, .56 if bare else .46, -.1, .25)
    if bare:   # the second fiddle is the one that saw everything
        s.tune('fiddle', 0, a, .18, .35, .25, -12)
    return s.mix()


def tidy():
    """The Cleaning Staff: a song for doing the housework to. The motor hums along, in B flat, as it has since 1974."""
    s = Song(138, 32, swing=.33)
    A, B = 'Bb6 G7 Cm7 F7 Bb6 G7 Cm7 F7 Bb6 Bb7 Eb6 Ebm6 Bb6 F7 Bb6 F7'.split(), 'Eb6 Eb6 Bb6 Bb6 C7 C7 F7 F7 Bb6 G7 Cm7 F7 Dm7 G7 C7 F7'.split()
    s.plan = A + B
    for bar, c in enumerate(s.plan):
        b = bar * 4
        if bar == 15:       # it has met the table's leg
            s.play('guitar', root(c, 34), b, .5, .72, -.1); s.drum('kick', b, .5)
            s.drum('toml', b + 1.5, .7, -.3); s.drum('tomm', b + 2, .6, -.3); s.drum('stroke', b + 2.5, .8, .3); s.drum('toml', b + 3.5, .8, -.3)
            continue
        if bar % 2 == 1:    # there, and back
            s.drum('stroke', b + 2, .7, -.5); s.drum('stroke', b + 3, .7, .5)
        low, v = root(c, 34), chord(c, 58)
        for k, m in enumerate((low, low + (3 if 'm' in c else 4), low + 7, low + (9 if '6' in c else 10))):
            s.play('guitar', m, b + k, .85, .62, -.1)
        for x in ((.5, 2.5) if bar % 2 == 0 else (.5, 1.5, 3)):
            for m in v:
                s.play('marimba', m, b + x, .3, .15, .4)
        for k in range(4):
            s.drum('hat', b + k, .55, .2)
        s.drum('hat', b + 1.5, .4, .2); s.drum('hat', b + 3.5, .4, .2)
        s.drum('brush', b + 1, .8); s.drum('brush', b + 3, .8)
        s.drum('kick', b, .45); s.drum('kick', b + 2, .35)
    s.tune('whistle', 0, 'D5/1 F5/.5 G5/.5 r/.5 Gb5/.5 F5/1 | B4/.5 D5/.5 F5/1 r/2 | Eb5/1 G5/.5 Bb5/.5 r/.5 A5/.5 G5/1 | F5/.5 Eb5/.5 C5/1 r/2 | '
           'D5/1 F5/.5 G5/.5 r/.5 Bb5/.5 G5/1 | F5/.5 D5/.5 B4/1 r/2 | C5/.5 Eb5/.5 G5/.5 Bb5/.5 G5/1 F5/1 | Eb5/.5 C5/.5 A4/1 r/2 | '
           'D5/1 F5/.5 G5/.5 r/.5 F5/.5 Bb5/1 | Ab5/1.5 F5/.5 D5/2 | G5/1 Bb5/.5 G5/.5 Eb5/1 G5/1 | Gb5/1.5 Eb5/.5 C5/2 | '
           'D5/.5 F5/.5 Bb5/1 G5/.5 F5/.5 D5/1 | C5/.5 Eb5/.5 A5/1 G5/.5 F5/.5 Eb5/1 | D5/.5 Bb4/.5 r/.5 F5/.5 Bb5/1 r/1 | r/4', .66, -.05, .35)
    s.tune('clarinet', 16, 'G5/1.5 Eb5/.5 Bb4/1 Eb5/1 | G5/.5 Ab5/.5 G5/1 Eb5/2 | F5/1.5 D5/.5 Bb4/1 D5/1 | F5/.5 G5/.5 F5/1 D5/2 | '
           'E5/1.5 C5/.5 Bb4/1 C5/1 | E5/.5 F5/.5 G5/1 Bb5/2 | A5/1 F5/1 Eb5/1 C5/1 | A4/.5 C5/.5 Eb5/.5 F5/.5 r/2', .50, -.05, .3)
    s.tune('whistle', 24, 'D5/1 F5/.5 G5/.5 r/.5 Gb5/.5 F5/1 | B4/.5 D5/.5 F5/1 r/2 | Eb5/1 G5/.5 Bb5/.5 r/.5 A5/.5 G5/1 | F5/.5 Eb5/.5 C5/1 r/2 | '
           'A5/1 F5/.5 D5/.5 F5/1 A5/1 | G5/.5 B4/.5 D5/.5 F5/.5 G5/2 | E5/.5 G5/.5 Bb5/.5 G5/.5 E5/1 C5/1 | Eb5/.5 F5/.5 A5/.5 C6/.5 r/2', .66, -.05, .35)
    s.tune('marimba', 1, 'r/2 F5/.5 D5/.5 B4/.5 G4/.5 | r/4 | r/2 A5/.5 F5/.5 Eb5/.5 C5/.5 | r/4 | r/2 G5/.5 F5/.5 D5/.5 B4/.5 | r/4 | r/2 C5/.5 Eb5/.5 F5/.5 A5/.5', .42, .35)
    y = s.mix()
    if RAW:
        return y
    n = len(y)
    t = np.arange(n) / SR
    turns = round(n / SR * hz(46))
    hum = sum(np.sin(2 * np.pi * k * turns * t * SR / n + k) / k ** .8 for k in range(1, 7)) * (1 + .15 * np.sin(2 * np.pi * round(n / SR * .7) * t * SR / n))
    return y + hum[:, None] * .010


def sucked():
    """... and what becomes of it when he pulls: the tune is drawn into the hose, and goes round and round in the bag."""
    y = tidy()
    n = int(1.5 * SR)
    # ever slower and lower, as a record does whose plug was pulled
    speed = np.linspace(1, .16, n) ** 1.2
    way = np.cumsum(speed)
    down = np.stack([np.interp(way, np.arange(len(y)), y[:, c]) for c in (0, 1)], 1)
    t = np.arange(n) / SR
    down *= np.clip((1.5 - t) / .25, 0, 1)[:, None]
    air = filt(np.random.default_rng(3).normal(0, 1, n), 'bandpass', (500, 1900)) * (t / 1.5) ** 2 * .09
    # in the bag: 16 bars, dull, hollow, turning from side to side
    m = round(16 * 4 * 60 / 138 * SR)
    x = y[:m].mean(1)
    three = np.concatenate([x, x, x])
    wet = three.copy()
    for d, g in ((0.0043, .6), (0.0078, .5), (0.0106, .4)):
        k = int(d * SR)
        wet[k:] += g * three[:-k]
    bag = filt(filt(wet, 'lowpass', 620, 3), 'highpass', 110)[m:2 * m]
    # squeezed: what is loud leans on the bag's side, what is soft comes nearer
    k = int(.12 * SR)
    loud = np.sqrt(np.convolve(np.tile(bag, 3) ** 2, np.hanning(k) / np.hanning(k).sum(), 'same')[m:2 * m])
    bag = bag / (loud + .15 * loud.mean()) ** .6
    u = np.arange(m) / m
    turn = .5 * np.sin(2 * np.pi * 28 * u)
    noise = np.random.default_rng(4).normal(0, 1, 3 * m)
    draft = filt(noise, 'bandpass', (420, 1300))[m:2 * m]
    seam = int(.2 * SR)
    fade = np.linspace(0, 1, seam)
    before = filt(noise, 'bandpass', (420, 1300))[m - seam:m]
    draft[-seam:] = draft[-seam:] * (1 - fade) + before * fade
    bag = bag * .075 / np.sqrt(np.mean(bag ** 2)) + draft * .035 * (1 + .3 * np.sin(2 * np.pi * 18 * u))
    bag = np.stack([bag * (1 - turn) ** .5, bag * (1 + turn) ** .5], 1)
    whole = np.concatenate([down + air[:, None], bag])
    k = 1500
    whole[n - k:n] = whole[n - k:n] * np.linspace(1, 0, k)[:, None] + bag[-k:] * np.linspace(0, 1, k)[:, None]
    return whole


def lift(ride=False):
    """The Lift: a bossa nova in a hurry. Its tune begins as every lift does: ding, dong. While he rides it is what they play in there."""
    if ride:
        s = Song(92, 16)
        s.plan = 'Bbmaj7 Gm7 Cm7 F7 Dm7 G7 Cm7 F7 Ebmaj7 Ebm6 Dm7 G7b9 Cm9 F13 Bb6 F7'.split()
        for bar, c in enumerate(s.plan):
            b, low = bar * 4, root(c, 36)
            s.play('bass', low, b, 1.4, .42); s.play('bass', low + fifth(c), b + 1.5, .5, .32); s.play('bass', low + fifth(c), b + 2, 1.4, .40); s.play('bass', low, b + 3.5, .5, .32)
            for m in chord(c, 55):
                s.play('strings', m, b, 3.9, .075, -.2, .5)
            for x in (0, 1.5, 3) if bar % 2 == 0 else (1, 2.5):
                for m in chord(c, 58):
                    s.play('vibes', m, b + x, .5, .11, .35)
            s.beats_of(bar, 1, 'xoxoxoxo', 'shaker', .7, .2)
            s.beats_of(bar, 1, 'x..x..x.' if bar % 2 == 0 else '..x.x...', 'block', .16, -.3)
            if bar % 8 == 7:
                s.drum('bell', b + 3, .5, .3)
        s.tune('organ', 0, 'D5/1.5 Bb4/.5 D5/2 | D5/.5 C5/.5 Bb4/1 G4/2 | Eb5/1.5 C5/.5 Eb5/2 | Eb5/.5 D5/.5 C5/1 A4/2 | F5/1.5 D5/.5 F5/1 A5/1 | G5/1.5 F5/.5 D5/1 B4/1 | '
               'C5/1 Eb5/1 G5/1 Bb5/1 | A5/2 F5/1 r/1 | G5/2 F5/1 D5/1 | Gb5/2 Eb5/1 C5/1 | F5/2 D5/1 A4/1 | Ab5/1 F5/1 D5/1 B4/1 | C5/1.5 D5/.5 Eb5/1 G5/1 | '
               'A5/1 G5/1 F5/1 D5/1 | D5/1.5 Bb4/.5 D5/1 F5/1 | C5/2 r/2', .62, 0, .5)
        return s.mix()
    s = Song(148, 32)
    A, B = 'Gm9 Gm9 Ebmaj7 D7b9 Gm9 C9 Am7b5 D7b9'.split(), 'Ebmaj7 Ab9 Dm7 G7b9 Cm9 Ab9 Am7b5 D7b9'.split()
    s.plan = A + A[:7] + ['Gm9'] + B + A
    for bar, c in enumerate(s.plan):
        b, low, last = bar * 4, root(c, 33), bar == 31
        up = low + fifth(c) if low + fifth(c) < 46 else low + fifth(c) - 12
        for x, m, long in ((0, low, 1.3), (1.5, up, .45), (2, up, 1.3), (3.5, low, .45)):
            s.play('bass', m, b + x, long, .60)
        for x in ((0, 1.5, 3) if bar % 2 == 0 else (.5, 2, 3.5)):
            for m in chord(c, 57):
                s.play('guitar', m, b + x, .55, .26, -.4)
        if 16 <= bar < 24 or bar >= 28:
            for m in chord(c, 60):
                s.play('strings', m, b, 3.9, .06, .2, .4)
        s.beats_of(bar, 1, 'xoxoxoxoxoxoxoxo', 'shaker', .85, .3)
        s.beats_of(bar, 1, 'x..x..x.' if bar % 2 == 0 else '..x.x...', 'blockh', .30, -.3)
        s.beats_of(bar, 1, 'x..xx..x', 'kick', .42)
        if bar % 8 == 7:
            for i, k in enumerate(('tomh', 'tomh', 'tomm', 'toml')):
                s.drum(k, b + 2 + i / 2, .45, .4 - i * .25)
    one = ('D5/1.5 Bb4/.5 r/.5 D5/.5 C5/.5 Bb4/.5 | A4/1.5 G4/.5 r/2 | D5/1.5 Bb4/.5 r/.5 G5/.5 F5/.5 D5/.5 | Eb5/1.5 C5/.5 r/.5 A4/1.5 | '
           'D5/1.5 Bb4/.5 r/.5 D5/.5 F5/.5 A5/.5 | G5/1.5 E5/.5 r/.5 D5/.5 E5/.5 G5/.5 | Eb5/1 C5/.5 A4/.5 r/.5 C5/.5 Eb5/.5 G5/.5 | ')
    s.tune('vibes', 0, one + 'F#5/1.5 D5/.5 r/2', .62, .05, .3)
    s.tune('vibes', 8, one + 'D5/1.5 Bb4/.5 G4/1 r/1', .62, .05, .3)
    s.tune('flute', 9, 'r/2 D6/.5 Bb5/.5 A5/.5 F5/.5 | r/4 | r/2.5 F#5/.5 A5/.5 C6/.5 | r/4 | r/4 | r/4 | r/2 D6/.5 A5/.5 Bb5/1', .30, .35, .4)
    # the trombones have seen the stairs, and they do not think much of them
    s.tune('brass', 16, 'G5/3 F5/.5 G5/.5 | Gb5/2.5 r/.5 Eb5/.5 F5/.5 | F5/3 D5/.5 F5/.5 | Ab5/1 F5/1 D5/1 B4/1 | Eb5/1.5 D5/.5 C5/1 G4/1 | C5/1.5 Bb4/.5 Gb4/2 | '
           'A4/.5 C5/.5 Eb5/.5 G5/.5 A5/2 | C6/.5 A5/.5 F#5/.5 Eb5/.5 D5/2', .44, -.1, .3, -12)
    s.tune('vibes', 24, one + 'F#5/.5 r/.5 A5/.5 r/.5 D5/.5 r/1.5', .56, .05, .3)
    s.tune('flute', 24, one + 'F#5/.5 r/.5 A5/.5 r/.5 D5/.5 r/1.5', .34, .2, .4)
    s.drum('bell', 0, .55, .3); s.drum('bell', 64, .55, .3)
    return s.mix()


def kitchen(late=False):
    """The Head Chef: a polka in a bad mood, with a knife on a board. When dessert comes, it runs for its life: a galop."""
    s = Song(176 if late else 138, 32)
    A, C = 'Dm Dm A7 A7 A7 A7 Dm Dm'.split(), 'Dm D7 Gm Gm Dm E7 A7 Dm'.split()
    B = 'F C7 C7 F Bb Gm E7 A7'.split()
    s.plan = A + C + B + C
    for bar, c in enumerate(s.plan):
        b, low = bar * 4, root(c, 36)
        up = low + fifth(c) if low + fifth(c) < 48 else low + fifth(c) - 12
        if late:
            for k in range(4):
                s.play('tuba', low if k % 2 == 0 else up, b + k, .5, .62)
                for m in chord(c, 57):
                    s.play('banjo' if bar < 16 else 'strings', m, b + k + .5, .3, .22, .3)
            s.beats_of(bar, 1, 'x.x.x.x.', 'kick', .5)
            s.beats_of(bar, 1, '.x.x.x.x', 'snare', .22)
            s.beats_of(bar, 1, 'xxxxxxxx', 'shaker', .5, .3)
        else:
            # oom-pah, oom-pah
            for k, m in ((0, low), (2, up)):
                s.play('tuba', m, b + k, .8, .66)
                for n in chord(c, 57):
                    s.play('organ', n, b + k + 1, .4, .24, -.3)
            s.beats_of(bar, 1, 'x...x...', 'kick', .45)
            s.beats_of(bar, 1, '..x...x.', 'snare', .18)
            s.beats_of(bar, 1, 'x..xx.xx' if bar % 2 else 'x.x.x.x.', 'block', .15, .35)     # (a knife on a board)
        if bar % 8 == 7:
            for i in range(4): s.drum('blockh', b + 2 + i / 2, .5, .4 - i * .25)
    head = ('A4/.5 D5/.5 r/.5 F5/.5 E5/.5 D5/.5 C#5/.5 D5/.5 | A5/1.5 G#5/.5 A5/1 r/1 | G4/.5 C#5/.5 r/.5 E5/.5 D5/.5 C#5/.5 Bb4/.5 C#5/.5 | G5/1.5 F#5/.5 G5/1 r/1 | '
            'E5/.5 G5/.5 r/.5 Bb5/.5 A5/.5 G5/.5 F5/.5 E5/.5 | C#5/1.5 E5/.5 G5/1 A5/1 | F5/.5 E5/.5 D5/.5 A4/.5 F4/1 A4/1 | D5/1 r/1 ')
    tail = ('A4/.5 D5/.5 r/.5 F5/.5 E5/.5 D5/.5 C#5/.5 D5/.5 | C6/1.5 A5/.5 F#5/1 D5/1 | Bb5/.5 A5/.5 G5/.5 D5/.5 Bb4/1 D5/1 | G5/1 F#5/.5 G5/.5 Bb5/1 G5/1 | '
            'A5/.5 F5/.5 D5/.5 F5/.5 A5/1 F5/1 | G#5/.5 E5/.5 B4/.5 E5/.5 G#5/1 B5/1 | A5/.5 G5/.5 E5/.5 C#5/.5 Bb4/.5 C#5/.5 E5/.5 G5/.5 | ')
    lead = 'fiddle' if late else 'clarinet'
    s.tune(lead, 0, head + 'A4/1 A4/1', .52, .1, .3)
    s.tune(lead, 8, tail + 'D5/1 A4/.5 A4/.5 D5/1 r/1', .52, .1, .3)
    if late: s.tune('whistle', 0, head + 'A4/1 A4/1', .16, .3, .3, 12)
    else: s.tune('bassoon', 8, tail + 'D5/1 A4/.5 A4/.5 D5/1 r/1', .22, -.2, .4, -12)
    # the menu, sung
    s.tune('brass' if late else 'fiddle', 16, 'C5/1.5 A4/.5 C5/.5 F5/.5 A5/1 | G5/1.5 E5/.5 Bb4/2 | G4/.5 C5/.5 E5/.5 G5/.5 Bb5/1 G5/1 | A5/1.5 F5/.5 C5/2 | '
           'D5/1.5 F5/.5 Bb5/1 F5/1 | G5/1.5 D5/.5 Bb4/2 | E5/.5 G#5/.5 B5/.5 G#5/.5 E5/.5 D5/.5 B4/.5 G#4/.5 | A4/.5 C#5/.5 E5/.5 G5/.5 A5/1 r/1', .5, -.05, .3, -12 if late else 0)
    s.tune(lead, 24, tail + 'D5/1 A4/.5 A4/.5 D5/1 r/1', .54, .1, .3)
    s.tune('brass', 24, tail + 'D5/1 A4/.5 A4/.5 D5/1 r/1', .20, -.3, .3, -12)
    return s.mix()


import canteen, press

SONGS = dict(critic=press.critic, critic_late=press.late, vend=canteen.vend, vend_late=canteen.late, disco=disco, hold=hold, hold_late=lambda: hold(True), audit=audit, audit_fat=lambda: audit(True), hen=hen, hen_bare=lambda: hen(True), tidy=tidy, tidy_bag=sucked, lift=lift, lift_ride=lambda: lift(True), kitchen=kitchen, kitchen_late=lambda: kitchen(True))

if __name__ == '__main__':
    OUT.mkdir(parents=True, exist_ok=True)
    for name in sys.argv[1:] or SONGS:
        y = SONGS[name]() * QUIET
        with sf.SoundFile(OUT / f'{name}.ogg', 'w', SR, 2, format='OGG', subtype='VORBIS', compression_level=.77) as f:
            for i in range(0, len(y), 20000):   # (in pieces: libsndfile's encoder does not like a minute at once)
                f.write(y[i:i + 20000])
        jump = np.abs(y[0] - y[-1]).max() if name != 'tidy_bag' else np.abs(y[int(1.5 * SR)] - y[-1]).max()
        print(f'{name}: {len(y) / SR:.2f} s, peak {np.abs(y).max():.2f}, rms {20 * np.log10(np.sqrt(np.mean(y ** 2))):.1f} dB, seam {jump:.3f}, {(OUT / (name + ".ogg")).stat().st_size // 1024} KB')
