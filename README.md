# Hyrule Below

A tower of 100 floors for [Triforge](https://github.com/Lejiww/Triforge), the PC port of *The Legend of Zelda: A Link to the Past*.

Every climb has new rooms. There is no black around them: you look down on the real Hyrule of your own game, and it sinks further below you with every staircase.

![Falling past all 100 floors, from night into morning, down to the castle lawn](docs/fall.webp)

> **Beta.** All 100 floors are built and can be played. A test robot has been through every floor of one tower, in several stretches and with its hearts kept full. No person has made a whole climb yet. If something is too hard, too easy or broken, please [open an issue](https://github.com/rages4calm/Triforge-Hyrule-Below/issues).

## Install

In the Triforge launcher, open **Browse** and pick Hyrule Below. (Or download `HyruleBelow-0.9.3.tfmod` from the [releases](https://github.com/rages4calm/Triforge-Hyrule-Below/releases) and add it there.) Then start a **new game file**: it asks whether you want the tower or the normal adventure. Your other files stay as they are.

**Good with it:** Living World, for day, night, weather and seasons outside the tower. The Cheats mod can stay on from version 1.2.0: no cheat works in the tower.

## The idea

You start on the roof, in the last dark minute before sunrise. A figure without a face knocks you off. You fall past all hundred floors and land on the castle lawn. The door is open. Climb back up.

**Up is stairs, and the land sinks. Down is a fall, and the land comes back.**

- **Ten blocks of ten floors.** Each has its own look. Floors crumble, stars swap floor and sky, bells call a cloud that carries you, and wind pushes you towards an open edge. From floor 51 the tower mixes them.
- **A captain on every 5th floor, a big boss on every 10th.** Each big boss fights in a new way, and most of them break the platform while you stand on it.
- **A garden grows where the boss died.** That is the rest area: a bed, a shop, upgrades.
- **An RPG.** Damage numbers, life bars, levels, treasure, better swords, and one gift of three after every boss.
- **Losing costs a fall and your purse,** not your level.
- **Somebody climbs below you.** From floor 52 a dark figure walks the floor you just left, step for step as you walked it.
- **Outside the day goes on.** With the Living World mod its day, night, weather and seasons are over the land, never in the rooms.
- **Your adventure is never touched.** A new game file asks: the tower, or the normal adventure? The normal adventure plays exactly as without the mod.
- **No cheats in here.** The [Cheats](https://github.com/rages4calm/Triforge-Cheats) mod, from the same maker, will not work in the tower.

The whole design is in [DESIGN.md](DESIGN.md).

## Pictures

| | |
|---|---|
| ![A garden high above the castle](docs/1-garden.png) A garden grown where the boss of floor 10 fell | ![Night on floor 29](docs/2-night.png) Night: the windows of the floors below are lit |
| ![Winter on floor 26](docs/3-winter.png) Another tower, in winter | ![Floor 97](docs/4-above-the-clouds.png) Floor 97, above the clouds |
| ![A star floor](docs/5-star-floor.png) One step on the star, and floor and sky change places | ![A cloud as a bridge](docs/6-cloud-bridge.png) Ring the bell, and a cloud carries you across |
| ![Blind in the dark](docs/14-blind.png) Floor 70: light a lamp, or Blind will not feel your sword | ![Wind on floor 43](docs/13-wind.png) Floor 43: no walls, and the wind pushes |
| ![A fight with numbers and levels](docs/7-fight.png) Push a soldier over the edge and he lands one floor down | ![Arrghus lands](docs/8-boss.png) Floor 60: Arrghus lands, and the floor under him goes |
| ![The roof at night](docs/12-roof.png) Floor 100: the roof, in the last dark minute before sunrise | ![Falling at sunrise](docs/11-fall.png) The way down: all hundred floors are really there |
| ![A dark figure one floor below](docs/9-somebody-below.png) Somebody walks where you walked a minute ago | ![The Dark World below](docs/10-dark-world.png) Floor 51: a wave runs over the land, and light turns to dark |

## What is in it

- The roof, the fall past all hundred floors, and the castle lawn.
- 100 random floors, with foes that fit them, chests, pots and treasure floors.
- Four tricks of the floor (crumbling stone, stars, clouds, wind), each with its own riddle, and three riddles between two floors.
- Captains on every 5th floor. Bosses: Moldorm (on floors 10 and 30), Lanmolas, Helmasaur King, Agahnim, Arrghus, Blind, Kholdstare, Vitreous, and somebody on the roof.
- Levels, one gift of three after a boss, gardens with a bed, a shop and a lift, and the hero's page (hold Select).
- Two endings, one halfway and one at the top.
- The climb is saved at every floor. Save states work too.

## Tested, and not yet

**Tested on Windows with Triforge 1.0.5 and Living World:** the plans of 1000 floors, a robot with a real sword on every floor of one tower and on many of others, every boss from the first to the last blow, and the start, the fall, several floors and all the bosses' looks in the real game.

**Not yet:** a whole climb by a person, how hard it feels, the sound, a controller, slower PCs, the Steam Deck, and Linux. It is for one player.

## Build it yourself

You need Windows, the [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) and Triforge installed with your own copy of the game added.

```
dotnet publish -p:PublishProfile=Triforge
```

The first time, a window asks where Triforge is. The mod's file is then in `.triforge\Packages`. How the code is laid out is in [ARCHITECTURE.md](ARCHITECTURE.md), the test tools are in [tools/README.md](tools/README.md).

## Thanks

- **Lejiww** for Triforge and its modding tools.
- **Beardmo** for the trick behind an open floor: an empty tile with a picture behind it. What you see through it here is this mod's own.

## License

The mod is under the [MIT License](LICENSE). The build files come from Triforge's mod template, by Lejiww: see [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt).

This is a fan-made mod. It is not made or approved by Nintendo or by Triforge's author. It holds no game files: no ROM, and nothing taken from one. The pictures in `docs` are screenshots of the running mod; the land and the rooms in them are drawn on the player's PC from the player's own copy of the game.
