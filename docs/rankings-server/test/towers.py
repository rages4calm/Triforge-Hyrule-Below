"""python towers.py : the short codes for built towers on a server of this PC (php -S), used and attacked. Nothing leaves this PC."""
import concurrent.futures as cf, json, os, pathlib, secrets, shutil, sqlite3, subprocess, sys, tempfile, time, urllib.error, urllib.request
here = pathlib.Path(__file__).resolve().parent.parent
T = pathlib.Path(tempfile.mkdtemp()); home = T / "home"; home.mkdir(); site = T / "site"; site.mkdir()
for f in ("lib.php", "towers.php"): shutil.copy(here / f, home)
shutil.copy(here / "public-towers.php", site / "towers-api.php")
PORT = 8793
srv = subprocess.Popen(["php", "-S", f"127.0.0.1:{PORT}", "-t", str(site)], env=dict(os.environ, RANKINGS_HOME=str(home)), stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, creationflags=0x08000000)
time.sleep(1); bad = 0
def ok(what, yes, more=""):
    global bad; bad += not yes; print(("ok   " if yes else "FAIL ") + what, more if not yes else "")
def raw(data, method="POST", kind="application/json"):
    r = urllib.request.Request(f"http://127.0.0.1:{PORT}/towers-api.php", data=data, method=method, headers={"Content-Type": kind})
    try:
        with urllib.request.urlopen(r, timeout=10) as a: return a.status, json.loads(a.read())
    except urllib.error.HTTPError as e: return e.code, json.loads(e.read())
def post(**m): return raw(json.dumps(m).encode())
def db(sql, *a):
    c = sqlite3.connect(home / "towers.sqlite", timeout=5); r = c.execute(sql, a).fetchall(); c.commit(); c.close(); return r
