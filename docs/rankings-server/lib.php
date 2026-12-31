<?php
// The online rankings of Hyrule Below. This file and the database lie OUTSIDE the public folder (~/hyrule-rankings);
// rankings-api.php takes results from the mod, rankings.php shows them inside the wiki's own page.
//
// What is kept of a player: a hash of a random key his copy of the mod made up, the name of his game file, his results.
// No address, no account, no e-mail. For the limits a network address is hashed with a secret of the day and gone within two days.
declare(strict_types=1);

const MODES = ['day', 'rush'];
const BOSSES = [10 => 'The Front Desk', 20 => 'Exact Change', 30 => 'The Cleaning Staff', 40 => 'The Reviewer', 50 => 'Mother Cluck',
    60 => 'The Lift', 70 => 'Saturday Knight', 80 => 'The Head Chef', 90 => 'Count Taxula', 100 => 'The roof'];
const GIFTS = ['wide' => 'Wide cut', 'beam' => 'Sword beam', 'spin' => 'Whirl', 'push' => 'Big push', 'dash' => 'No brakes', 'catch' => 'Not today', 'decoy' => 'Decoy', 'orbit' => 'Night light', 'boom' => 'Loud exit', 'frost' => 'Cold steel', 'anger' => 'Bad mood', 'magnet' => 'Magnet', 'breath' => 'Deep breath', 'ears' => 'Good ears', 'pass' => 'Backstage pass', 'proud' => 'Show-off', 'guard' => 'Bodyguard', 'leech' => 'Second helping'];
const FASTEST = 8;              // the game's own fast-forward, at most: so much shorter may the real time be
const LONGEST = 60 * 3600 * 200; // 200 hours, in frames
const SHOWN = 100;

// mods that change no fight, as in src/Parts/Ranks.Mods.cs; more of them: admin.php fair ID
const FAIR = ['Cheats', 'DynamicControllerPrompts', 'EnhancedInventory', 'ItemMapChecklist', 'KeybindManager', 'LinkSpriteSwap', 'LivingWorld', 'MoonlitVoices', 'MusicPacks', 'OpenDungeons', 'SNITracker', 'SpatialAudio', 'StartMenuBelow', 'TurtleRockFluteWarp', 'Vertonung'];

// the mod browser's own list: which packages there are, with the checksum of each. A climb counts only with mods from there, unchanged.
const CATALOGUE = 'https://raw.githubusercontent.com/Lejiww/Triforge-mods/main/index.json';
const FRESH = 300;              // seconds until it is asked for again
const BLOCKED = ['CharacterWeapons'];   // on no board, from the beginning; later ones: admin.php block ID, unblock ID

final class Refused extends Exception {}

final class Rankings
{
    private PDO $db;

