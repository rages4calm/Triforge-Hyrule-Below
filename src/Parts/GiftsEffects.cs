using Triforge.Api;

namespace HyruleBelow;

/// What the gifts do. Each one is felt with the first press of a button.
internal sealed partial class Gifts
{
    private sealed class Shove { public Sprite Foe; public float Dx, Dy, RestX, RestY; public int Left; }
    private sealed class Mote { public float X, Y, Dx, Dy; public int Age, Life; public ModImage Look; }
    private sealed record Ghost(ModImage Look, int X, int Y, int At);

    private const int Row = 42;            // cuts closer than this are "in a row"
    private const int Caught = 34;         // so long he already falls before he is caught

    private readonly List<Shove> _shoves = new();
    private readonly List<Mote> _motes = new();
    private readonly List<Ghost> _ghosts = new();
    private readonly HashSet<(Sprite, int)> _struck = new();   // (by whose ring)
    private readonly List<IDisposable> _listening = new();
    private const int Flight = 30;         // and so long he flies back

    // What each Link does with them: he swings, spins, dashes and is caught for himself. The names below are those of Game.Link's.
    private struct Doing
    {
        public int SwordWas, SwungAt, Cuts, Ring, RingX, RingY, PushedAt, Falling, Hop, Whirl, FromX, FromY, ToX, ToY;
        public (int X, int Y) Safe;
        public bool Dashed;
        public float RestX, RestY;
    }

    private readonly Doing[] _all = new Doing[Crew.Most];
    private ref int _swordWas => ref _all[Crew.Now].SwordWas;
    private ref int _swungAt => ref _all[Crew.Now].SwungAt;
    private ref int _cuts => ref _all[Crew.Now].Cuts;
    private ref int _ring => ref _all[Crew.Now].Ring;
    private ref int _ringX => ref _all[Crew.Now].RingX;
    private ref int _ringY => ref _all[Crew.Now].RingY;
    private ref int _pushedAt => ref _all[Crew.Now].PushedAt;
    private ref int _falling => ref _all[Crew.Now].Falling;
    private ref int _hop => ref _all[Crew.Now].Hop;
    private ref int _whirl => ref _all[Crew.Now].Whirl;
    private ref int _fromX => ref _all[Crew.Now].FromX;
    private ref int _fromY => ref _all[Crew.Now].FromY;
    private ref int _toX => ref _all[Crew.Now].ToX;
    private ref int _toY => ref _all[Crew.Now].ToY;
    private ref (int X, int Y) _safe => ref _all[Crew.Now].Safe;
    private ref bool _dashed => ref _all[Crew.Now].Dashed;
    private ref float _restX => ref _all[Crew.Now].RestX;
    private ref float _restY => ref _all[Crew.Now].RestY;

    private bool _boots, _beamHurt;
    private int? _beamFrom;
    private Ghost _copy;
    private int _copyLeft;
    private readonly int[] _beams = new int[10], _beamSeen = new int[10];

    public bool Has(string id) => Tower.Climb?.Gifts.Contains(id) == true;

    /// How often he took it: the second time it is stronger.
    public int Count(string id) => Tower.Climb?.Gifts.Count(g => g == id) ?? 0;

    /// How strong a blow from afar (the sword's beam) is with the hearts he has now, 0.4 to 1. For the damage tables.
    public float BeamStrength => .4f + .6f * Game.Memory.link_health_current / Math.Max(8, (int)Game.Memory.link_health_capacity);

    /// He was thrown just now: for foes that push him by hand (the game's own knock-back is seen by itself).
    public void Thrown() => _pushedAt = Tower.Frame;

    private void BeginEffects()
    {
        var rules = Game.Items.Functions;
        (_boots, _beamFrom, _beamHurt) = (rules.DashWithoutBoots, rules.SwordBeamFrom, rules.SwordBeamAtAnyHealth);
        for (int k = 0; k < _all.Length; k++)
        {
            _all[k] = new Doing { PushedAt = -1000, SwungAt = -1000, Dashed = _all[k].Dashed };
        }
        _listening.Add(Game.Events.Player.PushedBack.Subscribe(_ => _pushedAt = Tower.Frame));
        Calm();
        Apply();
    }

