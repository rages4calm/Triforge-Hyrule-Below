# The chicken choir's four notes (Content/Sounds/bok0.wav to bok3.wav), made by this formula: a throaty tone with two mouth resonances that
# starts with a small "b" and slides a little. No recording, nothing of the game.
import wave
import numpy as np

RATE = 32000
for k, note in enumerate((392.0, 494.0, 587.3, 784.0)):
    seconds = .30
    t = np.arange(int(seconds * RATE)) / RATE
    f = note * (1 + .22 * np.exp(-t * 55) - .10 * np.maximum(0, t - .16) / .14)
    p = 2 * np.pi * np.cumsum(f) / RATE
    o = np.zeros_like(t)
    for h in range(1, 14):
        hz = note * h
        loud = (np.exp(-((hz - 1150) / 520) ** 2) + .55 * np.exp(-((hz - 2700) / 700) ** 2) + .5 / h) / h ** .35
        o += loud * np.sin(h * p)
    o *= 1 + .35 * np.sin(2 * np.pi * 31 * t)
    o *= np.minimum(1, t / .006) * np.exp(-t * 5.5) * np.minimum(1, (seconds - t) / .06)
    o = o / np.abs(o).max() * .5
    with wave.open(f'Content/Sounds/bok{k}.wav', 'wb') as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes((o * 32767).astype('<i2').tobytes())