    public function __construct(private string $home, private ?int $now = null)
    {
        $new = !is_file("$home/rankings.sqlite");
        $this->db = new PDO("sqlite:$home/rankings.sqlite", null, null, [PDO::ATTR_ERRMODE => PDO::ERRMODE_EXCEPTION, PDO::ATTR_DEFAULT_FETCH_MODE => PDO::FETCH_ASSOC, PDO::ATTR_TIMEOUT => 4]);
        if ($new) {
            chmod("$home/rankings.sqlite", 0600);
        }
        $this->db->exec('CREATE TABLE IF NOT EXISTS players(id INTEGER PRIMARY KEY, keyhash TEXT NOT NULL UNIQUE, tag TEXT NOT NULL UNIQUE, name TEXT NOT NULL, made INTEGER NOT NULL, banned INTEGER NOT NULL DEFAULT 0)');
        $this->db->exec('CREATE TABLE IF NOT EXISTS runs(id INTEGER PRIMARY KEY, ticket TEXT NOT NULL UNIQUE, player INTEGER NOT NULL, mode TEXT NOT NULL, day INTEGER NOT NULL, made INTEGER NOT NULL, seen INTEGER NOT NULL,
            frames0 INTEGER NOT NULL, floor INTEGER NOT NULL DEFAULT 0, frames INTEGER NOT NULL DEFAULT 0, won INTEGER NOT NULL DEFAULT 0, falls INTEGER NOT NULL DEFAULT 0, losses INTEGER NOT NULL DEFAULT 0,
            level INTEGER NOT NULL DEFAULT 1, foes INTEGER NOT NULL DEFAULT 0, gifts TEXT NOT NULL DEFAULT \'\', splits TEXT NOT NULL DEFAULT \'\', marks TEXT NOT NULL DEFAULT \'{}\', version TEXT NOT NULL, hidden INTEGER NOT NULL DEFAULT 0)');
        $this->db->exec('CREATE INDEX IF NOT EXISTS runs_board ON runs(mode, day, floor)');
        $this->db->exec('CREATE INDEX IF NOT EXISTS runs_player ON runs(player)');
        // (since "Show my mods": 'LivingWorld 2.2.2,Other 1.0.0'; empty: he does not tell)
        if (!in_array('mods', $this->ask('PRAGMA table_info(runs)')->fetchAll(PDO::FETCH_COLUMN, 1), true)) {
            try {
                $this->db->exec('ALTER TABLE runs ADD COLUMN mods TEXT NOT NULL DEFAULT \'\'');
            } catch (PDOException $e) {
                if (!str_contains($e->getMessage(), 'duplicate column')) {     // (another visitor was first)
                    throw $e;
                }
            }
        }
        $this->db->exec('CREATE TABLE IF NOT EXISTS fair(id TEXT PRIMARY KEY COLLATE NOCASE)');
        if (!$this->ask('SELECT 1 FROM sqlite_master WHERE type = \'table\' AND name = \'blocked\'')->fetchColumn()) {
            $this->db->exec('CREATE TABLE IF NOT EXISTS blocked(id TEXT PRIMARY KEY COLLATE NOCASE)');
            foreach (BLOCKED as $id) {
                $this->block($id, true);
            }
        }
        $this->db->exec('CREATE TABLE IF NOT EXISTS limits(who TEXT NOT NULL, hour INTEGER NOT NULL, n INTEGER NOT NULL, PRIMARY KEY(who, hour))');
    }

    public function now(): int { return $this->now ?? time(); }

    private function ask(string $sql, array $with = []): PDOStatement
    {
        $s = $this->db->prepare($sql);
        foreach ($with as $k => $v) {
            $s->bindValue($k + 1, $v, is_int($v) ? PDO::PARAM_INT : PDO::PARAM_STR);
        }
        $s->execute();
        return $s;
    }

    // ---------------------------------------------------------------- from the mod

    /** One message of the mod. Throws Refused with a short word. */
    public function take(array $m, string $address): array
    {
        if (($m['do'] ?? null) === 'mods') {
            $this->catalogue(true);                               // (before the database is held: another server is asked)
        }
        $this->db->exec('BEGIN IMMEDIATE');
        try {
            $from = $this->mask($address);
            $this->limit("$from all", 600);
            $out = match ($m['do'] ?? null) {
                'start' => $this->start($m, $from),
                'result' => $this->result($m),
                'forget' => $this->forget($m),
                'mods' => $this->list(),
                default => throw new Refused('what'),
            };
            $this->db->exec('COMMIT');
            return $out;
        } catch (Refused $e) {
            $this->db->exec('COMMIT');       // (the limits count refused ones, too; nothing else was written before a refusal)
            throw $e;
        } catch (Throwable $e) {
            $this->db->exec('ROLLBACK');
            throw $e;
        }
    }

