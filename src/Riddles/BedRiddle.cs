using Triforge.Api;

namespace HyruleBelow;

/// The night guard sleeps in a bed on wheels. It rolls until something stops it. Put him on his mat, and don't wake him.
internal sealed class BedRiddle : Riddle
{
    private const int N = 6, Cell = 32;
    private static readonly (int X, int Y)[] s_ways = [(0, -1), (0, 1), (-1, 0), (1, 0)];
    private static readonly string[] s_bumps = ["Zzz... ow.", "Five more minutes...", "Not the stairs...", "Mother?", "...is it Monday?", "Wheee... zzz.", "Who's driving...", "Zzz... left here."];

    private bool[] _stone = new bool[N * N];
    private int[] _far = [];           // moves from each cell to the mat; -1: none
    private (int X, int Y) _home, _mat, _at;
    private float _bx, _by;
    private int _way = -1, _push, _pushed = -1, _bumps, _stuck, _moves;

    public override string Hello => Hard == 0 ? "The night guard is asleep. In a bed with wheels. Please park him on his mat." : Hard == 1 ? "He is asleep again. The wheels were a mistake." : "Same guard. More furniture.";
    public override string Help => "The bed rolls until something stops it. Lean against it for a moment.";
    public override string More => "Look where the bed would stop: at a crate or at the edge. Then push it so that it stops in line with the way out.";
    public override string Bravo => Hard == 0 ? "He never noticed. Neither did his boss." : null;

    public override void Start()
    {
        var r = Floor.Random("bed");
        int want = Hard switch { 0 => 3, 1 => 4, 2 => 6, _ => 7 };
        for (int turn = 0; ; turn++)
        {
            int stones = 5 + r.Below(4);
            _stone = new bool[N * N];
            for (int k = 0; k < stones; k++)
            {
                _stone[r.Below(N * N)] = true;
            }
            _mat = (r.Below(N), r.Below(N));
            if (_stone[_mat.Y * N + _mat.X])
            {
                continue;
            }
            Measure();
            var starts = Enumerable.Range(0, N * N).Where(c => _far[c] >= want - turn / 300 && _far[c] <= want + 1).ToList();
            if (starts.Count > 0)
            {
                int c = r.Of(starts);
                _home = (c % N, c / N);
                break;
            }
        }
        _at = _home;
        (_bx, _by) = (Puzzles.Left + _at.X * Cell, Puzzles.Top + _at.Y * Cell);
    }

    private bool Blocked(int x, int y) => x is < 0 or >= N || y is < 0 or >= N || _stone[y * N + x];

    private (int X, int Y) Roll((int X, int Y) from, int way)
    {
        var (dx, dy) = s_ways[way];
        while (!Blocked(from.X + dx, from.Y + dy))
        {
            from = (from.X + dx, from.Y + dy);
        }
        return from;
    }

    // where he can walk with the bed there: the field and the free way all round it (R x R), from outside
    private const int R = N + 2;

    private bool[] Walks((int X, int Y) bed)
    {
        var free = new bool[R * R];
        var next = new Queue<int>();
        free[0] = true;
        next.Enqueue(0);
        while (next.TryDequeue(out int t))
        {
            foreach (var (dx, dy) in s_ways)
            {
                int x = t % R + dx, y = t / R + dy;
                if (x is < 0 or >= R || y is < 0 or >= R || free[y * R + x] || (x - 1, y - 1) == bed || x is > 0 and <= N && y is > 0 and <= N && _stone[(y - 1) * N + x - 1])
                {
                    continue;
                }
                free[y * R + x] = true;
                next.Enqueue(y * R + x);
            }
        }
        return free;
    }

    // he gets behind it, and is not shut in when it has rolled away
    private bool CanPush((int X, int Y) at, int way)
    {
        int behind = (at.Y - s_ways[way].Y + 1) * R + at.X - s_ways[way].X + 1;
        return Walks(at)[behind] && Walks(Roll(at, way))[behind];
    }

    private void Measure()
    {
        _far = new int[N * N];
        Array.Fill(_far, -1);
        _far[_mat.Y * N + _mat.X] = 0;
        for (bool more = true; more;)
        {
            more = false;
            for (int c = 0; c < N * N; c++)
            {
                if (_stone[c])
                {
                    continue;
                }
                for (int w = 0; w < 4; w++)
                {
                    var to = Roll((c % N, c / N), w);
                    int far = _far[to.Y * N + to.X];
                    if (to != (c % N, c / N) && CanPush((c % N, c / N), w) && far >= 0 && (_far[c] < 0 || _far[c] > far + 1))
                    {
                        _far[c] = far + 1;
                        more = true;
                    }
                }
            }
        }
    }

