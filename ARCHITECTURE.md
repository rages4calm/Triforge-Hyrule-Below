# How the mod is built

For everybody who writes a part of it. What the game shall be is in `DESIGN.md`; this file is the contract of the code.

```
src/HyruleBelowMod.cs   the entry: nothing but Load
src/Core/               Tower (the one shared object), Part, Parts (the list), Climb (what is saved), Rng, Machine
src/Floors/             Floor, FloorPlan, Builder; Storey(s) = the random building; StoreyDraw = its room and picture; Platform; Yard
src/Ride/               Trip: StairTrip (the game's stairs and pits), Journey (our own long ways)
src/View/               Scene (one eye for every height), TowerView, LandView: pure drawing, no game in it
src/Parts/              one file for each part of the game: this is where you work
src/Lab/                switches, robot, checks: only in the lab build
```

The mod uses `Triforge.Api` only (`Game.…`) and reaches nowhere past it. It needs API 14.27.

## A part

A part is a class in `src/Parts/` that overrides hooks of `Part`. All parts are in the list already (`Core/Parts.cs`): fill your file, make more files beside it if you like, do not touch other parts' files or the list. A part that throws is named once in the log (`PART FAILED: Foes.Ready: …`) and the climb goes on; the lab's report counts it.

Parts are called in the order of the list in `Core/Parts.cs`: first those that carry the climb (CheatsLock, Files, Opening, the endings), then the tricks (Crumble, Star, Ferry, Wind), then goals, foes, loot, levels and gifts, captain and boss, the gardens, losing, and at the end what draws (Shadow, Outside, Numbers, Hud, HeroPage, Tunes, Voice). `End` goes backwards.

| Hook | When | What it may do |
|---|---|---|
| `Load()` | once, as the mod loads, long before any climb | Listen to events, add a menu line, a hidden HUD part or page. **Nothing that changes the normal game.** Never here: `Story.*`, `Title/FileSelect/GameOver.Replace`, `Hud.SetPart`, `Items.Functions`, limits |
| `Refuse(climb)` → text | a climb wants to start | Null = fine; else the reason in words for the player |
| `Begin(resumed)` | the climb starts | Switch on the rules you need, **remember the old value** |
| `Plan(floor)` | the floor's plan is asked for the first time (also for floors far below) | **Pure:** no `Game.…`, no `Tower.Here`. Chance only from `floor.Random("my part")`. Fill `floor.Plan` |
| `Define(floor, room)` | before the room is given to the game, also for its picture from above | The `RoomDefinition`: sprites of the room, chests, doors, sprite graphics. At most 16 pots + blocks + torches, 16 sprites, 4 stairs |
| `Drawn(floor)` | the game has drawn the room; nobody sees it yet | Tiles (`Game.Memory.Set_dung_bg2`), your own state for this visit |
| `Ready(floor)` | the room is ready | Put sprites in: `Game.Enemies[id].Spawn(floor.ToWorldX(x), floor.ToWorldY(y))` |
| `Arrive(floor, way)` | the first frame in which he can act there | The climb already knows the floor; it is saved right after |
| `Frame(floor)` | every frame in which he can act on a floor | Your game logic. Not in menus, texts, rides |
| `Always()` | every frame of the climb | Drawing, clocks. `Tower.Here` is null on a ride |
| `Hit(target, blow)` | Link's blow, before it counts | Change `blow.Amount`, or `blow.Cancel = true` |
| `Hurt(blow)` | a blow on Link, before it counts (never on a ride) | the same |
| `Beaten(foe, floor, pushed)` | a foe is gone: by blows, or `pushed` over an edge | once for each foe |
| `Leave(floor, way)` | the first frame in which he cannot act any more | Whatever belongs to this visit |
| `Save(climb)` | just before the climb is written | Put in what you keep |
| `End()` | the climb is over by **any** way: title, reset, a loaded state, walked out | Put back **everything** you switched in `Begin` |