    private function mask(string $address): string
    {
        // (of an IPv6 address the network: one house has very many)
        $bytes = @inet_pton($address);
        if (is_string($bytes) && strlen($bytes) === 16) {
            $address = bin2hex(substr($bytes, 0, 8));
        }
        $today = gmdate('Ymd', $this->now());
        $file = "{$this->home}/salt.json";
        $salt = is_file($file) ? json_decode((string)file_get_contents($file), true) : null;
        if (!is_array($salt) || ($salt['day'] ?? '') !== $today) {
            $salt = ['day' => $today, 'salt' => bin2hex(random_bytes(16))];
            file_put_contents($file, json_encode($salt), LOCK_EX);
            chmod($file, 0600);
        }
        return substr(hash_hmac('sha256', $address, $salt['salt']), 0, 20);
    }

    private function limit(string $who, int $most): void
    {
        $hour = intdiv($this->now(), 3600);
        $this->ask('INSERT OR IGNORE INTO limits(who, hour, n) VALUES(?, ?, 0)', [$who, $hour]);
        $this->ask('UPDATE limits SET n = n + 1 WHERE who = ? AND hour = ?', [$who, $hour]);
        if ((int)$this->ask('SELECT n FROM limits WHERE who = ? AND hour = ?', [$who, $hour])->fetchColumn() > $most) {
            throw new Refused('slow down');
        }
    }

    private static function number(array $m, string $name, int $low, int $high): int
    {
        $v = $m[$name] ?? null;
        if (!is_int($v) || $v < $low || $v > $high) {
            throw new Refused($name);
        }
        return $v;
    }

    private static function secret(array $m, string $name): string
    {
        $v = $m[$name] ?? null;
        if (!is_string($v) || !preg_match('/\A[0-9a-f]{64}\z/', $v)) {
            throw new Refused($name);
        }
        return hash('sha256', $v);
    }

    /** Letters, numbers and a few signs; everything else, and what nobody wants to read, becomes LINK. */
    public static function name(mixed $name): string
    {
        $name = is_string($name) && strlen($name) <= 60 && preg_match('//u', $name) ? trim($name) : '';
        if (!preg_match('/\A[A-Za-z0-9\p{Hiragana}\p{Katakana}\p{Han}ー .,!?-]{1,12}\z/u', $name) || !preg_match('/[\p{L}\p{N}]/u', $name)) {
            return 'LINK';
        }
        return self::rude($name) ? 'LINK' : $name;
    }

    public static function rude(string $text): bool
    {
        $plain = strtr(preg_replace('/[^a-z0-9]/', '', strtolower($text)), ['0' => 'o', '1' => 'i', '3' => 'e', '4' => 'a', '5' => 's', '7' => 't']);
        foreach (['fuck', 'shit', 'cunt', 'nigg', 'nigr', 'fagg', 'fag', 'rape', 'hitler', 'nazi', 'whore', 'slut', 'bitch', 'dick', 'cock', 'penis', 'pussy', 'porn', 'kike', 'spic', 'retard'] as $bad) {
            if (str_contains($plain, $bad)) {
                return true;
            }
        }
        return false;
    }

    private static function version(array $m): string
    {
        $v = $m['version'] ?? null;
        return is_string($v) && preg_match('/\A\d{1,3}\.\d{1,3}\.\d{1,3}\z/', $v) ? $v : throw new Refused('version');
    }

    public static function date(int $time): int { return (int)gmdate('Ymd', $time); }