    private void Block(int x, int y, bool on) => Solid(Puzzles.Left / 8 + x * 4, Puzzles.Top / 8 + y * 4, 4, 4, on);

    protected override void Ready()
    {
        if (Won > 0)
        {
            _at = _mat;
            (_bx, _by) = (Puzzles.Left + _at.X * Cell, Puzzles.Top + _at.Y * Cell);
        }
        for (int c = 0; c < N * N; c++)
        {
            Block(c % N, c / N, Full((c % N, c / N)));   // (the free ones too: the bed of the last visit stood somewhere else)
        }
        Everybody(Bounce);
    }

    // he fell into one of them from the floor above (or with several players: another one has rolled the bed onto him): he bounces
    // off, to the nearest place he can walk away from
    private void Bounce()
    {
        if (!Enumerable.Range(0, N * N).Any(c => Full((c % N, c / N)) && Math.Abs(Cx - Middle(c % N, true)) < 24 && Math.Abs(Cy - Middle(c / N, false)) < 24))
        {
            return;
        }
        var free = Walks(_at);
        int to = Enumerable.Range(0, R * R).Where(c => free[c])
            .MinBy(c => MathF.Pow(Middle(c % R - 1, true) - Cx, 2) + MathF.Pow(Middle(c / R - 1, false) - Cy, 2));
        Throw(Middle(to % R - 1, true), Middle(to / R - 1, false));
    }

    private bool Full((int X, int Y) cell) => cell == _at || _stone[cell.Y * N + cell.X];
    private static int Middle(int cell, bool across) => (across ? Puzzles.Left : Puzzles.Top) + cell * Cell + Cell / 2;

    protected override void Work()
    {
        float tx = Puzzles.Left + _at.X * Cell, ty = Puzzles.Top + _at.Y * Cell;
        if (_way >= 0)
        {
            _bx += Math.Clamp(tx - _bx, -4, 4);
            _by += Math.Clamp(ty - _by, -4, 4);
            if (_bx == tx && _by == ty)
            {
                _way = -1;
                Game.Sound.PlayEffect(SoundEffect.Thud);
                Say(s_bumps[_bumps++ % s_bumps.Length], tx + 16, ty - 10, 70);
                Done = _at == _mat ? 1 : 0;
            }
            return;
        }
        // from here no way leads there, or Link is shut in: he gets up, still asleep, and wheels himself home
        int cx = Math.Clamp((int)MathF.Floor((Cx - Puzzles.Left) / (float)Cell) + 1, 0, R - 1), cy = Math.Clamp((int)MathF.Floor((Cy - Puzzles.Top) / (float)Cell) + 1, 0, R - 1);
        bool shut = !Walks(_at)[cy * R + cx] && (cx - 1, cy - 1) != _at && !Blocked(cx - 1, cy - 1);
        if (Crew.IsMany && !shut)
        {
            Everybody(() => shut |= IsShut());
        }
        _stuck = shut || _far[_at.Y * N + _at.X] < 0 ? _stuck + 1 : 0;
        if (_stuck > 50)
        {
            if (AnyIn(Puzzles.Left + _home.X * Cell - 13, Puzzles.Top + _home.Y * Cell - 13, 59, 59))
            {
                return;   // (Link stands there: when he has gone)
            }
            Block(_at.X, _at.Y, false);
            _at = _home;
            Block(_at.X, _at.Y, true);
            (_bx, _by) = (Puzzles.Left + _at.X * Cell, Puzzles.Top + _at.Y * Cell);
            _stuck = 0;
            Slip();
            Say("Zzz... wrong floor...", _bx + 16, _by - 10, 100);
            return;
        }
        if (Crew.IsMany)
        {
            PushOfMany();
        }
        else
        {
            Push();
        }
    }

    private bool IsShut()
    {
        int x = Math.Clamp((int)MathF.Floor((Cx - Puzzles.Left) / (float)Cell) + 1, 0, R - 1), y = Math.Clamp((int)MathF.Floor((Cy - Puzzles.Top) / (float)Cell) + 1, 0, R - 1);
        return !Walks(_at)[y * R + x] && (x - 1, y - 1) != _at && !Blocked(x - 1, y - 1);
    }

