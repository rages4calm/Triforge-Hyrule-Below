using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_LAST=n: a robot for the last fight, which begins with n blows done. HB_LIFE=1: it keeps its real hearts.
/// HB_DOWN=hit, walk or skip: how it leaves the roof afterwards; without it waits.
/// HB_POSES=pose:pose:...: every step of these poses, four ways, as a sheet on the screen.
internal sealed class LastTest : Part
{
    private const int Up = (int)Buttons.Up, Down = (int)Buttons.Down, Left = (int)Buttons.Left, Right = (int)Buttons.Right, Sword = (int)Buttons.B;

    public override bool OnStage => true;

    private int _cut, _seen, _since, _hurts;
    private string _act = "";
    private (int X, int Y) _goal;

    public override void Arrive(Floor floor, Way way)
    {
        if (Lab.Has("LAST") && floor.Number == 100 && !Tower.Stage)
        {
            floor.Record.Wounds = Math.Max(floor.Record.Wounds, Lab.Number("LAST", 0));
        }
    }

    public override void Hurt(DamageArgs blow)
    {
        if (Lab.Has("LAST"))
        {
            _hurts++;
            Tower.Say($"  {Tower.Frame}: hurt, {blow.Amount}/8, in {_act}");
        }
    }

    public override void Leave(Floor floor, Way way)
    {
        if (Lab.Has("LAST"))
        {
            Tower.Say($"{Tower.Frame}: he leaves floor {floor.Number} by {way}, hurt {_hurts} times");
            Robot.Keys = 0;
        }
    }

    // walks and cuts like somebody who has understood the fight, but not always in time
    private void Fight(Floor floor)
    {
        var last = Tower.Part<LastFight>();
        var now = last.Now;
        if (now.Act != _act)
        {
            Tower.Say($"{Tower.Frame}: {now.Act} (after {Tower.Frame - _since} frames), {floor.Record.Wounds} blows, hurt {_hurts} times, {Game.Link.Health}/8");
            (_act, _since) = (now.Act, Tower.Frame);
        }
        if (!Lab.Has("LIFE"))
        {
            Game.Link.Health = Game.Link.MaxHealth;
        }
        var (lx, ly) = floor.LinkAt;
        float dx = now.X - lx, dy = now.Y - ly, far = MathF.Sqrt(dx * dx + dy * dy);
        int keys = 0;
        _cut = Math.Max(0, _cut - 1);
        switch (now.Act)
        {
            case "Waits":
                keys = To(floor, 248, 330);
                break;
            case "Meets":
                break;
            case "Echo":
                // a round over the roof; when he is near and on his way: turn round and cut
                if (now.Solid && far < 44 && _cut < 12)
                {
                    keys = Cut(dx, dy);
                    break;
                }
                if (Tower.Frame % 70 == 0 || Math.Abs(lx - _goal.X) + Math.Abs(ly - _goal.Y) < 14)
                {
                    _seen++;
                    _goal = (_seen % 4) switch { 0 => (170, 280), 1 => (330, 280), 2 => (330, 380), _ => (170, 380) };
                }
                keys = To(floor, _goal.X, _goal.Y);
                break;
            case "Mirror":
                // to the nearest slab whose other side is missing
                (int X, int Y)? best = null;
                var ways = Paths.To(floor, [(lx >> 3, ly >> 3)]);
                int least = int.MaxValue;
                for (int c = 0; c < 9; c++)
                {
                    for (int r = 0; r < 7; r++)
                    {
                        var (x, y) = LastSquares.Corner(c, r);
                        int at = (y + 4 >> 3) * 64 + (x + 8 >> 3);
                        if (c != 4 && last.Squares.IsThere(c, r) && now.Solid != last.Squares.IsThere(8 - c, r) && ways[at] >= 0 && ways[at] < least && (lx < 248) == (c < 4))
                        {
                            (least, best) = (ways[at], (x + 8, y + 4));
                        }
                    }
                }
                keys = best is { } goal ? To(floor, goal.X, goal.Y) : To(floor, lx < 248 ? 190 : 306, 320 + (Tower.Frame / 60 % 2 == 0 ? 20 : -20));
                break;
            case "Himself":
                if (now.Tired && now.Solid)
                {
                    keys = far < 30 && _cut < 12 ? Cut(dx, dy) : _cut < 12 ? To(floor, (int)now.X, (int)now.Y) : 0;
                }
                else if (far < 60)
                {
                    keys = To(floor, (int)(lx - dx / Math.Max(1, far) * 40 - dy / Math.Max(1, far) * 24), (int)(ly - dy / Math.Max(1, far) * 40 + dx / Math.Max(1, far) * 24));
                }
                else
                {
                    keys = To(floor, 248, 320);
                }
                break;
        }
        Robot.Keys = keys;
    }

    private int _morning;

