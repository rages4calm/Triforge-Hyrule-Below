<?php
// The boards as HTML, in the wiki's own look (theme/style.css). Everything that came from outside goes through e().
declare(strict_types=1);

function e(string|int $s): string { return htmlspecialchars((string)$s, ENT_QUOTES | ENT_SUBSTITUTE | ENT_HTML5, 'UTF-8'); }

function clock(int $frames, bool $exact = false): string
{
    $s = intdiv($frames, 60);
    return $exact ? sprintf('%d:%02d.%d', intdiv($s, 60), $s % 60, intdiv($frames % 60, 6))
        : ($s < 3600 ? sprintf('%d min %02d s', intdiv($s, 60), $s % 60) : sprintf('%d h %02d min', intdiv($s, 3600), intdiv($s, 60) % 60));
}

function dated(int $day): string { return gmdate('j F Y', strtotime("$day 00:00:00 UTC")); }

/** Cells are HTML already. */
function table(array $head, array $rows): string
{
    $out = '<div class="table stack board"><table role="table"><thead role="rowgroup"><tr role="row">';
    foreach ($head as $h) {
        $out .= '<th scope="col" role="columnheader">' . e($h) . '</th>';
    }
    $out .= '</tr></thead><tbody role="rowgroup">';
    foreach ($rows as $row) {
        $out .= '<tr role="row">';
        foreach (array_values($row) as $k => $cell) {
            $out .= '<td role="cell" data-h="' . e($head[$k]) . '">' . $cell . '</td>';
        }
        $out .= '</tr>';
    }
    return $out . '</tbody></table></div>';
}

function who(array $r): string { return '<a href="rankings.html?player=' . e($r['tag']) . '#player"><bdi>' . e($r['name']) . '</bdi></a> <small class="tag">' . e($r['tag']) . '</small>'; }

/** The floor's number at its window; the light is on when he came to the top. */
function window(int $floor, bool $won): string { return '<i class="win no' . ($won ? ' lit' : '') . '">' . $floor . '</i>' . ($won ? ' <span class="sr">to the top</span>' : ''); }

/** "Living World"-like ids with their versions; Cheats is there, but does nothing in the tower. */
function mods(array $r): string
{
    $out = [];
    foreach (array_filter(explode(',', $r['mods'])) as $mod) {
        [$id, $version] = explode(' ', $mod) + [1 => ''];
        $out[] = e(Rankings::rude($id) ? 'a mod' : $id) . ' ' . e($version) . (strtolower($id) === 'cheats' ? ' (switched off in the tower)' : '');
    }
    return implode(', ', $out);
}

function day_board(Rankings $r, int $day): string
{
    $today = Rankings::date($r->now());
    $runs = $r->day($day);
    $out = '<p><strong>' . ($day === $today ? 'Today, ' : '') . e(dated($day)) . '.</strong> ' . (count($runs) === 1 ? '1 player' : count($runs) . ' players') . '.' . ($day === $today ? ' The next tower starts at midnight UTC.' : '') . '</p>';
    if ($runs) {
        $rows = [];
        foreach (array_slice($runs, 0, SHOWN) as $k => $x) {
            $rows[] = [$k + 1, who($x), window((int)$x['floor'], (bool)$x['won']), clock((int)$x['at']), (int)$x['falls'], (int)$x['losses'], (int)$x['level'], (int)$x['foes'], (int)$x['tries']];
        }
        $out .= table(['Place', 'Player', 'Floor', 'Time', 'Falls', 'Lost', 'Level', 'Foes beaten', 'Tries'], $rows);
    } else {
        $out .= '<p>Nobody has climbed it yet. The first place is free.</p>';
    }
    if ($with = $r->day($day, true)) {
        $rows = [];
        foreach (array_slice($with, 0, SHOWN) as $k => $x) {
            $rows[] = [$k + 1, who($x), window((int)$x['floor'], (bool)$x['won']), clock((int)$x['at']), mods($x)];
        }
        $out .= '<h3>With other mods</h3><p>These climbs had mods that may change the fights. They have a board of their own.</p>' . table(['Place', 'Player', 'Floor', 'Time', 'Mods'], $rows);
    }
    $links = [];
    foreach ($r->days() as $d) {
        if ($d !== $day && $d !== $today) {
            $links[] = '<a href="rankings.html?day=' . $d . '#tower-of-the-day">' . e(gmdate('j M', strtotime("$d 00:00:00 UTC"))) . '</a>';
        }
    }
    if ($day !== $today) {
        array_unshift($links, '<a href="rankings.html#tower-of-the-day">Today</a>');
    }
    return $out . ($links ? '<p class="days">Other days: ' . implode(', ', array_slice($links, 0, 15)) . '</p>' : '');
}

function rush_board(Rankings $r): string
{
    $rows = [];
    foreach (array_slice($r->rush(true), 0, SHOWN) as $k => $x) {
        $rows[] = [$k + 1, who($x), '<strong>' . clock((int)$x['at'], true) . '</strong>', mods($x)];
    }
    return rush_table($r) . ($rows ? '<h3>With other mods</h3><p>These had mods that may change the fights.</p>' . table(['Place', 'Player', 'Time', 'Mods'], $rows) : '');
}

