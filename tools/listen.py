"""tools/listen.py WAV LOG [SECONDS]: what was asked of the music (HB_LISTEN=n) beside how loud it really was.

One row for each place and moment: frames from to, mode, floor, how he is there, the track asked for, the chip's own, and the
loudness of the sound in that time (the middle and the quietest stretch of a third of a second, 0 to 32767). Below 20: SILENT.
"""
import re, sys, wave, array

wav, log = sys.argv[1], sys.argv[2]
w = wave.open(wav)
rate, n = w.getframerate(), w.getnframes()
s = array.array("h"); s.frombytes(w.readframes(n))
each = rate // 60
frames = n // each
loud = []
for f in range(frames):
    block = s[f * each * 2:(f + 1) * each * 2:5]
    loud.append((sum(x * x for x in block) / max(1, len(block))) ** .5)
text = open(log, encoding="utf-8", errors="replace").read()
rows = [(int(m[1]), m[2], m[3], m[4], m[5], m[6]) for m in re.finditer(r"LISTEN (\d+) (\S+) (\S+) (\S+) (\d+) chip (\d+)", text)]
last = max((r[0] for r in rows), default=0)
start = int(sys.argv[3]) if len(sys.argv) > 3 else last - frames   # (the sound begins later than the count)
runs = []
for k, r in enumerate(rows):
    end = rows[k + 1][0] if k + 1 < len(rows) else last
    if runs and runs[-1][1:] == list(r[1:5]):
        runs[-1][0][1] = end
    else:
        runs.append([[r[0], end], *r[1:5]])
for (a, b), mode, floor, how, asked in runs:
    part = loud[max(0, a - start):max(0, b - start)]
    if len(part) < 20:
        continue
    thirds = sorted(sum(part[i:i + 20]) / 20 for i in range(0, len(part) - 19, 10))
    middle = thirds[len(thirds) // 2]
    quiet = sum(1 for t in thirds if t < 20) / len(thirds)
    print(f"{a - start:6}-{b - start:<6} {mode:10} floor {floor:4} {how:6} asked {asked:>3}  loud {middle:7.0f}  quietest {thirds[0]:6.0f}  silent {quiet:4.0%}{'   SILENT' if quiet > .9 else ''}")
