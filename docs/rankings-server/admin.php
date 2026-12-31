<?php
// For Crono, over SSH only: php ~/hyrule-rankings/admin.php list [n] | hide RUN | show RUN | ban TAG | unban TAG | close | open
declare(strict_types=1);
if (PHP_SAPI !== 'cli') {
    exit(1);
}
require __DIR__ . '/lib.php';
$r = new Rankings(__DIR__);
[$what, $which] = [$argv[1] ?? 'list', $argv[2] ?? ''];
if ($what === 'list') {
    foreach ($r->newest((int)($which ?: 30)) as $x) {
        $real = ($x['seen'] - $x['made']) / 60;
        printf("%5d  %-12s %s %-4s %-8s floor %3d%s  game %6.1f min, clock %6.1f min  falls %d losses %d level %d foes %d%s%s  %s\n", $x['id'], $x['name'], $x['tag'], $x['mode'], $x['day'] ?: '', $x['floor'], $x['won'] ? ' WON' : '    ',
            ($x['frames'] - $x['frames0']) / 3600, $real, $x['falls'], $x['losses'], $x['level'], $x['foes'], $x['hidden'] ? ' HIDDEN' : '', $x['banned'] ? ' BANNED' : '', $x['version']);
    }
    exit;
}
$n = match ($what) {
    'hide' => $r->hide((int)$which, true),
    'show' => $r->hide((int)$which, false),
    'ban' => $r->ban($which, true),
    'unban' => $r->ban($which, false),
    'close' => (int)touch(__DIR__ . '/closed'),
    'open' => (int)(is_file(__DIR__ . '/closed') && unlink(__DIR__ . '/closed')),
    default => exit("list [n] | hide RUN | show RUN | ban TAG | unban TAG | close | open\n"),
};
array_map('unlink', glob(__DIR__ . '/cache/*.html') ?: []);
echo $n ? "done\n" : "nothing found\n";
