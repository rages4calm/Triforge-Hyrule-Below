using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_DUEL=1: a robot that fights with the real sword, steps out of the way a little, and walks up when nobody is left.
/// HB_DUEL=2: the same, but it cares for nothing and gets hit. HB_LIFE=1: it keeps its real hearts (else they are filled).
/// HB_SWORD=level. It counts who hurt it with what.
internal sealed class Duel : Part
{
    private const int Up = (int)Buttons.Up, Down = (int)Buttons.Down, Left = (int)Buttons.Left, Right = (int)Buttons.Right, Sword = (int)Buttons.B;

    private readonly SortedDictionary<string, int> _hurt = new();
    private int _rest, _cuts, _since, _told;

    private static bool On => Lab.Text("DUEL") != "";

    public override void Begin(bool resumed)
    {
        if (Lab.Number("SWORD", 0) is > 0 and var sword)
        {
            Game.Memory.link_sword_type = (byte)sword;
        }
        if (On)
        {
            Blows.Landed += (foe, number, lucky) =>
            {
                if (Lab.Has("BLOWS"))
                {
                    Tower.Say($"  {Tower.Frame}: {foe.Name} #{foe.Slot} -{number}{(lucky ? "!" : "")}, {Blows.Left(foe):P0} left");
                }
            };
        }
    }

    public override void Arrive(Floor floor, Way way)
    {
        if (!On)
        {
            return;
        }
        _since = Tower.Frame;
        _stay = _second = 0;
        // HB_WOUNDS=n: so many blows are done already
        if (Lab.Number("WOUNDS", 0) is > 0 and var wounds && floor.Record.Wounds < wounds)
        {
            floor.Record.Wounds = wounds;
        }
        int living = Game.Actors.Sprites.Count(s => s.Exists && s.Kind is ActorKind.Enemy or ActorKind.Boss);
        Tower.Say($"frame {Tower.Frame}: floor {floor.Number} {floor.Kind} ({floor.Storey.Name}) by {way}; {living} foes stand here, plan {string.Join(" ", floor.Plan.Foes.Select(f => (Bestiary.Of(f.Kind)?.Name ?? "?") + (f.Elite ? "*" : "")))}, waiting {floor.Record.Waiting.Count}, wounds {floor.Record.Wounds}, level {Tower.Climb.Level}");
    }

    public override void Leave(Floor floor, Way way)
    {
        if (On)
        {
            if (Tower.Part<HyruleBelow.Riddles>().Now is { } riddle && riddle.Floor == floor)
            {
                Tower.Say($"RIDDLE {floor.Storey.Puzzle} hard {floor.Storey.Hard}: {(riddle.Won > 0 ? "solved" : "OPEN")} after {riddle.Age - riddle.Won} frames, {riddle.Slips} slips, {riddle.Done}/{riddle.Count}");
            }
            Tower.Say($"frame {Tower.Frame}: leaves floor {floor.Number} by {way} after {Tower.Frame - _since} frames; {_cuts} cuts; hurt by {string.Join("; ", _hurt.Select(h => $"{h.Key} x{h.Value}"))}");
            _hurt.Clear();
            _cuts = 0;
        }
    }

    public override void Beaten(Sprite foe, Floor floor, bool pushed)
    {
        if (On)
        {
            Tower.Say($"  {Tower.Frame}: {foe.Name} #{foe.Slot} {(pushed ? "falls" : "is beaten")}");
        }
    }

    public override void Hurt(DamageArgs blow)
    {
        if (On)
        {
            string who = $"{blow.Attacker?.Name ?? "a shot"} {blow.Amount}/8";
            _hurt[who] = _hurt.GetValueOrDefault(who) + 1;
        }
    }

