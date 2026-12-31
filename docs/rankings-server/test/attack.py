"""python attack.py : the rankings on a server of this PC (php -S), attacked and used. Nothing leaves this PC."""
import json, os, secrets, shutil, sqlite3, subprocess, sys, tempfile, time, urllib.request, urllib.error, datetime, concurrent.futures as cf, pathlib, html
here = pathlib.Path(__file__).resolve().parent.parent
T = pathlib.Path(tempfile.mkdtemp()); home = T / "home"; home.mkdir()
for f in ("lib.php", "view.php", "admin.php"): shutil.copy(here / f, home)
PORT = 8791
env = dict(os.environ, RANKINGS_HOME=str(home), PHP_CLI_SERVER_WORKERS="1")
srv = subprocess.Popen(["php", "-S", f"127.0.0.1:{PORT}", "-t", str(here.parent / "site")], env=env, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, creationflags=0x08000000)
time.sleep(1)
B = f"http://127.0.0.1:{PORT}/hyrule-below/"
bad = 0
def ok(what, yes, more=""):
    global bad; bad += not yes; print(("ok   " if yes else "FAIL ") + what, more if not yes else "")
def raw(data, method="POST", kind="application/json"):
    r = urllib.request.Request(B + "rankings-api.php", data=data, method=method, headers={"Content-Type": kind})
    try:
        with urllib.request.urlopen(r, timeout=10) as a: return a.status, json.loads(a.read())
    except urllib.error.HTTPError as e:
        t = e.read(); return e.code, json.loads(t) if t.startswith(b"{") else t
def post(**m): return raw(json.dumps(m).encode())
def page(q=""): return urllib.request.urlopen(B + "rankings.php" + q, timeout=10).read().decode()
def db(sql, *a):
    c = sqlite3.connect(home / "rankings.sqlite", timeout=5); r = c.execute(sql, a).fetchall(); c.commit(); c.close(); return r
def fresh():
    for f in (home / "cache").glob("*"): f.unlink()
def calm(): db("DELETE FROM limits")
today = int(datetime.datetime.now(datetime.timezone.utc).strftime("%Y%m%d"))
def start(key, mode="day", name="CRONO", **m):
    return post(**{**dict(do="start", key=key, mode=mode, name=name, day=today if mode == "day" else 0, version="1.4.0", floor=0, frames=0), **m})
def result(key, t, **m):
    return post(**{**dict(do="result", key=key, ticket=t, name="CRONO", floor=0, frames=0, at=m.get("frames", 0), won=False, falls=0, losses=0, level=1, foes=0, gifts=[], splits=[0]*10, version="1.4.0"), **m})
