# Hyrule Below: the design

This is the plan for the whole mod. It changes while the mod is built and played.

![Falling past all 100 floors](docs/fall.webp)

## The idea on one page
You start on the roof of a tower with 100 floors, in the last dark minute before sunrise. A figure without a face knocks you off. You fall past all hundred floors, from night into morning, and land on the castle lawn. The door is open. Climb back up.

**The one rule: up is stairs, and the land sinks. Down is a fall, and the land comes back.**

- **The view.** There is no black around the rooms. You look down on the real Hyrule of your own game. On floor 1 the castle lies right in front of you; with every staircase it gets smaller; at the top all of Hyrule fits from the west edge to the east edge. The floors you climbed stay there under your feet: you see them through every hole.
- **Random.** Every new tower has new rooms. The order of the ten blocks and their bosses stays, so there is always something to look forward to.
- **Ten blocks of ten floors.** Each block has its own look, its own tune and its own trick: holes, crumbling floors, stars that swap floor and sky, clouds that carry you, open edges, conveyor belts, carried fire, ice, switches, and a last block that remembers all of them.
- **A captain on every 5th floor, a big boss on every 10th.** The boss breaks the platform while you fight. When he falls, a garden grows out of the spot where he died: that is the rest area, with a bed, a shop and upgrades.
- **RPG.** Damage numbers, life bars, experience, LEVEL UP, treasure, better swords, and after every boss you choose one gift of three.
- **Losing** costs a fall and your purse, not your level.
- **Someone climbs below you.** From floor 52 a dark figure walks the floor you just left, step for step as you walked it. On floor 100 he waits for you.
- **Outside the day goes on:** Living World's hour, weather and seasons rule the land, never the rooms.
- **Your adventure is never touched.** The tower lives in a profile of its own.

Marks from here on: **GAME** = seen working in the real game (hidden window). **LAB** = seen working in the real engine without a window, with a robot or a script. **READ** = the code for it was read, not run. Everything without a mark is **PLAN**: it still has to be built and tried.

## 1. What it should be
| Wish | Answer | Today |
|---|---|---|
| Like the Ancient Cave of Lufia II, but a tower with 100 floors that you keep climbing | Section 2 | runs |
| RPG: treasures, levels, upgrades | Section 4 | runs: levels, gifts with their effects, chests, better swords |
| Rest area every so many levels: rest, shop, upgrades | Garden after every big boss, on 10, 20 ... 90, and one on 95 | runs on 10, 20 ... 90; the one on 95 is still empty |
| Every level harder | Section 7 | runs, not tuned yet |
| A boss about every 5 levels | Captain on 5, 15 ... 85, big boss on 10, 20 ... 90, the Shadow on 100 | captains on 5 and 15 and Moldorm run |
| No black outside, the real world below, further away the higher you climb | Section 5 | runs |
| Rooms random every time | Section 2 | runs: 40,000 floors calculated, none without a way |
| No conflict with other mods | Section 9 | 7 of 12 tried, 5 still to try |
| The original game stays as it is | Section 8 | runs: the normal adventure is the same, frame by frame, with and without the mod |
| Living World outside, never in the rooms | Section 5 | runs |
| Beautiful, one scene, no jigsaw | One closed building per floor, Nintendo's own wall joints | runs |

## 2. The climb
**Start.** All of it runs (GAME): a new file, the roof, the chicken, the figure who pushes you, the fall, the lawn with the sword.

**Ten blocks.** Each has one shape of building, one wall look, one tune, one trick. The ten floors of a block:
1 meet the trick · 2 use it · 3 trick and foes · 4 treasure floor · 5 captain on an open platform · 6 a small riddle · 7 the trick turned on the enemies · 8 the brave floor · 9 everything at once, and every foe you left alive or pushed down has come up the stairs after you · 10 big boss, then the garden.

| Floors | Wall look | Trick | Captain | Big boss |
|---|---|---|---|---|
| 1-10 | Hyrule Castle | holes: look down, drop down (LAB) | iron-ball soldier | Armos Knights (demo: Moldorm) |
| 11-20 | Eastern Palace | the floor crumbles behind you and grows back after 8 seconds | a strong archer with a guard | Lanmolas (LAB) |
| 21-30 | Tower of Hera | a star on the floor: one step, and floor and sky change places (LAB) | a strong Hinox | Moldorm (LAB) |
| 31-40 | Skull Woods | you are inside the clouds; ring a bell and a cloud carries you outside the tower for some seconds (LAB) | Poes with lanterns | Helmasaur King, mask already off |
| 41-50 | Desert Palace | no outer walls: edges all round | a Hinox who can only be pushed off | Agahnim, at the edge |
| 51-60 | Palace of Darkness | conveyor belts; outside lies the Dark World | two strong knights | Arrghus on dry ground |
| 61-70 | Thieves' Town | carry fire; every lamp you light lights a village below | the light thief (our own foe) | Blind |
| 71-80 | Ice Palace | ice | an ice guard | Kholdstare without his shell |
| 81-90 | Turtle Rock | switches and colour blocks | two captains you already know | Vitreous |
| 91-100 | Ganon's Tower | memory: one floor for each block you climbed | none; floor 95 is the last garden | your own shadow |

