#!/bin/bash
# tools/fair.sh: a Tower of the day beside other mods, with the rankings on, against a server of this PC that has a mod list of
# its own. Build first: tools/build.sh lab. GAME, HOME_LAB as in build.sh and lab.sh. For each run: which board (1 the ordinary
# one, 2 with mods, 3 none), whether it is sent, and in the end what the server has. EXTRA=FOLDER: one more mod (it is
# blocked). ONLY=NAME: just one of the runs.
cd "$(dirname "$0")/.." || exit 1
D="$(pwd)"; W="$D/runs/fair"; rm -rf "$W"; mkdir -p "$W/home" "$W/mods" "$W/packs" "$W/renamed/MusicPacks"; cp docs/rankings-server/{lib,view,admin}.php "$W/home/"
UP="$D"; while [ "$UP" != "/" ] && [ ! -f "$UP/slot.sh" ]; do UP="$(dirname "$UP")"; done; [ -f "$UP/slot.sh" ] && SLOT="bash $UP/slot.sh"
for id in StrongLink MusicPacks Cannon; do $SLOT dotnet build tools/othermod/OtherMod.csproj -c Release -nologo -v:q -clp:NoSummary -p:Id=$id "-p:Out=$(cygpath -w "$W/mods")" "-p:TriforgeDir=$(cygpath -w "$GAME")\\" 2>&1 | grep -E "error" | head -5; done
cp "$W/mods/Cannon/Cannon.dll" "$W/renamed/MusicPacks/MusicPacks.dll"; V=$(grep -oE 'new\([0-9]+, [0-9]+, [0-9]+\)' src/HyruleBelowMod.cs | head -1 | tr -d 'new() ' | tr , .)
python tools/fairpack.py "$W/packs" HyruleBelow=$V=.triforge/LabMods/HyruleBelow StrongLink=1.0.0="$W/mods/StrongLink" MusicPacks=1.0.0="$W/mods/MusicPacks" Cannon=1.0.0="$W/mods/Cannon"=secret ${EXTRA:+CharacterWeapons=3.4.2=$EXTRA}
# (a finished install, and another library put into it: without its mod.json Triforge would unpack the real one again)
python -c "import sys, zipfile; zipfile.ZipFile(sys.argv[1]).extract('mod.json', sys.argv[2])" "$W/packs/MusicPacks-1.0.0.tfmod" "$W/renamed/MusicPacks"
export RANKINGS_CATALOGUE="$(cygpath -w "$W/packs/index.json")" RANKINGS_HOME="$(cygpath -w "$W/home")"
php -S 127.0.0.1:8794 -t docs/rankings-server >/dev/null 2>&1 & P=$!; trap 'kill $P' EXIT
one() { # name, the board it must be on, whether it counts, the other mods' files and folders, more switches
  [ -n "$ONLY" ] && [ "$ONLY" != "$1" ] && return
  local n=$1 want="board $2, counts $3," m="$W/packs/HyruleBelow-$V.tfmod $4"; shift 4
  MODS="$m" LOG=400 TAIL=2 bash tools/lab.sh fair_$n 900 --HB_MODE=5 --HB_NAME=$n --HB_DAY=$(date -u +%Y%m%d) --HB_JUMP=200:3 --HB_RANKSON=1 --HB_RANKPAUSE=300 --HB_RANKFAIR=700 --HB_RANKS=http://127.0.0.1:8794/public-api.php "$@" > runs/fair/$n.txt 2>&1
  grep -q "FAIR: $want" runs/fair/$n.txt && echo "ok    $n: $want $(grep -oE 'menu: .*' runs/fair/$n.txt | cut -c1-150)" || { echo "WRONG $n, not $want"; grep -E "RANKS|FAIR|rror|busy" runs/fair/$n.txt | tail -8; }
}
# (three at a time)
one ALONE 1 True "" & one STRONG 2 False "$W/mods/StrongLink $W/packs/StrongLink-1.0.0.tfmod" & one SHOWN 2 True "$W/mods/StrongLink $W/packs/StrongLink-1.0.0.tfmod" --HB_RANKMODS=1 & wait $(jobs -p | grep -vx $P)
one SOUND 1 True "$W/mods/MusicPacks $W/packs/MusicPacks-1.0.0.tfmod" & one NOPACK 3 False "$W/mods/StrongLink" --HB_RANKMODS=1 & one RENAMED 3 False "$W/renamed/MusicPacks $W/packs/MusicPacks-1.0.0.tfmod" --HB_RANKMODS=1 & wait $(jobs -p | grep -vx $P)
one SECRET 3 False "$W/mods/Cannon $W/packs/Cannon-1.0.0.tfmod" --HB_RANKMODS=1 & [ -n "$EXTRA" ] && one BLOCKED 3 False "$EXTRA $W/packs/CharacterWeapons-3.4.2.tfmod" --HB_RANKMODS=1 & wait $(jobs -p | grep -vx $P)
echo "== the server"; php "$W/home/admin.php" list; php "$W/home/admin.php" mods
