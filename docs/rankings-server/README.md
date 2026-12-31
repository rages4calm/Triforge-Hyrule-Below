# The server of the online rankings

- `lib.php`, `view.php`, `admin.php` lie outside the public folder, in `~/hyrule-rankings`, with the database (SQLite).
- `public-api.php` takes messages from the mod, `public-page.php` puts the boards into the wiki's page. The wiki's `build.py` puts both into the site as `hyrule-below/rankings-api.php` and `rankings.php`; `folder.htaccess` shows the second one at `rankings.html`.
- `python test/attack.py`: starts it on this PC and attacks it (types, sizes, injection, scripts in names, other players' tickets, times nobody can play, floods, 640 messages at once).
- `php admin.php list | hide RUN | show RUN | ban TAG | unban TAG | mods | fair ID | unfair ID | oldest VERSION | close | open`, over SSH only. There is no admin page on the web, so there is no password to guess. A file named `closed` switches the endpoint off.

`mods` lists what the players who turned "Show my mods" on play with. A mod marked NEW is on no list yet: its climbs stand on the board "With other mods", and `fair ID` moves them to the ordinary one. The mod itself has the same list (`src/Parts/Ranks.Mods.cs`): bring both up to date with the next version.

`oldest 1.4.1` refuses new climbs of older versions of the mod: 1.4.0 does not look at other mods at all. Its players read "Not ranked: the server did not take it."; from 1.4.1 on the mod says that it is too old and asks for the update. Climbs that have begun go on; `oldest 0` takes it back.

**Order:** this server goes online before a version of the mod that has "Show my mods". The older server does not know `mods` and would put such a climb on the ordinary board.

What it cannot do: prove that a run is real. The mod runs on the player's PC and its source is open. The server sees when a run began and how long it really took, checks the order and the times, and keeps the rest for Crono's eye.

**SQLite:** the web host has 3.7.17 (2013). No `pragma_...()` tables, `WITH`, `ON CONFLICT ... DO UPDATE`, window functions, `RETURNING` or `DROP COLUMN`. A test on a newer one does not notice.
