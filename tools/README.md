# Test tools

The tower is developed with a small "lab": the game's own code, run without a window, a sound or a graphics card, about four times as fast as the game.

```
bash tools/build.sh lab
dotnet build tools/lab/Lab.csproj -c Release        (once: the runner)
bash tools/lab.sh fall 760 --HB_SEED=2 --HB_FLOOR=37 --HB_LOSE=100 "--SHOT=130;200;300"
bash tools/climb.sh day 2 "--HB_SKY=0:14:0:0:1"
```

(The first build asks where Triforge is, or takes `ARGS="-p:TriforgeGame=FOLDER"`. The scripts are for Git Bash.) A climb starts by itself. Pictures are in `runs/NAME/shots`, the log in `runs/NAME/Mods/mods.log`. These switches are only in the lab build; frames are the climb's own, places are room pixels.

| Switch | What it does |
|---|---|
| `HB_SEED=n`, `HB_FLOOR=n`, `HB_GARDEN=n`, `HB_LEVEL=n` | which tower, and where the climb begins |
| `HB_BEGIN=0` | no climb by itself |
| `HB_ROBOT=1`, `HB_FALLS=n`, `HB_TOP=n` | a robot walks to every staircase, jumps into a hole once on every n-th floor, is finished on floor n |
| `HB_JUMP=frame:floor[:x:y],...` | onto a floor at once; x = -1: the place with the best view |
| `HB_RIDE=frame:floor:frames:how,...` | a journey: how 0 straight through the floors, 1 along the outer wall, 2 unseen like the lift |
| `HB_WANTALL=frame` | makes all hundred pictures (before a great fall) |
| `HB_LOSE=frame` | out of hearts |
| `HB_TRUTH=1`, `HB_STALE=floor` | does each square that can fall look like what it is; what a floor remembers of its fallen squares. `HB_STAR=2` steps on a star, `HB_FALLALL=frame` drops all of them; then `HB_RIDE` far away and `HB_JUMP` back |
| `HB_FAIL=frame` | from then on no floor's picture can be made, as with too little memory |
| `HB_TITLE=n` | to the title, n frames after the program's start |
| `HB_RUPEES=n`, `HB_AT=frame:x:y,...` | rupees at the start; Link is put there on the same floor (room pixels); with `HB_FAIRY=1` a fairy in a bottle, with `HB_WEAK=1` half a heart again and again |
| `HB_HOLD=from:to:buttons,...` | holds buttons (B 1, Y 2, Select 4, Start 8, Up 16, Down 32, Left 64, Right 128, A 256, X 512, L 1024, R 2048) |
| `HB_SKY=frame:hour:weather:snow:season,...` | the world's clock and weather: 0 clear, 1 cloudy, 2 rain, 3 storm, 4 snow, 5 fog, 6 blizzard; snow 0-100; season 0 spring to 3 winter |
| `HB_LIGHT=frame:night:dusk:dark,...` | the light by hand, 0-100 each; dark 100 = the Dark World. Clouds are the same in every run |
| `HB_FIND=k`, `HB_USE=frame` | the chests hold the k-th find (0-20); he takes it in hand then |
| `HB_FREED=1`, `HB_BLUE=jar,lamp`, `HB_MODE=1` | the captives are free; blue treasures he has; 1 Walk, 2 One Breath |
| `HB_LOOTGO=frame:cage` | he stands before the floor's cage (17, 37, 57, 77) |
| `HB_RULES=1`, `HB_PRINT=1` | a climb from before 0.10; with `HB_CHECK=n` a number for every floor, to compare two builds |
| `HB_FOES=4B,24` | these kinds on every place for foes |
| `HB_SPAWN=frame:kind:x:y,...` | a foe |
| `HB_BOSS=09:16:20`, `HB_BOSSROOM=n` | a boss in the room of the 5th and 10th floors (16-pixel steps), with the sprite graphics of that room of the game |
| `HB_HIT=frame:every`, `HB_HARD=n` | blows on the boss (or the first foe) |
| `HB_FIGHT=1` | the robot fights |
| `HB_HEARTS=n` | keeps so many hearts |
| `HB_TRUTH=1`, `HB_STAR=1`, `HB_STANDAT=k` | says when a square looks like floor but is a hole, or the other way round; Link is put onto a star and then its panel, or onto the k-th square of the floor's trick |
| `HB_BED=1` (2: solved), `HB_LATE=1` | with `HB_MODE=4 HB_PUZZLE=Bed HB_FLOOR=3`: he lands in the crates of the bed riddle and comes back, what is solid is checked; with `HB_FLOOR=90 HB_AT=100:248:300`: sixty lines for the receipt of Count Taxula |
| `HB_SIZE=1` | with `HB_NOBODY=1 HB_NUMBERS=0 HB_ODD=1 HB_FLOOR=7`: can Link hit a creature of another size without the mod's own help |
| `HB_BREAK=frame:x:y,...`, `HB_RISE=...`, `HB_BLOOM=frame:x:y` | squares of a platform fall, come back; the garden grows |
# Test tools