    private void Morning(Floor floor)
    {
        if (_morning++ == 0)
        {
            Tower.Say($"{Tower.Frame}: the morning begins, open {floor.Record.Open}");
        }
        var (lx, ly) = floor.LinkAt;
        var (cx, cy) = LastLight.Hen;
        _cut = Math.Max(0, _cut - 1);
        Robot.Keys = _morning < 200 ? 0 : Lab.Text("DOWN") switch
        {
            "hit" => Math.Abs(lx - (cx - 30)) + Math.Abs(ly - (cy - 18)) > 5 && _cut == 0 && Game.Link.Facing != Facing.Right ? To(floor, cx - 30, cy - 18) : Cut(1, 0),
            "walk" => Down,
            "skip" => (int)Buttons.Start,
            _ => 0,
        };
    }

    // turn, and one frame later the sword
    private int Cut(float dx, float dy)
    {
        var way = Math.Abs(dx) > Math.Abs(dy) ? dx < 0 ? Facing.Left : Facing.Right : dy < 0 ? Facing.Up : Facing.Down;
        int key = way switch { Facing.Up => Up, Facing.Down => Down, Facing.Left => Left, _ => Right };
        if (Game.Link.Facing != way)
        {
            return key;
        }
        if (_cut == 0)
        {
            _cut = 22;
            return Sword;
        }
        return _cut > 18 ? Sword : 0;
    }

    private static int To(Floor floor, int x, int y)
    {
        var (lx, ly) = floor.LinkAt;
        var goal = floor.NearestStand(x, y);
        var ways = Paths.To(floor, [(goal.X >> 3, goal.Y >> 3)]);
        int tx = lx + 3 >> 3, ty = ly + 3 >> 3, here = ways[ty * 64 + tx];
        if (here <= 0)
        {
            return (goal.X < lx - 2 ? Left : goal.X > lx + 2 ? Right : 0) | (goal.Y < ly - 2 ? Up : goal.Y > ly + 2 ? Down : 0);
        }
        int keys = 0, best = here;
        foreach (var (i, j, key) in new[] { (-1, 0, Left), (1, 0, Right), (0, -1, Up), (0, 1, Down) })
        {
            int there = ways[(ty + j) * 64 + tx + i];
            if (there >= 0 && there < best)
            {
                (best, keys) = (there, key);
            }
        }
        // (into the middle of the tile's lane first)
        if (keys is Left or Right && Math.Abs(ly - ty * 8) > 2)
        {
            keys |= ly > ty * 8 ? Up : Down;
        }
        if (keys is Up or Down && Math.Abs(lx - tx * 8) > 2)
        {
            keys |= lx > tx * 8 ? Left : Right;
        }
        return keys;
    }

    private readonly List<(BodyPose Pose, int Step, Facing Way)> _wanted = new();
    private readonly List<ActorPicture> _have = new();
    private int _at = -1;

    public override void Frame(Floor floor)
    {
        if (Lab.Has("LAST") && floor.Number == 100 && !Tower.Stage)
        {
            Fight(floor);
        }
        else if (Lab.Has("LAST") && floor.Number == 100 && Tower.Part<LastMorning>().IsOn)
        {
            Morning(floor);
        }
        if (Lab.List("POSES") is not { Length: > 0 } list || Tower.Frame < 40)
        {
            return;
        }
        if (_at < 0)
        {
            foreach (int pose in list.SelectMany(l => l))
            {
                foreach (var way in new[] { Facing.Down, Facing.Up, Facing.Left, Facing.Right })
                {
                    for (int step = 0; step < Math.Min(16, PlayerCharacter.StepsOf((BodyPose)pose)); step++)
                    {
                        _wanted.Add(((BodyPose)pose, step, way));
                    }
                }
                Tower.Say($"pose {(BodyPose)pose}: {PlayerCharacter.StepsOf((BodyPose)pose)} steps");
            }
            _at = 0;
        }
        else if (_at > 0 && _have.Count < _wanted.Count)
        {
            _have.Add(LinkPicture.Now(true));
        }
        if (_at < _wanted.Count)
        {
            var next = _wanted[_at++];
            (Game.Link.Pose, Game.Link.PoseStep, Game.Link.Facing) = (next.Pose, next.Step, next.Way);
            if (_at == 1)
            {
                _have.Clear();
            }
            return;
        }
        Game.Link.Pose = null;
    }

    public override void Always()
    {
        // HB_DUMP=frame: the floors' pictures as they are used then
        if (Lab.Number("DUMP", -1) == Tower.Frame)
        {
            for (int i = 0; i < Tower.View.Levels.Count; i++)
            {
                File.WriteAllBytes(Path.Combine(Game.Launch.Get("OUT"), $"level{i}.raw"), System.Runtime.InteropServices.MemoryMarshal.AsBytes<uint>(Tower.View.Levels[i].Px).ToArray());
            }
        }
        if (_at < 0 || _have.Count < _wanted.Count)
        {
            return;
        }
        int x = -80, y = -6;
        var last = (_wanted[0].Pose, _wanted[0].Way);
        for (int i = 0; i < _have.Count; i++)
        {
            if ((_wanted[i].Pose, _wanted[i].Way) != last)
            {
                last = (_wanted[i].Pose, _wanted[i].Way);
                (x, y) = (-80, y + 40);
            }
            if (_have[i] is { } look)
            {
                Game.Graphics.DrawScreenInFront(look.Image, x + 10 + look.OffsetX, y + 10 + look.OffsetY);
            }
            x += 36;
        }
    }
}
