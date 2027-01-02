using Triforge.Api;

namespace HyruleBelow;

/// Everything of Mother Cluck's that is not herself: eggs, chicks, feathers, the furniture she hides behind, her blanket.
internal sealed partial class HenFight
{
    private const int MostChicks = 6;

    private enum EggDoes { Rolls, Rests, Cracks, Returns, Lost, Splat, Shells }

    private sealed class Egg { public EggDoes Does; public float X, Y, Z, Dx, Dy, Dz, Deep; public int Age; }

    private sealed class Chick { public float X, Y, Z, Dz, Dx, Dy; public int Tumbles, Age, Peeps; public bool Right, Moves; }

    private sealed class Plume { public float X, Y, Z, Dx, Dy, Dz; public int Age, Lives, Turn; public bool Cream; }

    private sealed class Cover { public string Kind; public float X, Y, Z, Dx, Dz; public bool Stands; public int Age; }

    private static readonly string[] s_throws = ["slipper", "teapot", "brush", "curler"];
    private static readonly string[] s_kinds = ["lamp", "plant", "parasol"];
    private static readonly Dictionary<(string, int), ModImage[]> s_looks = new();

    private readonly List<Egg> _eggs = new();
    private readonly List<Chick> _chicks = new();
    private readonly List<Plume> _plumes = new();
    private readonly List<Cover> _covers = new();
    private readonly List<(float X, float Y)> _trail = new();      // where he walked, the newest first
    private bool _furious;                                         // he struck a chick
    private int _scolded;
    private (float X, float Y)? _blanket;

    private void ForgetBrood()
    {
        _eggs.Clear();
        _chicks.Clear();
        _plumes.Clear();
        _covers.Clear();
        _trail.Clear();
        (_furious, _scolded, _blanket, _deep) = (false, 0, null, 0);
    }

    private static ModImage[] Looks(string art, string tag, int first, int many)
    {
        if (!s_looks.TryGetValue((art + tag, first), out var looks))
        {
            var from = OwnArt.Of(art);
            int each = from.Lasts(tag) / (art == "henfeather" ? 8 : 4);
            s_looks[(art + tag, first)] = looks = Enumerable.Range(first, many).Select(k => new ModImage(from.Width, from.Height, from.Pixels(tag, k * each + each / 2))).ToArray();
        }
        return looks;
    }

    /// A feather that flies this way (of eight, from the right, clockwise).
    private static ModImage[] Dart(int way) => Looks("henfeather", "dart", way & 7, 1);

    private static ModImage[] Thrown(string what) => Looks("henthrow", what, 0, 4);

    private void Fan(float x, float y, float toX, float toY, int many, float between, float pace)
    {
        float way = MathF.Atan2(toY - y, toX - x);
        for (int k = 0; k < many; k++)
        {
            float turn = way + (k - (many - 1) / 2f) * between;
            Shots.Add(Dart((int)MathF.Round(turn / (MathF.Tau / 8)) + 16), x, y, 5, pace * MathF.Cos(turn), pace * MathF.Sin(turn), 0, 190, false);
        }
    }

    private void Ring(int many, float pace)
    {
        for (int k = 0; k < many; k++)
        {
            float turn = (k + .5f) * MathF.Tau / many;
            Shots.Add(Dart((int)MathF.Round(turn / (MathF.Tau / 8))), X + 30 * MathF.Cos(turn), Y - 4 + 14 * MathF.Sin(turn), 4, pace * MathF.Cos(turn), pace * MathF.Sin(turn), 0, 190, false);
        }
    }

    private void Chips(float x, float y, int many)
    {
        for (int k = 0; k < many; k++)
        {
            float turn = Dice.NextSingle() * MathF.Tau;
            Motes.Add(x, y, 2, 1.1f * MathF.Cos(turn), .7f * MathF.Sin(turn), 1 + Dice.NextSingle(), 40, 4, 0xff8c8896, 0xff403c48, true);
        }
    }

    // ---- feathers that only sail