    /** A run begins: the server writes down when. */
    private function start(array $m, string $from): array
    {
        $key = self::secret($m, 'key');
        $mode = in_array($m['mode'] ?? null, MODES, true) ? $m['mode'] : throw new Refused('mode');
        $version = self::version($m);
        $oldest = is_file("{$this->home}/oldest") ? trim((string)file_get_contents("{$this->home}/oldest")) : '';
        if ($oldest !== '' && version_compare($version, $oldest, '<')) {
            throw new Refused('old');
        }
        $frames = self::number($m, 'frames', 0, $mode === 'rush' ? 0 : 60 * 3600 * 12);
        self::number($m, 'floor', 0, 9);                          // (whoever comes later was not watched from the beginning)
        $day = 0;
        if ($mode === 'day') {
            $day = self::number($m, 'day', 20260101, 29991231);
            $now = $this->now();
            // (an hour each way: a climb begun just before midnight, a clock that is a little wrong)
            if (!in_array($day, [self::date($now - 3600), self::date($now), self::date($now + 3600)], true)) {
                throw new Refused('day');
            }
        }
        $this->limit("$from start", 40);
        $this->limit('all start', 3000);
        if (filesize("{$this->home}/rankings.sqlite") > 200_000_000) {
            throw new Refused('full');
        }
        $player = $this->ask('SELECT * FROM players WHERE keyhash = ?', [$key])->fetch();
        if (!$player) {
            $this->limit("$from new", 10);
            $this->ask('INSERT INTO players(keyhash, tag, name, made) VALUES(?, ?, ?, ?)', [$key, bin2hex(random_bytes(4)), self::name($m['name'] ?? null), $this->now()]);
            $player = $this->ask('SELECT * FROM players WHERE keyhash = ?', [$key])->fetch();
        } elseif ($player['banned']) {
            throw new Refused('banned');
        }
        $ticket = bin2hex(random_bytes(32));
        $this->ask('INSERT INTO runs(ticket, player, mode, day, made, seen, frames0, frames, version) VALUES(?, ?, ?, ?, ?, ?, ?, ?, ?)',
            [hash('sha256', $ticket), (int)$player['id'], $mode, $day, $this->now(), $this->now(), $frames, $frames, $version]);
        if (random_int(1, 40) === 1) {
            $this->tidy();
        }
        return ['ok' => true, 'ticket' => $ticket];
    }

    /** How far this run is. Everything is told each time, so a message that got lost does no harm. */
    private function result(array $m): array
    {
        $run = $this->ask('SELECT r.*, p.banned FROM runs r JOIN players p ON p.id = r.player WHERE r.ticket = ? AND p.keyhash = ?', [self::secret($m, 'ticket'), self::secret($m, 'key')])->fetch();
        if (!$run || $run['banned']) {
            throw new Refused('ticket');
        }
        if ($run['won']) {
            return $this->place($run);                            // (it is finished: nothing changes any more)
        }
        $now = $this->now();
        $frames = self::number($m, 'frames', 0, LONGEST);
        $at = self::number($m, 'at', 0, LONGEST);
        $falls = max(self::number($m, 'falls', 0, 9999), (int)$run['falls']);
        $losses = max(self::number($m, 'losses', 0, 9999), (int)$run['losses']);
        $level = self::number($m, 'level', 1, 200);
        $foes = self::number($m, 'foes', 0, 20000);
        $floor = self::number($m, 'floor', 0, 100);
        $won = ($m['won'] ?? null) === true;
        $gifts = self::gifts($m['gifts'] ?? null);
        $mods = self::mods($m['mods'] ?? [], $run['mods']);
        if ($this->barred($mods)) {
            throw new Refused('mod');
        }
        $marks = json_decode($run['marks'], true) ?: [];
        $splits = '';
        if ($run['mode'] === 'rush') {
            $times = $m['splits'] ?? null;
            if (!is_array($times) || !array_is_list($times) || count($times) !== 10) {
                throw new Refused('splits');
            }
            $before = $run['splits'] === '' ? array_fill(0, 10, 0) : array_map('intval', explode(',', $run['splits']));
            $open = false;
            foreach ($times as $k => $t) {
                // (a beaten boss keeps his time; the ten come one after the other; nobody is beaten in a second)
                if (!is_int($t) || $t < 0 || $t > LONGEST || $open && $t > 0 || $t > 0 && $t < 60) {
                    throw new Refused('splits');
                }
                $open = $open || $t === 0;
            }
            foreach ($before as $k => $t) {
                $times[$k] = $t ?: $times[$k];                    // (after a crash he may meet one again: the first time stays)
            }
            $done = count(array_filter($times));
            if (array_sum($times) > $frames || $won && $done !== 10 || $floor > 10 * min(10, $done + 1)) {
                throw new Refused('splits');
            }
            $won = $done === 10;
            $floor = $done * 10;
            $splits = implode(',', $times);
        } else {
            if ($now > strtotime($run['day'] . ' 00:00:00 UTC') + 2 * 86400) {
                throw new Refused('closed');
            }
            // (a second and a half for a floor and ten minutes for a whole tower: nobody is so fast)
            if ($at > $frames || $at < ($floor - 1) * 90 || $won && ($floor !== 100 || $frames < 36000)) {
                throw new Refused('too fast');
            }
        }
        // after a crash an older save goes on: until he is as far again there is nothing new
        if ($frames < $run['frames'] || $floor < $run['floor']) {
            return $this->place($run);
        }
        // what he played since the beginning must have taken its time here, too
        if (($frames - $run['frames0']) / 60 / FASTEST > $now - $run['made'] + 5) {
            throw new Refused('clock');
        }
        if ($floor > $run['floor']) {
            $marks[(string)$floor] = $run['mode'] === 'day' ? $at : $frames;
        }
        $this->ask('UPDATE runs SET seen = ?, floor = ?, frames = ?, won = ?, falls = ?, losses = ?, level = ?, foes = ?, gifts = ?, splits = ?, marks = ?, version = ?, mods = ? WHERE id = ?',
            [$now, $floor, $frames, (int)$won, $falls, $losses, $level, $foes, $gifts, $splits, json_encode((object)$marks), self::version($m), $mods, (int)$run['id']]);
        $run['mods'] = $mods;
        $this->ask('UPDATE players SET name = ? WHERE id = ?', [self::name($m['name'] ?? null), (int)$run['player']]);
        return $this->place($run);
    }

