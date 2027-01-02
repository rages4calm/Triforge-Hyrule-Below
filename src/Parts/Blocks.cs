using Triforge.Api;

namespace HyruleBelow;

/// Block 9: blocks of two colours, and orbs. One colour is up and in the way, the other one lies in the floor; a blow on any
/// orb changes that. Everybody who is on a block that rises stands on it: he may walk off it, and foes slip off by themselves.
internal sealed class Blocks : Part
{
    private const float Speed = 1 / 13f;     // of a block's way up, for each frame
    private const int Again = 16;            // so long an orb does not mind another blow

    private readonly Dictionary<Storey.Field, float> _up = new();       // 0 in the floor, 1 up
    private readonly HashSet<Actor> _flew = new();                      // shots that have struck already
    private readonly List<(float X, float Y, float Dx, float Dy, int Age, int State)> _sparks = new();
    private readonly HashSet<Storey.Field> _under = new();   // the blocks came up under him: these carry him until he is off them
    private Floor _floor, _left;
    private readonly bool[] _swung = new bool[Crew.Most];
    private int _struck, _orb;

    /// 0: the orange ones are up, 1: the blue ones.
    public int State { get; private set; }

    /// Nothing moves now, and an orb takes a blow.
    public bool IsStill => Tower.Frame - _struck > Again;