    private void Shed(int many, float force)
    {
        for (int k = 0; k < many; k++)
        {
            float turn = Dice.NextSingle() * MathF.Tau, f = force * (.4f + .6f * Dice.NextSingle());
            _plumes.Add(new Plume { X = X + Dice.Next(-20, 21), Y = Y + Dice.Next(-3, 4), Z = Z + 20 + Dice.Next(24), Dx = f * MathF.Cos(turn), Dy = .6f * f * MathF.Sin(turn), Dz = .8f + Dice.NextSingle() * force, Lives = 130 + Dice.Next(90), Turn = Dice.Next(48), Cream = Dice.Next(3) == 0 });
        }
    }

    /// All of them at once.
    private void Burst()
    {
        for (int k = 0; k < 64; k++)
        {
            float turn = k * MathF.Tau / 64 * 5, f = 1 + 3.4f * Dice.NextSingle();
            _plumes.Add(new Plume { X = X + 10 * MathF.Cos(turn), Y = Y, Z = 24 + Dice.Next(30), Dx = f * MathF.Cos(turn), Dy = .7f * f * MathF.Sin(turn), Dz = 1.2f + 2.2f * Dice.NextSingle(), Lives = 260 + Dice.Next(260), Turn = Dice.Next(48), Cream = k % 3 == 0 });
        }
    }

    /// Her wings blow what lies about, small children too.
    private void Scatter(float push)
    {
        foreach (var plume in _plumes)
        {
            plume.X += push * .8f;
        }
        foreach (var chick in _chicks.Where(c => c.Tumbles == 0))
        {
            chick.X += push * .5f;
            if (Dice.Next(40) == 0 && chick.Z == 0)
            {
                (chick.Tumbles, chick.Dx, chick.Dy, chick.Dz) = (30, push * .5f, 0, 1.6f);
            }
        }
        if (Every(3))
        {
            Motes.Add(X + Math.Sign(push) * Dice.Next(30, 60), Y - 20 + Dice.Next(-24, 40), 4, push * 2.4f, 0, 0, 34, 3, 0xffffffff, 0xffd8c8c0);
        }
    }

    // ---- one frame of all of them

    private void Brood(Floor floor, (int X, int Y) feet)
    {
        feet = Crew.IsMany ? Hero(floor, feet) : feet;
        if (_trail.Count == 0 || FightTools.Far(_trail[0].X, _trail[0].Y, feet.X, feet.Y) >= 1.2f)
        {
            _trail.Insert(0, feet);
            if (_trail.Count > 100)
            {
                _trail.RemoveAt(100);
            }
        }
        _scolded = Math.Max(0, _scolded - 1);
        foreach (var egg in _eggs)
        {
            Roll(floor, egg);
        }
        _eggs.RemoveAll(e => e.Deep > 150 || e.Does == EggDoes.Splat && e.Age > 150 || e.Does == EggDoes.Shells && e.Age > 200);
        for (int k = 0; k < _chicks.Count; k++)
        {
            Follow(floor, _chicks[k], k, feet);
        }
        foreach (var cover in _covers)
        {
            Stand(floor, cover);
        }
        _covers.RemoveAll(c => !c.Stands && c.Age > 70);
    }

    // ---- eggs

    private void Lay(float dx, float dy, float pace) => _eggs.Add(new Egg { X = RearX, Y = Y - 3, Z = 14, Dx = dx * pace, Dy = dy * pace, Dz = 1.4f });

    private static void Turn(Egg egg, EggDoes does) => (egg.Does, egg.Age) = (does, 0);

    // of several Links the children follow always the same one: the first who stands
    private static (int X, int Y) Hero(Floor floor, (int X, int Y) feet)
    {
        foreach (var one in Crew.All)
        {
            if (Crew.Stands(one))
            {
                return FightCrew.FeetOf(floor, one);
            }
        }
        return feet;
    }

