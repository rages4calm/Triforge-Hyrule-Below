<?php
// For Crono, over SSH only: php ~/hyrule-rankings/admin.php list [n] | hide RUN | show RUN | ban TAG | unban TAG | mods | fair ID | unfair ID | block ID | unblock ID | oldest VERSION (0: any) | close | open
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
        printf("%5d  %-12s %s %-4s %-8s floor %3d%s  game %6.1f min, clock %6.1f min  falls %d losses %d level %d foes %d%s%s  %s  %s\n", $x['id'], $x['name'], $x['tag'], $x['mode'], $x['day'] ?: '', $x['floor'], $x['won'] ? ' WON' : '    ',
            ($x['frames'] - $x['frames0']) / 3600, $real, $x['falls'], $x['losses'], $x['level'], $x['foes'], $x['hidden'] ? ' HIDDEN' : '', $x['banned'] ? ' BANNED' : '', $x['version'], $x['mods']);
    }
    exit;
}
if ($what === 'mods') {
    // (NEW: not on the list of mods that change no fight; "fair ID" puts one there, and its climbs move to the ordinary board)
    foreach ($r->used() as $mod => $x) {
        printf("%-5s %-40s players %3d  climbs %4d  best floor %3d\n", $x['blocked'] ? 'BLOCK' : ($x['fair'] ? 'fair' : 'NEW'), $mod, $x['players'], $x['runs'], $x['best']);
    }
    echo 'blocked, on no board: ', implode(', ', $r->blockedOnes()) ?: 'none', "\n";
    exit;
}
$n = match ($what) {
    'hide' => $r->hide((int)$which, true),
    'show' => $r->hide((int)$which, false),
    'ban' => $r->ban($which, true),
    'unban' => $r->ban($which, false),
    'fair' => preg_match('/\A[A-Za-z][A-Za-z0-9_]{0,63}\z/', $which) ? $r->fair($which, true) : 0,
    'unfair' => $r->fair($which, false),
    'block' => preg_match('/\A[A-Za-z][A-Za-z0-9_]{0,63}\z/', $which) ? $r->block($which, true) : 0,
    'unblock' => $r->block($which, false),
    'oldest' => preg_match('/\A\d{1,3}\.\d{1,3}\.\d{1,3}\z/', $which) ? (int)(file_put_contents(__DIR__ . '/oldest', $which) !== false)
        : (int)($which === '0' && is_file(__DIR__ . '/oldest') && unlink(__DIR__ . '/oldest')),
    'close' => (int)touch(__DIR__ . '/closed'),
    'open' => (int)(is_file(__DIR__ . '/closed') && unlink(__DIR__ . '/closed')),
    default => exit("list [n] | hide RUN | show RUN | ban TAG | unban TAG | mods | fair ID | unfair ID | block ID | unblock ID | oldest VERSION (0: any) | close | open\n"),
};
array_map('unlink', glob(__DIR__ . '/cache/*.html') ?: []);
echo $n ? "done\n" : "nothing found\n";
