#!/bin/bash
# tools/lab.sh NAME FRAMES [arguments]: one run of the mod's lab build, without a window or a sound, as fast as the PC can.
# Build first: tools/build.sh lab. The arguments are in README.md. Results: runs/NAME (shots/, Mods/mods.log).
#   DLL=FOLDER    another lab build to test (a folder with HyruleBelow.dll); else this folder's own
#   HOME_LAB=DIR  where .triforge/Lab and .triforge/Game are, when this folder has none (a second worktree)
#   AUDIO='"soundEffects":false'   more audio settings of the game
#   ASPECT=21:9 SIZE=2560x1080   another shape of the picture (the size is needed with any but 16:9)
#   WORK=FOLDER   where the run's folder goes (else runs/)      T=seconds, LOG=lines, MODS="FOLDER ..." other mods to load too
cd "$(dirname "$0")/.." || exit 1
D="$(pwd)"; N=$1; F=$2; shift 2
UP="$D"; while [ "$UP" != "/" ] && [ ! -f "$UP/tower/gate.sh" ]; do UP="$(dirname "$UP")"; done
[ -f "$UP/tower/gate.sh" ] && WAIT="bash $UP/tower/gate.sh"   # (at most three runs at a time on Crono's PC)
B="${HOME_LAB:-$D}"; [ -d "$B/.triforge/Lab" ] || B="$(git worktree list --porcelain | sed -n '1s/^worktree //p')"
# (the real GD Editor has the same file name and opens a window: never that one)
[ "$(stat -c %s "$B/.triforge/Lab/TriforgeEditor.dll" 2>/dev/null || echo 9999999)" -lt 200000 ] || { echo "no windowless lab in $B/.triforge/Lab: build tools/lab"; exit 1; }
P="${WORK:-$D/runs}/$N"; case "$N" in ""|*..*|/*) echo "a plain name, please"; exit 1;; esac
rm -rf "$P"; mkdir -p "$P/Mods/HyruleBelow" "$P/saves" "$P/shots"
cp "${DLL:-$D/.triforge/LabMods/HyruleBelow}"/HyruleBelow.* "$P/Mods/HyruleBelow/" || exit 1
[ -d "$D/Content" ] && cp -r "$D/Content" "$P/Mods/HyruleBelow/"   # (the lift's bell)
for m in $MODS; do cp -r "$m" "$P/Mods/"; done
echo '{"display":{"aspectRatio":"'"${ASPECT:-16:9}"'","tallerScreen":true'"${SIZE:+,\"resolution\":\"$SIZE\"}"'},"audio":{"volume":0'"${AUDIO:+,$AUDIO}"'},"newGameDefaults":{"openWorld":false}}' > "$P/settings.json"
$WAIT timeout "${T:-100}" "$B/.triforge/Lab/TriforgeEditor.exe" "$P" "$B/.triforge/Game/Assets/zelda3_assets.dat" "$F" "--OUT=$P/shots" "--TF_TESTHERE=${PLACE:-r:115:7:13:1}" "$@" 2>&1 | tail -"${TAIL:-20}" | cut -c1-500
grep "HyruleBelow\]" "$P/Mods/mods.log" | sed 's/^.*\[HyruleBelow\] //' | cut -c1-700 | tail -"${LOG:-30}"
grep -iE "error|exception|refused|not loaded" "$P/Mods/mods.log" | grep -v "HyruleBelow\] " | head -5 | cut -c1-400
