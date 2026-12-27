# Hyrule Below

*(working title)*

A tower of 100 floors for [Triforge](https://github.com/Lejiww/Triforge), the PC port of *The Legend of Zelda: A Link to the Past*.

Every climb has new rooms. There is no black around them: you look down on the real Hyrule of your own game, and it sinks further below you with every staircase.

![Falling past all 100 floors, from night into morning, down to the castle lawn](docs/fall.webp)

> **Work in progress.** The first part is playable: the start on the roof, the fall, and the climb from floor 1 on, with captains, the first boss, the garden, levels, gifts and riddles. There is no download yet. What works and what is still to be built is listed [below](#what-works-today).

## The idea

You start on the roof, in the last dark minute before sunrise. A figure without a face knocks you off. You fall past all hundred floors and land on the castle lawn. The door is open. Climb back up.

**Up is stairs, and the land sinks. Down is a fall, and the land comes back.**

- **Ten blocks of ten floors.** Each has its own look and its own trick: holes, crumbling floors, stars that swap floor and sky, clouds that carry you, open edges, and more.
- **A captain on every 5th floor, a big boss on every 10th.** The boss breaks the platform while you fight.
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
| ![A fight with numbers and levels](docs/7-fight.png) Push a soldier over the edge and he lands one floor down | ![Moldorm breaks the platform](docs/8-boss.png) Moldorm, and the first square that broke away |
| ![The roof at night](docs/12-roof.png) Floor 100: the roof, in the last dark minute before sunrise | ![Falling at sunrise](docs/11-fall.png) The way down: all hundred floors are really there |
| ![A dark figure one floor below](docs/9-somebody-below.png) Somebody walks where you walked a minute ago | ![The Dark World below](docs/10-dark-world.png) Floor 51: a wave runs over the land, and light turns to dark |

## What works today

| Works | Still to be built |
|---|---|
| A new game file asks which game you want; the climb is saved at every floor and goes on after a restart | Crumbling floors, belts, fire to carry, ice and the other blocks' own tricks |
| The roof with the chicken, the fall past all hundred floors, the castle lawn | The other bosses (Moldorm stands in for them now), the captains above floor 45, the last fight |
| Random floors with 38 kinds of rooms, foes that fit the floor, chests, pots, treasure floors | The story's four moments |
| What opens the stairs: foes, plates, lamps, keys, and three riddles between two floors | More riddles, new ones for each block |
| Captains on 5 and 15, Moldorm on a platform that breaks away | Slower PCs, a still picture for the land |
| Levels, damage numbers, one gift of three, the hero's page (hold Select) | Prices and difficulty after real people have played it |
| The garden: bed, shop, lift, balcony. Losing: a fall, and your purse stays up there | |
| The land below in true perspective, with the hour, weather and season of Living World | |

Played from floor 1 to 10 by a robot with the real sword in several towers, without a window. In the real game: the start, the fall, the first floors, the captain, Moldorm, the garden, floors 11 to 13 and a restart. Not tried yet: a whole climb by a person, the sound, a controller.

## The way from here

1. **The idea and the view:** this repository today.
2. **A demo to play:** the first eleven floors, with one captain, one boss, one garden, levels and gifts. It runs; now it is played and tuned.
3. **The whole tower.**
4. **A trailer,** once everything works.

## Build it yourself

You need Windows, the [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) and Triforge installed with your own copy of the game added.

```
dotnet build HyruleBelow.csproj -c Release
```

The first time, a window asks where Triforge is. Start Triforge from this folder, make a new game file and choose the tower. How the code is laid out is in [ARCHITECTURE.md](ARCHITECTURE.md), the test tools are in [tools/README.md](tools/README.md).

## Thanks

- **Lejiww** for Triforge and its modding tools.
- **Beardmo** for the trick behind an open floor: an empty tile with a picture behind it. What you see through it here is this mod's own.

## License

The mod is under the [MIT License](LICENSE). The build files come from Triforge's mod template, by Lejiww: see [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt).

This is a fan-made mod. It is not made or approved by Nintendo or by Triforge's author. It holds no game files: no ROM, and nothing taken from one. The pictures in `docs` are screenshots of the running prototype; the land and the rooms in them are drawn on the player's PC from the player's own copy of the game.
