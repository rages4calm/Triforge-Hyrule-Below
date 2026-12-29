"""The Reviewer, floor 40: a tango, because he would insist on one. And what it becomes when he reads aloud."""
from band import *


def marcato(s, bar, c, push=False, soft=1.0):
    """Four short steps, the low one first; now and then the band leans into the next bar."""
    b, low, v = bar * 4, root(c, 33), chord(c, 55)
    for x in range(4):
        s.play('bass', low if x % 2 == 0 else low + 7 if low < 40 else low - 5, b + x, .34, .52 if x == 0 else .40)
    for x, loud in ((0, 1), (1, .7), (2, .9), (3, .7)) if not push else ((0, 1), (1.5, 1), (3, .9), (3.5, .8)):
        for m in v:
            s.play('clav', m, b + x, .16, .20 * loud * soft, -.35)
            s.play('strings', m, b + x, .16, .12 * loud * soft, .35)
    s.beats_of(bar, 1, 'x...x...' if not push else 'x..x..x.', 'brush', .55, .2)
    s.beats_of(bar, 1, 'x.......', 'kick', .45)


def song():
    import songs
    return songs.Song


def critic():
    s = song()(118, 32)
    A, A2 = 'Dm Dm A7 A7 A7 A7 Dm Dm'.split(), 'D7 D7 Gm Gm Dm A7 Dm Dm'.split()
    B, B2 = 'F F C7 C7 Gm A7 Dm Dm'.split(), 'Bb Bb F F Gm A7 Dm Dm'.split()
    s.plan = plan = A + A2 + B + B2
    for bar, c in enumerate(plan):
        if bar in (15, 31):     # tschak - tschak: he has made his point
            for x, up in ((0, 0), (1, 0)):
                for m in chord('A7' if x == 0 else 'Dm', 55):
                    s.play('clav', m, bar * 4 + x, .2, .26, -.35); s.play('strings', m, bar * 4 + x, .2, .16, .35)
                s.play('bass', root('A7' if x == 0 else 'Dm', 33), bar * 4 + x, .3, .55)
            s.plan[bar] = 'Dm'
            s.drum('kick', bar * 4, .6); s.drum('snare', bar * 4 + 1, .4)
            for i in range(5):  # he writes it down
                s.drum('key', bar * 4 + 2 + i * .25, .35, .4)
            s.drum('bell', bar * 4 + 3.5, .35, .4)
            continue
        marcato(s, bar, c, push=bar % 4 == 3)
    s.tune('fiddle', 0, 'D5/.75 C#5/.25 D5/.5 A4/.5 r/.5 F4/.5 A4/.5 D5/.5 | F5/1.5 E5/.25 D5/.25 A4/1 r/1 | E5/.75 D#5/.25 E5/.5 C#5/.5 r/.5 A4/.5 C#5/.5 E5/.5 | G5/1.5 F5/.25 E5/.25 C#5/1 r/1 | '
           'A5/.5 r/.5 G5/.5 r/.5 E5/.5 C#5/.5 A4/1 | Bb4/.25 A4/.25 G#4/.25 A4/.25 C#5/1 E5/1 G5/1 | F5/.75 E5/.25 D5/.5 A4/.5 F4/2 | r/.5 A4/.5 D5/.5 F5/.5 A5/1 r/1', .52, -.1, .3)
    s.tune('fiddle', 8, 'F#5/.75 E5/.25 D5/.5 C5/.5 r/.5 A4/.5 C5/.5 F#5/.5 | A5/1.5 G5/.25 F#5/.25 C5/1 r/1 | Bb5/.75 A5/.25 G5/.5 D5/.5 r/.5 Bb4/.5 D5/.5 G5/.5 | Bb5/2 G5/1 r/1 | '
           'A5/.5 r/.5 F5/.5 r/.5 D5/.5 F5/.5 A5/1 | G5/.5 E5/.5 C#5/.5 A4/.5 G4/.5 A4/.5 C#5/.5 E5/.5 | D5/2 r/.5 A4/.25 A4/.25 D5/1', .52, -.1, .3)
    # the second page: the clarinet has an opinion too
    s.tune('clarinet', 16, 'A5/2.5 G5/.5 F5/.5 C5/.5 | A4/1 C5/1 F5/1 r/1 | G5/2.5 F5/.5 E5/.5 C5/.5 | Bb4/1 C5/1 E5/1 r/1 | Bb5/1.5 A5/.5 G5/1 D5/1 | C#5/.5 E5/.5 G5/.5 E5/.5 C#5/1 A4/1 | F5/1.5 E5/.5 D5/2 | r/4', .58, .1, .3)
    s.tune('fiddle', 17, 'r/3 F4/.5 A4/.5 | C5/2 r/2 | r/3 E4/.5 G4/.5 | r/4 | r/4 | r/4 | A5/.5 r/.5 F5/.5 r/.5 D5/.5 C#5/.5 D5/1', .38, -.3, .3)
    s.tune('fiddle', 24, 'D5/.75 F5/.25 Bb5/1.5 A5/.5 F5/1 | D5/.5 r/.5 F5/.5 r/.5 Bb4/2 | C5/.75 F5/.25 A5/1.5 F5/.5 C5/1 | A4/.5 r/.5 C5/.5 r/.5 F5/2 | '
           'G5/.75 A5/.25 Bb5/.5 G5/.5 D5/.5 Bb4/.5 G4/1 | A4/.5 C#5/.5 E5/.5 G5/.5 A5/1 C#5/1 | D5/1.5 A4/.5 F4/1 r/1', .52, -.1, .3)
    s.tune('clarinet', 24, 'r/4 | r/2 D5/.5 C5/.5 Bb4/1 | r/4 | r/2 A4/.5 G4/.5 F4/1 | r/4 | r/4 | r/2 D4/.5 F4/.5 A4/1', .36, .3, .3)
    return s.mix(long=1.2)