    // the one who pushes now is the one it is about; who stands where the bed rolls to jumps aside
    private void PushOfMany()
    {
        bool pushes = false;
        var was = _at;
        Everybody(() =>
        {
            if (!pushes && PushedBy() >= 0)
            {
                pushes = true;
                Push();
            }
        });
        if (!pushes)
        {
            (_push, _pushed) = (0, -1);
        }
        if (_at != was)
        {
            Everybody(() =>
            {
                if (Math.Abs(Cx - Middle(_at.X, true)) < 24 && Math.Abs(Cy - Middle(_at.Y, false)) < 24)
                {
                    Bounce();
                }
            });
        }
    }

    // the way he pushes it: 0 up, 1 down, 2 left, 3 right; -1: not at all
    private int PushedBy()
    {
        float dx = _bx + 16 - Cx, dy = _by + 16 - Cy;
        var held = Tower.Held & (Buttons.Up | Buttons.Down | Buttons.Left | Buttons.Right);
        return held switch
        {
            Buttons.Up when dy is < 0 and >= -28 && Math.Abs(dx) < 15 => 0,
            Buttons.Down when dy is > 0 and <= 28 && Math.Abs(dx) < 15 => 1,
            Buttons.Left when dx is < 0 and >= -28 && Math.Abs(dy) < 15 => 2,
            Buttons.Right when dx is > 0 and <= 28 && Math.Abs(dy) < 15 => 3,
            _ => -1,
        };
    }

    private void Push()
    {
        int way = PushedBy();
        _push = way >= 0 && way == _pushed ? _push + 1 : 0;
        _pushed = way;
        if (_push < 14)
        {
            return;
        }
        _push = 0;
        var to = Roll(_at, way);
        if (to == _at)
        {
            Say("Zzz... wall.", _bx + 16, _by - 10, 50);
            return;
        }
        Block(_at.X, _at.Y, false);
        _at = to;
        Block(_at.X, _at.Y, true);
        _way = way;
        _moves++;
        Game.Sound.PlayEffect(SoundEffect.HeavyPush);
    }

    private static Pic s_bed;

    public override void Draw(bool here)
    {
        for (int i = 0; i < N * N; i++)
        {
            if (!_stone[i])
            {
                Put(RiddleArt.Slab(32, 32, (i + i / N) % 2 == 0 ? 0x8890a8 : 0x7c84a0, true), Puzzles.Left + i % N * Cell, Puzzles.Top + i / N * Cell);
            }
        }
        Put(RiddleArt.Mat, Puzzles.Left + _mat.X * Cell, Puzzles.Top + _mat.Y * Cell);
        for (int i = 0; i < N * N; i++)
        {
            if (_stone[i])
            {
                float y = Puzzles.Top + i / N * Cell;
                Put(RiddleArt.Pillar, Puzzles.Left + i % N * Cell + 2, y - 4, y + 28);
            }
        }
        s_bed ??= RiddleArt.BedWith(RiddleArt.Creature(SpriteId.GreenSwordSoldier, 0, 2));
        float bx = Won > 0 && Won > 9000 ? Puzzles.Left + _mat.X * Cell : _bx, by = Won > 9000 ? Puzzles.Top + _mat.Y * Cell : _by;
        Put(s_bed, bx, by - 8, by + 28);
        if (here && _way < 0)
        {
            int z = Age / 3 % 40;
            if (z < 30)
            {
                Game.Graphics.DrawWorldInFront(s_z, 0, Floor.ToWorldX((int)(bx + 22 + z / 5 + 2 * MathF.Sin(z * .3f))), Floor.ToWorldY((int)(by - 4 - z / 2)), 3);
            }
        }
    }

    private static readonly ModImage s_z = Numbers.Words("z", Numbers.White);

#if LAB
    public override int Play(Func<float, float, Func<int, int, bool>, int> walk)
    {
        int here = _far[_at.Y * N + _at.X];
        if (_way >= 0 || here <= 0)
        {
            return 0;
        }
        for (int w = 0; w < 4; w++)
        {
            var to = Roll(_at, w);
            if (to == _at || !CanPush(_at, w) || _far[to.Y * N + to.X] != here - 1)
            {
                continue;
            }
            var (dx, dy) = s_ways[w];
            float x = _bx + 16 - dx * 26, y = _by + 16 - dy * 26;
            bool there = dx != 0 ? Math.Abs(Cy - y) < 7 && Math.Abs(Cx - x) < 12 : Math.Abs(Cx - x) < 7 && Math.Abs(Cy - y) < 12;
            return there ? (int)(w == 0 ? Buttons.Up : w == 1 ? Buttons.Down : w == 2 ? Buttons.Left : Buttons.Right) : walk(x, y, null);
        }
        return 0;
    }
#endif
}