    private void EndEffects()
    {
        foreach (var one in _listening)
        {
            one.Dispose();
        }
        _listening.Clear();
        var rules = Game.Items.Functions;
        (rules.DashWithoutBoots, rules.SwordBeamFrom, rules.SwordBeamAtAnyHealth) = (_boots, _beamFrom, _beamHurt);
        Calm();
    }

    // the rules of the game the gifts need
    private void Apply()
    {
        Tower.Part<PerkCards>().Sync();
        var rules = Game.Items.Functions;
        if (Has("dash"))
        {
            rules.DashWithoutBoots = true;
        }
        if (Has("beam"))
        {
            rules.SwordBeamFrom = 1;
            rules.SwordBeamAtAnyHealth = true;
        }
    }

    private void Calm()
    {
        _shoves.Clear();
        _motes.Clear();
        _ghosts.Clear();
        _struck.Clear();
        Array.Clear(_beams);
        _copyLeft = 0;
        CalmMore();
        for (int k = 0; k < _all.Length; k++)
        {
            ref var one = ref _all[k];
            one.Safe = default;
            (one.Ring, one.Cuts, one.Falling, one.Hop, one.SwordWas, one.Whirl) = (-1, 0, 0, 0, 0, 0);
            if (one.Dashed)
            {
                one.Dashed = false;
                Crew.As(Crew.IsMany && k < Crew.Count ? Crew.All[k] : null, () => Game.Memory.link_disable_sprite_damage = 0);
            }
        }
    }

    private void Effects(Floor floor)
    {
        Crew.Each(Moving, floor);
        if (Has("beam"))
        {
            Beams();
        }
        if (Has("catch"))
        {
            Crew.Each(Catch, floor);
        }
        Copy();
        Shoves();
        More();
    }

    private void Moving(Floor floor)
    {
        Swings();
        if (Has("spin"))
        {
            Spin(floor);
        }
        if (Has("dash"))
        {
            Dash();
        }
    }

    private static IEnumerable<Sprite> Foes() => Game.Actors.Sprites.Where(s => s.Exists && s.IsActive && s.Kind is ActorKind.Enemy or ActorKind.Boss);