    public override void Frame(Floor floor)
    {
        if (!On)
        {
            return;
        }
        if (Tower.Part<Complaints>().IsOpen)   // (a letter: put it away)
        {
            Robot.Keys = Tower.Frame % 20 < 3 ? (int)Buttons.B : 0;
            return;
        }
        var m = Game.Memory;
        if (Lab.Text("LIFE") != "1")
        {
            m.link_health_current = m.link_health_capacity;
        }
        _rest = Math.Max(0, _rest - 1);
        if (Lab.List("HOLD").FirstOrDefault(h => Tower.Frame >= h[0] && Tower.Frame < h[1]) is { } held)
        {
            Robot.Keys = held[2];   // (a held button wins over what he would do)
            return;
        }
        Robot.Keys = 0;
        // HB_RIM=frame: the captain stands at the right edge then, Link left of him. HB_RIM=frame:1: nobody strikes at him while he hangs
        if (Lab.List("RIM") is [[var when, ..], ..] && Tower.Frame - _since == when && Game.Actors.Sprites.FirstOrDefault(s => s.Exists && Captain.Is(s)) is { } captain)
        {
            captain.X = floor.ToWorldX(384);
            captain.Y = floor.ToWorldY(320);
            Game.Link.X = floor.ToWorldX(356);
            Game.Link.Y = floor.ToWorldY(314);
        }
        if (Lab.List("RIM") is [[var then, ..], ..] && Tower.Frame - _since == then + 4 && Game.Actors.Sprites.FirstOrDefault(s => s.Exists && Captain.Is(s)) is { } pushed)
        {
            pushed.X = floor.ToWorldX(397);
        }
        // HB_EDGE=frame: Link stands at the right edge then, the captain left of him, and he does nothing for 500 frames
        if (Lab.Number("EDGE", 0) is > 0 and var edge && Tower.Frame is var now && now >= edge && now < edge + 500 && floor.Kind == FloorKind.Captain)
        {
            if (now == edge && Game.Actors.Sprites.FirstOrDefault(s => s.Exists && Captain.Is(s)) is { } near)
            {
                near.X = floor.ToWorldX(344);
                near.Y = floor.ToWorldY(320);
                Game.Link.X = floor.ToWorldX(382);
                Game.Link.Y = floor.ToWorldY(314);
            }
            return;
        }
        bool all = !Lab.Has("PLAY") || floor.Plan.Goal is Goal.Foes or Goal.Captain or Goal.Boss || Tower.Frame - _since < 1500
            || floor.Plan.Goal == Goal.Key && !floor.Record.Open && Tower.Part<Goals>().KeyPlace == null && !floor.Record.Notes.ContainsKey("goals.key");   // (then he leaves them alone)
        if (Lab.Has("PLAY") && floor.Storey.Again != null && !floor.Record.Open)
        {
            Robot.Keys = Guides.Repeated(floor, places => Walk(floor, places, false));
        }
        else if (Lab.Has("PLAY") && Guides.OnACloud(floor) is { } sails)
        {
            Robot.Keys = sails;
        }
        else if (Lab.Has("PLAY") && Guides.BeforeTheWind(floor, places => Walk(floor, places, false)) is { } careful)
        {
            Robot.Keys = careful;
        }
        else if (all && !(Lab.Has("PLAY") && floor.Record.Open && Tower.Frame - _since > 2400) && Aim(floor) is { } aim)
        {
            Robot.Keys = Hunt(floor, aim.X, aim.Y, aim.Wait);
        }
        else if (Lab.Has("PLAY") && Task(floor) is { } keys)
        {
            Robot.Keys = keys;
            if (Lab.Has("TELL") && Tower.Frame % 120 == 0)
            {
                Tower.Say($"TASK {floor.Plan.Goal}: keys {keys}, he is at {floor.LinkAt}, block {goals_()?.BlockPlace}, target {goals_()?.SetupOf(floor)?.Target}");
            }
        }
        else if (Lab.Text("CLIMB") == "1" || Lab.Has("PLAY"))
        {
            Robot.Keys = Walk(floor, [(floor.Storey.Up.X + 1, Storeys.Top + 5)], true);
        }
        if (Ice.Walled(floor, floor.LinkAt.X, floor.LinkAt.Y, 4) && Game.Link.State == LinkState.Ground && floor.LinkAt.Y > (Storeys.Top + 5) * 8 && Tower.Frame % 20 == 0)
        {
            Tower.Say($"IN A WALL on floor {floor.Number} at {floor.LinkAt}, frame {Tower.Frame}");
        }
        if (Lab.List("STEPS") is [[var from, var to], ..] && Tower.Frame >= from && Tower.Frame < to)   // HB_STEPS=from:to: where he is, in every frame
        {
            Tower.Say($"STEP {Tower.Frame} {floor.LinkAt} keys {Robot.Keys} speed {m.link_actual_vel_x},{m.link_actual_vel_y} ice {m.link_flag_moving} state {m.link_player_handler_state} blocks {Tower.Part<Blocks>().State}");
        }
        if (Tower.Frame - _since > Lab.Number("LIMIT", 6000) && _told != floor.Number)
        {
            _told = floor.Number;
            for (int y = Storeys.Top - 2; y < Storeys.Top + 7; y++)
            {
                Tower.Say($"  row {y}: " + string.Join(" ", Enumerable.Range(floor.Storey.Up.X - 2, 8).Select(x => Game.Memory.Get_dung_bg2_attr_table(y * 64 + x).ToString("X2"))) + "   " + string.Join(" ", Enumerable.Range(floor.Storey.Down.X - 2, 8).Select(x => Game.Memory.Get_dung_bg2_attr_table(y * 64 + x).ToString("X2"))));
            }
            Tower.Say($"  up {floor.Storey.Up} down {floor.Storey.Down}, stairs {string.Join(" ", Enumerable.Range(0, 4).Select(k => Game.Memory.Get_dung_inter_starcases(k).ToString("X")))}, open {floor.Record.Open}, module {m.main_module_index}/{m.submodule_index}, handler {m.link_player_handler_state}, keys {Robot.Keys:X}");
            Tower.Say($"frame {Tower.Frame}: STILL on floor {floor.Number} at {floor.LinkAt}: {string.Join(", ", Game.Actors.Sprites.Where(s => s.Exists).Select(s => $"{s.Name}#{s.Slot} {s.State} h{s.Health} at {s.X - floor.ToWorldX(0)},{s.Y - floor.ToWorldY(0)}"))}");
            Robot.Finished = true;
        }
    }

    // HB_PLAY=1: he plays like a person: beats the foes, then does what opens the stairs, takes a card, walks up
    private int _stay, _second;
    private static Goals goals_() => Tower.Part<Goals>();

    private int? Task(Floor floor)
    {
        var goals = Tower.Part<Goals>();
        if (floor.Record.Open && floor.Storey.Puzzle != Puzzle.None && floor.LinkAt.Y > 140)
        {
            return Guides.Steer(floor, floor.Storey.Up.X * 8 + 16, 146, null);   // (around what stands there)
        }
        if (floor.Record.Open || goals.SetupOf(floor) is not { } set)
        {
            return null;
        }
        switch (floor.Plan.Goal)
        {
            case Goal.Lamps:
                if (set.Fire && goals.Flame == 0)
                {
                    return Hunt(floor, set.Lamps[0].X * 8 + 8, set.Lamps[0].Y * 8 + 8, false);
                }
                for (int k = 0; k < set.Lamps.Count; k++)
                {
                    int i = set.Order != null ? set.Order[k] : k;
                    if (!goals.IsLit(i))
                    {
                        return Hunt(floor, set.Lamps[i].X * 8 + 8, set.Lamps[i].Y * 8 + 8, false);
                    }
                }
                return 0;
            case Goal.Key:
                return goals.KeyPlace is { } key ? Walk(floor, [((key.X + 3) / 8, (key.Y + 3) / 8), (key.X / 8, key.Y / 8)], false) : floor.Record.Notes.ContainsKey("goals.key") ? null : 0;
            case Goal.Switch when set.Block is { } from && goals.BlockPlace is { } at && Math.Abs(at.X - set.Target.X * 8) + Math.Abs(at.Y - set.Target.Y * 8) > 2:
            {
                int dx = Math.Sign(set.Target.X - from.X), dy = Math.Sign(set.Target.Y - from.Y);
                var (lx, ly) = floor.LinkAt;
                int bx = (int)at.X - dx * 16, by = (int)at.Y - dy * 16;
                int off = dx != 0 ? Math.Abs(ly + 8 - by) : Math.Abs(lx - bx), back = dx != 0 ? (bx - lx) * dx : (by - ly - 8) * dy;
                bool behind = off <= 3 && back is >= -6 and <= 40;
                return behind ? dx > 0 ? Right : dx < 0 ? Left : dy > 0 ? Down : Up : Walk(floor, [(bx / 8, by / 8)], false);
            }
            case Goal.Switch when set.Plates.Count > 1 && set.Echo:
            {
                var plate = set.Plates[_second > 0 ? 1 : 0];
                int keys = Walk(floor, [plate], false);
                if (_second == 0 && keys == 0 && ++_stay > 100)
                {
                    _second = Tower.Frame;
                }
                if (_second > 0 && Tower.Frame - _second > 900)
                {
                    _second = _stay = 0;
                }
                return keys;
            }
            case Goal.Switch when set.Plates.Count > 0:
                return Walk(floor, [set.Plates[^1]], false);
            case Goal.Trick:
                return Guides.Riddle(floor, places => Walk(floor, places, false));
            default:
                return null;
        }
    }

    public override void Always()
    {
        if (!On || Tower.Playing)
        {
            return;
        }
        // a choice, a text, a menu: A now and then
        Robot.Keys = !Tower.Riding && Tower.Frame % 50 < 3 ? (int)Buttons.A : 0;
    }

    // the middle of what he strikes at, and whether it is better to keep away for now
    private (int X, int Y, bool Wait)? Aim(Floor floor)
    {
        var (lx, ly) = floor.LinkAt;
        if (Tower.Part<Captain>().RimPlace is { } rim)
        {
            if (Lab.List("RIM") is [[_, 1], ..])
            {
                return (rim.X + 8, rim.Y + 8, true);
            }
            return (rim.X + 8, rim.Y + 8, false);
        }
        Sprite best = null;
        int least = int.MaxValue;
        foreach (var foe in Game.Actors.Sprites)
        {
            if (!foe.Exists || !foe.IsAlive || foe.Kind is not (ActorKind.Enemy or ActorKind.Boss) || foe.ModType != null || foe.IsLookout || foe.GameType == SpriteId.BombSoldier && !Tower.Part<Foes>().IsOurs(foe) || Bestiary.Of(foe.GameType) is { Role: FoeRole.Trap })
            {
                continue;
            }
            int far = Math.Abs(foe.X - floor.ToWorldX(lx)) + Math.Abs(foe.Y - floor.ToWorldY(ly));
            if (far < least)
            {
                least = far;
                best = foe;
            }
        }
        if (best == null)
        {
            return null;
        }
        if (Tower.Part<Boss>().Fight is { } fight && best.Kind == ActorKind.Boss)
        {
            if (fight.Target(floor) is { } target)
            {
                return (target.X, target.Y, false);
            }
            return fight.Dangers(floor).Select(d => ((int, int, bool)?)(d.X, d.Y, true)).FirstOrDefault() ?? (best.X - floor.ToWorldX(0) + 8, best.Y - floor.ToWorldY(0) + 8, true);
        }
        var box = best.HitBox;
        int x = box.Width > 0 ? box.X + box.Width / 2 : best.X + 8, y = box.Width > 0 ? box.Y + box.Height / 2 : best.Y + 8;
        bool wait = Lab.Text("DUEL") == "1" && best.GameType == SpriteId.BallAndChainTrooper && best.AiState >= 2 && least > 26;
        return (x - floor.ToWorldX(0), y - floor.ToWorldY(0), wait);
    }

    private int Hunt(Floor floor, int fx, int fy, bool wait)
    {
        var (lx, ly) = floor.LinkAt;
        lx += 8;
        ly += 16;
        if (Lab.Has("ODDTELL") && Tower.Frame % 20 == 0 && Tower.Part<Foes>().OddOne is { } odd)
        {
            Tower.Say($"ODD {Tower.Frame}: him ({lx}, {ly}) {Game.Link.Facing}, wants ({fx}, {fy}), odd ({odd.X - floor.ToWorldX(0)}, {odd.Y - floor.ToWorldY(0)}) box {odd.HitBox.X - floor.ToWorldX(0)},{odd.HitBox.Y - floor.ToWorldY(0)} {odd.HitBox.Width}x{odd.HitBox.Height}, {odd.State}, left {Blows.Left(odd)}, cuts {_cuts}");
        }
        int dx = fx - lx, dy = fy - ly;
        bool side = Math.Abs(dx) > Math.Abs(dy);
        int far = side ? Math.Abs(dx) : Math.Abs(dy), off = side ? dy : dx, face = side ? dx > 0 ? Right : Left : dy > 0 ? Down : Up;
        // a boss's head comes at him: across, out of its way
        if (Lab.Text("DUEL") == "1" && Tower.Part<Boss>().Fight is { } fight)
        {
            foreach (var (hx, hy, near) in fight.Dangers(floor))
            {
                int ax = lx - hx, ay = ly - hy;
                if (ax * ax + ay * ay < near * near && !(far < 31 && Math.Abs(off) < 13))
                {
                    return Away(floor, hx, hy);
                }
            }
        }
        if (wait && dx * dx + dy * dy < 84 * 84)
        {
            return Away(floor, fx, fy);
        }
        if (wait)
        {
            return 0;
        }
        // (on stones that will not hold he does not stop to strike)
        bool loose = Brittle(floor, (lx - 4) / 8, (ly - 4) / 8);
        if (far < 31 && Math.Abs(off) < 13 && !loose)
        {
            // (a sword and a direction in the same frame do not turn him: what flies at him he has to face first)
            if (_rest == 0 && Tower.Part<Boss>().Fight is AgahnimFight && Game.Link.Facing != (face == Up ? Facing.Up : face == Down ? Facing.Down : face == Left ? Facing.Left : Facing.Right))
            {
                return face;
            }
            if (_rest == 0)
            {
                _rest = 18;
                _cuts++;
                return face | Sword;
            }
            return _rest is > 14 or >= 3 ? 0 : face;
        }
        var goals = new List<(int, int)>();
        foreach (var (gx, gy) in new[] { (fx - 22, fy), (fx + 22, fy), (fx, fy - 22), (fx, fy + 22) })
        {
            for (int k = 0; k < 4; k++)
            {
                int x = (gx - 8) / 8 + (k & 1), y = (gy - 8) / 8 + (k >> 1);
                if (floor.StandTile(x, y) && !Paths.IsEdge(floor.Storey, x, y) && !Brittle(floor, x, y))
                {
                    goals.Add((x, y));
                }
            }
        }
        if (goals.Count == 0)
        {
            goals.Add(NearestSafe(floor, fx, fy));
        }
        return Walk(floor, goals, false);
    }

    private static bool Brittle(Floor floor, int x, int y) => floor.Storey.Trick == Trick.Crumble && !floor.Storey.IsRiddle && !floor.Storey.IsFirm(x, y);

    private static (int, int) NearestSafe(Floor floor, int fx, int fy)
    {
        int least = int.MaxValue;
        (int, int) best = (31, 40);
        for (int y = 0; y < 63; y++)
        {
            for (int x = 0; x < 63; x++)
            {
                int far = (x * 8 + 8 - fx) * (x * 8 + 8 - fx) + (y * 8 + 8 - fy) * (y * 8 + 8 - fy);
                if (far < least && floor.StandTile(x, y) && !Paths.IsEdge(floor.Storey, x, y) && !Brittle(floor, x, y))
                {
                    least = far;
                    best = (x, y);
                }
            }
        }
        return best;
    }

    // one of the eight ways that leads farthest off, on firm ground
    private static int Away(Floor floor, int fx, int fy)
    {
        var (lx, ly) = floor.LinkAt;
        ly += 8;
        int best = 0;
        float most = -1;
        for (int k = 0; k < 8; k++)
        {
            int dx = k is 1 or 2 or 3 ? 1 : k is 5 or 6 or 7 ? -1 : 0, dy = k is 0 or 1 or 7 ? -1 : k is 3 or 4 or 5 ? 1 : 0;
            int x = lx + dx * 12, y = ly + dy * 12;
            if (!floor.Stand(x, y) || Paths.IsEdge(floor.Storey, x >> 3, y >> 3))
            {
                continue;
            }
            float far = MathF.Sqrt((x + 8 - fx) * (x + 8 - fx) + (y + 8 - fy) * (y + 8 - fy));
            if (far > most)
            {
                most = far;
                best = (dx > 0 ? Right : dx < 0 ? Left : 0) | (dy > 0 ? Down : dy < 0 ? Up : 0);
            }
        }
        return best;
    }

    // (HB_TELL: says where there is no way, once a second)
    private static int Walk(Floor floor, IReadOnlyList<(int X, int Y)> goals, bool stairs)
    {
        int keys = OnFoot(floor, goals, stairs, out bool never);
        if (never && Lab.Has("TELL") && Tower.Frame % 60 == 0)
        {
            Tower.Say($"NO WAY from {floor.LinkAt} to {string.Join(" ", goals.Take(4))}");
        }
        return (never || (floor.Storey.Stars.Count > 0 || floor.Storey.Restless) && !(stairs && floor.LinkAt.Y < (Storeys.Top + 7) * 8)) && !s_asking && floor.Storey.Trick != Trick.None ? Asked(floor, goals) ?? keys : keys;
    }

    // no way on foot: the trick's guide knows what to do (and asks for a walk to some other place, but not again for a guide)
    private static bool s_asking;

    private static int? Asked(Floor floor, IReadOnlyList<(int X, int Y)> goals)
    {
        s_asking = true;
        int? keys = Guides.Stuck(floor, goals, places => Walk(floor, places, false));
        s_asking = false;
        return keys;
    }

    private static int OnFoot(Floor floor, IReadOnlyList<(int X, int Y)> goals, bool stairs, out bool never)
    {
        never = false;
        var (lx, ly) = floor.LinkAt;
        ly += 8;
        int goal = (floor.Storey.Up.X + 1) * 8;
        if (stairs && Math.Abs(lx - goal) <= 2 && ly <= (Storeys.Top + 5) * 8 + 10)
        {
            return Up | (lx < goal - 1 ? Right : lx > goal + 1 ? Left : 0);
        }
        var way = Paths.To(floor, goals);
        int At(int p, int q) => p is < 0 or > 62 || q is < 0 or > 62 ? -1 : way[q * 64 + p];
        int x = (lx + 4) / 8, y = (ly + 4) / 8, ox = lx - x * 8, oy = ly - y * 8, far = At(x, y);
        if (far == 0)
        {
            return stairs ? lx < goal ? Right : lx > goal ? Left : Up : 0;
        }
        if (far < 0)
        {
            for (int k = 0; k < 49; k++)
            {
                int p = x + k % 7 - 3, q = y + k / 7 - 3;
                if (At(p, q) >= 0 && (floor.Storey.Trick != Trick.Blocks || Math.Abs(p - x) < 2 && Math.Abs(q - y) < 2))
                {
                    return (lx < p * 8 ? Right : lx > p * 8 ? Left : 0) | (ly < q * 8 ? Down : ly > q * 8 ? Up : 0);
                }
            }
            never = true;
            return 0;
        }
        foreach (var (p, q, key) in new[] { (x, y - 1, Up), (x, y + 1, Down), (x - 1, y, Left), (x + 1, y, Right) })
        {
            if (At(p, q) is >= 0 and var next && next < far)
            {
                int loose = Paths.IsEdge(floor.Storey, x, y) || Paths.IsEdge(floor.Storey, p, q) ? 0 : 2;
                return p != x ? oy > loose ? Up : oy < -loose ? Down : key : ox > loose ? Left : ox < -loose ? Right : key;
            }
        }
        return 0;
    }
}
