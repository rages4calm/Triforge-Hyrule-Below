<?php
// The door for towers people built: one JSON message in, one out. All rules are in ~/hyrule-rankings/towers.php.
declare(strict_types=1);
ini_set('display_errors', '0');
header('Content-Type: application/json');
header('Cache-Control: no-store');
header('X-Content-Type-Options: nosniff');
$answer = static function (int $code, array $what): never {
    http_response_code($code);
    exit(json_encode($what));
};
$home = getenv('RANKINGS_HOME') ?: dirname(__DIR__, 3) . '/hyrule-rankings';
if (($_SERVER['REQUEST_METHOD'] ?? '') !== 'POST') {
    header('Allow: POST');
    $answer(405, ['ok' => false, 'why' => 'post']);
}
if (!is_file("$home/towers.php") || is_file("$home/towers-closed")) {       // (a file named "towers-closed" is the off switch)
    $answer(503, ['ok' => false, 'why' => 'closed']);
}
// (a form of another website cannot send this type without being asked first)
if (!str_starts_with(strtolower($_SERVER['CONTENT_TYPE'] ?? ''), 'application/json')) {
    $answer(415, ['ok' => false, 'why' => 'type']);
}
$text = file_get_contents('php://input', false, null, 0, 12289);
if (!is_string($text) || strlen($text) > 12288) {
    $answer(413, ['ok' => false, 'why' => 'long']);
}
$message = json_decode($text, true, 4);
if (!is_array($message)) {
    $answer(400, ['ok' => false, 'why' => 'json']);
}
require "$home/towers.php";
try {
    $answer(200, (new Towers($home))->take($message, $_SERVER['REMOTE_ADDR'] ?? ''));
} catch (Refused $e) {
    $answer($e->getMessage() === 'slow down' ? 429 : 422, ['ok' => false, 'why' => $e->getMessage()]);
} catch (Throwable $e) {
    error_log('hyrule towers: ' . $e->getMessage());
    $answer(500, ['ok' => false, 'why' => 'server']);
}