Weather, fog and darkness are never used in the rooms.

**What opens the stairs.** A grille closes the stairs up. A small sign shows what opens it: beat all foes, light the lamps, reach the switch, find the key, beat the captain. Treasure floors and gardens are always open. The stairs you came up close behind you: down is only a fall. After four minutes the stairs open by themselves. The menu has "Restart floor".

(The bosses in this table were the first plan. Since 1.2.0 all nine below the roof are our own: The Front Desk, Exact Change, The Cleaning Staff, The Reviewer, Mother Cluck, The Lift, Saturday Knight, The Head Chef, Count Taxula.)

**Random.** Each floor is checked before it is built: stairs and chests must be reachable (LAB: 40,000 floors, 300 of them drawn and looked at; two robot climbs of 100 floors on foot). Still to go into that check: grilles, goals, foes, and both states of the colour blocks. If a floor fails three times, a plain guard hall is built. Never the same shape twice in a row, at least eight plans per shape (today: about 22 pairs of shape and plan, five wall looks).

**The name is the tower.** The first tower carries your name, the next new file with that name gets LINK 2, then LINK 3 and so on (since 1.2.0). At the question of a new file X and Y choose another number, for instance a friend's. Same name and same version of the mod: same tower.

**Three ways to play.** At first only **Climb** is open. After your first loss also **Walk** (half the damage; out of hearts costs one floor). After the garden of floor 10 also **One Breath** (one life, no lift).

**Time (an estimate, the demo will show it):** about a minute a floor, about 14 minutes a block, 2 h 20 for all of it without losing, 2½ to 4 hours with.

## 3. The garden
![The garden on floor 10](docs/1-garden.png)

The boss breaks his platform while you fight; the squares break only at the rim. At the last blow the holes close and the winner is safe. Then grass, hedges, trees and flowers grow out of the spot where he died, in the same room without a reload. (LAB, with blows by a script, not by a player.)
- **Bed:** all hearts back. It also turns the light outside to morning or night.
- **Shop:** goods lie on the ground with their price. Also upgrades: sword reach, bag. No shields.
- **Balcony:** jump and dive home along your own tower.
- **Lift:** brings you from the lawn to any garden of this tower, and to the floor where you last fell.
- A hedge all round: you cannot fall out of a rest place. Nothing solid grows where you stand (LAB). Nothing but you lands in a garden.

## 4. The RPG part
![Numbers, life bars and levels](docs/7-fight.png)

**While you fight** (LAB): the number of every blow, life bars, an experience bar, a burst at LEVEL UP. One switch turns the numbers off.

**Levels** come from fighting. Every foe gives experience once. A pushed foe counts as beaten at once. About 25 levels; one level is about 10 percent more attack, one heart back, never a stop for a menu.

**Gifts.** After each of the 18 captains and bosses: choose 1 of 3 (the choice screen runs, LAB; the effects are to build). Always something you can see, at most six words: the third cut goes wide · the sword beam always works · spin while walking · mirror shield · shoulder charge · dash through foes · a decoy of yourself · cuts push twice as far · a caught fall when you are thrown over an edge · blessed pots · a heart for every elite foe · one more of the same, stronger.

**Certain, not luck:** one heart from every big boss (3 at the start, 12 at the end, 3 more to buy). A better sword after 20, 50 and 80, given right after the boss, and the two floors after it stay as easy as before so that you feel it.

**Treasure.** One tool per block in the great chest of the treasure floor; it opens extra treasure and is never needed for the way. One chest you see on the floor below and only the right drop reaches. One chest on legs that runs from you. At most four blue treasures per climb: they stay for ever.

**People.** At most four captives per climb. Everyone you free adds one thing to every garden and one light in the land below at night.

**Stays for ever:** freed people, blue treasures, best height, best time. **Belongs to one tower:** level, hearts, sword, gifts, tools, rupees, the lift.

## 5. The view
![Night on floor 29](docs/2-night.png)