The tower is developed with a small "lab": the game's own code, run without a window, a sound or a graphics card, about four times as fast as the game.

```
bash tools/build.sh lab
dotnet build tools/lab/Lab.csproj -c Release        (once: the runner)
bash tools/lab.sh fall 760 --HB_SEED=2 --HB_FLOOR=37 --HB_LOSE=100 "--SHOT=130;200;300"
bash tools/climb.sh day 2 "--HB_SKY=0:14:0:0:1"
```

(The first build asks where Triforge is, or takes `ARGS="-p:TriforgeGame=FOLDER"`. The scripts are for Git Bash.) A climb starts by itself. Pictures are in `runs/NAME/shots`, the log in `runs/NAME/Mods/mods.log`. These switches are only in the lab build; frames are the climb's own, places are room pixels.

| Switch | What it does |
|---|---|
| `HB_SEED=n`, `HB_FLOOR=n`, `HB_GARDEN=n`, `HB_LEVEL=n` | which tower, and where the climb begins |
| `HB_BEGIN=0` | no climb by itself |
| `HB_ROBOT=1`, `HB_FALLS=n`, `HB_TOP=n` | a robot walks to every staircase, jumps into a hole once on every n-th floor, is finished on floor n |
| `HB_JUMP=frame:floor[:x:y],...` | onto a floor at once; x = -1: the place with the best view |
| `HB_RIDE=frame:floor:frames:how,...` | a journey: how 0 straight through the floors, 1 along the outer wall, 2 unseen like the lift |
| `HB_WANTALL=frame` | makes all hundred pictures (before a great fall) |
| `HB_LOSE=frame` | out of hearts |
| `HB_FAIL=frame` | from then on no floor's picture can be made, as with too little memory |
| `HB_TITLE=n` | to the title, n frames after the program's start |
| `HB_KEYS=frame:buttons[:frames],...` | pressed for four frames (or so many), counted from the program's start: also in the menus |
| `HB_PAGES=frame,...`, `HB_WIDE=256` | the file select's questions and the building page work here too; how they look goes to `page_FRAME.raw` (426 or 256 x 240, RGB) |
| `HB_MODE=5`, `HB_DAY=20261229`, `HB_NAME=X`, `HB_DAYPRINT=1` | the tower of that day; everything it offers in the log, to compare two climbs |
| `HB_RANKS=address`, `HB_RANKSON=1`, `HB_RANKPAUSE=ms`, `HB_RANKWIN=frame`, `HB_RANKFORGET=frame`, `HB_RANKFAIR=frame`, `HB_RANKMODS=1` | the online rankings against a server of this PC (`Lab/RanksTest.cs`); a lab build never talks to the real one. `tools/fair.sh`: with a strong mod beside it, with a harmless one, with none |
| `HB_MODE=6`, `HB_RUSH=1` (2: in a hurry), `HB_FELL=after:every`, `HB_OFF=frame`, `HB_AGAIN=1` | the boss rush and its robot (`Lab/ModesTest.cs`) |
| `ASPECT=4:3` before `tools/lab.sh` | the narrow picture |
| `HB_RUPEES=n`, `HB_AT=frame:x:y,...` | rupees at the start; Link is put there on the same floor (room pixels); with `HB_FAIRY=1` a fairy in a bottle, with `HB_WEAK=1` half a heart again and again |
| `HB_HOLD=from:to:buttons,...` | holds buttons (B 1, Y 2, Select 4, Start 8, Up 16, Down 32, Left 64, Right 128, A 256, X 512, L 1024, R 2048) |
| `HB_SKY=frame:hour:weather:snow:season,...` | the world's clock and weather: 0 clear, 1 cloudy, 2 rain, 3 storm, 4 snow, 5 fog, 6 blizzard; snow 0-100; season 0 spring to 3 winter |
| `HB_LIGHT=frame:night:dusk:dark,...` | the light by hand, 0-100 each; dark 100 = the Dark World. Clouds are the same in every run |
| `HB_FOES=4B,24` | these kinds on every place for foes |
| `HB_SPAWN=frame:kind:x:y,...` | a foe |
| `HB_BOSS=09:16:20`, `HB_BOSSROOM=n` | a boss in the room of the 5th and 10th floors (16-pixel steps), with the sprite graphics of that room of the game |
| `HB_HIT=frame:every`, `HB_HARD=n` | blows on the boss (or the first foe) |
| `HB_FIGHT=1` | the robot fights |
| `HB_HEARTS=n` | keeps so many hearts |
| `HB_SPARED=1` | no foe hurts him (for the robot, which does not fight) |
| `HB_BREAK=frame:x:y,...`, `HB_RISE=...`, `HB_BLOOM=frame:x:y` | squares of a platform fall, come back; the garden grows |
| `HB_LOOT=n`, `HB_LOOTGO=frame:what,...`, `HB_CHASE=frame` | says where the special chests of n towers are; jumps to `hole` (above the drop chest), `drop`, `great`, `legs`, `chest`, `pot` (`hole` to `legs`: not onto the floor he is on); from then on he runs after the chest on legs |
| `HB_CARDS=frame`, `HB_MOVES=1` | three gifts to choose from; records Link's moves for their pictures (frames 60-372, before the cards) |
| `HB_GIFTS=wide,push` | he has these gifts at once (wide, beam, spin, push, dash, catch, decoy) |
| `HB_UMBRELLA=n` | the falling seller has asked n times (0: asks on the next fall, 5: gives it away, 6: Link has it); `HB_HOLES=n` falls so far. With `HB_ROBOT=1 HB_FALLS=1 HB_SEED=2 HB_FLOOR=12` the first fall is at frame 132 |
| `HB_LIFT=frame:floor,...` | takes the garden's lift there; `HB_GUEST=n` (0 to 12) with this passenger, 1 is the chicken |
| `HB_BONKS=n` | so many walls run into already (9: the next one brings the invoice); with `HB_GIFTS=dash` |
| `HB_IDLE=n` | the chicken comes after n still frames; `HB_SAT=n`: it has sat on him n times (3: it stays on) |
| `HB_PIT=frame,...` | puts him over a hole |
| `HB_OPEN=frame`, `HB_OFFER=frame` | the floor's stairs open as if its captain were beaten (the offer follows); an offer at once |
| `HB_WOUNDS=n` | the boss has already taken n blows |
| `HB_CAP=n`, `HB_CAPACITY=n` | Link has n hearts (9 on floor 60, then one more for each ten floors) |
| `HB_BACK=1` | who falls off a boss's platform is put back at once |
| `HB_ART=CE:5:6` | all tiles of a sprite in these palettes, as a raw picture: game data, never commit it |
| `HB_RELOAD=frame` | the climb is written, read and begun again |
| `HB_THROW=frame:x:y`, `HB_GTELL=1` | a blow throws him that way (pixels x 16); how far foes are pushed and Link's state in the log |
| `HB_SHADOW=n`, `HB_BEHIND=n` | from which floor on he is seen, how many frames behind |
| `HB_XP=frame:amount,...`, `HB_FOEBAR=frame:now:most,...` | experience as sparks; a captain's life bar at the bottom |
| `HB_OWNED=wide,beam` | gifts he has from the start (only in the list: for the dash itself `HB_GIFTS=dash`) |
| `HB_NUMBERS=0` | the option Numbers off (or 1: on) |
| `HB_NOHUD=1`, `HB_THREADS=n` | no level bar; how many threads draw the view |
| `HB_TELL=1` (or 2) | every arrival (every step of the game) in the log |
| `HB_CREW=3`, `HB_CREWDO=wander,follow` | two to four Links; what the others do, one word for each (wander, follow, fight, still). `HB_CREWSPLIT=1`: each has a view of his own (else one picture for all), `HB_CREWVIEW=n`: the pictures show player n's, `HB_CREWCPU=frame`: one more comes then, whom the computer plays. For anything that asks what is seen add `--DRAW=1`: the common picture moves only when it is drawn |
| `HB_CREWFROM=frame`, `HB_CREWUNTIL=frame` | they join then, they leave then (frames of the program) |
| `HB_CREWAT=frame:player:x:y,...`, `HB_CREWHOLD=player:from:to:buttons,...` | puts one of them there; holds his buttons |
| `HB_CREWDOWN=frame:player,...`, `HB_CREWHEARTS=n`, `HB_CREWTELL=n` | his last heart is gone; keeps so many hearts; every n frames in the log where they all are and how they do |
| `HB_LAST=n`, `HB_LIFE=1` | a robot plays the last fight on floor 100, n blows done already; it keeps its real hearts |
| `HB_DOWN=hit` (walk, skip) | how it leaves the roof afterwards; without it waits |
| `HB_DUMP=frame`, `HB_POSES=39,2` | the floors' pictures as they are used then (levelN.raw); every step of these poses of Link as a sheet |
| `HB_CAST=n`, `HB_BALLS=1` | Agahnim throws only this (0 light, 2 seeker, 5 lightning); his lights in the log |
| `HB_ENDING=frame`, `HB_SPELL=1` | floor 50 is won and the first ending begins; the spell was cast before, so 51 to 60 show the Dark World |
| `HB_MEAN=1` | every 120 frames: how long our part of a frame takes |
| `HB_REPORT=frame` | times, counts, failures (also every 5000 frames) |
| `HB_END=frame` | ends the climb and compares the game with before it |
| `HB_CHECK=n` | n towers as pure logic: is every floor whole, does nothing stand on an edge, no plan twice in a row? |
| `HB_MAP=11:19` | the plans of these floors as text in the log |
| `HB_SHEET=n` (or `21:30`) | the pictures of floors 1 to n (21 to 30) from above; then `python tools/sheet.py runs/NAME/shots OUT.png` |
| `HB_DICE=n` | chance begins with this number every time: two builds then play the same fight, blow for blow |
| `HB_ALIKE=1` (or 2) | one number for each kind of picture taken from the game, to compare two builds (2: as raw files too) |
| `HB_TUNES=1` | every change of the music in the log |
| `HB_CHOOSE=place=choice,...`, `HB_SHUFFLE=1`, `HB_MUSICFILES=1` | the Tower soundtrack: these choices, a fixed mix; test files in the mod's `Music` folder (`Lab/SoundTest.cs` names them) |
| `HB_BEND=0:0`, `HB_NOBUS=1`, `HB_MUTE=1`, `HB_SAYMUSIC=1` | "Music follows the climb" and "Music falls with you" off; no sound bus free; all music taken away; what the chip plays, in the log |
| `HB_LISTEN=n`, `AUDIO='"soundEffects":false'` before `tools/lab.sh` | every n frames which tune was asked for and whether the chip plays; nothing but music in the sound. With `--WAV=file`: `python tools/listen.py file runs/NAME/Mods/mods.log` puts both side by side, place by place |
| `HB_LISTENS=0`, `HB_MUSICIS=frame:241,...`, `HB_MUSICON=frame:0,frame:1` | how long nothing is heard counts in frames only (the lab is faster than the game); the game itself asks for a tune or a fade; the option Music off and on |
| `HB_BENDER=folder`, `HB_PAGES=folder` | the bender alone with made-up music, as raw floats; the soundtrack's page as pictures |
| `HB_CLOCK=1`, `HB_DAYSPEED=n` | every hour of the world and its weather in the log; the day goes n times faster |
| `HB_CHECK=n` | n towers as pure logic: is every floor whole? |
| `HB_GOAL=Foes` (Switch, Lamps, Key), `HB_RIDDLE=1` (2, 3) | this goal, this riddle (order below, block through the hole, echo) on every floor with rooms |
| `HB_OPEN=1` | all stairs are open (always so with `HB_ROBOT`) |
| `HB_PATIENCE=n`, `HB_PUT=frame:x:y,...` | the stairs open by themselves after n frames (only for robots); Link stands there, the visit goes on |
| `HB_HINT1=s`, `HB_HINT2=s`, `HB_KNOCK=0..2` | seconds until the two hints; Link knocks at the stairs and gives this answer (0 go on, 1 give up, 2 broken) |
| `HB_STRAY=frame`, `HB_FAIL=frame` | a foe is put out of reach, a part fails: both must open the stairs and write BUG |
| `HB_CARDS=ears,pass,guard`, `HB_PRIDE=1` or `n` | just these cards are offered; what the perk gifts do in the log, with n riddles in a row |
| `HB_ODD=1..6` | the odd one of every floor is this one (OddOnes) |
| `HB_MODE=4`, `HB_PUZZLE=name`, `HB_PUZZLEHARD=0..3`, `HB_TELLRIDDLE=1` | the puzzle climb; only this riddle, this hard; its state in the log |
| `HB_GOALS=1`, `HB_GOALALL=1` | what each floor wants, in the log; the goals of all hundred floors, checked |
| `HB_CHECK=n` | n towers as pure logic: is every floor whole? |
| `HB_GROUND=1` (or 2, 3) | he is put on every belt and onto the ice: how far it carries him, in the log (2: the foes on belts, 3: his own speed) |
| `HB_GOAL=Foes` (Switch, Lamps, Key), `HB_RIDDLE=1` (2, 3) | this goal, this riddle (order below, block through the hole, echo) on every floor with rooms |
| `HB_OPEN=1` | all stairs are open (always so with `HB_ROBOT`) |
| `HB_PATIENCE=n`, `HB_PUT=frame:x:y,...` | the stairs open by themselves after n frames; Link stands there, the visit goes on |
| `HB_SPEED=from:to,...` | how long the mod's part of these frames takes, and what of it is the view (medians, ms, in the log); slow frames too |
| `HB_SAME=from:to:every,...` | one number for all view pictures of these frames, to compare two builds; every n-th as a raw file (576 x 256) |
| `HB_PAN=1`, `HB_FLASH=1` | the eye wanders by itself (only for pictures of the view); lightning again and again |
| `HB_SIMPLE=1`, `HB_SIMPLEAT=frame:0,...` | "Simple view" on; switched on (1) or off (0) at that frame |
| `HB_ORB=frame,...`, `HB_ORBTELL=n` | the first orb is struck, wherever he is; every n frames who stands in a block that is up |
| `HB_GOALS=1`, `HB_GOALALL=1` | what each floor wants, in the log; the goals of all hundred floors, checked |
| `HB_PROVE=n`, `HB_ONLY=floor` | can every riddle, chest and stair of n towers be reached, and does every chest stand safely (from `HB_SEED` on, rules `HB_RULES`)? `HB_TELL=n` more examples, `HB_WHERE=1` the places, `HB_HASH=1` a number for every riddle, to compare two builds |
| `HB_EDGES=n`, `HB_SAFE=1` | Link walks up to n chests at an edge from nine sides and opens them: how often did he fall? With `HB_SAFE` chests in the middle of a room, to compare |
| `HB_TEXTS=ALL` or `8,...` | he opens a big chest with each find; how long is the game's own box there? |
| `HB_WITH=edge:2,luck:1,coat:1`, `HB_BLOWS=frame,...` | bought goods; what a hundred blows against him are worth |
| `HB_LAND=x,y`, `HB_HARDCLIMB=1` | where he lands who falls to this tile; a hard climb |
| `HB_GERALDGO=frame:gerald,frame:note,frame:by` | Link stands before Gerald (or his sign, his pot), on the complaint of this floor, or beside it. Gerald: 3, 8, 16, 23, 29, 38, 63, 72, 79, 86, 92, 95, 98 |
| `HB_POTS_BROKEN=n`, `HB_NOTESREAD=n` | so many pots are broken, so many complaints read (29: only floor 99 is left) |
| `HB_GERALDART=1` | all pictures of Gerald and his things. `HB_PROVE` also counts his places and the complaints', and whether he is in the way |
| `HB_RIVAL=Stairs`, `HB_RIVALSET=wins:2,kind:1`, `HB_RIVALGO=frame:x:y`, `HB_RIVALA=from:every:times` | Hortensia: this meeting on the first floor (Hello, Flag, Stairs, Falls, Owes, Stuck, Podium, Last; 0: nobody races), notes of theirs, Link beside them, A again and again. `HB_RIVALROBOT=1` with `HB_ROBOT=1`: he talks to them in every garden and is helped up where the walker is stuck; more in `RivalTest.cs` |
| `HB_REPEATS=n` | the floors he plays several times (23, 43, 63, 83) in n towers, as pure logic: can each be done, longest walk, tries, time; with `HB_MAP=23:83` as letters; `HB_PLAIN=1`: only the plain hall for when nothing else fits |
| `HB_LAZY=frame`, `HB_ANEW=1` | with `HB_DUEL=1 HB_PLAY=1` on such a floor (the robot rings and plays the takes): it stands still in the last take until this frame; it rings once more in the middle |
| `HB_STOLEN=n`, `HB_PLACE=name` | proves the floors with a stolen piece of Hyrule (12, 32, 52, 72, 92) over n towers; this place on all of them |
| `HB_PLACES=1`, `HB_ATLAS=1`, `HB_FOLK=1` | every stolen place as a whole storey and its hole in the land (`.raw`, 512 and 256x192), the land with its blocks (for the cuts and sums in `StolenPlaces.All.cs`), the people who can live there. Of the game: look at them, never keep them in the repository |
| `HB_REPLAY=from:frames` | records these frames as the bug report does, plays them and compares every frame |
| `HB_REPLAYOPEN=file` | with `HB_BEGIN=0`: opens that recording (`runs/NAME/saves/replays/walk` of a run with `HB_REPLAY`, the whole path) in a game started afresh and compares |
| `HB_TALLY=1`, `HB_MOST=frames`, `HB_THROUGH=1` | one fight with a boss, counted: won or lost, how long, what took his hearts |
| `HB_FAST=1..4` | blows that are too strong, too many or from another mod, at the part changes |
| `HB_EAR=1..3`, `HB_LOOK=from:to` | what is heard at each swing; what the boss does |
| `HB_BLIND=seed`, `HB_SIGNS=1` | a player who has read nothing; with signs he follows the picture show |
| `HB_LOST=floor:times`, `HB_CARD=1` | he has lost there so often already; how high each page of the boss tips is |
| `HB_DUMP=folder` | the whole memory of 660 frames after every 1800th, to compare a recording with its replay in the real program |
| `HB_HAUNT=floor`, `HB_DARK=floor` | that floor is haunted, that one without light (-1: none is; `HB_PROVE` does not look at it, `HB_RULES=4` has none); any floor with rooms will do |
| `HB_TRICKSAY=n`, `HB_NOFOES=1` | every n frames how the furniture and the lights are, and every blow on a floor without light; no foes |
| `HB_BAT=1` (2), `HB_KINDLE=frame` | he strikes the flying furniture back (only holds the shield to it; neither goes with `HB_REPLAY`); he stands under the first candlestick and strikes |
| `HB_SOLVE=frame` | the floor's goal is done |
| `HB_BOSSEND=frame` | the boss of this floor is beaten then: for his garden and what comes after |
| `HB_TRICKART=1` | the pictures of these floors and of Gerald's window, as `trick_*.png` |
| `HB_SPECIAL=Haunted` (LightsOut) | with `HB_PROVE=n`: only such floors, and whether their furniture is in anybody's way |
| `HB_TRICKS=0` (1 yes, 2 no) | "Tricks outside the game" as if windows could be opened here; what would be seen is in the log. 0: Gerald asks in the next garden whose gifts are chosen |
| `HB_RING=1`, `HB_CLICK=n` | with `HB_TRICKS=1`: he rings on every floor; a click into his window every n frames |
| `HB_HEAVY=frame,...`, `HB_TILT=k` | with `HB_TRICKS=1`: heavy blows that hang the picture crooked and straight; begins with the k-th angle (5: the steepest) |

