# Test tools

The tower is developed with a small "lab": the game's own code, run without a window, a sound or a graphics card. A climb of 100 floors takes about 20 seconds in it.

```
dotnet build HyruleBelow.csproj -c Release
dotnet build tools/lab/Lab.csproj -c Release
bash tools/lab.sh fall 760 --TP_RUN=Rise --TP_SEED=2 --TP_DIVE=120 --TP_DIVEFOR=600 "--SHOT=300;500;700"
bash tools/climb.sh day 2 "--TP_SKY=0:14:0:0:1"
```

(The first build asks where Triforge is, or takes `-p:TriforgeGame=FOLDER`. In the scripts `/` paths are for Git Bash.)

The same arguments work in the real game.

| Argument | What it does |
|---|---|
| `TP_RUN=Rise` | starts the climb (`Check`: calculates many floors and looks for a way; `Gallery`: pictures of floors) |
| `TP_SEED=n` | which tower |
| `TP_FLOOR=n` | the floor to start on |
| `TP_ROBOT=1`, `TP_FALLS=n` | a robot walks to every staircase, and jumps into a hole every n floors |
| `TP_JUMP=frame:floor:x:y,...` | puts Link on a floor (16-pixel steps; x = -1: the best view point) |
| `TP_SKY=frame:hour:weather:snow:season,...` | weather 0 clear, 1 cloudy, 2 rain, 3 storm, 4 snow, 5 fog, 6 blizzard; season 0 spring to 3 winter. Without it the world's own clock and weather are used |
| `TP_PLAN=frame:floor:night:dusk:dark,...` | the light by hand; dark 1 = the Dark World |
| `TP_DIVE=frame`, `TP_DIVEFOR=frames` | the great fall past all floors |
| `TP_FIX=floor:star` or `floor:cloud` | makes that floor a star floor or a cloud floor |
| `TP_CLOUD=frame:frames` | rings the bell of a cloud floor |
| `TP_ROOF=1`, `TP_BOSS=id:x:y`, `TP_HIT=frame:every`, `TP_BREAK=frame:x:y,...` | an open platform, a boss on it, blows by the script, squares that break away |
| `TP_FOES=id`, `TP_FIGHT=frame:id:x:y,...`, `TP_RPG=1` | enemies; numbers, life bars, experience and levels |
| `TP_LAST=1` | out of hearts: the fall to the last garden |
| `TP_GHOST=1` | somebody one floor below does what you did there |
| `TP_HOLD=from:to:buttons,...` | holds buttons (Up 16, Down 32, Left 64, Right 128, B 1, A 256) |
| `TP_THREADS=n` | how many threads draw the view |
