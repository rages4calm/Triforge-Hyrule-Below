<?php
// The wiki's page "Online rankings" with the live boards in it. If anything goes wrong the page comes as the wiki made it.
declare(strict_types=1);
ini_set('display_errors', '0');
header('Content-Type: text/html; charset=utf-8');
header('Cache-Control: no-cache');
header('X-Content-Type-Options: nosniff');
header('Referrer-Policy: same-origin');
header("Content-Security-Policy: default-src 'none'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; font-src 'self' data:; connect-src 'self'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'");
$page = (string)file_get_contents(__DIR__ . '/rankings.html');
$home = getenv('RANKINGS_HOME') ?: dirname(__DIR__, 3) . '/hyrule-rankings';
try {
    require "$home/lib.php";
    require "$home/view.php";
    $r = new Rankings($home);
    $day = is_string($_GET['day'] ?? null) && preg_match('/\A20\d{6}\z/', $_GET['day']) ? (int)$_GET['day'] : null;
    $tag = is_string($_GET['player'] ?? null) && preg_match('/\A[0-9a-f]{8}\z/', $_GET['player']) ? $_GET['player'] : null;
    [$days, $rush] = boards($r, $home, $day);
    $with = str_replace(['<p>The board of the day is not here right now. Try again in a minute.</p>', '<p>The boss rush board is not here right now. Try again in a minute.</p>'], [$days, $rush], $page);
    if ($tag !== null) {
        $at = strpos($with, '<h2');
        $with = $at === false ? $with : substr($with, 0, $at) . player_page($r, $tag) . substr($with, $at);
        header('X-Robots-Tag: noindex');
    }
    $page = $with;
} catch (Throwable $e) {
    error_log('hyrule rankings page: ' . $e->getMessage());
}
echo $page;
