"""The jukebox's bad record: a needle in one groove, dust, and a bump that comes round and round. All made of noise, by us.
python dud.py writes Content/Music/dud.ogg"""
import pathlib
import numpy as np
import soundfile as sf

RATE, TURN, TURNS = 44100, 1.8, 8           # one turn of a record at 33 1/3
n = int(RATE * TURN)
dice = np.random.default_rng(1948)
out = np.zeros(n * TURNS)
dust = np.zeros(n)
for at in dice.integers(0, n - 400, 34):     # the same dust in every turn: it is always the same groove
    click = np.exp(-np.arange(400) / dice.uniform(4, 40)) * np.sin(np.arange(400) * dice.uniform(.15, .9))
    dust[at:at + 400] += click * dice.uniform(.05, .4)
t = np.arange(n) / RATE
bump = np.sin(2 * np.pi * 58 * t) * np.exp(-t * 14) * .5
# what is left of the music: one wobbling note, cut off as it begins
start = np.clip((t - .35) * 40, 0, 1) * np.clip((.95 - t) * 60, 0, 1)
note = np.sign(np.sin(2 * np.pi * (311 * t + 1.6 * np.sin(2 * np.pi * 3.1 * t)))) * start * .05
for k in range(TURNS):
    out[k * n:(k + 1) * n] = dust + bump + note
hiss = dice.normal(0, 1, out.size)
out += np.convolve(hiss, np.ones(6) / 6, 'same') * .012
out *= .5 / np.abs(out).max()
sf.write(str(pathlib.Path(__file__).resolve().parents[2] / 'Content' / 'Music' / 'dud.ogg'), np.stack([out, out], 1), RATE, format='OGG', subtype='VORBIS')
print('dud.ogg', out.size / RATE, 's')
