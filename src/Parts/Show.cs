using Triforge.Api;

namespace HyruleBelow;

/// The picture show for somebody who is stuck: small pictures in the room that move the way he has to move, without a word. A
/// fight says in every frame what one does now (OwnFight.Shows); here it is drawn. It is only a picture: nothing of the game
/// depends on it. It lies over the boss but behind Link, and gives way to whatever flies about.
internal sealed class Show
{
    internal enum Does { Walks, Points, Cuts, Flies, Shut, Waits, Pushes }

    /// X, Y: the place it is about (room pixels). Dx, Dy: from which side one strikes, where it flies to, which way it pushes.
    internal readonly record struct Cue(Does What, float X, float Y, float Dx = 0, float Dy = 0, float At = -1, ModImage Picture = null);

    private readonly List<Cue> _cues = new();
    private readonly PictureStyle _style = new();
    private readonly List<(float X, float Y)> _keepOff = new();
    private int _age;
    private float _seen;
    private Floor _floor;

    /// What it says in this frame. (The robot of the tests does nothing else but follow it.)
    public IReadOnlyList<Cue> Cues => _cues;

    /// Something one has to walk round: its middle on the floor and half its size.
    public (float X, float Y, float HalfWide, float HalfHigh)? Round { get; set; }

    // ---- the words of its language

    /// Go there: footprints from where he stands, and a ring at the end (without: there is something to be seen already).
    public Show Walk(float x, float y, bool ring = true) => Add(new(Does.Walks, x, y, At: ring ? 1 : 0));

    /// This one: an arrow sinks onto it.
    public Show Point(float x, float y) => Add(new(Does.Points, x, y));

    /// Strike at this spot from there: (-1, 0) from its left, (0, 1) from below. at: less than 0, the sword strikes again and again; else
    /// how far the blow is, 0 (raised) to 1 (now).
    public Show Cut(float x, float y, float dx, float dy, float at = -1) => Add(new(Does.Cuts, x, y, dx, dy, at));

    /// This thing flies from here to there.
    public Show Fly(ModImage thing, float x, float y, float toX, float toY) => Add(new(Does.Flies, x, y, toX, toY, -1, thing));

    /// No blow counts here now.
    public Show Shut(float x, float y) => Add(new(Does.Shut, x, y));

    /// Not yet.
    public Show Wait(float x, float y) => Add(new(Does.Waits, x, y));

    /// That way with him.
    public Show Push(float x, float y, float dx, float dy) => Add(new(Does.Pushes, x, y, dx, dy));

    private Show Add(Cue cue)
    {
        _cues.Add(cue);
        return this;
    }

    // ----

    /// A new frame: nothing is said yet.
    public void Clear()
    {
        _cues.Clear();
        Round = null;
    }

    /// seen: 0 to 1, for its coming and going. flying: what is dangerous now (room pixels).
    public void Draw(Floor floor, float seen, IEnumerable<(float X, float Y)> flying)
    {
        if (Tower.Now.Playing)
        {
            _age++;
        }
        (_floor, _seen) = (floor, seen);
        _keepOff.Clear();
        _keepOff.AddRange(flying);
        foreach (var cue in _cues)
        {
            switch (cue.What)
            {
                case Does.Walks: Walks(cue); break;
                case Does.Points: Piece(HelpArt.Arrow, cue.X, cue.Y - 7 - 7 * MathF.Abs(MathF.Sin(_age * MathF.PI / 30))); break;
                case Does.Cuts: Cuts(cue); break;
                case Does.Flies: Flies(cue); break;
                case Does.Shut: Piece(HelpArt.Lock, cue.X + (_age % 70 < 12 ? _age / 2 % 2 * 2 - 1 : 0), cue.Y); break;
                case Does.Waits: Piece(HelpArt.Glass, cue.X, cue.Y, angle: Math.Clamp(_age % 90 - 70, 0, 20) * 9); break;
                case Does.Pushes: Pushes(cue); break;
            }
        }
    }

    // its middle at this place, over everything of ours that stands there
    private void Piece(ModImage picture, float x, float y, float opacity = 1, float angle = 0, float scale = 1, bool flip = false, (float X, float Y)? pivot = null)
    {
        opacity *= _seen;
        if (opacity < .04f || _keepOff.Exists(d => Math.Abs(d.X - x) < 15 && Math.Abs(d.Y - y) < 15))
        {
            return;
        }
        (_style.Opacity, _style.Angle, _style.Scale, _style.FlipX, _style.FootY) = (opacity, angle, scale, flip, 400);
        (_style.PivotX, _style.PivotY) = pivot is { } p ? (p.X, p.Y) : ((double?)null, (double?)null);
        var (px, py) = pivot ?? (picture.Width / 2f, picture.Height / 2f);
        Game.Graphics.DrawWorld(picture, 0, _floor.ToWorldX(0) + MathF.Round(x - px), _floor.ToWorldY(0) + MathF.Round(y - py), _style);
    }