### Built towers (`Lab/BlueTest.cs`, `Lab/BlueWinner.cs`, `Lab/BuildTest.cs`)

| Switch | What it does |
|---|---|
| `HB_BUILT=every` (`small`, `cruel`: the three examples; `plain`: all outlines; `house`: everything a visitor can use; or a file with a code) | the climb is in this tower; `HB_FLOOR`, `HB_ROBOT`, `HB_LIFT` and the rest work as ever |
| `HB_BUILTCHECK=1` | what the inspector says of each of its floors |
| `HB_BUILTPLAY=1` | does on every floor what its goal wants and goes on to the flag: how many frames until the stairs opened (a boss falls by himself here) |
| `HB_BUILTMAP=frame:floor,...` | the page of the map button at this floor, as `page_FRAME.raw` |
| `HB_BUILTBAD=1` | 1800 broken and hostile codes: none may throw or take much memory |
| `HB_TOWERS=address`, `HB_BUILTSHARE=frame`, `HB_BUILTID=letters`, `HB_BUILTTELL=stars` | seven letters from a post office on this PC, and back; a climb that knows its letters; a review (from another run, so from another key). Without `HB_TOWERS` a lab build talks to nobody |
| `HB_BUILD=every` (`small`, `cruel`, `empty`, `here`: the tower he stands in, rebuilt as the page closes; or a file), `HB_BUILDFLOOR=n`, `HB_BUILDRUPEES=n` | the building page opens; with rupees it also locks the bosses and one look. Pictures with `HB_PAGES`, buttons with `HB_KEYS` |
| `HB_MOUSE=frame:x:y:buttons;...`, `HB_TYPE=frame:text` | the mouse on a page (1 left, 2 right, 4 and 8 the wheel), until the next entry; letters of a keyboard |
| `HB_CLIP=file` | the clipboard of this run: it never touches the PC's own. What was copied last is in `shots/clipboard.txt` |

