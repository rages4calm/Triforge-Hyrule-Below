using Triforge.Api;

namespace HyruleBelow;

/// Block 3: a star on the floor. One step on it, and floor and sky change places, in a wave from the star outward.
/// On the brave floor they do it by themselves, and for a moment both are there. On the riddle's floor three lights lie on
/// isles, each of which can be reached only while the right bridges are there.
internal sealed class Star : Part
{
    private const float Wave = .16f;                            // frames for each pixel away from the star
    private const int Comes = 32, Both = 46, Period = 216, Warns = 60;   // the brave floor's rhythm, in frames
    private const int Flight = 44;                              // a fetched light on its way to the sign

    private readonly List<(int X, int Y, int After)> _falls = new();     // squares that will go
    private readonly List<(int X, int Y, int Age, int Light)> _flying = new();
    private readonly List<(float X, float Y, int Age, int Kind)> _glints = new();
    private readonly Dictionary<Storey.Panel, (uint[] Outline, uint[] Twinkle)> _pictures = new();
    private readonly Dictionary<Storey.Panel, float> _pale = new();      // how much of a missing panel's outline is seen
    private Floor _floor, _left;
    private readonly bool[] _used = new bool[Crew.Most];   // he has not stepped off since the last swap (each of them for himself)
    private int _swapped, _clock;
    private (float X, float Y) _from;   // where the last wave began

    /// 0: the squares are as at first, 1: the two sets have changed places.
    public int State { get; private set; }

    /// He has not stepped off a star since its last swap.
    public bool IsOn => _used[0];

    /// Nothing falls or comes now.
    public bool IsStill => _falls.Count == 0 && _floor?.Platform is not { IsRising: true };

    /// The brave floor: so many frames until the old squares fall while both sets are there; 0: only one set is there.
    public int BothFor => _floor is { Storey.Restless: true } && _clock is >= Comes and < Comes + Both ? Comes + Both - _clock : 0;

    /// The brave floor: so many frames until the ground under feet at this tile (2 x 2 tiles) falls; 999: it stays.
    public int HoldsFor(int tx, int ty)
    {
        if (_floor is not { Storey.Restless: true, Platform: { } platform })
        {
            return 999;
        }
        int least = 999, grain = _floor.Storey.Grain;
        foreach (var (x, y) in _floor.Storey.Squares)
        {
            if (x >= tx * 8 + 16 || y >= ty * 8 + 16 || x + grain <= tx * 8 || y + grain <= ty * 8)
            {
                continue;
            }
            if (platform.Missing.Contains((x, y)))
            {
                least = platform.IsLoose(x, y) ? 0 : least;   // (it shakes already; else it is a hole)
                continue;
            }
            int falls = Period - _clock + Comes + Both;
            foreach (var (fx, fy, after) in _falls)
            {
                if (fx == x && fy == y)
                {
                    falls = after;
                }
            }
            least = Math.Min(least, falls);
        }
        return least;
    }

    /// The riddle: is this light still there?
    public bool IsThere(int light) => _floor != null && (Got(_floor) >> light & 1) == 0;

    private static bool Is(Floor floor) => floor.Storey is { Trick: Trick.Star, Squares.Count: > 0 };

    private static int Got(Floor floor) => floor.Record.Notes.GetValueOrDefault("star.lights");

    public override void Begin(bool resumed)
    {
        Forget();
        _left = null;
    }

    public override void End()
    {
        Forget();
        _left = null;
    }

    private void Forget()
    {
        _falls.Clear();
        _flying.Clear();
        _glints.Clear();
        _pictures.Clear();
        _pale.Clear();
        _floor = null;
        _swapped = -999;
        _clock = Comes + Both;
        Array.Fill(_used, true);   // (who lands on a star has not stepped on it)
        State = 0;
    }

    private (uint[] Outline, uint[] Twinkle) PictureOf(Storey.Panel panel) =>
        _pictures.TryGetValue(panel, out var pictures) ? pictures : _pictures[panel] = (TrickArt.Outline(panel), TrickArt.Twinkle(panel));

    // every visit begins with the squares as at first (Drawn: before anything of it is seen)
    public override void Drawn(Floor floor)
    {
        Forget();
        if (!Is(floor))
        {
            return;
        }
        floor.Platform?.Restore();
        _floor = floor;
        foreach (var panel in floor.Storey.Panels)
        {
            PictureOf(panel);
            _pale[panel] = 1;
        }
        if (floor.Storey.IsRiddle)
        {
            floor.Plan.Count = floor.Storey.StarLights.Count;
            floor.Plan.Done = System.Numerics.BitOperations.PopCount((uint)Got(floor));
        }
    }

