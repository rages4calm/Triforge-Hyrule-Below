<?php
// Towers people built in Hyrule Below 2.0: a short code of seven letters stands for one. Lies OUTSIDE the public folder, beside lib.php, with a
// database of its own (towers.sqlite). Nothing is sent here unless a player presses the button for it.
//
// What is kept: the tower itself (text only the mod understands), its name and its builder's name (the same filter as on the boards), a hash of the
// builder's random key; of who climbed it a hash of his key, how far he came, his falls and his stars. No address, no account.
// (The web host's SQLite is from 2013: no upsert, WITH, window functions or RETURNING.)
declare(strict_types=1);
require_once __DIR__ . '/lib.php';

final class Towers
{
    public const SIGNS = 'BCDFGHJKLMNPQRSTVWXZ';   // (no vowels: no words)
    public const LENGTH = 7, LONGEST = 9000, EACH = 40, FULL = 300_000_000;
    private PDO $db;

    public function __construct(private string $home, private ?int $now = null)
    {
        $new = !is_file("$home/towers.sqlite");
        $this->db = new PDO("sqlite:$home/towers.sqlite", null, null, [PDO::ATTR_ERRMODE => PDO::ERRMODE_EXCEPTION, PDO::ATTR_DEFAULT_FETCH_MODE => PDO::FETCH_ASSOC, PDO::ATTR_TIMEOUT => 4]);
        if ($new) {
            chmod("$home/towers.sqlite", 0600);
        }
        $this->db->exec('CREATE TABLE IF NOT EXISTS towers(id TEXT PRIMARY KEY, builder TEXT NOT NULL, print TEXT NOT NULL, code TEXT NOT NULL, name TEXT NOT NULL, author TEXT NOT NULL, floors INTEGER NOT NULL,
            version TEXT NOT NULL, made INTEGER NOT NULL, asked INTEGER NOT NULL, fetched INTEGER NOT NULL DEFAULT 0, hidden INTEGER NOT NULL DEFAULT 0)');
        $this->db->exec('CREATE UNIQUE INDEX IF NOT EXISTS towers_print ON towers(builder, print)');
        $this->db->exec('CREATE TABLE IF NOT EXISTS climbs(tower TEXT NOT NULL, who TEXT NOT NULL, floor INTEGER NOT NULL, falls INTEGER NOT NULL, stars INTEGER NOT NULL, won INTEGER NOT NULL, at INTEGER NOT NULL, PRIMARY KEY(tower, who))');
        $this->db->exec('CREATE TABLE IF NOT EXISTS banned(who TEXT PRIMARY KEY)');
        $this->db->exec('CREATE TABLE IF NOT EXISTS limits(who TEXT NOT NULL, hour INTEGER NOT NULL, n INTEGER NOT NULL, PRIMARY KEY(who, hour))');
    }

    private function now(): int { return $this->now ?? time(); }

    private function ask(string $sql, array $with = []): PDOStatement
    {
        $s = $this->db->prepare($sql);
        foreach ($with as $k => $v) {
            $s->bindValue($k + 1, $v, is_int($v) ? PDO::PARAM_INT : PDO::PARAM_STR);
        }
        $s->execute();
        return $s;
    }