- The land is the player's own Hyrule, drawn every frame in true perspective, with clouds, the tower's outer walls with windows, and the real floors below. (GAME)
- It sinks fast at first and slower higher up: about 8 percent a staircase at the bottom, about 1 percent at the top. On floor 1 the castle is almost as big as in the game.
- Cost on the development PC (Core Ultra 7 265F): 2 to 6 ms a frame, up to 16 in the great fall, one frame of up to 50 when a new floor is built and one of 125 at the start of the great fall (floors will be built beforehand).
- **Hour, weather, season from the world.** With Living World its clock, weather and seasons rule everything outside (GAME, Living World 2.0.0). Its clock normally stands still indoors; the tower lets it run on. Without it the tower has a day of its own.
- **The height decides how you see it.** Below about 30 rain and snow fall past you. 31 to 40 you are inside the clouds. Above that you look down on them; lightning glows under your feet, as one slow glow, softer with the game's own "Dim flashes".
- **Four moments belong to the story, whatever the clock says:** the dark minute at the start, sunset on 50, the Dark World on 51 to 60 (no weather there; light returns on 61), sunrise at the end.
- From below nobody sees the tower on the normal map. Its door stands on a lawn of our own that looks like the castle garden.
- To build: stars from 81, a calm view, a still picture, and a switch to the calm view on slow PCs.
- Best in wide. In 4:3 the land still fills about half of the picture at the stairs, never less than 46 percent.

## 6. Falling, losing, winning
- **A pit** costs one floor and no heart. You land on the nearest place to stand (LAB: up to 32 falls in a climb).
- **What falls, lands.** A foe you push over an edge stands one floor down (LAB as a picture; meeting him there is to build). Keys cannot fall.
- **Small foes never knock you over an edge.** Only bosses and your own feet do. After two falls from the same floor within a minute a rail rises, but never on captain and boss floors.
- **Fall off a boss platform:** he keeps his wounds, the squares are back when you return, no new heart below.
- **Out of hearts:** no game over. You fall past the floors you climbed into the last garden (before the first garden: onto the lawn), rupees raining around you, and wake with all hearts. (The fall: LAB.) Level, hearts, gifts and sword stay, the boss keeps all his wounds, the lift takes you straight back to the floor where you fell. Your rupees lie up there as a purse; lose again before you fetch it and it is gone.
- **Floor 50 is a first ending:** sunset, a short credit roll, your result. Then Agahnim's last spell turns all of Hyrule dark.
- **The Shadow.** From 52 somebody walks the floor you just left as you walked it (LAB). At 61 he looks up. At 71 he stands right below you. At 81 you hear steps, and see them. At 91 he is gone. On 100 he waits: first he repeats you, then he attacks with your own gifts, then the roof breaks. No life bar: every hit makes the sky lighter, the last one is the sunrise. Then you jump, and the fall is the credits. Later: a friend's hero as the last boss.

## 7. The curve (a first table; to be tested with real people)
| Block | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 |
|---|---|---|---|---|---|---|---|---|---|---|
| Your hearts | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 |
| Normal blow (hearts) | 1/2 | 1/2 | 1 | 1 | 1 | 1 1/2 | 1 1/2 | 2 | 2 | 2 1/2 |
| Heavy blow (hearts) | 1 | 1 1/2 | 1 1/2 | 2 | 2 | 2 1/2 | 3 | 3 | 3 1/2 | 4 |
| Foes on a floor | 3-6 | 3-6 | 5-8 | 5-8 | 5-8 | 6-9 | 6-9 | 7-10 | 7-10 | 7-10 |
| Kinds at once | 1-2 | 1-2 | 2-3 | 2-3 | 2-3 | 3 | 3 | 3-4 | 3-4 | 3-4 |

Hits a foe needs stay the same in every block: small 1, soldier 2-3, big 5; captains 8 rising to 12; bosses 12 rising to 18; the Shadow 20. Blind and Agahnim keep their own counting (nine hits; six to eight balls), the Armos Knights two each. Foes' health is set once per block, so you enter a block needing 3 hits for a soldier and leave it needing 2.

From floor to floor it gets harder by one more foe, one more kind or one tighter place, not by longer health bars. At most about ten foes move at once; five places stay free for the engine. Pots, coins and the one heart of a floor exist once per tower.