function rush_table(Rankings $r): string
{
    $runs = $r->rush();
    if (!$runs) {
        return '<p>Nobody has beaten all ten yet. The first place is free.</p>';
    }
    $rows = [];
    foreach (array_slice($runs, 0, SHOWN) as $k => $x) {
        $rows[] = [$k + 1, who($x), '<strong>' . clock((int)$x['at'], true) . '</strong>', (int)$x['losses'], (int)$x['falls'], e(gmdate('j M Y', (int)$x['seen'])), (int)$x['tries']];
    }
    $out = table(['Place', 'Player', 'Time', 'Lost', 'Falls', 'When', 'Finished'], $rows);
    $best = [];
    foreach ($runs as $x) {
        foreach (explode(',', $x['splits']) as $k => $t) {
            if (!isset($best[$k]) || (int)$t < $best[$k][0]) {
                $best[$k] = [(int)$t, $x];
            }
        }
    }
    $rows = [];
    foreach (array_keys(BOSSES) as $k => $floor) {
        $rows[] = [$floor, e(BOSSES[$floor]), clock($best[$k][0], true), who($best[$k][1])];
    }
    return $out . '<h3>Fastest on each boss</h3><p>From the best run of every player.</p>' . table(['Floor', 'Boss', 'Time', 'Player'], $rows);
}

function player_page(Rankings $r, string $tag): string
{
    $p = $r->player($tag);
    if (!$p) {
        return '<h2 id="player">Player</h2><p>This player is not on the boards. <a href="rankings.html">Back to the boards</a></p>';
    }
    $out = '<h2 id="player"><bdi>' . e($p['name']) . '</bdi> <small class="tag">' . e($p['tag']) . '</small></h2><p>On the boards since ' . e(gmdate('j F Y', (int)$p['made'])) . '. <a href="rankings.html">Back to the boards</a></p>';
    foreach (array_slice($p['runs'], 0, 40) as $k => $x) {
        $day = $x['mode'] === 'day';
        $splits = $day ? [] : array_map('intval', explode(',', $x['splits']));
        $title = $day ? 'Tower of ' . dated((int)$x['day']) . ': ' . ($x['won'] ? 'to the top' : 'floor ' . (int)$x['floor']) : 'Boss rush: ' . clock(array_sum($splits), true);
        $out .= '<details class="door"' . ($k === 0 ? ' open' : '') . '><summary><i class="leaf"></i><span>' . e($title) . '</span></summary><div class="room"><ul>'
            . '<li>Time in the tower: ' . clock((int)$x['frames']) . '</li><li>Falls: ' . (int)$x['falls'] . '. Lost: ' . (int)$x['losses'] . '. Level: ' . (int)$x['level'] . '. Foes beaten: ' . (int)$x['foes'] . '.</li>';
        $gifts = [];
        foreach (array_filter(explode(',', $x['gifts'])) as $g) {
            [$id, $n] = explode(':', $g) + [1 => '1'];
            if (isset(GIFTS[$id])) {
                $gifts[] = e(GIFTS[$id]) . ((int)$n > 1 ? ' x' . (int)$n : '');
            }
        }
        $out .= $gifts ? '<li>Gifts: ' . implode(', ', $gifts) . '</li>' : '';
        $out .= '<li>Hyrule Below ' . e($x['version']) . '</li>' . ($x['mods'] !== '' ? '<li>Mods: ' . mods($x) . '</li>' : '') . '</ul>';
        $rows = [];
        if ($day) {
            foreach (json_decode($x['marks'], true) ?: [] as $floor => $t) {
                if ((int)$floor % 10 === 0) {
                    $rows[] = [(int)$floor, clock((int)$t)];
                }
            }
            $out .= $rows ? table(['Floor', 'Reached after'], $rows) : '';
        } else {
            foreach (array_keys(BOSSES) as $i => $floor) {
                $rows[] = [$floor, e(BOSSES[$floor]), clock($splits[$i] ?? 0, true)];
            }
            $out .= table(['Floor', 'Boss', 'Time'], $rows);
        }
        $out .= '</div></details>';
    }
    return $out;
}

/** The two boards; kept for a minute, so that a thousand visitors cost as much as one. */
function boards(Rankings $r, string $home, ?int $day): array
{
    $today = Rankings::date($r->now());
    $day = $day !== null && in_array($day, $r->days(), true) ? $day : $today;
    $file = "$home/cache/$day.html";
    if (is_file($file) && $r->now() - filemtime($file) < 60 && is_array($kept = json_decode((string)file_get_contents($file), true))) {
        return $kept;
    }
    $made = [day_board($r, $day), rush_board($r)];
    is_dir("$home/cache") || mkdir("$home/cache", 0700);
    $new = "$file." . bin2hex(random_bytes(4));
    file_put_contents($new, json_encode($made, JSON_INVALID_UTF8_SUBSTITUTE));
    rename($new, $file);
    return $made;
}
