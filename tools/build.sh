#!/bin/bash
# tools/build.sh [lab]: builds the mod; with "lab" the build for the tests (switches, robot). The game's libraries are taken
# from GAME (a folder with Triforge.exe), else from this folder's .triforge/Game, else from the main folder's when this is a
# second worktree. Extra: ARGS="-p:..."
cd "$(dirname "$0")/.." || exit 1
D="$(pwd)"; UP="$D"; while [ "$UP" != "/" ] && [ ! -f "$UP/slot.sh" ]; do UP="$(dirname "$UP")"; done
[ -f "$UP/slot.sh" ] && WAIT="bash $UP/slot.sh"   # (one build at a time on Crono's PC)
MAIN="$(git worktree list --porcelain 2>/dev/null | sed -n '1s/^worktree //p')"
[ -z "$GAME" ] && [ ! -d .triforge/Game ] && [ -d "$MAIN/.triforge/Game" ] && GAME="$MAIN/.triforge/Game"
# (without the game's folder the build would open a window that asks for it: never)
[ -f "${GAME:-.triforge/Game}/Assets/zelda3_assets.dat" ] || { echo "no game with its data: set GAME to the folder with Triforge.exe"; exit 1; }
OPT=""; [ -n "$GAME" ] && OPT="-p:TriforgeDir=$(cygpath -w "$GAME")\\"; [ "$1" = lab ] && OPT="$OPT -p:Lab=true"
$WAIT timeout "${T:-150}" dotnet build HyruleBelow.csproj -c Release -nologo -v:q -clp:NoSummary $OPT $ARGS 2>&1 | grep -E "error|warn|Fehler" | sort -u | sed "s#$(cygpath -w "$D" | sed 's/\\/\\\\/g')##" | cut -c1-260 | head -"${N:-60}"
[ "$1" = lab ] && ls -la .triforge/LabMods/HyruleBelow/HyruleBelow.dll || ls -la .triforge/Mods/HyruleBelow/HyruleBelow.dll; date
