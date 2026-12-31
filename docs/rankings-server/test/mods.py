"""python mods.py : "Show my mods" on a server of this PC (php -S): the two boards, an older database, Crono's list. Nothing leaves this PC."""
import datetime, json, os, pathlib, secrets, shutil, sqlite3, subprocess, sys, tempfile, time, urllib.error, urllib.request
here = pathlib.Path(__file__).resolve().parent.parent; T = pathlib.Path(tempfile.mkdtemp()); home = T / "home"; site = T / "site"; home.mkdir(); site.mkdir()
for f in ("lib.php", "view.php", "admin.php"): shutil.copy(here / f, home)
shutil.copy(here / "public-api.php", site / "api.php"); shutil.copy(here / "public-page.php", site / "page.php")
(site / "rankings.html").write_text("<h2>x</h2><p>The board of the day is not here right now. Try again in a minute.</p><hr><p>The boss rush board is not here right now. Try again in a minute.</p>")
# a database as 1.4.0's server made it, with a run in it
c = sqlite3.connect(home / "rankings.sqlite"); today = int(datetime.datetime.now(datetime.timezone.utc).strftime("%Y%m%d")); now = int(time.time())
c.execute("CREATE TABLE players(id INTEGER PRIMARY KEY, keyhash TEXT NOT NULL UNIQUE, tag TEXT NOT NULL UNIQUE, name TEXT NOT NULL, made INTEGER NOT NULL, banned INTEGER NOT NULL DEFAULT 0)")
c.execute("CREATE TABLE runs(id INTEGER PRIMARY KEY, ticket TEXT NOT NULL UNIQUE, player INTEGER NOT NULL, mode TEXT NOT NULL, day INTEGER NOT NULL, made INTEGER NOT NULL, seen INTEGER NOT NULL, frames0 INTEGER NOT NULL, floor INTEGER NOT NULL DEFAULT 0, frames INTEGER NOT NULL DEFAULT 0, won INTEGER NOT NULL DEFAULT 0, falls INTEGER NOT NULL DEFAULT 0, losses INTEGER NOT NULL DEFAULT 0, level INTEGER NOT NULL DEFAULT 1, foes INTEGER NOT NULL DEFAULT 0, gifts TEXT NOT NULL DEFAULT '', splits TEXT NOT NULL DEFAULT '', marks TEXT NOT NULL DEFAULT '{}', version TEXT NOT NULL, hidden INTEGER NOT NULL DEFAULT 0)")
c.execute("INSERT INTO players VALUES(1, 'x', 'aaaaaaaa', 'OLDONE', ?, 0)", (now,)); c.execute("INSERT INTO runs(ticket, player, mode, day, made, seen, frames0, floor, frames, version) VALUES('y', 1, 'day', ?, ?, ?, 0, 30, 90000, '1.4.0')", (today, now, now)); c.commit(); c.close()
PORT = 8793; B = f"http://127.0.0.1:{PORT}/"; bad = 0
srv = subprocess.Popen(["php", "-S", f"127.0.0.1:{PORT}", "-t", str(site)], env=dict(os.environ, RANKINGS_HOME=str(home)), stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, creationflags=0x08000000); time.sleep(1)
def ok(what, yes, more=""):
    global bad; bad += not yes; print(("ok   " if yes else "FAIL ") + what, more if not yes else "")
def post(**m):
    try:
        with urllib.request.urlopen(urllib.request.Request(B + "api.php", data=json.dumps(m).encode(), headers={"Content-Type": "application/json"}), timeout=10) as a: return a.status, json.loads(a.read())
    except urllib.error.HTTPError as e: return e.code, json.loads(e.read())
def db(sql, *a):
    c = sqlite3.connect(home / "rankings.sqlite", timeout=5); r = c.execute(sql, a).fetchall(); c.commit(); c.close(); return r
def page():
    for f in (home / "cache").glob("*"): f.unlink()
    return urllib.request.urlopen(B + "page.php", timeout=10).read().decode()
adm = lambda *a: subprocess.run(["php", str(home / "admin.php"), *a], capture_output=True, text=True, encoding="utf-8").stdout
def climb(name, floor, mode="day", **m):
    k = secrets.token_hex(32); t = post(do="start", key=k, mode=mode, name=name, day=today if mode == "day" else 0, version="1.4.0", floor=0, frames=0)[1]["ticket"]; db("UPDATE runs SET made = made - 18000 WHERE floor = 0")
    return lambda floor=floor, **n: post(**{**dict(do="result", key=k, ticket=t, name=name, floor=floor, frames=200000, at=200000, won=False, falls=0, losses=0, level=5, foes=9, gifts=[], splits=[0] * 10, version="1.4.0"), **m, **n})
try:
    ok("without a word of mods, as 1.4.0", climb("PLAIN", 40)() == (200, {"ok": True, "rank": 1, "of": 2}))
    ok("harmless mods: the ordinary board", climb("FAIRONE", 50, mods=["LivingWorld 2.2.2", "Cheats 1.2.0"])()[1] == {"ok": True, "rank": 1, "of": 3})
    strong = climb("STRONG", 90, mods=["LimitBreak 1.0.0", "LivingWorld 2.2.2"]); ok("a strong one: a board of its own", strong()[1] == {"ok": True, "rank": 1, "of": 1})
    ok("taken out later it still counts", strong(95, mods=[])[1] == {"ok": True, "rank": 1, "of": 1} and db("SELECT mods FROM runs WHERE floor = 95")[0][0].startswith("LimitBreak"))
    rush = dict(mode="rush", splits=[3000] * 10, frames=200000, won=True)
    ok("boss rush with it", climb("RUSHER", 100, **rush, mods=["LimitBreak 1.0.0"])()[1] == {"ok": True, "rank": 1, "of": 1})
    for what, m in {"no list": "LimitBreak 1.0.0", "a script": ["<script> 1.0.0"], "a comma": ["A,B 1.0.0"], "a number": [5], "25": [f"M{k} 1.0.0" for k in range(25)], "no version": ["LimitBreak"]}.items(): ok("refused: " + what, strong(96, mods=m) == (422, {"ok": False, "why": "mods"}))
    p = page(); top, rest = p.split("With other mods", 1); ok("the page", all(n in top for n in ("FAIRONE", "PLAIN", "OLDONE")) and "STRONG" not in top and "STRONG" in rest and "LimitBreak 1.0.0" in rest and "RUSHER" in rest and "Nobody has beaten all ten" in rest)
    a = adm("mods"); ok("Crono's list, the new one first", a.startswith("NEW   LimitBreak 1.0.0") and "players   2" in a and "fair  LivingWorld" in a, a); print(a)
    adm("fair", "limitbreak"); p = page(); ok("fair: they move over", "With other mods" not in p and "STRONG" in p); adm("unfair", "LimitBreak"); ok("and back", "With other mods" in page())
    adm("oldest", "1.4.1"); go = lambda v: post(do="start", key=secrets.token_hex(32), mode="rush", name="X", day=0, version=v, floor=0, frames=0)
    ok("oldest: 1.4.0 is told to update", go("1.4.0") == (422, {"ok": False, "why": "please update to 1.4.1"})); ok("1.4.1 and 1.10.0 are not", go("1.4.1")[0] == 200 and go("1.10.0")[0] == 200); ok("one that has begun goes on", strong(97)[0] == 200)
    adm("oldest", "0"); ok("taken back", go("1.4.0")[0] == 200)
finally:
    srv.kill(); srv.wait(); time.sleep(.3); shutil.rmtree(T, ignore_errors=True)
print("FAILED:", bad); sys.exit(bool(bad))