    private static function gifts(mixed $gifts): string
    {
        if (!is_array($gifts) || !array_is_list($gifts) || count($gifts) > 120) {
            throw new Refused('gifts');
        }
        $known = array_filter($gifts, fn($g) => is_string($g) && isset(GIFTS[$g]));
        $n = array_count_values($known);
        return implode(',', array_map(fn($g) => $g . ':' . min(3, $n[$g]), array_keys($n)));
    }

    /** Those told now and those told before: one that ran in half of the climb stays. */
    private static function mods(mixed $mods, string $before): string
    {
        if (!is_array($mods) || !array_is_list($mods) || count($mods) > 24) {
            throw new Refused('mods');
        }
        $all = [];
        foreach ([...array_filter(explode(',', $before)), ...$mods] as $mod) {
            if (!is_string($mod) || !preg_match('/\A([A-Za-z][A-Za-z0-9_]{0,63}) \d{1,3}\.\d{1,3}\.\d{1,3}\z/', $mod, $part)) {
                throw new Refused('mods');
            }
            $all[strtolower($part[1])] = $mod;
        }
        return implode(',', array_slice($all, 0, 60));
    }

    // ---------------------------------------------------------------- the mod browser's list

    private ?array $catalogue = null;

    /** What the mod browser has: id in small letters => [id, version => the first 16 letters of its package's checksum]. Null: never seen. */
    private function catalogue(bool $ask = false): ?array
    {
        $file = "{$this->home}/mods.json";
        if ($ask && (!is_file($file) || filemtime($file) < $this->now() - FRESH) && ($lock = fopen("{$this->home}/mods.lock", 'c'))) {
            if (flock($lock, LOCK_EX | LOCK_NB)) {                // (one visitor asks, the others take what there is)
                $new = self::understood(self::fetched(getenv('RANKINGS_CATALOGUE') ?: CATALOGUE));
                if ($new !== null) {
                    file_put_contents("$file.new", json_encode($new), LOCK_EX);
                    chmod("$file.new", 0600);
                    rename("$file.new", $file);
                    $this->catalogue = null;
                } elseif (is_file($file)) {
                    touch($file);                                 // (the last good one stays; the next try is after a while)
                }
                clearstatcache();
                flock($lock, LOCK_UN);
            }
            fclose($lock);
        }
        return $this->catalogue ??= is_file($file) ? json_decode((string)file_get_contents($file), true) : null;
    }