    /** One message of the mod. Throws Refused with a short word. */
    public function take(array $m, string $address): array
    {
        $this->db->exec('BEGIN IMMEDIATE');
        try {
            $from = $this->mask($address);
            $this->limit("$from all", 300);
            $out = match ($m['do'] ?? null) {
                'share' => $this->share($m, $from),
                'fetch' => $this->fetch($m, $from),
                'told' => $this->told($m),
                'mine' => $this->mine($m),
                'forget' => $this->forget($m),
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

    // the address, hashed with a secret of the day (its own one: the two databases cannot be laid side by side)
    private function mask(string $address): string
    {
        $bytes = @inet_pton($address);
        if (is_string($bytes) && strlen($bytes) === 16) {
            $address = bin2hex(substr($bytes, 0, 8));
        }
        $today = gmdate('Ymd', $this->now());
        $file = "{$this->home}/towers-salt.json";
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

    private function key(array $m): string
    {
        $v = $m['key'] ?? null;
        if (!is_string($v) || !preg_match('/\A[0-9a-f]{64}\z/', $v)) {
            throw new Refused('key');
        }
        $who = hash('sha256', "tower $v");
        if ($this->ask('SELECT 1 FROM banned WHERE who = ?', [$who])->fetchColumn()) {
            throw new Refused('banned');
        }
        return $who;
    }

    private static function number(array $m, string $name, int $low, int $high): int
    {
        $v = $m[$name] ?? null;
        if (!is_int($v) || $v < $low || $v > $high) {
            throw new Refused($name);
        }
        return $v;
    }

    /** The name of a tower: as on the boards, a little longer. */
    public static function title(mixed $name): string
    {
        $name = is_string($name) && strlen($name) <= 90 && preg_match('//u', $name) ? trim($name) : '';
        $good = preg_match('/\A[A-Za-z0-9\p{Hiragana}\p{Katakana}\p{Han}ー \'.,!?-]{1,24}\z/u', $name) && preg_match('/[\p{L}\p{N}]/u', $name);
        return $good && !Rankings::rude($name) ? $name : 'A TOWER';
    }

    /** Seven letters as somebody may type them. */
    public static function id(mixed $text): string
    {
        $id = is_string($text) && strlen($text) < 40 ? strtoupper(preg_replace('/[\s-]/', '', $text)) : '';
        return preg_match('/\A[' . self::SIGNS . ']{' . self::LENGTH . '}\z/', $id) ? $id : throw new Refused('code');
    }

    private function share(array $m, string $from): array
    {
        $who = $this->key($m);
        $code = $m['code'] ?? null;
        if (!is_string($code) || !preg_match('/\A[A-Za-z0-9_.-]{20,' . self::LONGEST . '}\z/', $code)) {
            throw new Refused('tower');
        }
        $version = $m['version'] ?? null;
        if (!is_string($version) || !preg_match('/\A\d{1,3}\.\d{1,3}\.\d{1,3}\z/', $version)) {
            throw new Refused('version');
        }
        $floors = self::number($m, 'floors', 1, 20);
        $print = hash('sha256', $code);
        $id = $this->ask('SELECT id FROM towers WHERE builder = ? AND print = ?', [$who, $print])->fetchColumn();
        if ($id !== false) {
            return ['ok' => true, 'id' => $id];                   // (the same tower once more)
        }
        $this->limit("$from share", 20);
        $this->limit('all share', 1500);
        clearstatcache();
        if (filesize("{$this->home}/towers.sqlite") > self::FULL) {
            throw new Refused('full');
        }
        if ((int)$this->ask('SELECT COUNT(*) FROM towers WHERE builder = ?', [$who])->fetchColumn() >= self::EACH) {
            throw new Refused('many');
        }
        do {
            $id = '';
            for ($k = 0; $k < self::LENGTH; $k++) {
                $id .= self::SIGNS[random_int(0, strlen(self::SIGNS) - 1)];
            }
        } while ($this->ask('SELECT 1 FROM towers WHERE id = ?', [$id])->fetchColumn());
        $this->ask('INSERT INTO towers(id, builder, print, code, name, author, floors, version, made, asked) VALUES(?, ?, ?, ?, ?, ?, ?, ?, ?, ?)',
            [$id, $who, $print, $code, self::title($m['name'] ?? null), Rankings::name($m['author'] ?? null), $floors, $version, $this->now(), $this->now()]);
        if (random_int(1, 20) === 1) {
            $this->tidy();
        }
        return ['ok' => true, 'id' => $id];
    }

    private function fetch(array $m, string $from): array
    {
        $id = self::id($m['id'] ?? null);
        $this->limit("$from fetch", 120);                         // (nobody tries out all codes)
        $t = $this->ask('SELECT * FROM towers WHERE id = ? AND hidden = 0', [$id])->fetch();
        if (!$t) {
            throw new Refused('unknown');
        }
        $this->ask('UPDATE towers SET fetched = fetched + 1, asked = ? WHERE id = ?', [$this->now(), $id]);
        return ['ok' => true, 'id' => $id, 'code' => $t['code'], 'name' => $t['name'], 'author' => $t['author'], 'floors' => (int)$t['floors']] + $this->sums($id);
    }

    // what those who told it say of it: how many, how many got to the top, their falls, ten times their stars on average
    private function sums(string $id): array
    {
        $s = $this->ask('SELECT COUNT(*) AS climbs, COALESCE(SUM(won), 0) AS won, COALESCE(SUM(falls), 0) AS falls, COALESCE(AVG(stars), 0) AS stars FROM climbs WHERE tower = ?', [$id])->fetch();
        return ['climbs' => (int)$s['climbs'], 'won' => (int)$s['won'], 'falls' => (int)$s['falls'], 'stars' => (int)round(10 * (float)$s['stars'])];
    }

    private function told(array $m): array
    {
        $who = $this->key($m);
        $id = self::id($m['id'] ?? null);
        $t = $this->ask('SELECT builder, floors FROM towers WHERE id = ? AND hidden = 0', [$id])->fetch();
        if (!$t) {
            throw new Refused('unknown');
        }
        $floor = self::number($m, 'floor', 0, (int)$t['floors']);
        $falls = self::number($m, 'falls', 0, 9999);
        $stars = self::number($m, 'stars', 1, 5);
        $won = ($m['won'] ?? null) === true && $floor === (int)$t['floors'];
        if ($t['builder'] !== $who) {                             // (his own opinion of his own tower is known)
            $this->ask('INSERT OR REPLACE INTO climbs(tower, who, floor, falls, stars, won, at) VALUES(?, ?, ?, ?, ?, ?, ?)', [$id, $who, $floor, $falls, $stars, (int)$won, $this->now()]);
        }
        return ['ok' => true] + $this->sums($id);
    }

    private function mine(array $m): array
    {
        $out = [];
        foreach ($this->ask('SELECT id, name, floors, fetched FROM towers WHERE builder = ? AND hidden = 0 ORDER BY made DESC LIMIT ' . self::EACH, [$this->key($m)])->fetchAll() as $t) {
            $out[] = ['id' => $t['id'], 'name' => $t['name'], 'floors' => (int)$t['floors'], 'fetched' => (int)$t['fetched']] + $this->sums($t['id']);
        }
        return ['ok' => true, 'towers' => $out];
    }

    private function forget(array $m): array
    {
        $who = $this->key($m);
        $this->ask('DELETE FROM climbs WHERE who = ? OR tower IN (SELECT id FROM towers WHERE builder = ?)', [$who, $who]);
        $this->ask('DELETE FROM towers WHERE builder = ?', [$who]);
        return ['ok' => true];
    }

    private function tidy(): void
    {
        $now = $this->now();
        $this->ask('DELETE FROM limits WHERE hour < ?', [intdiv($now, 3600) - 24]);
        // (a tower nobody asked for in two years)
        $this->ask('DELETE FROM climbs WHERE tower IN (SELECT id FROM towers WHERE asked < ?)', [$now - 730 * 86400]);
        $this->ask('DELETE FROM towers WHERE asked < ?', [$now - 730 * 86400]);
    }

    // ---- for Crono alone: php towers.php list [n] | hide ID | show ID | ban ID (its builder, with all his towers) | close | open

    public function newest(int $n): array
    {
        return array_map(fn($t) => $t + $this->sums($t['id']), $this->ask('SELECT id, name, author, floors, version, made, fetched, hidden, LENGTH(code) AS size FROM towers ORDER BY made DESC LIMIT ?', [$n])->fetchAll());
    }

    public function hide(string $id, bool $yes): int { return $this->ask('UPDATE towers SET hidden = ? WHERE id = ?', [(int)$yes, $id])->rowCount(); }

    public function ban(string $id): int
    {
        $this->ask('INSERT OR IGNORE INTO banned(who) SELECT builder FROM towers WHERE id = ?', [$id]);
        return $this->ask('UPDATE towers SET hidden = 1 WHERE builder IN (SELECT builder FROM towers WHERE id = ?)', [$id])->rowCount();
    }
}

if (PHP_SAPI === 'cli' && realpath($argv[0] ?? '') === __FILE__) {
    $t = new Towers(__DIR__);
    [$what, $which] = [$argv[1] ?? 'list', $argv[2] ?? ''];
    if ($what === 'list') {
        foreach ($t->newest((int)($which ?: 30)) as $x) {
            printf("%s  %-24s by %-12s %2d floors  fetched %4d  climbed %4d, %d to the top, %d falls, %.1f stars  %s  %s  %d letters%s\n", $x['id'], $x['name'], $x['author'], $x['floors'], $x['fetched'], $x['climbs'],
                $x['won'], $x['falls'], $x['stars'] / 10, gmdate('Y-m-d', (int)$x['made']), $x['version'], $x['size'], $x['hidden'] ? '  HIDDEN' : '');
        }
        exit;
    }
    $n = match ($what) {
        'hide' => $t->hide(strtoupper($which), true),
        'show' => $t->hide(strtoupper($which), false),
        'ban' => $t->ban(strtoupper($which)),
        'close' => (int)touch(__DIR__ . '/towers-closed'),
        'open' => (int)(is_file(__DIR__ . '/towers-closed') && unlink(__DIR__ . '/towers-closed')),
        default => exit("list [n] | hide ID | show ID | ban ID | close | open\n"),
    };
    echo $n ? "done\n" : "nothing found\n";
}