    // flat on the floor, under everybody's feet
    private void Lies(uint[] px, int w, int h, float x, float y, float opacity)
    {
        if (opacity * _seen > .04f)
        {
            Tower.Now.View.Things.Add(new(px, w, h, MathF.Round(x - w / 2f), MathF.Round(y - h / 2f), 0, 1, 0, 0) { Seen = (int)(256 * Math.Min(1, opacity * _seen)) });
        }
    }

    // ---- footprints

    private void Walks(Cue cue)
    {
        var (fx, fy) = FightTools.Feet(_floor);
        if (cue.At > 0)
        {
            Lies(HelpArt.Ring.GetPixels(), HelpArt.Ring.Width, HelpArt.Ring.Height, cue.X, cue.Y, .75f + .25f * MathF.Sin(_age * MathF.PI / 24));
        }
        var way = Way(_floor, fx, fy, cue);
        // one foot after the other: the newest ones are the clearest
        float all = 0;
        for (int k = 1; k < way.Count; k++)
        {
            all += FightTools.Far(way[k - 1].X, way[k - 1].Y, way[k].X, way[k].Y);
        }
        const int step = 13;
        int many = (int)((all - 24) / step), front = many < 1 ? 0 : _age / 7 % (many + 7);
        for (int k = 0; k < many; k++)
        {
            float far = 18 + k * step;
            int leg = 1;
            while (leg < way.Count - 1 && far > FightTools.Far(way[leg - 1].X, way[leg - 1].Y, way[leg].X, way[leg].Y))
            {
                far -= FightTools.Far(way[leg - 1].X, way[leg - 1].Y, way[leg].X, way[leg].Y);
                leg++;
            }
            var (from, to) = (way[leg - 1], way[leg]);
            float long_ = Math.Max(1, FightTools.Far(from.X, from.Y, to.X, to.Y)), dx = (to.X - from.X) / long_, dy = (to.Y - from.Y) / long_;
            int side = k % 2 == 0 ? 1 : -1, back = front - k;
            float x = from.X + dx * far - dy * 4 * side, y = from.Y + dy * far + dx * 4 * side;
            if (FightTools.IsFloor(_floor, x, y))
            {
                var (px, w, h) = FootOf(dx, dy, side < 0);
                Lies(px, w, h, x, y, back is >= 0 and < 6 ? 1 - back * .1f : .35f);
            }
        }
    }