    private static function fetched(string $where): string
    {
        if (!str_starts_with($where, 'https://')) {
            return (string)@file_get_contents($where);            // (the tests have a file)
        }
        $c = curl_init($where);
        curl_setopt_array($c, [CURLOPT_RETURNTRANSFER => true, CURLOPT_CONNECTTIMEOUT => 3, CURLOPT_TIMEOUT => 6, CURLOPT_FOLLOWLOCATION => false, CURLOPT_PROTOCOLS => CURLPROTO_HTTPS, CURLOPT_USERAGENT => 'hyrule-rankings',
            CURLOPT_NOPROGRESS => false, CURLOPT_PROGRESSFUNCTION => static fn($c, $all, $now) => (int)($now > 5_000_000)]);
        $text = curl_exec($c);
        return is_string($text) && curl_getinfo($c, CURLINFO_RESPONSE_CODE) === 200 ? $text : '';
    }

    private static function understood(string $text): ?array
    {
        $out = [];
        $all = json_decode($text, true, 12);
        foreach (is_array($all) && is_array($all['mods'] ?? null) ? $all['mods'] : [] as $mod) {
            $id = $mod['id'] ?? null;
            if (!is_string($id) || !preg_match('/\A[A-Za-z][A-Za-z0-9_]{0,63}\z/', $id)) {
                continue;
            }
            foreach (is_array($mod['versions'] ?? null) ? $mod['versions'] : [] as $v) {
                if (is_string($v['version'] ?? null) && is_string($v['sha256'] ?? null) && preg_match('/\A[0-9a-fA-F]{64}\z/', $v['sha256'])) {
                    $out[strtolower($id)]['id'] = $id;
                    $out[strtolower($id)]['v'][$v['version']] = strtolower(substr($v['sha256'], 0, 16));
                }
            }
        }
        return isset($out['hyrulebelow']) ? $out : null;          // (without our own mod it is not the list)
    }

    /** For the mod: each mod of the browser => [1: changes no fight, the checksums]. What is blocked is not in it. */
    private function list(): array
    {
        $out = [];
        foreach ($this->catalogue() ?? throw new RuntimeException('no list of mods yet') as $key => $mod) {
            if (!$this->blocked($key)) {
                $out[$mod['id']] = [(int)($key === 'hyrulebelow' || !$this->modded(['mods' => $mod['id'] . ' 0.0.0'])), ...array_values($mod['v'])];
            }
        }
        return ['ok' => true, 'mods' => $out];
    }

    private ?array $blocked = null;

    private function blocked(string $id): bool
    {
        $this->blocked ??= array_flip(array_map('strtolower', $this->ask('SELECT id FROM blocked')->fetchAll(PDO::FETCH_COLUMN)));
        return isset($this->blocked[strtolower($id)]);
    }

    /** One of these mods is blocked, or the mod browser does not have it in this version. */
    private function barred(string $mods): bool
    {
        $there = $this->catalogue();
        foreach (array_filter(explode(',', $mods)) as $mod) {
            [$id, $version] = explode(' ', $mod);
            if ($this->blocked($id) || $there !== null && !isset($there[strtolower($id)]['v'][$version])) {
                return true;
            }
        }
        return false;
    }

    private function withBlocked(array $run): bool
    {
        return (bool)array_filter(explode(',', $run['mods']), fn($mod) => $mod !== '' && $this->blocked(explode(' ', $mod)[0]));
    }

