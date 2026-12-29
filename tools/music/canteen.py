"""Exact Change, floor 20: surf music for a canteen a thousand feet from the sea. And what it becomes when E5 is about."""
from band import *
import band


def surf(s, bar, c, next_, organ=True, crisp=1.0):
    """The band under it: a bass that runs, a guitar that chops, the drummer's one idea."""
    b, low = bar * 4, root(c, 33)
    up = 9 if 'm' not in c and '7' not in c else 10
    for i, m in enumerate((0, 0, 7, 0, up, 0, 7, 7)):
        s.play('bass', low + (m if low + m < 48 else m - 12), b + i / 2, .40, .50 if i % 2 == 0 else .38)
    v = chord(c, 57)
    for x in (1, 1.5, 3):
        for m in v:
            s.play('guitar', m, b + x, .22, .26, -.4)
    if organ:
        for x in (.5, 2.5, 3.5):
            for m in v:
                s.play('organ', m, b + x, .3, .21, .4)
    s.beats_of(bar, 1, 'x...xx..', 'kick', .7)
    s.beats_of(bar, 1, '..xx..x.', 'snare', .5 * crisp)
    s.beats_of(bar, 1, 'xoxoxoxo', 'hat', .75, .25)


def vend():
    s = songs_song()(152, 32)
    A, A2, B = 'A A D A F#m D Bm7 E7'.split(), 'A A D A F#m D E7 A'.split(), 'D D A A B7 B7 E7 E7'.split()
    s.plan = plan = A + A2 + B + A2
    for bar, c in enumerate(plan):
        b = bar * 4
        if bar == 15:       # somebody buys something: the coin goes down, the spring turns, it drops
            for m in chord(c, 57):
                s.play('guitar', m, b, .3, .28, -.4)
            s.play('bass', root(c, 33), b, .4, .5); s.drum('kick', b, .7)
            for i, x in enumerate((1, 1.25, 1.75)):
                s.drum('coin', b + x, .7 - i * .15, .2 + i * .2)
            s.drum('ratchet', b + 2, .5, -.2)
            s.drum('toml', b + 3, .9, -.1); s.drum('kick', b + 3, .6)
            continue
        surf(s, bar, c, plan[(bar + 1) % 32], organ=not 16 <= bar < 24)
        if bar % 8 == 7:
            for i, k in enumerate(('tomh', 'tomh', 'tomm', 'toml')):
                s.drum(k, b + 3 + i / 4, .55, .4 - i * .25)
        elif bar % 4 == 1:
            s.drum('coin', b + 3.5, .45, .5)
    call = ('C#5/.5 r/.5 C#5/.5 B4/.5 A4/1 E4/1 | A4/.5 B4/.5 C#5/1 r/1 E5/1 | F#5/.5 r/.5 F#5/.5 E5/.5 D5/1 A4/1 | C#5/1.5 B4/.5 A4/1 r/1 | '
            'F#4/.5 A4/.5 C#5/.5 F#5/.5 E5/1 C#5/1 | D5/.5 r/.5 D5/.5 E5/.5 F#5/1 D5/1 | ')
    s.tune('twang', 0, call + 'B4/.5 D5/.5 F#5/.5 A5/.5 F#5/1 D5/1 | E5/1 D5/.5 B4/.5 G#4/1 r/1', .62, -.05, .5)
    s.tune('twang', 8, call + 'E5/.5 r/.5 D5/.5 B4/.5 G#4/.5 B4/.5 D5/1 | A4/.5 r/3.5', .62, -.05, .5)
    # the organ has been waiting for this since the doors opened
    s.tune('organ', 16, 'A5/.5 A5/.5 r/.5 F#5/.5 D5/1 F#5/1 | B5/.5 A5/.5 r/.5 F#5/.5 A5/2 | E5/.5 E5/.5 r/.5 C#5/.5 A4/1 C#5/1 | F#5/.5 E5/.5 r/.5 C#5/.5 E5/2 | '
           'D#5/.5 F#5/.5 r/.5 A5/.5 F#5/1 D#5/1 | B4/.5 D#5/.5 F#5/.5 A5/.5 B5/2 | G#5/.5 r/.5 E5/.5 r/.5 D5/.5 r/.5 B4/.5 r/.5 | G#4/.5 B4/.5 D5/.5 E5/.5 G#5/1 r/1', .95, .1, .3)
    s.tune('twang', 17, 'r/2 A3/.5 D4/.5 F#4/.5 A4/.5 | r/4 | r/2 E3/.5 A3/.5 C#4/.5 E4/.5 | r/4 | r/2 B3/.5 D#4/.5 F#4/.5 A4/.5', .40, -.35, .5)
    s.tune('twang', 24, call + 'E5/.5 r/.5 D5/.5 B4/.5 G#4/.5 B4/.5 D5/1 | C#5/.5 A4/.5 r/.5 E4/.5 A4/1 r/1', .62, -.05, .5)
    s.tune('vibes', 24, 'r/4 | r/2.5 C#6/.5 E6/.5 r/.5 | r/4 | r/2.5 C#6/.5 A5/.5 r/.5 | r/4 | r/4 | r/4', .30, .4, .4)
    s.drum('crash', 0, .6, -.3); s.drum('crash', 64, .6, .3); s.drum('crash', 96, .5, -.3)
    return s.mix(long=1.3)


