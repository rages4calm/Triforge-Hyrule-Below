#!/bin/bash
# tools/climb.sh NAME SEED [arguments]: one picture of every floor from 1 to 100 of the tower with that seed
F=$(seq 1 100); J=""; S=""; for f in $F; do J+="$((60+48*(f-1))):$f:-1,"; S+="$((104+48*(f-1)));"; done
N=$1; K=$2; shift 2; T=170 bash "$(dirname "$0")/lab.sh" "$N" 4864 --TP_RUN=Rise "--TP_SEED=$K" "--TP_JUMP=${J%,}" "--SHOT=${S%;}" "$@"
