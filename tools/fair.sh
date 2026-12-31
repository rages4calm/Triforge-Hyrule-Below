#!/bin/bash
# tools/fair.sh: a Tower of the day beside another mod, with the rankings on, against a server of this PC. Build first: tools/build.sh lab.
# GAME, HOME_LAB as in build.sh and lab.sh. For each run: what the server has, what the mod says.
cd "$(dirname "$0")/.." || exit 1
D="$(pwd)"; W="$D/runs/fair"; rm -rf "$W"; mkdir -p "$W/home"; cp docs/rankings-server/{lib,view,admin}.php "$W/home/"
UP="$D"; while [ "$UP" != "/" ] && [ ! -f "$UP/slot.sh" ]; do UP="$(dirname "$UP")"; done; [ -f "$UP/slot.sh" ] && SLOT="bash $UP/slot.sh"
for id in StrongLink MusicPacks; do $SLOT dotnet build tools/othermod/OtherMod.csproj -c Release -nologo -v:q -clp:NoSummary -p:Id=$id "-p:Out=$(cygpath -w "$W/mods")" "-p:TriforgeDir=$(cygpath -w "$GAME")\\" 2>&1 | grep -E "error" | head -5; done
RANKINGS_HOME="$(cygpath -w "$W/home")" php -S 127.0.0.1:8794 -t docs/rankings-server >/dev/null 2>&1 & P=$!; trap 'kill $P' EXIT
one() { # name, mod, more switches
  local n=$1 m=$2; shift 2; echo "== $n"
  MODS="${m:+$W/mods/$m}" LOG=400 TAIL=2 $SLOT bash tools/lab.sh fair_$n 900 --HB_MODE=5 --HB_NAME=$n --HB_DAY=$(date -u +%Y%m%d) --HB_JUMP=200:3 --HB_RANKSON=1 --HB_RANKPAUSE=500 --HB_RANKFAIR=700 --HB_RANKS=http://127.0.0.1:8794/public-api.php "$@" | grep -E "RANKS|FAIR|rror|busy"
}
one STRONG StrongLink; one STRONGSHOW StrongLink --HB_RANKMODS=1; one SOUND MusicPacks; one ALONE ""
echo "== the server"; php "$W/home/admin.php" list; php "$W/home/admin.php" mods