    private ?array $fair = null;

    /** A mod that may change the fights ran in it: it belongs on the board with mods. */
    public function modded(array $run): bool
    {
        $this->fair ??= array_flip(array_map('strtolower', [...FAIR, ...$this->ask('SELECT id FROM fair')->fetchAll(PDO::FETCH_COLUMN)]));
        foreach (array_filter(explode(',', $run['mods'])) as $mod) {
            if (!isset($this->fair[strtolower(explode(' ', $mod)[0])])) {
                return true;
            }
        }
        return false;
    }

    private function place(array $run): array
    {
        $board = $run['mode'] === 'day' ? $this->day((int)$run['day'], $this->modded($run)) : $this->rush($this->modded($run));
        foreach ($board as $k => $r) {
            if ($r['player'] === $run['player']) {
                return ['ok' => true, 'rank' => $k + 1, 'of' => count($board)];
            }
        }
        return ['ok' => true, 'rank' => 0, 'of' => count($board)];
    }

    private function forget(array $m): array
    {
        $id = $this->ask('SELECT id FROM players WHERE keyhash = ? AND banned = 0', [self::secret($m, 'key')])->fetchColumn();
        if ($id !== false) {
            $this->remove((int)$id);
        }
        return ['ok' => true];
    }

    public function remove(int $player): void
    {
        $this->ask('DELETE FROM runs WHERE player = ?', [$player]);
        $this->ask('DELETE FROM players WHERE id = ?', [$player]);
        array_map('unlink', glob("{$this->home}/cache/*.html") ?: []);
    }

    private function tidy(): void
    {
        $now = $this->now();
        $this->ask('DELETE FROM limits WHERE hour < ?', [intdiv($now, 3600) - 24]);
        $this->ask('DELETE FROM runs WHERE seen < ? AND (floor = 0 OR mode = \'rush\' AND won = 0)', [$now - 3 * 86400]);
        $this->ask('DELETE FROM players WHERE banned = 0 AND made < ? AND id NOT IN (SELECT player FROM runs)', [$now - 3 * 86400]);
    }

    // ---------------------------------------------------------------- the boards

    // the first run of each player in a sorted list
    private static function best(array $runs): array
    {
        $out = $tries = [];
        foreach ($runs as $r) {
            $tries[$r['player']] = ($tries[$r['player']] ?? 0) + 1;
            $out[$r['player']] ??= $r;
        }
        return array_map(fn($r) => $r + ['tries' => $tries[$r['player']]], array_values($out));
    }

    public function day(int $day, bool $modded = false): array
    {
        $runs = $this->ask('SELECT r.*, p.name, p.tag FROM runs r JOIN players p ON p.id = r.player WHERE r.mode = \'day\' AND r.day = ? AND r.floor > 0 AND r.hidden = 0 AND p.banned = 0', [$day])->fetchAll();
        $runs = array_values(array_filter($runs, fn($r) => $this->modded($r) === $modded && !$this->withBlocked($r)));
        foreach ($runs as &$r) {
            // the time counts at the moment he got to his highest floor, or won
            $marks = json_decode($r['marks'], true) ?: [];
            $r['at'] = $r['won'] ? (int)$r['frames'] : (int)($marks[(string)$r['floor']] ?? $r['frames']);
        }
        unset($r);
        usort($runs, fn($a, $b) => [$b['won'], $b['floor'], $a['at'], $a['seen']] <=> [$a['won'], $a['floor'], $b['at'], $b['seen']]);
        return self::best($runs);
    }

