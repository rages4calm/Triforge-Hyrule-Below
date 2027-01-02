<?php   // php old_towers.php FOLDER : the code for shared towers on this machine's own SQLite, in a private FOLDER with lib.php and towers.php. Nothing public is touched.
declare(strict_types=1);
if (PHP_SAPI !== 'cli') { exit(1); }
$home = $argv[1]; require "$home/towers.php";
echo 'PHP ', PHP_VERSION, ', SQLite ', (new PDO('sqlite::memory:'))->query('SELECT sqlite_version()')->fetchColumn(), "\n"; $bad = 0;
$t = new Towers($home); [$a, $b] = [bin2hex(random_bytes(32)), bin2hex(random_bytes(32))]; $ip = '1.2.3.4';
$is = static function (string $what, bool $good) use (&$bad): void { $bad += (int)!$good; echo $good ? 'ok     ' : 'WRONG  ', $what, "\n"; };
$no = static function (array $m, string $why) use ($t, $ip, $is): void { try { $t->take($m, $ip); $is("refused: $why", false); } catch (Refused $e) { $is("refused: $why", $e->getMessage() === $why); } };
$share = ['do' => 'share', 'key' => $a, 'code' => str_repeat('Ab3_', 200), 'version' => '2.0.0', 'floors' => 5, 'name' => 'THE TRY', 'author' => 'CRONO'];
$id = $t->take($share, $ip)['id']; $is("seven letters: $id", strlen($id) === 7);
$is('the same tower keeps its letters', $t->take($share, $ip)['id'] === $id);
$f = $t->take(['do' => 'fetch', 'id' => strtolower($id)], $ip); $is('fetched as it was sent', $f['code'] === $share['code'] && $f['name'] === 'THE TRY' && $f['floors'] === 5);
$told = ['do' => 'told', 'key' => $b, 'id' => $id, 'floor' => 5, 'falls' => 2, 'stars' => 4, 'won' => true];
$t->take($told, $ip); $s = $t->take(['stars' => 2] + $told, $ip); $is('one review for each climber, the last one counts', $s['climbs'] === 1 && $s['stars'] === 20 && $s['won'] === 1);
$m = $t->take(['do' => 'mine', 'key' => $a], $ip); $is('what they said', count($m['towers']) === 1 && $m['towers'][0]['falls'] === 2);
$no(['do' => 'fetch', 'id' => 'AAAAAAA'], 'code'); $no(['floors' => 99] + $share, 'floors'); $no(['code' => "x' OR 1=1 --"] + $share, 'tower');
$is('hidden', $t->hide($id, true) === 1); $no(['do' => 'fetch', 'id' => $id], 'unknown'); $t->hide($id, false); $t->newest(5);
$t->take(['do' => 'forget', 'key' => $a], $ip); $no(['do' => 'fetch', 'id' => $id], 'unknown');
$tidy = new ReflectionMethod($t, 'tidy'); $tidy->invoke($t); $is('tidied', true);
echo "FAILED: $bad\n"; exit($bad ? 1 : 0);