    public override void Arrive(Floor floor, Way way)
    {
        // the floor he came from is whole again when he looks down on it
        if (_left != null && _left != floor && _left.HasPicture)
        {
            _left.Platform?.Restore();
        }
        _left = null;
        if (_floor != floor || floor.Record.Open)
        {
            return;
        }
        var (note, line) = floor.Storey.IsRiddle ? ("star.riddle", "Three lights went missing. The stars know the way. Mostly.")
            : floor.Storey.Restless ? ("star.brave", "This floor cannot make up its mind. Please keep the beat.")
            : ("star.told", "Mind the star. It has opinions about where the floor goes.");
        if (floor.Kind != FloorKind.Captain && Tower.Climb.Notes.TryAdd(note, 1))
        {
            Tower.Announce(line);
        }
    }

    public override void Leave(Floor floor, Way way)
    {
        if (_floor == floor)
        {
            _left = floor;
        }
    }

    public override void Frame(Floor floor)
    {
        if (_floor != floor || floor.Platform is not { } platform)
        {
            return;
        }
        for (int k = _falls.Count - 1; k >= 0; k--)
        {
            var (x, y, after) = _falls[k];
            if (after > 0)
            {
                _falls[k] = (x, y, after - 1);
                continue;
            }
            _falls.RemoveAt(k);
            floor.Break(x, y);
        }
        if (floor.Storey.Restless)
        {
            if (++_clock >= Period)
            {
                _clock = 0;
                var (x, y) = floor.LinkAt;
                Swap(floor, platform, x + 8, y + 16, Comes + Both);
            }
        }
        else
        {
            Crew.Each(Step, floor, platform);
        }
        if (floor.Storey.IsRiddle && !floor.Record.Open)
        {
            Fetch(floor);
        }
    }

    private void Step(Floor floor, Platform platform)
    {
        var (lx, ly) = floor.LinkAt;
        foreach (var (sx, sy) in floor.Storey.Stars)
        {
            int cx = sx * 8 + 8, cy = sy * 8 + 8;
            if (Game.Link.Z > 0 || Math.Abs(lx + 8 - cx) >= 11 || Math.Abs(ly + 16 - cy) >= 11)
            {
                continue;
            }
            if (!_used[Crew.Now] && IsStill)
            {
                _used[Crew.Now] = true;
                Swap(floor, platform, cx, cy, 8);
                Game.Sound.PlayEffect(SoundEffect.Chime);
                for (int k = 0; k < 14; k++)
                {
                    _glints.Add((cx + 13 * MathF.Sin(k * .9f), cy + 11 * MathF.Cos(k * .9f), -k % 5, k % 3));
                }
            }
            return;
        }
        _used[Crew.Now] = false;
    }

    /// For the tower's hand: as if somebody had stepped on the first star. rest: so long nothing falls yet.
    internal bool Touch(Floor floor, int rest)
    {
        if (_floor != floor || floor.Platform is not { } platform || floor.Storey.Restless || floor.Storey.Stars.Count == 0 || !IsStill)
        {
            return false;
        }
        var (x, y) = floor.Storey.Stars[0];
        Swap(floor, platform, x * 8 + 8, y * 8 + 8, rest);
        Game.Sound.PlayEffect(SoundEffect.Chime);
        return true;
    }

    /// The two sets of squares change places, from this place outward. rest: so long nothing falls.
    private void Swap(Floor floor, Platform platform, float fromX, float fromY, int rest)
    {
        State = 1 - State;
        _swapped = Tower.Frame;
        _from = (fromX, fromY);
        bool brave = floor.Storey.Restless;
        foreach (var (x, y) in floor.Storey.Squares)
        {
            float half = floor.Storey.Grain / 2f, dx = x + half - fromX, dy = y + half - fromY;
            int far = (int)(MathF.Sqrt(dx * dx + dy * dy) * (brave ? .05f : Wave));
            if (platform.Missing.Contains((x, y)))
            {
                floor.Rise(x, y, brave ? far / 3 : far + 6);
            }
            else
            {
                _falls.Add((x, y, far + rest));
            }
        }
        Game.Sound.PlayEffect(brave ? SoundEffect.MantleSlide : SoundEffect.Shatter);
    }

    // ---- the riddle's lights

    private void Fetch(Floor floor)
    {
        Crew.Each(Take, floor);
        for (int k = _flying.Count - 1; k >= 0; k--)
        {
            var (x, y, age, light) = _flying[k];
            _flying[k] = (x, y, age + 1, light);
            if (age + 1 >= Flight)
            {
                _flying.RemoveAt(k);
                floor.Plan.Done++;
                Game.Sound.PlayEffect(SoundEffect.Blip);
            }
        }
    }