    // a blow of ours, through all the same hooks as the sword's
    private void Strike(Sprite foe, float dx, float dy, float cuts = 1)
    {
        // (one that is going down already must not be struck: it would go down once more, and pay once more)
        if (!foe.IsAlive || foe.IsLookout || foe.HitFlash > 0 || (Game.Memory.sprite_hit_timer[foe.Slot] & 0x80) != 0)
        {
            return;
        }
        Blows.Own(foe, cuts);
        foe.PendingDamage = 4;
        foe.HitFlash = 25;
        if (foe.Kind == ActorKind.Enemy)
        {
            float far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy));
            foe.RecoilX = (int)(48 * dx / far);
            foe.RecoilY = (int)(48 * dy / far);
            foe.RecoilTimer = 15;
        }
        Burst(foe.X + 8, foe.Y + 6, 5, 1.6f);
    }

    // ---- the third cut goes wide

    private void Swings()
    {
        int sword = Game.Link.SwordFrames;
        bool cut = sword is > 0 and < 9 && (_swordWas == 0 || sword < _swordWas) && Game.Link.State == LinkState.Ground;
        _swordWas = sword;
        if (cut)
        {
            _cuts = Tower.Frame - _swungAt < Row ? _cuts + 1 : 1;
            _swungAt = Tower.Frame;
            if (_cuts == 3)
            {
                _cuts = 0;
                if (Has("wide"))
                {
                    _ring = 0;
                    (_ringX, _ringY) = (Game.Link.X + 8, Game.Link.Y + 14);
                    int who = Crew.Now;
                    _struck.RemoveWhere(s => s.Item2 == who);
                    Game.Sound.PlayEffect((SoundEffect)0x223);
                }
            }
        }
        if (_ring < 0)
        {
            return;
        }
        float reach = RingReach(_ring);
        foreach (var foe in Foes())
        {
            float dx = foe.X + 8 - _ringX, dy = foe.Y + 8 - _ringY;
            if (dx * dx + dy * dy < (reach + 8) * (reach + 8) && _struck.Add((foe, Crew.Now)))
            {
                Strike(foe, dx, dy);
            }
        }
        if (++_ring >= Rings)
        {
            _ring = -1;
        }
    }

    private const int Rings = 14;

    private float RingReach(int t) => 12 + (32 + 12 * Count("wide")) * (1 - MathF.Pow(1 - (t + 1) / (float)Rings, 2));

    // ---- spin while walking

    private void Spin(Floor floor)
    {
        var link = Game.Link;
        bool turning = link.State == LinkState.SpinAttacking;
        bool charging = !turning && link.SwordFrames >= 9 && link.SpinCharge > 0 && (Tower.Held & Buttons.B) != 0;
        if (charging && link.SpinCharge < 47)
        {
            link.SpinCharge = Math.Min(47, link.SpinCharge + 1 + 2 * Count("spin"));
        }
        if (turning)
        {
            _whirl++;
            Walk(floor, 1.5f);
        }
        else
        {
            _whirl = 0;
            if (charging)
            {
                Walk(floor, .6f);
            }
        }
    }

    // his feet go on where the game holds them still
    private void Walk(Floor floor, float speed)
    {
        var held = Tower.Held;
        int dx = ((held & Buttons.Right) != 0 ? 1 : 0) - ((held & Buttons.Left) != 0 ? 1 : 0);
        int dy = ((held & Buttons.Down) != 0 ? 1 : 0) - ((held & Buttons.Up) != 0 ? 1 : 0);
        if (dx != 0 && dy != 0)
        {
            speed *= .75f;
        }
        _restX += dx * speed;
        _restY += dy * speed;
        int goX = (int)_restX, goY = (int)_restY;
        _restX -= goX;
        _restY -= goY;
        var (x, y) = floor.LinkAt;
        if (goX != 0 && floor.Stand(x + goX + (goX > 0 ? 8 : 0), y))
        {
            Game.Link.X += goX;
            x += goX;
        }
        if (goY != 0 && floor.Stand(x, y + goY + (goY > 0 ? 8 : 0)))
        {
            Game.Link.Y += goY;
        }
    }

    // ---- dash through foes

    private void Dash()
    {
        var link = Game.Link;
        if (!link.IsDashing || link.DashCharge > 0 && link.VelocityX == 0 && link.VelocityY == 0)
        {
            if (_dashed)
            {
                _dashed = false;
                Game.Memory.link_disable_sprite_damage = 0;
            }
            return;
        }
        _dashed = true;
        Game.Memory.link_disable_sprite_damage = 1;   // (nothing that he runs through touches him)
        var (wx, wy) = Way(link.Facing);
        foreach (var foe in Foes())
        {
            float dx = foe.X - link.X - wx * 6, dy = foe.Y - link.Y - 6 - wy * 6;
            if (Math.Abs(dx) < 17 + 5 * Count("dash") && Math.Abs(dy) < 17 + 5 * Count("dash"))
            {
                // out of his way: to the side it stands on
                float side = wx != 0 ? (dy < 0 ? -1 : 1) : dx < 0 ? -1 : 1;
                Strike(foe, wx == 0 ? side : wx * .6f, wy == 0 ? side : wy * .6f);
            }
        }
        if (Tower.Frame % 3 == 0 && link.Picture() is { } look)
        {
            _ghosts.Add(new Ghost(Tinted(look.Image, Numbers.Gold, .55f), link.X + look.OffsetX, link.Y + look.OffsetY, Tower.Frame));
        }
    }

    // ---- the sword's beam: with few hearts it does not fly far

    private void Beams()
    {
        var m = Game.Memory;
        bool whole = m.link_health_current + 4 >= m.link_health_capacity;
        int most = (int)(10 + 26 * BeamStrength);
        foreach (var beam in Game.Actors.OfType<Ancilla>())
        {
            int slot = beam.Slot;
            if (slot >= _beams.Length || beam.Id != AncillaId.SwordBeam)
            {
                continue;
            }
            if (_beamSeen[slot] != Tower.Frame - 1)
            {
                _beams[slot] = 0;
            }
            _beamSeen[slot] = Tower.Frame;
            if (++_beams[slot] > most && !whole)
            {
                Burst(beam.X + 8, beam.Y + 8, 6, 1);
                beam.Remove();
                _beams[slot] = 0;
            }
        }
    }

    // ---- cuts push twice as far

    private void Pushed(Sprite foe, DamageArgs blow)
    {
        if (!Has("push") || foe.Kind != ActorKind.Enemy || !(blow.BySword || blow.IsUnknownSource))
        {
            return;
        }
        float dx = foe.X - Game.Link.X, dy = foe.Y - Game.Link.Y - 6;
        var (wx, wy) = Way(Game.Link.Facing);
        float far = Math.Max(1, MathF.Sqrt(dx * dx + dy * dy));
        // more the way he looks than the way it happens to stand: one can aim
        dx = dx / far + (blow.BySword ? wx * 1.5f : 0);
        dy = dy / far + (blow.BySword ? wy * 1.5f : 0);
        far = Math.Max(.1f, MathF.Sqrt(dx * dx + dy * dy));
        _shoves.RemoveAll(s => s.Foe == foe);
        _shoves.Add(new Shove { Foe = foe, Dx = dx / far, Dy = dy / far, Left = 8 + 8 * Count("push") });
    }

    private void Shoves()
    {
        foreach (var shove in _shoves)
        {
            if (!shove.Foe.Exists || !shove.Foe.IsAlive || shove.Left-- <= 0)
            {
                shove.Left = 0;
                continue;
            }
            float speed = 1 + shove.Left * .16f;
            shove.RestX += shove.Dx * speed;
            shove.RestY += shove.Dy * speed;
            int dx = (int)shove.RestX, dy = (int)shove.RestY;
            shove.RestX -= dx;
            shove.RestY -= dy;
            if (shove.Left % 2 == 0)
            {
                _motes.Add(new Mote { X = shove.Foe.X + 8 - shove.Dx * 6, Y = shove.Foe.Y + 14, Dx = -shove.Dx * .4f, Dy = -.2f, Life = 16, Look = Dust });
            }
            if ((dx != 0 || dy != 0) && shove.Foe.Push(dx, dy))
            {
                shove.Left = 0;
            }
        }
        _shoves.RemoveAll(s => s.Left <= 0);
    }

    // ---- one throw on every floor does not count

    private void Catch(Floor floor)
    {
        var m = Game.Memory;
        if (_hop > 0)
        {
            Fly();
            return;
        }
        if (m.player_near_pit_state < 2)
        {
            _falling = 0;
            var at = floor.LinkAt;
            if (m.player_near_pit_state == 0 && Tower.Frame - _pushedAt > 45 && Game.Link.State == LinkState.Ground && floor.Stand(at.X, at.Y) && floor.Stand(at.X + 8, at.Y + 8))
            {
                _safe = at;
            }
            return;
        }
        if (_falling == 0 && (Tower.Frame - _pushedAt > 60 || _safe == default || floor.Record.Notes.GetValueOrDefault("gifts.caught") >= Count("catch")))
        {
            return;
        }
        if (++_falling < Caught)
        {
            return;
        }
        _falling = 0;
        floor.Record.Notes["gifts.caught"] = floor.Record.Notes.GetValueOrDefault("gifts.caught") + 1;
        Machine.WakeLink();
        m.link_disable_sprite_damage = 0;
        Burst(Game.Link.X + 8, Game.Link.Y + 12, 10, 1.6f);
        (_fromX, _fromY) = (Game.Link.X, Game.Link.Y);
        _safe = floor.NearestStand(_safe.X, _safe.Y);   // (the place may have fallen out since)
        (_toX, _toY) = (floor.ToWorldX(_safe.X), floor.ToWorldY(_safe.Y));
        _hop = Flight;
        Game.Sound.PlayEffect(SoundEffect.Fairy);
        Tower.Part<Numbers>().Show("NOT TODAY", Numbers.Gold, _toX + 8, _toY - 34);
        Tower.Say($"floor {floor.Number}: thrown, and caught");
    }

    // in a high bow back onto the floor, turning
    private void Fly()
    {
        var link = Game.Link;
        var m = Game.Memory;
        _hop--;
        float t = 1 - _hop / (float)Flight;
        Machine.WakeLink();   // (below him is still the hole)
        m.fallhole_var1 = 0;
        link.X = (int)(_fromX + (_toX - _fromX) * t);
        link.Y = (int)(_fromY + (_toY - _fromY) * t - 20 * MathF.Sin(MathF.PI * t));   // (the ground's own state knows no height)
        link.Facing = (_hop / 4 % 4) switch { 0 => Facing.Down, 1 => Facing.Left, 2 => Facing.Up, _ => Facing.Right };
        _motes.Add(new Mote { X = link.X + 8 + _hop * 7 % 9 - 4, Y = link.Y + 16, Dy = .5f, Life = 16 });
        if (_hop == 0)
        {
            m.countdown_for_blink = 45;
            Game.Sound.PlayEffect(SoundEffect.Land);
        }
    }

    // ---- a copy of him stays where he was hurt, and they all go for that one

    private void LeaveCopy()
    {
        if (_copyLeft > 0 || (Crew.IsMany ? Game.Link.Picture() ?? _now : _now) is not { } look)
        {
            return;
        }
        _copyLeft = 110 + 60 * Count("decoy");
        _copy = new Ghost(Tinted(look.Image, 0xffe8a060, .45f), Game.Link.X + look.OffsetX, Game.Link.Y + look.OffsetY, Tower.Frame);
        Burst(Game.Link.X + 8, Game.Link.Y + 10, 8, 1.4f);
    }

    private void Copy()
    {
        if (_copyLeft <= 0)
        {
            return;
        }
        _copyLeft--;
        int x = _copy.X + _copy.Look.Width / 2 - 8, y = _copy.Y + _copy.Look.Height - 18;
        foreach (var foe in Foes())
        {
            if (foe.Kind != ActorKind.Enemy)
            {
                continue;
            }
            foe.LoseLink(2);
            // slowly around the copy, as long as nothing pushes them
            int dx = x - foe.X, dy = y - foe.Y;
            if (Tower.Frame % 2 == 0 && foe.RecoilTimer == 0 && dx * dx + dy * dy > 20 * 20 && dx * dx + dy * dy < 140 * 140)
            {
                foe.Push(Math.Abs(dx) > 3 ? Math.Sign(dx) : 0, Math.Abs(dy) > 3 ? Math.Sign(dy) : 0, false);
            }
        }
        if (_copyLeft == 0)
        {
            Burst(x + 8, y + 8, 10, 1.6f);
        }
    }

    // ---- what is seen of it

    private static (int X, int Y) Way(Facing facing) => facing switch { Facing.Up => (0, -1), Facing.Down => (0, 1), Facing.Left => (-1, 0), _ => (1, 0) };

    private void Burst(float x, float y, int count, float speed)
    {
        for (int k = 0; k < count; k++)
        {
            float way = k * MathF.Tau / count + .4f;
            _motes.Add(new Mote { X = x, Y = y, Dx = speed * MathF.Cos(way), Dy = speed * MathF.Sin(way), Life = 18 });
        }
    }

    private void DrawEffects()
    {
        if (Tower.Riding || Tower.Here == null)
        {
            _motes.Clear();
            _ghosts.Clear();
            for (int k = 0; k < _all.Length; k++)
            {
                _all[k].Ring = -1;
            }
            return;
        }
        var g = Game.Graphics;
        foreach (var ghost in _ghosts)
        {
            if ((Tower.Frame + ghost.At) % 2 == 0)   // (half there)
            {
                g.DrawWorldStanding(ghost.Look, 0, ghost.X, ghost.Y, ghost.Y, 2);
            }
        }
        _ghosts.RemoveAll(ghost => Tower.Frame - ghost.At > 14);
        if (_copyLeft > 0 && (_copyLeft > 40 || _copyLeft % 4 < 2))
        {
            g.DrawWorldStanding(_copy.Look, 0, _copy.X, _copy.Y, _copy.Y + _copy.Look.Height, 2);
        }
        for (int k = 0; k < Crew.Count; k++)
        {
            ref var one = ref _all[k];
            if (one.Ring >= 0)
            {
                var ring = Ring((int)RingReach(one.Ring), one.Ring);
                g.DrawWorldInFront(ring, 0, one.RingX - ring.Width / 2, one.RingY - ring.Height / 2, 3);
            }
            if (one.Whirl > 0)
            {
                var whirl = Whirl(one.Whirl);
                g.DrawWorldInFront(whirl, 0, Crew.All[k].X + 8 - whirl.Width / 2, Crew.All[k].Y + 14 - whirl.Height / 2, 3);
            }
        }
        DrawMore();
        foreach (var mote in _motes)
        {
            mote.Age++;
            mote.X += mote.Dx;
            mote.Y += mote.Dy;
            mote.Dx *= .92f;
            mote.Dy *= .92f;
            var look = mote.Look ?? Numbers.Spark(mote.Age);
            if (mote.Look == null || mote.Age % 3 != 0)
            {
                g.DrawWorldInFront(look, 0, (int)mote.X - look.Width / 2, (int)mote.Y - look.Height / 2, 2);
            }
        }
        _motes.RemoveAll(mote => mote.Age > mote.Life);
    }

    private static readonly Dictionary<(int, int), ModImage> s_rings = new();
    private static readonly ModImage[] s_whirls = new ModImage[8];
    private static ModImage s_dust;

    private static ModImage Dust => s_dust ??= Disc(3, 0xffc8d8e0, 0xff90a0b0);

    private static ModImage Disc(int r, uint light, uint edge)
    {
        int n = r * 2 + 1;
        var px = new uint[n * n];
        for (int i = 0; i < px.Length; i++)
        {
            int x = i % n - r, y = i / n - r, d = x * x + y * y;
            px[i] = d > r * r ? 0 : d > (r - 1) * (r - 1) ? edge : light;
        }
        return new ModImage(n, n, px);
    }

    // a wave of light that runs outward and gets thin
    private static ModImage Ring(int reach, int t)
    {
        if (!s_rings.TryGetValue((reach, t), out var known))
        {
            var px = new uint[(reach * 2 + 3) * (reach * 2 + 3)];
            Arc(px, reach * 2 + 3, reach + 1, reach + 1, reach, Math.Max(1.6f, 9 - t * .6f), t * .35f, MathF.Tau, t < 9 ? 0 : (t - 8) * .16f);
            s_rings[(reach, t)] = known = new ModImage(reach * 2 + 3, reach * 2 + 3, px);
        }
        return known;
    }

    private static ModImage Whirl(int t)
    {
        const int r = 25, n = r * 2 + 3;
        int k = t % 8;
        if (s_whirls[k] == null)
        {
            var px = new uint[n * n];
            Arc(px, n, r + 1, r + 1, r, 7, k * MathF.Tau / 8, 3.6f, 0);
            s_whirls[k] = new ModImage(n, n, px);
        }
        return s_whirls[k];
    }

    /// A blade of light on a round way: from "way" backwards over "length", thinner to its end; holes: how much is gone.
    private static void Arc(uint[] px, int width, int cx, int cy, float reach, float thick, float way, float length, float holes)
    {
        int high = px.Length / width;
        bool round = length > 6.2f;
        for (int y = Math.Max(0, cy - (int)reach - 1); y <= Math.Min(high - 1, cy + reach + 1); y++)
        {
            for (int x = Math.Max(0, cx - (int)reach - 1); x <= Math.Min(width - 1, cx + reach + 1); x++)
            {
                float dx = x - cx, dy = y - cy, d = MathF.Sqrt(dx * dx + dy * dy), back = way - MathF.Atan2(dy, dx);
                back -= MathF.Floor(back / MathF.Tau) * MathF.Tau;
                if (back > length)
                {
                    continue;
                }
                float here = round ? thick * (.75f + .25f * MathF.Sin(back * 5)) : thick * (1 - back / length);
                float into = (reach - d) / Math.Max(.1f, here);
                if (into is < 0 or > 1 || holes > 0 && ((x * 7 + y * 13 + x * y) & 15) / 16f < holes)
                {
                    continue;
                }
                px[y * width + x] = into < .3f ? 0xffffffff : into < .6f ? 0xffb0f0ff : (x + y & 1) == 0 ? Numbers.Gold : 0;
            }
        }
    }

    private static ModImage Tinted(ModImage image, uint color, float much)
    {
        var px = image.GetPixels();
        var into = new uint[px.Length];
        for (int i = 0; i < px.Length; i++)
        {
            into[i] = px[i] >> 24 == 0 ? 0 : Numbers.Mix(px[i], color, much);
        }
        return new ModImage(image.Width, image.Height, into);
    }
}
