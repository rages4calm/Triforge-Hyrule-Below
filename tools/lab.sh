#!/bin/bash
# tools/lab.sh NAME FRAMES [arguments]: one run of the tower without a window or sound, as fast as the PC can.
# The pictures asked for with --SHOT=frame;frame;... are in runs/NAME/shots, the mod's own log is in runs/NAME/Mods/mods.log.
# Build first (see README.md):  dotnet build HyruleBelow.csproj -c Release  and  dotnet build tools/lab/Lab.csproj -c Release
cd "$(dirname "$0")/.." || exit 1; N=$1; F=$2; shift 2; P=runs/$N; mkdir -p "$P/Mods" "$P/saves"; cp -r .triforge/Mods/HyruleBelow "$P/Mods/"
echo '{"display":{"aspectRatio":"16:9","tallerScreen":true},"newGameDefaults":{"openWorld":false}}' > "$P/settings.json"
timeout "${T:-90}" .triforge/Lab/TriforgeEditor.exe "$P" .triforge/Game/Assets/zelda3_assets.dat "$F" "--OUT=$P/shots" --TF_TESTHERE=r:115:7:13:1 "$@" 2>&1 | tail -20
grep "HyruleBelow\]" "$P/Mods/mods.log" | sed 's/^.*\[HyruleBelow\] //' | cut -c1-300 | tail -"${LOG:-25}"
