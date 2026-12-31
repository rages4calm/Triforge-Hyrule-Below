# The dull clink of a blow that did nothing (Content/Sounds/thunk.wav), made by this formula: a low thump, three tones of a thick plate that
# die at once, and the tick of the blade on it. No recording, nothing of the game.
import wave
import numpy as np

RATE, SECONDS = 32000, .20
t = np.arange(int(SECONDS * RATE)) / RATE
o = sum(loud * np.sin(2 * np.pi * (note * t - .004 * note * .10 * (1 - np.exp(-t * 90)))) * np.exp(-t * fades)
        for note, loud, fades in ((174, 1, 26), (412, .62, 34), (733, .34, 46), (1496, .16, 85)))
tick = np.random.default_rng(7).normal(size=len(t))
o += .30 * np.convolve(tick, np.ones(9) / 9, 'same') * np.exp(-t * 320)
o *= np.minimum(1, t / .0010) * np.minimum(1, (SECONDS - t) / .04)
o = o / np.abs(o).max() * .5
with wave.open('Content/Sounds/thunk.wav', 'wb') as w:
    w.setnchannels(1)
    w.setsampwidth(2)
    w.setframerate(RATE)
    w.writeframes((o * 32767).astype('<i2').tobytes())
