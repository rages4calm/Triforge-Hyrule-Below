<?php   // php old.php FOLDER : the server's code on this machine's own SQLite, on the copy of a database in FOLDER (lib.php, view.php, rankings.sqlite). Nothing public is touched.
declare(strict_types=1);
if (PHP_SAPI !== 'cli') { exit(1); }
$home = $argv[1]; require "$home/lib.php";
$r = new Rankings($home); $db = new PDO("sqlite:$home/rankings.sqlite", null, null, [PDO::ATTR_ERRMODE => PDO::ERRMODE_EXCEPTION]);
echo 'SQLite ', $db->query('SELECT sqlite_version()')->fetchColumn(), "\n"; $bad = 0;
foreach ([['PLAIN', 40, ['LivingWorld 2.2.2']], ['STRONG', 90, ['LimitBreak 1.0.0']]] as [$name, $floor, $mods]) {
    $key = bin2hex(random_bytes(32)); $day = (int)gmdate('Ymd');
    $t = $r->take(['do' => 'start', 'key' => $key, 'mode' => 'day', 'day' => $day, 'name' => $name, 'version' => '1.4.1', 'floor' => 0, 'frames' => 0], '1.2.3.4')['ticket'];
    $db->exec('UPDATE runs SET made = made - 18000 WHERE floor = 0');
    $a = $r->take(['do' => 'result', 'key' => $key, 'ticket' => $t, 'name' => $name, 'version' => '1.4.1', 'floor' => $floor, 'frames' => 200000, 'at' => 200000, 'won' => false, 'falls' => 0, 'losses' => 0, 'level' => 5, 'foes' => 9, 'gifts' => [], 'splits' => array_fill(0, 10, 0), 'mods' => $mods], '1.2.3.4');
    $on = in_array($name, array_column($r->day($day, $name === 'STRONG'), 'name'), true); $bad += (int)!($a['ok'] && $on); echo $name, ' ', json_encode($a), $on ? ' on its board' : ' NOT on its board', "\n";
    $r->take(['do' => 'forget', 'key' => $key], '1.2.3.4');
}
$list = $r->take(['do' => 'mods'], '1.2.3.4'); $good = isset($list['mods']['HyruleBelow']) && !isset($list['mods']['CharacterWeapons']); $bad += (int)!$good; echo 'the list: ', count($list['mods'] ?? []), ' mods', $good ? '' : ' WRONG', "\n";
$r->block('LimitBreak', true); $r->block('LimitBreak', false);
$r->fair('LimitBreak', true); $r->fair('LimitBreak', false); $r->newest(5); echo "FAILED: $bad\n"; exit($bad ? 1 : 0);
