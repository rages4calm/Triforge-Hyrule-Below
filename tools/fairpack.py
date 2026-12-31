"""python tools/fairpack.py OUT ID=VERSION=FOLDER[=as:ID] ... : packages (.tfmod) of mod folders, and OUT/index.json, a list like the mod browser's
that has all of them but those with "=secret" behind. For tools/fair.sh; nothing of it is ever published."""
import hashlib, io, json, os, sys, zipfile
out, mods = sys.argv[1], {}
for one in sys.argv[2:]:
    name, version, folder, *more = one.split('=')
    files, data = {}, io.BytesIO()
    with zipfile.ZipFile(data, 'w', zipfile.ZIP_DEFLATED) as z:
        for f in sorted(os.listdir(folder)):
            path = os.path.join(folder, f)
            if os.path.isfile(path):
                b = open(path, 'rb').read(); files[f] = hashlib.sha256(b).hexdigest(); z.writestr(f, b)
        z.writestr('mod.json', json.dumps({'format': 1, 'id': name, 'name': name, 'version': version, 'files': files}))
    b = data.getvalue(); open(os.path.join(out, f'{name}-{version}.tfmod'), 'wb').write(b)
    if 'secret' not in more:
        mods.setdefault(name, []).append({'version': version, 'sha256': hashlib.sha256(b).hexdigest()})
json.dump({'format': 1, 'mods': [{'id': k, 'name': k, 'versions': v} for k, v in mods.items()]}, open(os.path.join(out, 'index.json'), 'w'))