    private void Take(Floor floor)
    {
        var storey = floor.Storey;
        var (lx, ly) = floor.LinkAt;
        for (int k = 0; k < storey.StarLights.Count; k++)
        {
            int x = storey.StarLights[k].X * 8 + 8, y = storey.StarLights[k].Y * 8 + 8;
            if (IsThere(k) && Math.Abs(lx + 8 - x) < 13 && Math.Abs(ly + 14 - y) < 14)
            {
                floor.Record.Notes["star.lights"] = Got(floor) | 1 << k;
                _flying.Add((x, y, 0, k));
                Game.Sound.PlayEffect(SoundEffect.KeyPickup);
                Tower.SaveSoon();
            }
        }
    }

    // ---- what is seen of it

    public override void Always()
    {
        if (Tower.View == null)
        {
            return;
        }
        // the riddle's lights are seen from the floor above too
        if (Tower.Here is { Number: > 1 } above && Tower.Known(above.Number - 1) is { Storey: { IsRiddle: true, Trick: Trick.Star }, Record.Open: false } below)
        {
            for (int k = 0; k < below.Storey.StarLights.Count; k++)
            {
                if ((Got(below) >> k & 1) == 0)
                {
                    var pic = TrickArt.StarLights[Tower.Frame / 16 % 2];
                    Tower.View.Things.Add(new(pic.Px, pic.W, pic.H, below.Storey.StarLights[k].X * 8 + 3, below.Storey.StarLights[k].Y * 8 + 1, Tower.View.Step - 4, 1, 0, 0));
                }
            }
        }
        if (_floor is not { } floor || Tower.Here != floor || floor.Platform is not { } platform)
        {
            return;
        }
        Panels(floor, platform);
        Front();
        if (!floor.Storey.Restless)
        {
            foreach (var (x, y) in floor.Storey.Stars)
            {
                Shine(floor, x * 8 + 8, y * 8 + 8);
            }
        }
        if (floor.Storey.IsRiddle && !floor.Record.Open)
        {
            Lights(floor);
        }
        for (int k = _glints.Count - 1; k >= 0; k--)
        {
            var (x, y, age, kind) = _glints[k];
            _glints[k] = (x, y - .45f, age + 1, kind);
            if (age > 34)
            {
                _glints.RemoveAt(k);
            }
            else if (age >= 0 && (age < 24 || age % 2 == 0))
            {
                var pic = TrickArt.Glints[age is > 8 and < 24 ? kind : 2];
                Game.Graphics.DrawWorldStanding(pic.Image, 0, floor.ToWorldX((int)x - pic.W / 2), floor.ToWorldY((int)y - pic.H / 2), floor.ToWorldY((int)y + age / 2 + 6));
            }
        }
    }

    private static readonly uint[] s_speck = [0xffffffff, 0xffffe8c8, 0xffffe8c8, 0xffffd8a8];

    // where floor will come: its pale outline and drifting dust. Where it is about to go: its stars twinkle
    private void Panels(Floor floor, Platform platform)
    {
        int there = 1 + State;
        bool still = IsStill, brave = floor.Storey.Restless;
        bool warns = brave && _clock >= Period - Warns, goes = brave && _clock < Comes + Both;
        float breath = .5f + .5f * MathF.Sin(Tower.Frame * .05f);
        foreach (var panel in floor.Storey.Panels)
        {
            bool missing = still && panel.Set != there;
            float pale = _pale[panel] = Math.Clamp(_pale[panel] + (missing ? .04f : -.12f), 0, 1);
            if (pale > 0)
            {
                bool soon = warns && Tower.Frame / 6 % 2 == 0;
                Tower.View.Things.Add(new(PictureOf(panel).Outline, panel.W, panel.H, panel.X, panel.Y, .6f, 1, 0, 0) { Seen = (int)(pale * (soon ? 190 : 84 + 40 * breath)) });
                for (int k = 0, n = Math.Min(16, 2 + panel.W * panel.H / 900); k < n; k++)
                {
                    int seed = k * 7919 + panel.X * 31 + panel.Y * 17, life = 150 + seed % 60, age = (Tower.Frame + seed) % life, turn = (Tower.Frame + seed) / life;
                    float x = panel.X + 4 + (seed / 7 + turn * 53) % Math.Max(1, panel.W - 8) + 5 * MathF.Sin(age * .04f + k), y = panel.Y + 4 + (seed / 11 + turn * 37) % Math.Max(1, panel.H - 8) - age * .06f;
                    Tower.View.Things.Add(new(s_speck, 2, 2, x, y, .6f, 1, 0, 0) { Seen = (int)(pale * 230 * MathF.Sin(MathF.PI * age / life)) });
                }
            }
            // (the old ones twinkle until they fall: until then State says they are the others already)
            if (warns && panel.Set == there || goes && panel.Set != there && _falls.Count > 0)
            {
                int beat = goes ? 4 : 8;
                if (Tower.Frame / beat % 2 == 0)
                {
                    Tower.View.Things.Add(new(PictureOf(panel).Twinkle, panel.W, panel.H, panel.X, panel.Y, 0, 1, 0, 0) { Seen = goes ? 220 : 170 });
                }
            }
        }
    }