    /// The way of the footprints from this place (feet), round what stands there: straight, or over one of its corners, or two.
    public List<(float X, float Y)> Way(Floor floor, float fx, float fy, Cue walk)
    {
        var (from, to) = ((X: fx, Y: fy), (walk.X, walk.Y));
        if (Round is not { } box || IsFree(box, from, to))
        {
            return [from, to];
        }
        var corners = new List<(float X, float Y)>();
        foreach (var (sx, sy) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
        {
            var corner = (box.X + sx * (box.HalfWide + 10), box.Y + sy * (box.HalfHigh + 8));
            if (FightTools.IsFloor(floor, corner.Item1, corner.Item2))
            {
                corners.Add(corner);
            }
        }
        List<(float X, float Y)> best = [from, to];
        float least = float.MaxValue;
        foreach (var one in corners.Where(c => IsFree(box, from, c)))
        {
            foreach (var two in corners.Where(c => IsFree(box, one, c) && IsFree(box, c, to)))
            {
                float far = FightTools.Far(fx, fy, one.X, one.Y) + FightTools.Far(one.X, one.Y, two.X, two.Y) + FightTools.Far(two.X, two.Y, walk.X, walk.Y);
                if (far < least)
                {
                    (least, best) = (far, one == two ? [from, one, to] : [from, one, two, to]);
                }
            }
        }
        // (at the corner already: on to the next)
        if (best.Count > 2 && FightTools.Far(fx, fy, best[1].X, best[1].Y) < 7)
        {
            best.RemoveAt(1);
        }
        return best;
    }

    // does this way lead through it? (Who stands at its edge, or has to go there, may.)
    private static bool IsFree((float X, float Y, float HalfWide, float HalfHigh) box, (float X, float Y) from, (float X, float Y) to)
    {
        float Deep(float x, float y) => Math.Min(box.HalfWide - Math.Abs(x - box.X), box.HalfHigh - Math.Abs(y - box.Y));
        float may = Math.Max(0, Math.Max(Deep(from.X, from.Y), Deep(to.X, to.Y)));
        for (int k = 1; k < 24; k++)
        {
            if (Deep(from.X + (to.X - from.X) * k / 24, from.Y + (to.Y - from.Y) * k / 24) > may + .5f)
            {
                return false;
            }
        }
        return true;
    }

    private static readonly Dictionary<(int, bool), (uint[] Px, int W, int H)> s_feet = new();

    // a foot in one of eight directions
    private static (uint[] Px, int W, int H) FootOf(float dx, float dy, bool left)
    {
        int turn = ((int)MathF.Round(MathF.Atan2(dx, -dy) / (MathF.PI / 4)) + 8) % 8;
        if (!s_feet.TryGetValue((turn, left), out var known))
        {
            const int size = 12;
            var from = HelpArt.Foot.GetPixels();
            var px = new uint[size * size];
            float cos = MathF.Cos(turn * MathF.PI / 4), sin = MathF.Sin(turn * MathF.PI / 4);
            for (int k = 0; k < px.Length; k++)
            {
                float x = k % size + .5f - size / 2f, y = k / size + .5f - size / 2f;
                int u = (int)MathF.Floor(x * cos + y * sin + HelpArt.Foot.Width / 2f), v = (int)MathF.Floor(-x * sin + y * cos + HelpArt.Foot.Height / 2f);
                if ((uint)u < HelpArt.Foot.Width && (uint)v < HelpArt.Foot.Height)
                {
                    px[k] = from[v * HelpArt.Foot.Width + (left ? HelpArt.Foot.Width - 1 - u : u)];
                }
            }
            s_feet[(turn, left)] = known = (px, size, size);
        }
        return known;
    }

    // ---- a sword

    private void Cuts(Cue cue)
    {
        // raised, down, the blow, a moment of nothing
        const int raised = 24, falls = 6, stays = 14, all = 54;
        int age = _age % all;
        float at = cue.At >= 0 ? cue.At : age < raised ? 0 : Math.Min(1, (age - raised) / (float)falls);
        float seen = cue.At >= 0 || age < raised + falls + stays ? 1 : Math.Max(0, 1 - (age - raised - falls - stays) / 6f);
        bool level = Math.Abs(cue.Dx) > Math.Abs(cue.Dy);
        // the blade's way (0: up, clockwise): it ends where it points at the spot
        float end = level ? cue.Dx > 0 ? -90 : 90 : cue.Dy > 0 ? 0 : 180, begins = level ? cue.Dx > 0 ? 10 : -10 : cue.Dy > 0 ? 90 : 90, eased = at * at * (3 - 2 * at);
        float x = cue.X + (level ? Math.Sign(cue.Dx) * 21 : 0), y = cue.Y + (level ? 0 : Math.Sign(cue.Dy) * 21);
        if (at is > .05f and < 1 || cue.At < 0 && age >= raised + 2 && age < raised + falls + 6)
        {
            var (turn, flip) = level ? cue.Dx > 0 ? (0f, true) : (0f, false) : cue.Dy > 0 ? (90f, true) : (90f, false);
            Piece(HelpArt.Slash, x, y, .8f * seen, turn, 1, flip);
        }
        Piece(HelpArt.Sword, x, y, seen, begins + (end - begins) * eased, 1, false, (5.5f, 18.5f));
        if (at >= 1)
        {
            int k = cue.At >= 0 ? _age / 4 % 3 : Math.Min(2, (age - raised - falls) / 4);
            Piece(HelpArt.Star[k], cue.X, cue.Y, seen);
        }
    }

    // ---- something in the air

    private void Flies(Cue cue)
    {
        const int flies = 46, all = 74;
        int age = _age % all;
        float far = FightTools.Far(cue.X, cue.Y, cue.Dx, cue.Dy), high = Math.Clamp(far * .3f, 14, 44), t = Math.Min(1, age / (float)flies);
        int many = Math.Max(2, (int)(far / 11));
        for (int k = 1; k < many; k++)
        {
            var (sx, sy) = On(k / (float)many);
            Piece(HelpArt.Spot, sx, sy, k / (float)many < t ? .9f : .45f);
        }
        var (x, y) = On(t);
        if (cue.Picture != null)
        {
            Piece(cue.Picture, x, y, age < flies + 14 ? .8f : 0);
        }
        if (age >= flies)
        {
            Piece(HelpArt.Star[Math.Min(2, (age - flies) / 5)], cue.Dx, cue.Dy, age < flies + 16 ? 1 : 0);
        }

        (float X, float Y) On(float at) => (cue.X + (cue.Dx - cue.X) * at, cue.Y + (cue.Dy - cue.Y) * at - 4 * high * at * (1 - at));
    }

    private void Pushes(Cue cue)
    {
        float angle = MathF.Atan2(cue.Dx, -cue.Dy) * 180 / MathF.PI;
        for (int k = 0; k < 3; k++)
        {
            int back = (_age / 6 + 9 - k) % 5;
            Piece(HelpArt.Chevron, cue.X + cue.Dx * 11 * k, cue.Y + cue.Dy * 11 * k, back == 0 ? 1 : back == 1 ? .7f : .4f, angle);
        }
    }
}