def age(hours): db("UPDATE runs SET made = made - ?", int(hours * 3600))
try:
    ok("GET is refused", raw(None, "GET")[0] == 405)
    ok("a form's type is refused", raw(b"a=1", kind="application/x-www-form-urlencoded")[0] == 415)
    ok("text/plain is refused", raw(b"{}", kind="text/plain")[0] == 415)
    ok("a long one is refused", raw(b'{"a":"' + b"x" * 5000 + b'"}')[0] == 413)
    ok("rubbish is refused", raw(b"\xff\x00{")[0] == 400)
    ok("deep nesting is refused", raw(b"[" * 2000 + b"]" * 2000)[0] == 400)
    k = secrets.token_hex(32); s, a = start(k); t = a.get("ticket", "")
    ok("a run begins", s == 200 and len(t) == 64, a)
    ok("floor 50 at once is refused", result(k, t, floor=50, frames=6000)[1]["why"] == "clock", )
    ok("floor 50 in no time is refused", result(k, t, floor=50, frames=100)[1]["why"] == "too fast")
    age(5)
    s, a = result(k, t, floor=43, frames=200000, falls=2, losses=1, level=12, foes=80, gifts=["beam", "beam", "wide", "<script>", "nope"])
    ok("a good result counts", a == {"ok": True, "rank": 1, "of": 1}, a)
    ok("an older save changes nothing", result(k, t, floor=42, frames=210000)[0] == 200 and db("SELECT floor, frames, falls FROM runs WHERE level = 12") == [(43, 200000, 2)])
    ok("not less time", result(k, t, floor=43, frames=1000)[0] == 422 and result(k, t, floor=43, frames=190000)[0] == 200 and db("SELECT frames FROM runs WHERE level = 12") == [(200000,)])
    ok("no time from the future", result(k, t, floor=43, frames=210000, at=210001)[0] == 422)
    ok("not won below the top", result(k, t, floor=60, won=True, frames=300000, falls=2, losses=1)[0] == 422)
    for what, m in {"floor 101": dict(floor=101), "floor as text": dict(floor="50"), "floor 50.5": dict(floor=50.5), "negative falls": dict(falls=-1), "huge": dict(frames=10**30), "gifts as text": dict(gifts="x"), "level true": dict(level=True), "gifts as object": dict(gifts={"a": "beam"})}.items():
        s, a = result(k, t, **{**dict(floor=43, frames=210000, falls=2, losses=1), **m}); ok("refused: " + what, s == 422, (s, a))
    k2 = secrets.token_hex(32)
    ok("another player's ticket is refused", result(k2, t, floor=44, frames=220000)[1]["why"] == "ticket")
    sql = "' OR 1=1; DROP TABLE runs; --"
    for f in ("key", "ticket"): ok("injection in " + f, result(*( (sql, t) if f == "key" else (k, sql)))[0] == 422)
    for m in (dict(mode=sql), dict(version=sql), dict(day=sql), dict(mode="day", day=today + 1 if today % 100 < 28 else 20990101), dict(floor=99), dict(day=20260105)): ok(f"start refused {m}", start(k2, **m)[0] == 422)
    # names
    for n in ["<script>alert(1)</script>", '"><img src=x onerror=alert(1)>', "'); DROP TABLE players;--", "a\u202eb", "Z\u0351\u0352\u0353", "<b>x", "FUCK", "Sh1t", "\x00\x01", "", "   ", "A" * 500, ["x"], None, "&lt;b"]:
        calm(); kk = secrets.token_hex(32); s, a = start(kk, name=n); got = db("SELECT name FROM players ORDER BY id DESC LIMIT 1")[0][0]
        ok(f"name {str(n)[:24]!r} becomes LINK", s == 200 and got == "LINK", (s, a, got))
    calm(); s, a = start(secrets.token_hex(32), name="クロノ"); ok("a Japanese name stays", db("SELECT name FROM players ORDER BY id DESC LIMIT 1")[0][0] == "クロノ")
    # even if something bad got into the database, the page shows it as text
    kk = secrets.token_hex(32); calm(); tt = start(kk)[1]["ticket"]; age(5); result(kk, tt, floor=20, frames=90000)
    evil = '<script>alert(1)</script>"\'><img src=x onerror=alert(1)>'
    db("UPDATE players SET name = ? WHERE id = (SELECT player FROM runs WHERE floor = 20)", evil)
    db("UPDATE runs SET version = ?, gifts = ? WHERE floor = 20", evil, evil)
    tag = db("SELECT p.tag FROM players p JOIN runs r ON r.player = p.id WHERE floor = 20")[0][0]
    fresh(); p = page(); q = page(f"?player={tag}")
    ok("evil text is only text", "<script>alert" not in p + q and "<img src=x" not in p + q and "&lt;script&gt;alert" in p and "&lt;script&gt;alert" in q)
    for bad_q in ("?day=<script>", "?player=<script>alert(1)</script>", "?day[]=1", "?player[]=x", "?day=20990101", "?player=" + "0" * 8, "?player=../../etc"):
        p = page(urllib.request.quote(bad_q, safe="?=[]")); ok("page takes " + bad_q, "Tower of the day" in p and "<script>alert" not in p and "Warning" not in p and "Fatal" not in p)
    ok("the cache made no strange files", {f.name for f in (home / "cache").iterdir()} <= {f"{today}.html"}, list((home / "cache").iterdir()))
    # the board's order, and a boss rush
    db("UPDATE players SET name = 'MARLE' WHERE tag = ?", tag); calm()
    for n, fl, fr in (("LUCCA", 43, 190000), ("FROG", 100, 400000), ("ROBO", 7, 9000)):
        kk = secrets.token_hex(32); tt = start(kk, name=n)[1]["ticket"]; age(5); s, a = result(kk, tt, name=n, floor=fl, frames=fr, won=fl == 100, level=9, foes=50, gifts=["spin", "guard"]); ok(n + " is taken", s == 200, a)
        if n == "FROG": ok("a finished run is closed", result(kk, tt, name=n, floor=100, frames=36001, won=True)[1].get("rank") == 1 and db("SELECT frames FROM runs WHERE won = 1")[0][0] == 400000)
    fresh(); p = page(); order = [p.index(f"<bdi>{n}<") for n in ("FROG", "LUCCA", "CRONO", "MARLE", "ROBO")]; ok("the order is right", order == sorted(order), order)
    calm(); kr = secrets.token_hex(32); tr = start(kr, "rush", name="AYLA")[1]["ticket"]; age(3)
    sp = [3000 + 700 * k for k in range(10)]
    R = lambda n, **m: result(kr, tr, **{**dict(name="AYLA", floor=min(100, 10 * n + 10), frames=200000, splits=sp[:n] + [0] * (10 - n), won=n == 10, level=25), **m})
    ok("rush 3 of 10", R(3)[1] == {"ok": True, "rank": 0, "of": 0})
    ok("a split does not change", R(4, splits=[2000] + sp[1:4] + [0] * 6)[0] == 200 and db("SELECT splits FROM runs WHERE mode = 'rush' AND floor > 0")[0][0].startswith("3000,"))
    ok("no gap in the splits", R(4, splits=sp[:3] + [0, 5000] + [0] * 5)[0] == 422)
    ok("no boss in a second", R(4, splits=sp[:3] + [30] + [0] * 6)[0] == 422)
    ok("not won with nine", R(9, won=True)[0] == 422)
    ok("rush done", R(10)[1] == {"ok": True, "rank": 1, "of": 1})
    # limits
    calm(); codes = [start(secrets.token_hex(32))[0] for _ in range(14)]; ok("ten new players an hour from one address", codes.count(200) == 10 and codes[-1] == 429, codes)
    calm(); codes = [start(k)[0] for _ in range(45)]; ok("40 starts an hour", codes.count(200) == 40, codes)
    calm(); t0 = time.time()
    with cf.ThreadPoolExecutor(12) as ex: codes = list(ex.map(lambda _: result(k, t, floor=43, frames=200000, falls=2, losses=1)[0], range(640)))
    ok("600 messages an hour, then no more, never an error", codes.count(200) == 600 and set(codes) == {200, 429}, {c: codes.count(c) for c in set(codes)}); print(f"     640 messages at once: {(time.time()-t0)/640*1000:.1f} ms each")
    # a banned one, the switch, the way out
    calm(); adm = lambda *a: subprocess.run(["php", str(home / "admin.php"), *a], capture_output=True, text=True, encoding="utf-8").stdout
    ok("the list for Crono", "FROG" in adm("list", "500"))
    ftag = db("SELECT p.tag FROM players p WHERE name = 'FROG'")[0][0]; adm("ban", ftag); ok("a banned player is gone", "FROG" not in page()); adm("unban", ftag)
    adm("close"); ok("the off switch", start(k)[0] == 503); adm("open")
    ktag = db("SELECT p.tag FROM players p JOIN runs r ON r.player = p.id WHERE r.level = 12 OR r.frames = 200000 AND r.floor = 43")[0][0]; ok("he is on the page", ktag in page())
    ok("forget", post(do="forget", key=k)[1] == {"ok": True} and not db("SELECT 1 FROM players WHERE tag = ?", ktag) and ktag not in page())
    ips = json.dumps(db("SELECT * FROM limits")) + json.dumps(db("SELECT * FROM players")); ok("no address in the database", "127.0.0.1" not in ips)
    db("UPDATE runs SET day = 20261228 WHERE floor = 7"); fresh(); ok("an older day", "28 December 2026" in page("?day=20261228") and "ROBO" in page("?day=20261228"))
    n = 100; t0 = time.time(); [page() for _ in range(n)]; print(f"     the page: {(time.time()-t0)/n*1000:.1f} ms")
    if "--stay" in sys.argv: fresh(); print("open", B + "rankings.php", tag); srv.wait()
finally:
    srv.kill(); srv.wait(); time.sleep(.3); shutil.rmtree(T, ignore_errors=True)
print("FAILED:", bad); sys.exit(bool(bad))