def calm(): db("DELETE FROM limits")
def code(n=900): return "HB1." + secrets.token_urlsafe(n)[:n]
def share(key, text, **m): return post(**{**dict(do="share", key=key, code=text, name="Crooked House", author="CRONO", floors=5, version="2.0.0"), **m})
try:
    ok("GET, a form, rubbish, a long one are refused", raw(None, "GET")[0] == 405 and raw(b"a=1", kind="application/x-www-form-urlencoded")[0] == 415 and raw(b"\xff{")[0] == 400 and raw(b'{"a":"' + b"x" * 13000 + b'"}')[0] == 413)
    k, c = secrets.token_hex(32), code(8990); s, a = share(k, c); i = a.get("id", "")
    ok("a tower gets seven letters", s == 200 and len(i) == 7 and not set(i) & set("AEIOUY0123456789"), a)
    ok("the same tower, the same letters", share(k, c)[1]["id"] == i)
    s, a = post(do="fetch", id=i[:3].lower() + "-" + i[3:] + " "); ok("it comes back as it was, typed loosely", s == 200 and a["code"] == c and (a["name"], a["author"], a["floors"], a["climbs"]) == ("Crooked House", "CRONO", 5, 0), a)
    ok("an unknown one", post(do="fetch", id="B" * 7)[1]["why"] == "unknown")
    for w in ("", "' OR 1=1;--", "AAAAAAA", "BBBBBB", 7, None, ["B"], "B" * 5000): ok(f"no such letters: {str(w)[:12]!r}", post(do="fetch", id=w)[0] == 422)
    f = secrets.token_hex(32); tell = lambda key=f, **m: post(**{**dict(do="told", key=key, id=i, floor=5, falls=3, stars=4, won=True), **m})
    ok("a friend's review", tell()[1] == {"ok": True, "climbs": 1, "won": 1, "falls": 3, "stars": 40})
    ok("his second one takes the first one's place", tell(stars=5, falls=1)[1] == {"ok": True, "climbs": 1, "won": 1, "falls": 1, "stars": 50})
    ok("the builder's own does not count", tell(key=k, stars=5)[1]["climbs"] == 1)
    ok("another one", tell(key=secrets.token_hex(32), stars=2, won=True, floor=2)[1] == {"ok": True, "climbs": 2, "won": 1, "falls": 4, "stars": 35})
    for w in (dict(stars=6), dict(stars=0), dict(stars="5"), dict(floor=6), dict(floor=-1), dict(falls=10**9), dict(key="x"), dict(id="x")): ok(f"refused: {w}", tell(**w)[0] == 422)
    s, a = post(do="mine", key=k); ok("what is his", s == 200 and [(t["id"], t["fetched"], t["climbs"]) for t in a["towers"]] == [(i, 1, 2)] and post(do="mine", key=f)[1]["towers"] == [], a)
    for w in (dict(code="<script>"), dict(code="x" * 19), dict(code=c + "'"), dict(code=["a"]), dict(code=c + "\n"), dict(floors=21), dict(floors=0), dict(version="2"), dict(key="0" * 63)): ok(f"refused: {str(w)[:40]}", share(*(k, code()), **{x: y for x, y in w.items() if x not in ("code", "key")})[0] == 422 if not {"code", "key"} & set(w) else share(w.get("key", k), w.get("code", code()))[0] == 422)
    for n, want in (("<b>x</b>", "A TOWER"), ("FUCK this", "A TOWER"), ("x" * 25, "A TOWER"), ("Mom's place, 2nd try!", "Mom's place, 2nd try!"), ("クロノの塔", "クロノの塔"), (7, "A TOWER"), ("...", "A TOWER")):
        x = share(k, code(), name=n, author=n); ok(f"name {str(n)[:14]!r}", post(do="fetch", id=x[1]["id"])[1]["name"] == want)
    calm(); g = secrets.token_hex(32); r = [share(g, code(30))[0] for _ in range(22)]; ok("20 new towers an hour", r.count(200) == 20 and r[-1] == 429, r)
    for _ in range(2): calm(); r = [share(g, code(30)) for _ in range(20)]
    ok("40 towers each", db("SELECT COUNT(*) FROM towers")[0][0] == 40 + 1 + 7 and r[-1][1].get("why") == "many", r[-1])
    calm(); r = [post(do="fetch", id="B" * 7)[0] for _ in range(125)]; ok("nobody tries them all", r.count(429) == 5, r.count(429))
    calm()
    with cf.ThreadPoolExecutor(10) as ex: r = list(ex.map(lambda _: post(do="fetch", id=i)[0], range(200)))
    ok("many at once: never an error", set(r) == {200, 429} and r.count(200) == 120, {x: r.count(x) for x in set(r)})
    calm(); adm = lambda *a: subprocess.run(["php", str(home / "towers.php"), *a], capture_output=True, text=True, encoding="utf-8").stdout
    ok("the list for Crono", i in adm("list", "100")); adm("hide", i); ok("hidden", post(do="fetch", id=i)[1]["why"] == "unknown"); adm("show", i); ok("shown again", post(do="fetch", id=i)[0] == 200)
    x = share(g, code(30))[1]; gid = db("SELECT id FROM towers WHERE builder = (SELECT builder FROM towers GROUP BY builder ORDER BY COUNT(*) DESC LIMIT 1)")[0][0]; adm("ban", gid)
    ok("a banned builder is gone with all of his", post(do="fetch", id=gid)[1]["why"] == "unknown" and share(g, code(30))[1]["why"] == "banned")
    adm("close"); ok("the off switch", post(do="fetch", id=i)[0] == 503); adm("open")
    ok("forget", post(do="forget", key=k)[1] == {"ok": True} and post(do="fetch", id=i)[1]["why"] == "unknown" and not db("SELECT 1 FROM climbs WHERE tower = ?", i))
    everything = json.dumps([db("SELECT * FROM " + t) for t in ("towers", "climbs", "limits", "banned")]); ok("no address and no key in the database", "127.0.0.1" not in everything and k not in everything and f not in everything)
finally:
    srv.kill(); srv.wait(); time.sleep(.3); shutil.rmtree(T, ignore_errors=True)
print("FAILED:", bad); sys.exit(bool(bad))