    // the wave: a ring of small lights that runs from the star outward (over the sky and the squares, not over firm floor)
    private void Front()
    {
        int age = Tower.Frame - _swapped;
        if (age is < 0 or > 60 || _floor.Storey.Restless)
        {
            return;
        }
        float radius = age / Wave;
        for (int k = 0; k < 72; k++)
        {
            float way = (k + age % 2 * .5f) * MathF.Tau / 72, far = radius - 5 * (k * 7 % 4);
            float x = _from.X + far * MathF.Cos(way), y = _from.Y + far * MathF.Sin(way);
            if (x is > 0 and < 510 && y is > 0 and < 510)
            {
                Tower.View.Things.Add(new(s_speck, 2, 2, x, y, 0, 1, 0, 0) { Seen = 240 - age * 3 });
            }
        }
    }

    // the star breathes; it is brighter when he comes near, and dark while it can do nothing
    private void Shine(Floor floor, int cx, int cy)
    {
        var (lx, ly) = floor.NearestLink(cx, cy);
        float dx = lx + 8 - cx, dy = ly + 16 - cy, near = Math.Clamp(1.25f - MathF.Sqrt(dx * dx + dy * dy) / 80, 0, 1);
        float breath = .5f + .5f * MathF.Sin(Tower.Frame * .07f + cx);
        int age = Tower.Frame - _swapped;
        void Put(uint[] px, int size, int seen)
        {
            if (seen > 0)
            {
                Tower.View.Things.Add(new(px, size, size, cx - size / 2, cy - size / 2, 0, 1, 0, 0) { Seen = Math.Min(256, seen) });
            }
        }
        bool his = Math.Abs(_from.X - cx) < 1 && Math.Abs(_from.Y - cy) < 1;
        if (age is >= 0 and < 26 && his)
        {
            float left = 1 - age / 26f;
            Put(TrickArt.Shine48, 48, (int)(170 * left));
            Put(TrickArt.StarLit, 32, (int)(256 * left));
            return;
        }
        if (_used.Contains(true) && his || !IsStill)
        {
            Put(TrickArt.Shade28, 28, 96);
            return;
        }
        Put(TrickArt.Shine48, 48, (int)(18 + 14 * breath + 26 * near));
        Put(TrickArt.Shine36, 36, (int)(22 + 16 * breath + 30 * near));
        Put(TrickArt.StarLit, 32, (int)(50 + 70 * breath + 90 * near));
        if ((Tower.Frame + cx) % (near > .4f ? 12 : 26) == 0)
        {
            int k = Tower.Frame / 3;
            _glints.Add((cx + k * 7 % 23 - 11, cy + k * 5 % 19 - 6, 0, k % 2));
        }
    }

    private void Lights(Floor floor)
    {
        for (int k = 0; k < floor.Storey.StarLights.Count; k++)
        {
            if (!IsThere(k))
            {
                continue;
            }
            int x = floor.Storey.StarLights[k].X * 8 + 8, y = floor.Storey.StarLights[k].Y * 8 + 8;
            float breath = MathF.Sin(Tower.Frame * .06f + k * 2);
            var pic = TrickArt.StarLights[(Tower.Frame + k * 5) / 12 % 2];
            Game.Graphics.DrawWorldStanding(pic.Image, 0, floor.ToWorldX(x - pic.W / 2), floor.ToWorldY((int)(y - 9 + 1.6f * breath)), floor.ToWorldY(y + 6));
            if ((Tower.Frame + k * 9) % 22 == 0)
            {
                _glints.Add((x + (Tower.Frame / 22 * 5 + k) % 13 - 6, y - 2, 0, 0));
            }
        }
        // to the sign beside the stairs up, in a bow
        foreach (var (x, y, age, _) in _flying)
        {
            float t = age / (float)Flight, tx = floor.Storey.Up.X * 8 + 46, ty = floor.Storey.Up.Y * 8 + 16;
            t *= t;
            float px = x + (tx - x) * t, py = y - 10 + (ty - y + 10) * t - 30 * MathF.Sin(MathF.PI * t);
            var pic = TrickArt.StarLights[age / 4 % 2];
            Game.Graphics.DrawWorldInFront(pic.Image, 0, floor.ToWorldX((int)px - pic.W / 2), floor.ToWorldY((int)py - pic.H / 2), 3);
            if (age % 3 == 0)
            {
                _glints.Add((px, py, 6, 1));
            }
        }
    }
}