    private static bool Is(Floor floor) => floor.Storey is { Trick: Trick.Blocks, Orbs.Count: > 0 };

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
        _up.Clear();
        _flew.Clear();
        _sparks.Clear();
        _under.Clear();
        _floor = null;
        Array.Fill(_swung, true);
        _struck = -999;
        State = 0;
    }

    // every visit begins with the orange ones up (Drawn: before anything of it is seen)
    public override void Drawn(Floor floor)
    {
        Forget();
        if (!Is(floor))
        {
            return;
        }
        AsAtFirst(floor);
        _floor = floor;
        foreach (var field in floor.Storey.Fields)
        {
            _up[field] = field.IsUp(0) ? 1 : 0;
        }
    }

    private static void AsAtFirst(Floor floor)
    {
        floor.Storey.SetBlocks(0);
        Tell(floor);
        foreach (var field in floor.Storey.Fields)
        {
            TrickArt.Blocks(floor.Storey, floor.Level.Px, field, field.IsUp(0) ? 1 : 0);
        }
        foreach (var orb in floor.Storey.Orbs)
        {
            TrickArt.PaintOrb(floor.Level.Px, orb, 0);
        }
    }

    // what the tiles of the blocks do now, for him, for the foes and for whoever asks where one can stand
    private static void Tell(Floor floor)
    {
        foreach (var field in floor.Storey.Fields)
        {
            foreach (int t in field.Tiles)
            {
                floor.Tile(t, null);
            }
        }
        floor.Restand();
    }

    public override void Arrive(Floor floor, Way way)
    {
        // the floor he came from is as at first again when he looks down on it
        if (_left != null && _left != floor && _left.HasPicture)
        {
            AsAtFirst(_left);
        }
        _left = null;
        if (_floor != floor && Is(floor))
        {
            Drawn(floor);   // (the mod was loaded anew in the middle of a visit)
        }
        if (_floor == floor && Tower.Climb.Notes.TryAdd("blocks.told", 1))
        {
            Tower.Announce("Orange or blue: one of them is always in your way. Please hit the orb to complain.");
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
        if (_floor != floor)
        {
            return;
        }
        Crew.Each(Strike, floor);
        Shots(floor);
        if (_under.Count > 0 && _under.RemoveWhere(field => !Crew.Is(IsOn, floor, field)) > 0)
        {
            // (he has stepped off: now they are in the way like all others)
            floor.Storey.SetBlocks(State, _under.Contains);
            Tell(floor);
        }
        foreach (var field in floor.Storey.Fields)
        {
            float to = field.IsUp(State) ? 1 : 0, up = _up[field];
            if (up != to)
            {
                _up[field] = up = to > up ? Math.Min(1, up + Speed) : Math.Max(0, up - Speed);
                TrickArt.Blocks(floor.Storey, floor.Level.Px, field, up * up * (3 - 2 * up));
            }
        }
        SlipOff(floor);
    }

    // his feet's box, a pixel inside
    private static bool IsOn(Floor floor, Storey.Field field)
    {
        var (x, y) = floor.LinkAt;
        return field.Touches(x + 1, y + 9, 14, 14);
    }

    // ---- the orbs

    private void Strike(Floor floor)
    {
        bool swing = Game.Link.IsSwingingSword || Game.Link.IsDashing || (Tower.Pressed & Buttons.A) != 0;
        ref bool swung = ref _swung[Crew.Now];
        if (!swing)
        {
            swung = false;
            return;
        }
        for (int k = 0; k < floor.Storey.Orbs.Count && !swung; k++)
        {
            if (Reaches(floor, floor.Storey.Orbs[k]))
            {
                swung = true;
                Swap(floor, k);
            }
        }
    }

    // his sword gets there
    private static bool Reaches(Floor floor, (int X, int Y) orb)
    {
        var (lx, ly) = floor.LinkAt;
        float dx = orb.X * 8 - lx, dy = orb.Y * 8 - ly - 8;
        if (Game.Link.State is LinkState.SpinAttacking or LinkState.SpinAttackMotion)
        {
            return dx * dx + dy * dy < 35 * 35;
        }
        int reach = Game.Link.IsDashing ? 24 : 32;
        return Game.Link.Facing switch
        {
            Facing.Up => dy < 0 && dy > -reach && Math.Abs(dx) < 22,
            Facing.Down => dy > 0 && dy < reach && Math.Abs(dx) < 22,
            Facing.Left => dx < 0 && dx > -reach && Math.Abs(dy) < 22,
            _ => dx > 0 && dx < reach && Math.Abs(dy) < 22,
        };
    }

    // what he throws or shoots: a boomerang, an arrow, the sword's beam, a pot. Each of them once
    private void Shots(Floor floor)
    {
        _flew.RemoveWhere(shot => !shot.Exists);
        foreach (var actor in Game.Actors)
        {
            bool shot = actor is Ancilla { Id: AncillaId.Boomerang or AncillaId.Arrow or AncillaId.SwordBeam or AncillaId.Hookshot or AncillaId.FireRodShot or AncillaId.IceRodShot }
                || actor is Sprite { GameType: SpriteId.ThrownItem } thrown && thrown.State != SpriteState.Carried && thrown.Z > 0;
            if (!shot || _flew.Contains(actor))
            {
                continue;
            }
            int x = actor.X - floor.ToWorldX(0) + 8, y = actor.Y - floor.ToWorldY(0) + 8;
            for (int k = 0; k < floor.Storey.Orbs.Count; k++)
            {
                var (ox, oy) = floor.Storey.Orbs[k];
                if (Math.Abs(x - ox * 8 - 8) < 18 && Math.Abs(y - oy * 8 - 6) < 18)
                {
                    _flew.Add(actor);
                    Swap(floor, k);
                    break;
                }
            }
        }
    }

    /// This orb has been struck.
    internal void Swap(Floor floor, int orb)
    {
        if (!IsStill)
        {
            return;
        }
        State = 1 - State;
        _struck = Tower.Frame;
        _orb = orb;
        _under.Clear();
        if (Crew.IsMany)
        {
            _under.UnionWith(floor.Storey.Fields.Where(f => f.IsUp(State) && Crew.Is(IsOn, floor, f)));
        }
        else if (floor.Storey.Fields.Find(f => f.IsUp(State) && IsOn(floor, f)) is { } his)
        {
            _under.Add(his);
        }
        floor.Storey.SetBlocks(State, _under.Contains);
        Tell(floor);
        foreach (var each in floor.Storey.Orbs)
        {
            TrickArt.PaintOrb(floor.Level.Px, each, State);
        }
        var (x, y) = floor.Storey.Orbs[orb];
        for (int k = 0; k < 12; k++)
        {
            float way = k * MathF.Tau / 12;
            _sparks.Add((x * 8 + 8, y * 8 - 1, 1.5f * MathF.Cos(way), 1.2f * MathF.Sin(way), 0, State));
        }
        Game.Sound.PlayEffect(SoundEffect.Tink);
        Game.Sound.PlayEffect(SoundEffect.Switch);
    }

    // ---- whoever stands where a block is up

    // Foes, and what lies about: they slide to the nearest free floor. What flies stays where it is.
    private void SlipOff(Floor floor)
    {
        foreach (var body in Game.Actors.Sprites)
        {
            if (body.State is not (SpriteState.Active or SpriteState.Stunned) || body.ModType != null || body.Z > 0 || body.GameType == SpriteId.ThrownItem
                || Bestiary.Of(body.GameType) is { Gait: FoeGait.Flies })
            {
                continue;
            }
            int x = body.X - floor.ToWorldX(0), y = body.Y - floor.ToWorldY(0);
            if (!In(x + 3, y + 6) && !In(x + 12, y + 6) && !In(x + 3, y + 13) && !In(x + 12, y + 13))
            {
                continue;
            }
            int least = int.MaxValue;
            var to = (X: x, Y: y);
            for (int k = 0; k < 17 * 17; k++)
            {
                int i = (x + 4 >> 3) + k % 17 - 8, j = (y + 6 >> 3) + k / 17 - 8, dx = i * 8 - x, dy = j * 8 - 2 - y;
                if (dx * dx + dy * dy < least && floor.StandTile(i, j) && floor.StandTile(i + 1, j) && floor.StandTile(i, j + 1) && floor.StandTile(i + 1, j + 1))
                {
                    least = dx * dx + dy * dy;
                    to = (i * 8, j * 8 - 2);
                }
            }
            body.X += Math.Clamp(to.X - x, -2, 2);
            body.Y += Math.Clamp(to.Y - y, -2, 2);
        }

        bool In(int px, int py)
        {
            int tile = (py >> 3) * 64 + (px >> 3);
            return (uint)tile < 4096 && floor.Storey.Kind[tile] is (5 or 6) && floor.Storey.Blocked.Contains(tile);
        }
    }

    // ---- what is seen of it

    public override void Always()
    {
        if (_floor is not { } floor || Tower.Here != floor || Tower.View == null)
        {
            return;
        }
        int since = Tower.Frame - _struck;
        for (int k = 0; k < floor.Storey.Orbs.Count; k++)
        {
            var orb = floor.Storey.Orbs[k];
            bool lit = since is >= 0 and < 7;
            float breath = .5f + .5f * MathF.Sin(Tower.Frame * .06f + k), burst = since is >= 0 and < 30 ? (1 - since / 30f) * (k == _orb ? 1 : .6f) : 0;
            Glow(TrickArt.OrbShine[State], 44, 10 + 8 * breath + 60 * burst);
            Glow(TrickArt.OrbShineMid[State], 35, 12 + 9 * breath + 60 * burst);
            Glow(TrickArt.OrbShineNear[State], 26, 14 + 10 * breath + 60 * burst);
            var pic = TrickArt.OrbOf(State, lit);
            var (x, y) = TrickArt.OrbAt(orb);
            Game.Graphics.DrawWorldStanding(pic.Image, 0, floor.ToWorldX(x), floor.ToWorldY(y), floor.ToWorldY(orb.Y * 8 + 14));

            void Glow(uint[] px, int size, float seen) =>
                Tower.View.Things.Add(new(px, size, size, orb.X * 8 + 8 - size / 2, orb.Y * 8 + 6 - size / 2, 0, 1, 0, 0) { Seen = (int)seen });
        }
        for (int k = _sparks.Count - 1; k >= 0; k--)
        {
            var (x, y, dx, dy, age, state) = _sparks[k];
            _sparks[k] = (x + dx, y + dy, dx * .93f, dy * .93f, age + 1, state);
            if (age > 24)
            {
                _sparks.RemoveAt(k);
            }
            else if (age < 16 || age % 2 == 0)
            {
                Game.Graphics.DrawWorldInFront(TrickArt.OrbSparks[state].Image, 0, floor.ToWorldX((int)x - 1), floor.ToWorldY((int)y - 1), 3);
            }
        }
    }
}