`Way`: Stairs, Hole (he stepped in), Thrown (a blow pushed him in), Lift, Loss (out of hearts), Dive (the great fall), Door (the castle's door), Load (a loaded file, a save state, the tests).

The order on one staircase: `Leave` → `Drawn` → `Ready` → `Arrive` → `Frame`, `Frame` … With each frame: `Frame` of all parts, then `Always` of all parts, then the picture is drawn. So what you put into `Tower.View.Things` in `Frame` or `Always` is seen in the same frame.

## Shared calls every part may use

`Tower` in a part is the one tower (`Tower.Now` elsewhere).

- `Climb` (null: no climb), `Climbing`, `Here` (the floor he is on; null on a ride), `Playing` (he stands there and the player has him), `Riding`, `Trip`, `Frame` (frames since the climb began or was loaded).
- `Height`: how high the eye is, 11.5 between two floors. `Tower.FloorShown` is the same as a whole number: the floor the eye is at now, falls and rides too, for the lift's display.
- `Tower[12]`: any floor, 0 to 100. Its plan is there at once; `Level` (its picture) is made when it is missing (15 to 30 ms: not in a ride, ask the Builder before).
- `Part<Levels>()`: another part. Only its public members.
- `Held`, `Pressed`: the player's buttons. On a ride the game does not get them, you do.
- `Ride(journey)`, `Go(floor, x, y)` (at once, without a ride), `Begin(climb, resumed)`, `End()`, `SaveSoon()` (writes at the next moment he can act; every arrival does it already), `Say(text)` (the log).
- `Tower.Announce(string text)`: the lift's voice says a line (it goes to `Voice`). Lines are short, friendly, come once per tower and never in the middle of a fight.
- `View.Things.Add(new(pixels, width, height, x, y, depth, 1, dark, color))`: a picture on or under the floor, in the tower's pixels, each frame anew. Depth in pixels: `View.Step` is one floor down, negative is above him.
- `Builder.WantAll()` / `Progress` / `WantNear()`: all hundred pictures for the great fall, about 2 seconds before it.

- `Part<Levels>()`: `Attack`, `Need(level)`, `Gain(amount, x, y)` (experience as sparks from a world place; a foe is worth 10 by itself, a captain 80 and a boss 120 when `Record.Open` is set). `Part<Hud>()`: `ShowFoe(name, now, most)`, `HideFoe()`; bosses show themselves. `Part<HeroPage>().IsOpen`. `Options.Numbers`, `Options.Announcements`: the player's switches (`Announce` asks by itself).

### Floor

`Number` (0 = the courtyard), `Block` (0-9), `Step` (1-10), `Kind` (Rooms, Treasure 4th, Captain 5th, Boss 10th, Garden 95, Star, Cloud, Courtyard, Roof 100), `Storey` (the building as tiles: `M`, `Up`, `Down`, `Chests`, `Pots`, `Torches`), `Room`, `Plan`, `Record`, `IsGarden`, `Entry` (where he comes in), `LinkAt`.

- `Plan` (`FloorPlan`): `Goal` (Open, Foes, Captain, Boss, Switch, Lamps, Key), `Places` (good places for foes), `Foes` (kind, place, elite), `Loot` (what, place). The parts fill it in `Plan(floor)`.
- `Record` (`FloorRecord`, saved): `Seen`, `Open`, `Beaten` and `Taken` (one bit for each entry of the plan's lists, same order), `Wounds`, `Waiting` (foes that fell down here), `Notes`.
- `Stand(x, y)`, `NearestStand(x, y)`, `StandTile(tx, ty)`: can Link stand there?
- `Tile(tile, behavior)`: what a tile does, now and at every later visit; null puts back the room's own. `OpenStairs(up, open)`: shuts a staircase like a wall. What is *seen* of both is yours.
- `Break(x, y)`, `Rise(x, y, after)`, `Grow(x, y)`: only on platforms: a square of 32 x 32 falls out, comes back, the garden grows (and `Record.Open` is set).
- `Random("my part")`: this floor's own random numbers for you. The same tower always gives the same, whatever other parts take.

### Climb

Saved as JSON in the game file: `Version`, `Rules`, `Name`, `Seed`, `Floor`, `Highest`, `Garden`, `Level`, `Xp`, `Gifts`, `Floors`, `Purse`, `Frames`, `Falls`, `Losses`, `Foes`, `Helped`, `Link`, `Counter` and `Notes`. Keep your own numbers in `Climb.Notes["mypart.what"]` or `floor.Record.Notes["mypart.what"]`: no new property needed.

### Several Links

The tower is played by one to four Links (players of this device, of the network, the computer's). The game has one Link in its memory and turns the others in when it is their turn: `Game.Link` is always the one the question is about. `Crew` is the place for everything about all of them. **One player alone must come out the same as before, to the last dice:** ask `if (Crew.IsMany)` where the two ways differ, and keep the old line for one.

- `Crew.Each(what, with)`: for each who stands, as `Game.Link` (`Crew.Now` is his place in the row, 0 to 3: for what a part remembers of each). `Crew.Is(question, with)`: of anybody? `Crew.AllAre(…)`, `Crew.One(…)`: who? `Crew.As(one, what)`: as this one. `Crew.Nearest`, `First`, `Stands`, `NameOf`, `ColorOf`, `PictureOf`.
- `Crew.Listen((input, pressed, who) => …)` instead of `Input.Read` to take buttons away. `Tower.Held`/`Pressed` are the turn's Link's (on a ride anybody's); `HeldByAny`, `PressedByAny`.
- A lambda that takes along what the method was given costs memory in every frame, used or not: put it into a method of its own.
- Hooks: `Part.About` gives the place `Frame` is about: `Game.Link` is then the one nearest to it; while `IsTalking`, `Frame` is that of the one it talks `With` (`Core/Part.cs`).
- Pictures: `Machine.Top`, `Machine.KeepIn` (the edges of what they see together), `Machine.InFront` (papers and plates on the display). `Company` (src/Ride) has them on a ride: who comes from where, beside whom, one picture for all.
- `Companions`: a fall alone (Gerald fishes him out, a heart poorer), the last heart (up again three times between two gardens, then he watches), whose turn it is at the cards, the mark `crew` in the climb's notes that keeps it off the online boards.
- Fights: `FightCrew.Hurt`, `HurtWhere`, `IsMet`, `WhoCuts` instead of touching `Game.Link`; `Boss.Aimed` gives the one he goes for in turn (`OwnFight.LooksRound`: may he choose another one now?), `FightCrew.Whole` makes blows count less: half as many again for each further player.
- The repeat floors: every Link has earlier selves of his own. A step with `Away` (in a hole, without hearts, come later) holds no plate and is not drawn. The bell rings by itself once one stands on a plate and the others stand still on or beside one.
- The bottom left corner is the third player's only while `Game.Players.InOnePicture`. In the draw phase (`Always`) `Game.Link` is player 1, not the nearest one.
- In one picture for all, the game shows as much beside a floor as the camera's bounds allow, and those are ours: `Machine.OpenSides`, up to half of what `Scene.Widest` has more than a room (160 pixels at 16:9, 320 at 21:9). Change one of the two and the other has to follow. In the lab, try it with `--DRAW=1`: else `Game.World.View` keeps the size of the last picture that was drawn.

### Files

`Files` owns everything around a game file; no part does anything there itself.

- A new file asks "Hyrule Below or A Link to the Past?" (`FilePages.cs`, its picture `FileView.cs`). A reason from `Refuse` is shown there. The normal adventure stays exactly the game without the mod.
- A file of the tower starts straight on `Climb.Floor`, at `floor.Entry`. **`Begin(resumed)` comes while the file loads**, before any room: do not read the game's memory there. A new climb that shall start elsewhere sets `Climb.Floor` in its `Begin` (the opening: 100).
- It is written at every arrival, with the game's own save, at the title and as the program closes, twice (`saves/mods/HyruleBelow/fileN.json`, `climbN.json`); the higher `Counter` wins. Hearts, rupees, items and everything else in the game's own block come with it by themselves (`Climb.Link`). `Save(climb)` must not read the game's memory: at the title it is empty.
- A save state, a death or another mod's travel: `End`, then `Begin(true)`, and he stands at his floor's `Entry` again. A loaded state sets `Helped`.
- The story's step stays 1 in these files, the world he sees is the one after the rain (`WorldStepRule`).

A replay (the bug report's recording) brings the game's whole state every 30 seconds. `Snapshot` puts the mod's own state beside it: the fields of the tower and of all parts, by reflection, so a new field is in it by itself. Therefore dice are `Dice`, never `Random`, and nothing that counts for the play may hang on the clock or on the picture. Small pictures go along; what a part makes when its floor is made (big pictures, a fight) it makes again in `Resume`. `HB_REPLAY` checks it.

Three things Triforge does not put into a state, and the tower mends: a room drawn whose foes and holes are still to come (`Tower.ReadyAgain`), a room from before the state that is told as ready after it (`_putBack`), and that a replay plays is known only after the state was loaded, so `Files` takes it before the first frame's buttons are read.

### Journey

```csharp
Tower.Ride(new Journey(30, Way.Lift)
{
    Place = (240, 300),        // where he stands at the end; null: the floor's Entry
    Frames = 180,              // 0: by the distance
    Heights = [(0, 12), (40, 12), (180, 30)],   // or null: slowly off, fast, softly there
    Beside = false,            // true: over the edge and along the outer wall (balcony, great fall)
    Tumble = false,            // true: Link is seen in the air
    AllFloors = false,         // true: every floor deep down (Builder.WantAll before)
    Each = j => { },           // every frame: j.Frame, j.Part, j.Height, j.LinkAt
    Done = () => { },          // once, when he stands there
});
```

Everybody stands still, nothing hurts him, no menu opens. The room is entered unseen 46 frames before the end. False when he is on a way already.

## Places

- **Tile**: 0-4095 = `y * 64 + x`, 8 x 8 pixels. The storey's map `M`, `Tile(...)`.
- **Room pixel**: 0-511 from the room's left upper corner. Everything in `Floor`, `FloorPlan`, `FloorRecord`, `Journey.Place`. For Link it is his body's left upper corner (`Game.Link.X/Y`); his feet's box begins 8 pixels lower.
- **World pixel**: what the game uses. `floor.ToWorldX(x)`, `floor.ToWorldY(y)`.
- **Tower pixel**: a room pixel plus `floor.OffX`, `floor.OffY`. All floors lie over each other (0, 0); only the courtyard's room is somewhere else (0, 190). `View.CamX/CamY`, `View.Things`, `Journey.LinkAt`.
- **Screen**: `Game.Graphics.DrawHud`, `DrawScreenInFront`: the game's 256 x 224, x from about -85 to 341 in the wide picture.

Colours of pictures are `0xAABBGGRR`.

## Rules of the house

- What is outside (hour, weather, season) is only in the view, never in a room.
- No picture, sound or text of the game in the repository, not even changed: make it at run time from the player's own game (`Game.Sprites[..].Pictures`, `Game.Link.Picture()`, tiles).
- What you allocate each frame costs: keep `ModImage`s you draw again.
- Texts for players are short and plain.
- Do not call `Rooms.Enter` yourself: `Go` or `Ride`.
- Nothing of 2 x 2 tiles (torch, pot, chest) stands on the outermost ring of a platform: the edge's pictures take that ring.
- The game's own dungeons, bosses' rewards and story stay out: `Boss` shows how a boss ends without them.

## Build and test

In a worktree of your own (the game's files are taken from the main folder by themselves):

```
git worktree add ../tower/w_NAME -b part-NAME build     # from the main folder, once
bash tools/build.sh                                      # the mod
bash tools/build.sh lab                                  # with switches and robot, into .triforge/LabMods
bash tools/lab.sh NAME 600 --HB_SEED=2 --HB_FLOOR=7 "--SHOT=100;300"     # runs/NAME/shots/f100.png ...
```

The lab is the game without window and sound; it starts a climb by itself. All switches are in `tools/README.md`; add your own in `src/Lab/` (a file of your own with its own `Part`, added in `Lab.Load`), never in a part. `HB_REPORT=n` says times, failures and counts at frame n; `HB_END=n` ends the climb there and compares the game's rules with before; `HB_ROBOT=1 HB_TOP=100` climbs the tower. A frame of more than 30 ms leaves a line `SLOW` in the log.

## Tricks (the block's own mechanic)

`Storey.Trick` says which trick a floor has; `TrickPlan.Of(seed, floor)` decides: 11-19 `Crumble`, 21-29 `Star`, 31-39 `Cloud`, 41-49 `Edge`, later blocks mix them; never on the 4th (treasure) and the 10th floor (boss). A trick is five files:

| File | What |
|---|---|
| `Floors/TrickPlan.X.cs` | pure logic. `XFit(storey, seed, floor)` puts the trick into an ordinary plan that is already whole (false: it does not fit, another plan is tried); `XOwn(...)` gives a storey of the trick's own (the riddle of the 6th floor), null for all other floors; `XArena(...)` the captain's platform on the 5th |
| `Floors/TrickArt.X.cs` | how its squares and signs look, drawn over the block's own floor at run time |
| `Parts/X.cs` | runs it: hooks of `Part`, only on floors with this trick |
| `Lab/Guides.X.cs` | what the playing robot has to know: how the riddle is done, what to do when there is no way on foot |

What a trick puts into a storey (all in `Trick.cs`): `Square(x, y, tiles, kind)` = tiles that come and go together, kind 1 there at first, 2 missing at first (a star swaps 1 and 2), 3 brittle; `Stars`, `Ferries`, `Answer` (the riddle's solution), `IsRiddle` (the stairs open by `Goal.Trick`: count in `floor.Plan.Done`, whole at `floor.Plan.Count`). `Explore` = steps to every place by all means (foot, star, ferry): what stands on a floor must be reachable this way. `IsFirm` = nothing under his feet comes or goes: every plate, lamp, key and chest needs that. In the game `floor.Break(x, y)`, `floor.Rise(x, y, after)` let squares fall and come back; `floor.Platform.Restore()` puts all back as at first.

The steps of a block: 1 meet the trick, 2 use it, 3 trick and foes, 4 treasure (no trick), 5 captain, 6 riddle, 7 the trick against the foes, 8 the brave floor, 9 everything at once, 10 the boss and the garden.

**Star** (21 to 29, and mixed in from 51). A square is firm (0), there at first (1) or missing at first (2); a step on a star changes 1 and 2, in a wave of 0.16 frames per pixel, and both sets overlap for a moment. `StarFit` cuts strips across an ordinary plan so that the stairs can only be reached by swapping; `Trap` is floor 27, `Board` the brave floor (`Storey.Restless`, 216 frames for a beat, 60 of them a warning), `StarArena` the captain's platform, `StarOwn` the riddle with three lights (note `star.lights`). `Solve` and `Flood` prove over place and state that every floor can be done and that he always gets back to a star. `Storey.StandIn(x, y, state)`: where one can stand; state 2 means both sets.

**Cloud** (31 to 39, and as a guest later). Docks, bells (`Storey.Bells`; `Way` -1 is the captain's bell) and rides (`Storey.Skyways`: `Path` with one point per pixel, `Stands` = a bridge, `Storms`). `Parts/Ferry.cs`: a cloud is away, comes (56 frames), waits (130), rides, lies, goes; it moves him with the game's own drag and lends the tiles under it as floor. `Ferry.Carries(x, y)` tells other parts that a place is held by a cloud. Riddle lights: note `cloud.lights`. `View/CloudBridge.cs` draws the puffs (`TowerView.Cumuli`, anew each frame) and the mist (`Level.Mist`) that makes what lies below a cloud floor sky.

**Edge** (41 to 49, and later). A gatehouse with both stairs, then platforms without outer walls: pier, well (wide), ring, mill, vee (middle), meander, isles, comb, ladder (narrow), windfield (the riddle). `Storey.Winds` (one direction; two in turn on steps 8 and 9 and for the captain; four for the riddle), `Breaks` (stone windbreaks) and `Lee(wind)`, the map of calm tiles: ask `Lee` for everything that has to do with shelter. `Parts/Wind.cs` runs the gusts, pushes him and small foes, leads flyers back over the floor and plays the riddle (`Cock`, `Basket`, `Plates`, `Roll`). `Until`, `Direction`, `IsCalm`: what the wind does now. A captain who can only be beaten by the edge is moved with `Captain.Shove`: the game itself treats holes as walls for him.

## Bosses

`Boss` puts him there, counts whole blows, breaks the platform's rim, ends the fight and lets the garden grow. What one boss does in his own way is a `BossFight` in a file of its own (`Parts/BossFight.X.cs`): who, where, on which floors, how many blows, what a blow counts, every frame, his end. `Boss.Wound(foe, blows, how)` is for damage that is not a blow with a weapon. `Target` and `Dangers` tell the robot where to strike and what to keep away from.

**Bosses that are ours to draw.** The engine keeps a sprite's parts within 256 pixels, so on the wide platform a big boss comes apart. Such a fight gives its sprite a `Behavior` without `RunOriginal` and draws in `BossFight.Draw` (every frame, also in menus). `BossArt.Of(id)` cuts his pieces out of the player's own game; `Draw` puts a piece at a room place, `Below` under the floor, `Shadow` only where there is floor, `Strike` lets any part of him hurt Link by the engine's own rules. `BossShots` are stones and fire that take no sprite places and fall over the edge. A fight that opens the floor itself returns `BreaksTheFloor = false` and asks `Boss`: `MayOpen`, `Open(x, y, warning, back)`, `CrackRim(near, most)`. The life bar shows `Boss.Bar` (whole blows), not the sprite's health. Never use `Game.Effects.Tremor` in the tower: it leaves black lines in the view. `BossBig` grows a picture to any size with fine lines and lays flat ones (shadow, water, ice) on the floor, cut off at holes and edges. A `Thing` with `Soft` is blended by each pixel's own alpha. `TowerView.Gloom` darkens falling squares: set it back in `End`.

| Floor | Who | Files |
|---|---|---|
| 10, 30 | Moldorm, led by the game's own code | `BossFight.Moldorm.cs` |
| 20, 40 | Lanmolas, Helmasaur King, led and drawn by us | `BossFight.Lanmolas.cs`, `BossFight.Helmasaur.cs`, `BossArt.cs` |
| 50 | Agahnim: three of the game's sprites led by us; only his own light sent back counts | `BossFight.Agahnim.cs`, `BossFight.AgahnimArt.cs` |
| 60, 80 | Arrghus (puffs, leaps that break squares, a slide), Kholdstare (one, two, then three eyes; falling ice turns tiles to the game's own ice, `Thaw` puts them back) | `BossFight.Arrghus.cs`, `BossFight.Kholdstare.cs`, `BossFight.KholdstareIce.cs`, `BossBig.cs` |
| 70 | Blind: a night of its own (`Outside.Instead` and a darkness on the floor), lamps that flare and blind him, heads that come off | `BossFight.Blind.cs`, `BossFight.BlindArt.cs`, `BossFight.Tools.cs` |
| 90 | Vitreous: an eye drawn as a turning ball, slime, small eyes as the player's shots, marked lightning, hops that take the outer row of squares | `BossFight.Vitreous.cs`, `BossFight.VitreousArt.cs`, `BossFight.Tools.cs` |
| 10 to 90 | since 1.2.0 our own nine come first in `Boss.s_fights`; the ones above only stand in should one be missing | `Own.*Fight*.cs`, `OwnFight.cs`, `OwnArt.cs`, `OwnWish.cs`, `OwnBulk.cs` |
| 100 | Link's own shadow, not a `BossFight` but a part | `LastFight*.cs`, `LastSquares.cs` |

The day tower (`DayTower.cs`: its seed text must never change), the boss rush (`BossRush*.cs`, `GardenRush.cs`), the rival (`Rival*.cs`) and the music (`Soundtrack*.cs`, `Jukebox.cs`, `MusicClimbs.cs`, `src/Sound/MusicBender.cs`) are parts of their own. What the player chose for the rival is read once, when the climb is made.

`FirstEnding` is the scene after floor 50 and the state of the world outside: `World` (how much Dark World, 0 to 1) and `Evening` are read by `Outside`. Its notes in the climb: `ending.credits`, `ending.spell`, `ending.light`.

**The last fight** (floor 100): the roof is made of 9 x 7 slabs (`TrickPlan.Last`, `LastSquares`), of which all but the corner ones may fall. Fourteen blows, three acts: `Echo` (he does what Link did a moment ago), `Mirror` (he stands where Link would stand in a mirror, and only a hole beats him), `Himself` (he fights with the gifts Link has chosen; open to a blow when he is out of breath). Blows are kept in `floor.Record.Wounds`. Then `Ride/LastLight` (dawn), `Parts/LastMorning` (the quiet roof, three ways down) and `Ride/GreatFall` with `last` (the same fall as in the opening, with the names of `Ride/Names`). Of several Links he is the shadow of one at a time (`LastFight.FollowOne`): another one's turn comes when he vanishes, at a new circle, or when that one is down. The tower is won in `GreatFall.Enter`: note `won`.

## Haunted floors, floors without light, and outside the picture

- `Floors/Furniture.cs` finds the places: as far as the ordinary pots from everything, and never a way narrower for it (`Storey.Rooms`). What stands there is a loose tile with our picture on it, so floor is under it when it lifts.
- `Haunted`: one in each block from 21 on. Four of his pieces come back from a sword in time (five from floor 61 on), then he sleeps. Fewer than four places: the floor is an ordinary one.
- `LightsOut`: one in each block from 41 on. Every second foe is a shade: `Hides(foe)` is asked in `Foes.Hit` before anything else. A new thing that shines on such a floor goes into its list of lights. Its darkness lies over everything in the world but the menus.
- `GeraldCalls` and `Crooked` are outside of the game's picture and only with a yes (`Options.Tricks`). They are in no snapshot, they use no dice of the climb, and nothing may ask them anything. A heavy blow of a fight says `Crooked.Heavy("who")`, one line; the rest is decided there.

## How a floor has to look

- Every wall is closed. A platform (`Open`) before a hall begins eight rows under the hall's last inside row: four for the hall's wall, four for its front, which is as wide as the platform. A gap in the platform's first rows is a `Hole`, so the front goes on over it. `Walls()` does the rest; ends in the open get the wall's outer line.
- Brittle and swapping squares lie in straight strips or whole rectangles, never ragged.
- No leftover of floor that is narrower than two tiles, no way narrower than three (`Rooms()` must not grow by what is put in).

Look at every plan from above (`HB_SHEET`, `tools/sheet.py`) before it counts as done.

## What stands

All hundred floors can be climbed: rooms, foes, goals, loot, captains on every 5th, bosses on every 10th floor, gardens after them and on 95, the first ending on 50, the last fight on 100 and the way home. Tricks: 11-49 one for each block, from 51 on a mix of the four.

## The tower's hand (`Parts/TowerHand.cs`, `Parts/Hand*.cs`)

`TowerHand` is the hand itself, whoever moves it: `new TowerHand(acts, color)`, each frame `Frame(floor, held, pressed)` or `FrameAt(floor, x, y, pressed)`, then `Draw(floor)`. It pays from its purse (100, fills with time and with each blow on a Link), or asks `Pays(price)` when that is set (rupees; set it every frame, a snapshot does not keep it). `No` says why the chosen act cannot be done here, `Done` how many it has done. `Part<Hand>()` carries out the acts, for every hand there is: each is announced where it comes down.

- A loosened square is a hole for a while. `Storey.Spares(tiles)` proves first that wherever one could walk before, one still can (with the star's squares or the blocks this way and that way, and with the holes that are there already). The goal's lamps, plates and keys stay. No hole on puzzle floors.
- Blows of the hand are weak (`_mild`: a third, at most half a heart).
- The chair (`Hand.Chair.cs`): two persons or more, `Climb.Rules` 5 on. Who sits is in `Climb.Notes["hand.who"]` (his number), with `hand.hearts` and the section's count (`hand.from`, `hand.falls`, `hand.mine`). He watches (`LinkPlayer.Watch`), `SpectatorControls` is off, his buttons come from `Tower.HeldBy(k)`. `Hand.Has(k)`: this one is the tower, nobody helps him up.
- `End` raises nobody and leaves the notes alone: it also runs when a state or a replay is loaded, and there the players are as that state has them.
- The mouse moves the first player's hand from the moment it is moved, until he uses the directions. `Game.Mouse.X/Y` know no zoom, so its place is worked out from `PictureX/PictureY` (`Hand.Under`): in one picture from `Game.World.View`; on a split screen the whole window stands for the whole floor, because nobody tells a mod where his part of it is. Players on other devices have no mouse here.
- Where everybody has a picture of his own, whoever is in the chair sees the whole floor (`SeesAll`: `LinkPlayer.ViewZoom` .5, every frame on a floor; 1 for all on a ride, when he gets up, at the climb's end) and his hand reaches all of it. In one picture (`Game.Players.InOnePicture`, kept in replays) it reaches about as far as the climbers see. Never ask what this screen shows: a replay on another one has to come out the same.
- For that view the `Scene` is 864 wide at 16:9 (`Widest`), and with pictures of their own always 576 high: one may be at the upper wall and one at the lower. `Scene.Opens`: the first frames after a ride, before the game says how much is seen. `Machine.OpenSides(floor, wide)` opens his camera's sides only; the others keep 32 pixels of air.

## A tower somebody built (`src/Blue`, `Parts/GuestTower*`, `Parts/BuildPage*`)

`Climb.Blue` is the code of a whole tower. `Tower.Blue` is the tower read from it, or null: then it is the hundred floors, and nothing here runs. A part that belongs to the hundred floors alone says so (`Part.OnlyInHundred`).

- `Blueprint` is the data (12 x 10 squares a floor, things on half squares), `.Storey` makes a `Storey` and a plan of a floor, `.Check` is the inspector (pure, no game), `.Code` the text. A code can come from anybody: `FromCode` never throws and gives null and a reason; whoever climbs a stranger's tower asks `GuestTower.WhyNot` first.
- Count floors with `Tower.Top` (the roof) and `Tower.Blue`, never with 100. What a floor is: `Floor.Kind`, its looks: `Floor.House`, which boss or captain: `Floor.Like`.
- `BuildWork` does everything one can do to a tower, with its price and one step back; `BuildPage` only shows it. New things to put down: one line in `BuildItems`, one in `Solids`, a picture in `HouseArt` or `BuildIcons`. Kinds are numbers in the code: new ones only at the end of their list.
- After a change of the tower he stands in: `Tower.Rebuild(blueprint)`.
- `GuestTower.Used` tells when somebody paid for a thing of the house.