### The tower's hand (`Lab/HandTest.cs`)

| Switch | What it does |
|---|---|
| `HB_HANDACT=frame:act:x:y,...` | a hand with a full purse does this (0 loosen, 1 pot, 2 machine, 3 hen, 4 foe, 5 lamps, 6 door, 7 Gerald, 8 rope, 9 fairy, 10 sign, 11 light); 40 frames between two. The log says why not |
| `HB_HANDBOT=1` | a hand that does something all the time, with the purse it really has; `2`: with a full one, as fast as it may |
| `HB_HANDLOOK=1`, `HB_HANDMAP=frame` | which acts each floor has; where one can stand on it |
| `HB_CHAIR=frame:player,...` | puts that one before the landlord's chair (courtyard, garden); he sits down with A |
| `HB_TOWERIS=player` | that one is the tower from the first floor on, without a chair |
| `HB_TOWERBOT=1`, `HB_TOWERFROM=frame` | buttons for whoever is the tower (players 2 to 4): moves, turns, acts |

### The players the computer plays (`Lab/BrainTest.cs`)

| Switch | What it does |
|---|---|
| `HB_BRAIN=hero` (any temper: tourist, collector, scholar, hurried, unlucky, critic, reader, pupil) | a brain plays Link, with the hearts and the level he has there. At the end one line for each floor: how he left it, who hurt him, what he was at |
| `HB_ON=3,7,12`, `HB_LIMIT=n` | these floors one after the other, he comes by the stairs (without it he goes on as long as he lives); so many frames for a floor (3600: short for a floor of clouds) |
| `HB_BRAINHEARTS=n` | so many hearts |
| `HB_BRAINTELL=n`, `HB_BRAINSTEPS=from:to`, `HB_BRAINMAP=frame` | what he is at, every n frames or in each of these frames; the ground around him and how far it is from there |