def late():
    """He reads aloud, standing: twice the steps, a bell for the stars, and an orchestra that agrees with him."""
    s = song()(138, 24)
    A, A2 = 'Dm Dm Gm Gm A7 A7 Dm A7'.split(), 'Dm Dm Bb Bb Gm A7 Dm A7'.split()
    B = 'Bb Bb F F Gm Gm A7 A7'.split()
    s.plan = plan = A + B + A2
    for bar, c in enumerate(plan):
        marcato(s, bar, c, push=bar % 2 == 1, soft=1.1)
        b, v = bar * 4, chord(c, 62)
        for i in range(8):      # the violins at the back are paid by the note
            s.play('strings', v[i % len(v)], b + i / 2, .22, .13, .45)
        s.beats_of(bar, 1, 'x.xxx.xx', 'snare', .20, .1)
        if bar % 8 == 0: s.drum('crash', b, .5, -.3)
        if bar % 4 == 3: s.drum('key', b + 3, .4, .4); s.drum('key', b + 3.25, .4, .4); s.drum('bell', b + 3.5, .3, .4)
    s.tune('fiddle', 0, 'D5/.5 D5/.5 A5/1.5 G5/.25 F5/.25 E5/.5 F5/.5 | D5/1 A4/1 F4/1 r/1 | D5/.5 D5/.5 Bb5/1.5 A5/.25 G5/.25 F5/.5 G5/.5 | D5/1 Bb4/1 G4/1 r/1 | '
           'A5/.5 G5/.5 E5/.5 C#5/.5 G5/.5 E5/.5 C#5/.5 A4/.5 | E5/.5 r/.5 G5/.5 r/.5 A5/2 | F5/.5 E5/.5 D5/.5 A4/.5 D5/2 | C#5/.5 E5/.5 G5/.5 E5/.5 C#5/1 r/1', .54, -.1, .3)
    s.tune('brass', 8, 'D5/3 F5/1 | Bb4/2 D5/2 | C5/3 F5/1 | A4/2 C5/2 | Bb4/2 D5/1 G5/1 | F5/1 D5/1 Bb4/2 | A4/1 C#5/1 E5/1 G5/1 | A5/2 E5/1 C#5/1', .50, .1, .3)
    s.tune('fiddle', 8, 'r/4 | r/2 F5/.5 D5/.5 Bb4/1 | r/4 | r/2 F5/.5 C5/.5 A4/1 | r/4 | r/4 | r/4 | r/4', .34, -.35, .3)
    s.tune('fiddle', 16, 'D5/.5 D5/.5 A5/1.5 G5/.25 F5/.25 E5/.5 F5/.5 | D5/1 A4/1 F4/1 r/1 | D5/.5 D5/.5 Bb5/1.5 A5/.25 G5/.25 F5/.5 A5/.5 | F5/1 D5/1 Bb4/1 r/1 | '
           'Bb5/.5 A5/.5 G5/.5 D5/.5 Bb4/.5 D5/.5 G5/1 | A5/.5 r/.5 E5/.5 r/.5 C#5/.5 E5/.5 A5/1 | D5/.5 A4/.5 F5/.5 D5/.5 A5/2 | G5/.5 E5/.5 C#5/.5 A4/.5 C#5/1 r/1', .54, -.1, .3)
    return s.mix(long=1.2)