def late():
    """A creature feature: the same band, the lights are out, and something green is coming."""
    s = songs_song()(168, 24)
    A, A2, B = 'Am Am Dm Am F Dm E7 E7'.split(), 'Am Am Dm Am F E7 Am Am'.split(), 'Dm Dm Am Am B7 B7 E7 E7'.split()
    s.plan = plan = A + B + A2
    for bar, c in enumerate(plan):
        surf(s, bar, c, plan[(bar + 1) % 24], organ=8 <= bar < 16, crisp=1.1)
        s.beats_of(bar, 1, 'x..x..x.', 'toml', .42, -.3)
        if bar % 4 == 3:    # it hops
            s.drum('blockh', bar * 4 + 3, .4, .5); s.drum('block', bar * 4 + 3.5, .4, .5)
    call = ('C5/.5 r/.5 C5/.5 B4/.5 A4/1 E4/1 | A4/.5 B4/.5 C5/1 r/1 E5/1 | F5/.5 r/.5 F5/.5 E5/.5 D5/1 A4/1 | C5/1.5 B4/.5 A4/1 r/1 | ')
    s.tune('twang', 0, call + 'F4/.5 A4/.5 C5/.5 F5/.5 E5/.5 r/.5 C5/1 | D5/.5 r/.5 D5/.5 E5/.5 F5/1 D5/1 | E5/.5 G#5/.5 B5/.5 G#5/.5 E5/1 D5/1 | B4/.5 G#4/.5 E4/1 r/2', .60, -.05, .5)
    s.tune('theremin', 8, 'A5/3 F5/1 | D5/2 F5/2 | E5/3 C5/1 | A4/2 E5/2 | F#5/3 A5/1 | B5/3 A5/1 | G#5/2 B5/2 | D6/1 B5/1 G#5/1 E5/1', .62, .1, .6)
    s.tune('twang', 9, 'r/2 A3/.5 F3/.5 D3/1 | r/4 | r/2 E3/.5 C3/.5 A2/1 | r/4 | r/2 D#4/.5 B3/.5 F#3/1', .42, -.35, .5)
    s.tune('twang', 16, call + 'F4/.5 A4/.5 C5/.5 F5/.5 A5/.5 r/.5 F5/1 | E5/.5 r/.5 D5/.5 B4/.5 G#4/.5 B4/.5 E4/1 | A4/.5 C5/.5 E5/.5 C5/.5 A4/1 r/1 | A3/.5 C4/.5 E4/.5 C4/.5 A3/1 r/1', .60, -.05, .5)
    s.tune('theremin', 17, 'r/2 E6/2 | r/4 | r/2 E6/1 C6/1 | r/4 | r/4 | A5/1 C6/1 E6/2 | r/4', .30, .35, .6)
    s.drum('crash', 0, .6, -.3); s.drum('crash', 32, .7, .3); s.drum('crash', 64, .6, -.3)
    return s.mix(long=1.5)


def songs_song():
    import songs     # (check.py puts its own listener there)
    return songs.Song