### A landlord's days (`Lab/HouseTest.cs`, `Lab/YearsTest.cs`; with `HB_MODE=7 HB_FLOOR=0`)

| Switch | What it does |
|---|---|
| `HB_HOUSE=n` | n days: the doors are opened at the desk, somebody looks on and reads the evening. Each evening page as `evening{day}.{page}.png` |
| `HB_HOUSEDAY`, `HB_HOUSETILL`, `HB_HOUSESTARS` (390: 3.9), `HB_HOUSEROOM` | how the house stands at first; the last one is how many floors the town allows |
| `HB_HOUSEFLOORS=n`, `HB_HOUSEOF=small` (`every`, `cruel`) | it has so many floors, those of this example again and again (`every:5`: five further on; the furnished one is the 9th of "every") |
| `HB_HOUSEEVENT=1..5`, `HB_HOUSEANSWER=0/1` | rain, coupons, school class, audit, strike; and what he says to it |
| `HB_HOUSEPURSE=n`, `HB_HOUSEHEARTS=n`, `HB_HOUSEFAINT=frame,...` | so much money and so many hearts for each guest; then all who are in get a last blow |
| `HB_HOUSEKEEPS=500` | the house keeps these stars by day, whatever they write (with 20 floors: it is won) |
| `HB_HOUSEHAND=n`, `HB_HOUSEKEYS=frame:buttons,...` | his hand does the next act beside the first guest every n frames; what he presses by day |
| `HB_HOUSETELL=n`, `HB_HOUSEFAR=y`, `HB_HOUSEWAIT=n` | who is where, every n frames; the lawn from far away; the first morning is so much longer (for `HB_KEYS`) |
| `HB_HOUSESTATE=save:load` (`0:0`: in the evening) | a real save state, made and loaded so many frames after the doors opened. It needs a real file, see below |
| `HB_YEARS=days`, `HB_YEARSEED=n`, `HB_YEARTELL=1` | whole years in figures: what a good, a cruel, a dear and a lazy house earn, and what is said of them |

A landlord through the real file page (title, a file called G, the page's answer "Landlord"), for files and states:
`HB_BEGIN=0 HB_PAGES=1 HB_TITLE=930 HB_KEYS=1700:8,1780:32,1800:256,1930:256,1960:8,2090:64,2110:64,2170:256,2200:256,2240:256`.
With `HB_TITLE=930,6000` and `6820:8,7200:32,7300:256,7500:256` at the end of the keys he goes back to the title by day and loads that file.

The runner itself: `--DRAW=1` makes a picture in every frame (the camera moves only then, as in the game), `--FLAT=1` leaves the HUD
in the picture when the camera is far; a test may ask for a picture by name: `AppContext.SetData("lab.shot", name)`.