    public function rush(bool $modded = false): array
    {
        $runs = $this->ask('SELECT r.*, p.name, p.tag FROM runs r JOIN players p ON p.id = r.player WHERE r.mode = \'rush\' AND r.won = 1 AND r.hidden = 0 AND p.banned = 0')->fetchAll();
        $runs = array_values(array_filter($runs, fn($r) => $this->modded($r) === $modded && !$this->withBlocked($r)));
        foreach ($runs as &$r) {
            $r['at'] = array_sum(array_map('intval', explode(',', $r['splits'])));
        }
        unset($r);
        usort($runs, fn($a, $b) => [$a['at'], $a['seen']] <=> [$b['at'], $b['seen']]);
        return self::best($runs);
    }

    public function days(): array
    {
        return array_map('intval', $this->ask('SELECT DISTINCT day FROM runs WHERE mode = \'day\' AND floor > 0 AND hidden = 0 ORDER BY day DESC LIMIT 60')->fetchAll(PDO::FETCH_COLUMN));
    }

    public function player(string $tag): ?array
    {
        $p = $this->ask('SELECT id, name, tag, made FROM players WHERE tag = ? AND banned = 0', [$tag])->fetch();
        if (!$p) {
            return null;
        }
        $p['runs'] = array_values(array_filter($this->ask('SELECT * FROM runs WHERE player = ? AND hidden = 0 AND (mode = \'day\' AND floor > 0 OR won = 1) ORDER BY made DESC LIMIT 200', [(int)$p['id']])->fetchAll(), fn($r) => !$this->withBlocked($r)));
        return $p;
    }

    // ---------------------------------------------------------------- for Crono alone (admin.php)

    public function newest(int $n): array
    {
        return $this->ask('SELECT r.id, r.mode, r.day, r.floor, r.won, r.frames, r.frames0, r.made, r.seen, r.falls, r.losses, r.level, r.foes, r.hidden, r.splits, r.version, r.mods, p.name, p.tag, p.banned FROM runs r JOIN players p ON p.id = r.player ORDER BY r.seen DESC LIMIT ?', [$n])->fetchAll();
    }

    /** What people play with, of those who show it: mod => players, runs, best floor of a tower, fair or not. */
    public function used(): array
    {
        $out = [];
        foreach ($this->ask('SELECT player, mode, floor, mods FROM runs WHERE mods <> \'\'')->fetchAll() as $r) {
            foreach (explode(',', $r['mods']) as $mod) {
                $o = &$out[$mod];
                $o ??= ['players' => [], 'runs' => 0, 'best' => 0, 'fair' => !$this->modded(['mods' => $mod]), 'blocked' => $this->withBlocked(['mods' => $mod])];
                $o['players'][$r['player']] = true;
                $o['runs']++;
                $o['best'] = max($o['best'], $r['mode'] === 'day' ? (int)$r['floor'] : 0);
                unset($o);
            }
        }
        $out = array_map(fn($o) => ['players' => count($o['players'])] + $o, $out);
        uasort($out, fn($a, $b) => [$a['fair'], $b['players']] <=> [$b['fair'], $a['players']]);
        return $out;
    }

    public function fair(string $id, bool $yes): int
    {
        $this->fair = null;
        return $this->ask($yes ? 'INSERT OR IGNORE INTO fair(id) VALUES(?)' : 'DELETE FROM fair WHERE id = ?', [$id])->rowCount();
    }

    public function block(string $id, bool $yes): int
    {
        $this->blocked = null;
        return $this->ask($yes ? 'INSERT OR IGNORE INTO blocked(id) VALUES(?)' : 'DELETE FROM blocked WHERE id = ?', [$id])->rowCount();
    }

    public function blockedOnes(): array { return $this->ask('SELECT id FROM blocked ORDER BY id')->fetchAll(PDO::FETCH_COLUMN); }

    public function hide(int $run, bool $yes): int { return $this->ask('UPDATE runs SET hidden = ? WHERE id = ?', [(int)$yes, $run])->rowCount(); }

    public function ban(string $tag, bool $yes): int { return $this->ask('UPDATE players SET banned = ? WHERE tag = ?', [(int)$yes, $tag])->rowCount(); }
}