    private void Roll(Floor floor, Egg egg)
    {
        egg.Age++;
        if (egg.Deep > 0)
        {
            egg.Deep += 1 + egg.Deep * .07f;
            return;
        }
        if (egg.Does is EggDoes.Rolls or EggDoes.Rests or EggDoes.Cracks)
        {
            if (egg.Age > 8 && FightCrew.WhoCuts(floor, egg.X, egg.Y - 4, Fair(34, 40), Fair(17, 22)) is { } batter)
            {
                BatBy(floor, egg, batter);
                return;
            }
            egg.Z += egg.Dz;
            egg.Dz -= .16f;
            if (egg.Z <= 0)
            {
                (egg.Z, egg.Dz) = (0, egg.Does == EggDoes.Rolls ? 1.5f : 0);
                if (egg.Does == EggDoes.Rolls && egg.Age < 90)
                {
                    Game.Sound.PlayEffect(SoundEffect.Blip);
                }
            }
        }
        switch (egg.Does)
        {
            case EggDoes.Rolls:
                // (no child of hers falls off: at an edge it thinks again)
                if (!FightTools.IsFloor(floor, egg.X + egg.Dx * 9, egg.Y + egg.Dy * 9))
                {
                    (egg.Dx, egg.Dy) = (-egg.Dx * .5f, -egg.Dy * .5f);
                    egg.Age = Math.Max(egg.Age, 130);
                }
                (egg.X, egg.Y) = (egg.X + egg.Dx, egg.Y + egg.Dy);
                if (egg.Age > 130)
                {
                    (egg.Dx, egg.Dy) = (egg.Dx * .95f, egg.Dy * .95f);
                }
                if (egg.Age > 165)
                {
                    Turn(egg, EggDoes.Rests);
                }
                else if (egg.Age < 140 && egg.Z < 11 && FightCrew.Hurt(floor, egg.X, egg.Y - 3, 5, 4, 8))   // (Foes says how much it is on this floor)
                {
                    Turn(egg, EggDoes.Splat);
                    Game.Sound.PlayEffect(SoundEffect.SmallSplash);
                }
                break;
            case EggDoes.Rests when egg.Age > 170 || IsBare:
                Turn(egg, EggDoes.Cracks);
                break;
            case EggDoes.Cracks when egg.Age > 60:
                Turn(egg, EggDoes.Shells);
                if (_chicks.Count < MostChicks)
                {
                    _chicks.Add(new Chick { X = egg.X, Y = egg.Y, Dz = 2 });
                    Cluck(3, .5f);
                    if (_chicks.Count == 1)
                    {
                        Tell("He looks just like his father.", 100);
                    }
                }
                break;
            case EggDoes.Returns:
                float dx = X - egg.X, dy = Y - 8 - egg.Y, far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy));
                (egg.X, egg.Y) = (egg.X + 4.6f * dx / far, egg.Y + 4.6f * dy / far);
                egg.Z = 10 + 8 * MathF.Sin(egg.Age * .2f);
                if (far > 30)
                {
                    break;
                }
                Turn(egg, EggDoes.Splat);
                (egg.X, egg.Y) = (egg.X - 14 * dx / far, Y + 6);
                egg.Z = 0;
                if (Left > Standing + Bare && _does is Does.Sits or Does.Huffs or Does.Strains or Does.Plops or Does.Flicks)
                {
                    Bowl(dx / far, dy / far);
                }
                break;
            case EggDoes.Lost:
                (egg.X, egg.Y) = (egg.X + egg.Dx, egg.Y + egg.Dy);
                egg.Z = Math.Max(0, egg.Z + egg.Dz);
                egg.Dz -= .16f;
                if (egg.Z > 0)
                {
                    break;
                }
                if (FightTools.IsFloor(floor, egg.X, egg.Y))
                {
                    Turn(egg, EggDoes.Splat);
                    Game.Sound.PlayEffect(SoundEffect.SmallSplash);
                }
                else
                {
                    egg.Deep = 1;
                }
                break;
        }
    }

    // struck: towards her it flies back at her, any other way it is lost
    private void BatBy(Floor floor, Egg egg, LinkPlayer batter) => Crew.As(batter, () => Bat(egg, FightTools.Feet(floor)));

    private void Bat(Egg egg, (int X, int Y) feet)
    {
        var (wx, wy) = Game.Link.Facing switch { Facing.Up => (0f, -1f), Facing.Down => (0f, 1f), Facing.Left => (-1f, 0f), _ => (1f, 0f) };
        if (Game.Link.State is LinkState.SpinAttacking or LinkState.SpinAttackMotion)
        {
            float ax = egg.X - feet.X, ay = egg.Y - feet.Y, r = Math.Max(1, MathF.Sqrt(ax * ax + ay * ay));
            (wx, wy) = (ax / r, ay / r);
        }
        float dx = X - egg.X, dy = Y - egg.Y, far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy));
        Game.Sound.PlayEffect(SoundEffect.HammerPeg);
        if (Left > Standing + Bare && (dx * wx + dy * wy) / far > .35f)
        {
            Turn(egg, EggDoes.Returns);
            WasRight(_floorNow, egg.X, egg.Y - 8);
            return;
        }
        if (Left > Standing + Bare)
        {
            InVain(_floorNow, egg.X, egg.Y - 8);
        }
        Turn(egg, EggDoes.Lost);
        (egg.Dx, egg.Dy, egg.Dz, egg.Z) = (wx * 3, wy * 3, 2.2f, 4);
    }

    // ---- chicks

    private void Follow(Floor floor, Chick chick, int k, (int X, int Y) feet)
    {
        chick.Age++;
        chick.Peeps = Math.Max(0, chick.Peeps - 1);
        chick.Z = Math.Max(0, chick.Z + chick.Dz);
        chick.Dz = chick.Z > 0 ? chick.Dz - .16f : 0;
        if (chick.Tumbles > 0)
        {
            chick.Tumbles--;
            Step(floor, chick, chick.X + chick.Dx, chick.Y + chick.Dy);
            return;
        }
        if (chick.Age > 50 && _scolded == 0 && FightCrew.WhoCuts(floor, chick.X, chick.Y - 4, 26, 12) is { } villain)
        {
            // he did it again
            var at = FightCrew.FeetOf(floor, villain);
            float ax = chick.X - at.X, ay = chick.Y - at.Y, r = Math.Max(1, MathF.Sqrt(ax * ax + ay * ay));
            (chick.Tumbles, chick.Dx, chick.Dy, chick.Dz) = (44, 1.6f * ax / r, 1.2f * ay / r, 2.4f);
            _scolded = 300;
            Cluck(3, 1);
            if (!IsOpen && !Dying)
            {
                _furious = true;
                _next = Math.Min(_next, 1);
                _turn = Left > Standing + Bare ? 2 : _turn;      // (the feathers, now)
                Tell("MY BABY!", 80);
            }
            return;
        }
        // one after the other behind him; when she runs, half of them run behind her
        var (toX, toY) = _trail[Math.Min(_trail.Count - 1, 14 + k * 11)];
        if (IsBare && k % 2 == 1)
        {
            (toX, toY) = (X + (_right ? -30 : 30) - (_right ? 6 : -6) * k, Y + 4);
        }
        float dx = toX - chick.X, dy = Math.Max(212, toY) - chick.Y, far = MathF.Sqrt(dx * dx + dy * dy);
        chick.Moves = far > 5 && FightTools.Far(feet.X, feet.Y, chick.X, chick.Y) > 16;     // (never on his toes)
        if (chick.Moves)
        {
            float pace = Math.Min(far, far > 60 ? 2.4f : 1.7f);
            Step(floor, chick, chick.X + dx / far * pace, chick.Y + dy / far * pace);
            chick.Right = Math.Abs(dx) > 1 ? dx > 0 : chick.Right;
        }
        // (he walks into them: they make room, he has to see his own feet)
        float nx = chick.X - feet.X, ny = chick.Y - feet.Y + 6, near = Math.Max(.5f, MathF.Sqrt(nx * nx + ny * ny));
        if (near < 17)
        {
            Step(floor, chick, chick.X + 1.2f * nx / near + .1f, chick.Y + 1.2f * ny / near);
        }
        if (Dice.Next(260) == 0)
        {
            chick.Peeps = 24;
        }
    }

    // (small wings, but over a hole they do)
    private static void Step(Floor floor, Chick chick, float x, float y)
    {
        (chick.X, chick.Y) = (Math.Clamp(x, 100, 412), Math.Clamp(y, 212, 460));
        if (!FightTools.IsFloor(floor, chick.X, chick.Y))
        {
            chick.Z = Math.Max(chick.Z, 6 + chick.Age / 5 % 2);
        }
    }

    // ---- furniture

    /// Somebody up there means well: three pieces come down, all of them too small.
    private void DropCovers()
    {
        _covers.RemoveAll(c => c.Stands);
        int first = Dice.Next(3);
        (float X, float Y)[] places = [(152, 300), (360, 304), (256, 420)];
        for (int k = 0; k < 3; k++)
        {
            var (x, y) = Carried(_floorNow, places[k].X + Dice.Next(-10, 11), places[k].Y + Dice.Next(-10, 11), 12);
            _covers.Add(new Cover { Kind = s_kinds[(first + k) % 3], X = x, Y = y, Z = 190 + 40 * k, Stands = true });
        }
        Game.Sound.PlayEffect(SoundEffect.LinkFallPit);
    }

    private static Floor _floorNow => Tower.Now.Here;

    private void Stand(Floor floor, Cover cover)
    {
        cover.Age++;
        if (!cover.Stands)
        {
            (cover.X, cover.Z, cover.Dz) = (cover.X + cover.Dx, cover.Z + cover.Dz, cover.Dz - .16f);
            return;
        }
        if (cover.Z > 0)
        {
            cover.Z = Math.Max(0, cover.Z - 5);
            if (cover.Z == 0)
            {
                Chips(cover.X, cover.Y, 4);
                Game.Sound.PlayEffect(SoundEffect.Thud);
            }
            return;
        }
        // struck away; if she is on the way to it, she has to think again
        if (FightCrew.WhoCuts(floor, cover.X, cover.Y - 6, 38, 20) is { } cutter)
        {
            (cover.Stands, cover.Age, cover.Dx, cover.Dz, cover.Z) = (false, 0, cover.X < FightCrew.FeetOf(floor, cutter).X ? -2.6f : 2.6f, 3.4f, 2);
            Game.Sound.PlayEffect(cover.Kind == "parasol" ? SoundEffect.Swish : SoundEffect.Break);
        }
    }

    // ---- her blanket

    // never without an audience: what is missing of four comes running out of the hall
    private void ComeAll()
    {
        foreach (var cover in _covers.Where(c => c.Stands))
        {
            (cover.Stands, cover.Age, cover.Dx, cover.Dz) = (false, 0, cover.X < X ? -2.4f : 2.4f, 3);
        }
        while (_chicks.Count < 4)
        {
            _chicks.Add(new Chick { X = 236 + 14 * _chicks.Count, Y = 213 });
        }
        _eggs.RemoveAll(e => e.Does is EggDoes.Rolls or EggDoes.Rests or EggDoes.Cracks or EggDoes.Returns);
    }

    // part: how far they have come with it
    private void Fetch(Floor floor, float part, bool carry, bool leave)
    {
        foreach (var cover in _covers)
        {
            Stand(floor, cover);
        }
        _blanket = carry && Age > 40 ? (256 + (X - 256) * part, 214 + (Y - 214) * part) : null;
        for (int k = 0; k < _chicks.Count; k++)
        {
            var chick = _chicks[k];
            float aside = (k - (_chicks.Count - 1) / 2f) * (carry ? 48f / _chicks.Count : 20);
            // under the cloth; then in a row before her; then after her
            var (toX, toY) = leave ? (Math.Clamp(X - (_right ? 44 + 12 * k : -44 - 12 * k), 104, 408), Y + 3) : carry ? ((_blanket?.X ?? 256) + aside, (_blanket?.Y ?? 214) + 3) : (X + aside, Y + 12);
            float dx = toX - chick.X, dy = toY - chick.Y, far = MathF.Sqrt(dx * dx + dy * dy), pace = Math.Min(far, 7);
            chick.Moves = far > 1.5f;
            if (chick.Moves)
            {
                (chick.X, chick.Y) = (chick.X + dx / far * pace, chick.Y + dy / far * pace);
                chick.Right = Math.Abs(dx) > 1 ? dx > 0 : chick.Right;
            }
            (chick.Age, chick.Tumbles, chick.Z) = (chick.Age + 1, 0, 0);
        }
    }

    // ---- pictures

    private void PaintBlanket(Floor floor)
    {
        if (_blanket is var (x, y))
        {
            OwnArt.Of("henblanket", 0).Draw(floor, "carried", Age, x, y, 8, foot: y + 8);
        }
    }

    private void PaintBrood(Floor floor)
    {
        var shell = OwnArt.Of("henegg", 5);
        foreach (var egg in _eggs)
        {
            string tag = egg.Does switch { EggDoes.Rests => "rest", EggDoes.Cracks => "crack", EggDoes.Splat => "splat", EggDoes.Shells => "shells", _ => "roll" };
            if (egg.Deep > 0)
            {
                Tower.Now.View.Things.Add(new(shell.Pixels(tag, egg.Age), shell.Width, shell.Height, egg.X - 12, egg.Y - 16, egg.Deep, 1, Math.Min(170, (int)egg.Deep), 0xffb0a090));
                continue;
            }
            if (egg.Does is EggDoes.Splat or EggDoes.Shells)
            {
                shell.Lie(tag, egg.Age, egg.X, egg.Y - 4);
                continue;
            }
            BossArt.Shadow(floor, egg.X, egg.Y, 14, 6);
            bool back = egg.Dx < 0;
            shell.Draw(floor, tag, egg.Age, egg.X, egg.Y, egg.Z, back);
        }
        var small = OwnArt.Of("henchick", 5);
        foreach (var chick in _chicks)
        {
            string tag = chick.Tumbles > 0 ? "tumble" : chick.Moves || chick.Z > 0 ? "walk" : chick.Peeps > 0 || Dying ? "peep" : _does == Does.Stands || chick.Age % 700 < 300 ? "stand" : "sit";
            BossArt.Shadow(floor, chick.X, chick.Y, 11, 5, 80);
            small.Draw(floor, tag, chick.Age, chick.X, chick.Y, chick.Z, !chick.Right);
        }
        foreach (var cover in _covers)
        {
            if (cover.Stands)
            {
                BossArt.Shadow(floor, cover.X, cover.Y - 1, 20, 7, cover.Z > 0 ? 60 : 96);
            }
            OwnArt.Of("hencover", 2).Draw(floor, cover.Kind, cover.Age, cover.X, cover.Y, cover.Z, false, foot: cover.Y + 4);
        }
        PaintPlumes(floor);
    }

    private void PaintPlumes(Floor floor)
    {
        bool moves = Tower.Now.Playing;
        var feather = OwnArt.Of("henfeather", 11);
        foreach (var plume in _plumes)
        {
            if (moves)
            {
                plume.Age++;
                bool sails = plume.Dz < 0;
                (plume.Dx, plume.Dy) = (plume.Dx * .96f, plume.Dy * .96f);
                plume.Dz = Math.Max(-.55f, plume.Dz - .07f);
                if (plume.Z > 0)
                {
                    plume.X += plume.Dx + (sails ? .7f * MathF.Sin((plume.Age + plume.Turn) * .07f) : 0);
                    plume.Y += plume.Dy;
                    plume.Z = Math.Max(0, plume.Z + plume.Dz);
                    if (plume.Z == 0)
                    {
                        // (it lies there a while; over the edge there is nothing to lie on)
                        plume.Age = FightTools.IsFloor(floor, plume.X, plume.Y) ? Math.Max(plume.Age, plume.Lives - 120) : plume.Lives;
                    }
                }
            }
            if (plume.Age >= plume.Lives || plume.Lives - plume.Age < 24 && plume.Age % 4 < 2)
            {
                continue;
            }
            string tag = plume.Cream ? "cream" : plume.Dz > 0 ? "dart" : "sail";
            int age = plume.Z > 0 ? plume.Age + plume.Turn : plume.Turn;
            if (plume.Z > 0)
            {
                feather.Draw(floor, tag, age, plume.X, plume.Y, plume.Z);
            }
            else
            {
                feather.Lie(tag, age, plume.X, plume.Y);
            }
        }
        _plumes.RemoveAll(p => p.Age >= p.Lives);
    }
}
