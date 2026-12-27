# The lift's bell (Content/Sounds/ding.wav), made by this formula: five sine waves of a small bell that fade away. No recording, nothing of the game.
import sys, wave
import numpy as np

RATE, SECONDS, NOTE = 32000, 1.5, 1244.5
t = np.arange(int(SECONDS * RATE)) / RATE
o = sum(loud * np.sin(2 * np.pi * NOTE * high * t) * np.exp(-t * fades)
        for high, loud, fades in ((1, 1, 3.4), (2.0, .42, 5.2), (3.01, .20, 8.5), (4.17, .10, 13), (5.43, .05, 19)))
o *= np.minimum(1, t / .0012) * np.minimum(1, (SECONDS - t) / .2)
o = o / np.abs(o).max() * .42
with wave.open(sys.argv[1] if len(sys.argv) > 1 else 'Content/Sounds/ding.wav', 'wb') as w:
    w.setnchannels(1)
    w.setsampwidth(2)
    w.setframerate(RATE)
    w.writeframes((o * 32767).astype('<i2').tobytes())