## 8. The original game stays as it is
- **The tower is played in a profile of its own** (in the launcher: Install, last line "A new profile"). The adventure's file, save states and achievements stay in the old profile. READ: the save memory and every save state hold all three files of a profile, so a separate file alone would not be enough. Started in a profile that already holds an adventure, the mod first shows one page that says so. Other mods must be put into the new profile too.
- Everything the mod switches is put back on every way out: door, travel by another mod, loaded state, reset, title. One exception: the engine call that lets bosses live in any room stays on until the program closes; it is made only when a climb starts, and there is a small engine fix for its one side effect (section 10).
- What stays for ever is kept twice (in the file and in the mod's settings). Nothing is written during a replay.
- Save states, autosave and replays hold no rooms of a mod. The seed, the floor and the climb are kept with the file, and the floor is built again from them. The climb saves itself on every staircase, in two copies. Quit on a floor and you are back at its stairs with the hearts you had. A loaded save state marks the climb "with help".
- The game's own 100 achievements can be switched off per file in the game's options. The mod only reads that switch and asks before it gives you the sword.
- The package holds no picture, sound or text from the game. Everything is made on the player's PC from the player's own game.

## 9. Together with other mods
| Mod | In the tower | State |
|---|---|---|
| Living World 2.0.0 | its day, night, weather and seasons over the land | GAME |
| Music Packs 1.2.1 | each block asks for its tune, the pack plays its own version | GAME, one pack, three tunes |
| [Cheats](https://github.com/rages4calm/Triforge-Cheats) (from the same maker) | **locked: no cheat works in the tower,** see below; everywhere else it works as before | its menu opened in the tower (GAME), the lock is to build |
| Enhanced Inventory 1.2.2 | the ring works; the hero page becomes one of its pages | ring GAME, page to build |
| Item & Map Checklist 1.1.0 | opens; does not count tower finds | opens GAME |
| Keybind Manager 0.4.2 | loads; the tower has no key of its own | GAME |
| Open Dungeons 2.0.17 | it changed the number of the room behind stairs and pits, so the first staircase led out of the tower; `RoomNumbers` puts it back. Its light works in here | stairs, pits and the great fall in the lab, two floors in the GAME |
| Randomizer | the tower needs a normal file (answer No to its question) | not tried yet |
| Link Sprite Swap, Keep The Shovel, Regeneration, Vertonung | probably fine | not tried yet |

The first six ran together in the real game without an error.

**No cheats in the tower.** People should enjoy the climb, so the Cheats mod does nothing in here.
- Every cheat goes through one check in that mod (READ: `Powers.Allowed`): the switches, the gifts, the items and the travel. One more condition there turns all of them off, and its menu says why.
- The two mods talk through a small shared note in memory, the way Cheats and the Keybind Manager already do: the tower writes "somebody is climbing", and Cheats answers "I know the lock".
- A Cheats without that answer (1.1.0 and older) does not get around it: then the tower stays shut and asks you to update Cheats or take it out.
- So a new version of Cheats has to come out together with the demo, or before it.
- Not possible: stopping somebody who changes the code and builds a version of his own.


## 10. Small changes in the engine that would help
Nothing is needed for the demo. Each would be a small pull request of its own, off unless a mod uses it:
1. Explosions show wrong pictures when a mod lets bosses live in any room. One line. Needed before the mod is released.
2. A boss beaten in a mod's own dungeon ends the program (READ). One line. There is a way round it.
3. A wish, not a need: "a mod's own run does not count" for the achievements.
4. Later: a room picture from a definition, open sides for a room, the land behind the room on the graphics card, save states that stop at the border of a mod's run (only then can a door lead into the tower from the normal adventure).

## 11. Whose trick is it
The open floor is Beardmo's trick: an empty tile with a picture behind it. What you see through it is our own: the land in true perspective, clouds, walls and the real floors below. Beardmo is named in the credits.

## 12. Versions
**Demo:** the opening fall · floors 1 to 11 · iron-ball captain on 5 · Moldorm on 10 with 8 hits, the breaking platform and the garden · bed and shop · levels, numbers, bars · six gifts · one chest that only a drop reaches · foes that land · out of hearts back to the garden · Living World outside · a view-point tour of floors 25, 35, 45, 55 and 100, with one star floor and one cloud floor to try.
**1.0:** 100 floors, ten tricks, 9 captains, 9 big bosses and the Shadow, 12 gifts in three steps, 4 captives, blue treasures.
**Later:** own bosses (a storm bird; a giant whose hand lies on the ledge seven floors before he climbs over the rim), tiles that flip light and dark world, a friend's hero as last boss, flags of friends on the floors where they fell, a door into the tower from the normal adventure.

## 13. Not tested yet, so nobody is surprised
Killing a boss with the real sword on the open platform · the gifts' effects · hero page, shop, bed, lift · saving · starting the tower's own file · weak PCs, Steam Deck, phones · LEVEL UP, Lanmolas, the losing fall and the wave in the real window (they ran in the lab) · the six mods that are not tried yet · the length of a climb with real players.
