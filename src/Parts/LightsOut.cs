using System.Runtime.CompilerServices;
using Triforge.Api;

namespace HyruleBelow;

/// A floor without light (2.0, one in each block from 41 on; Specials). He comes in, a fuse blows, and from then on he sees
/// what light falls on: of the candle on his hat (a lantern helps), of a candlestick he lights and that burns down, of fire,
/// of a spark. Some of the foes are shades: out of the light nobody sees them and nothing hurts them, but their eyes show
/// before they are near. They never touch him unseen, for the candle goes where he goes. With the floor's goal the light is
/// back. What counts (who is seen, what burns) is worked out from places alone; the darkness itself is only a picture.
internal sealed class LightsOut : Part
{
    private const int Burns = 1200, Stands = 6;
    private const string Met = "lights.met";

    private enum Hue : byte { Warm, Cold, Green }

    private readonly record struct Light(float X, float Y, float Reach, float Strong, Hue Hue);
    private record struct Spark(float X, float Y, int Left, int Reach);

    private static readonly PropertyKey<int> s_shade = new("HyruleBelow.Shade");   // 1: only there in the light, 2: an ordinary one

    private readonly ConditionalWeakTable<Floor, List<Furniture.Spot>> _places = new();
    private readonly StrongBox<bool> _again = new();   // (a report plays on: what belongs to the room is laid once more)
    private readonly List<Light> _lights = new();
    private readonly List<Spark> _sparks = new();

    private readonly List<(int X, int Y)> _people = new();
    private int[] _burn = [];
    private float[] _glow = [];
    private int _age, _back, _seen, _heard;
    private float _dark;
    private bool _on;
    private readonly bool[] _swung = new bool[Crew.Most];

    /// For the tests: this floor has no light, whatever the tower says; -1: all have.
    public static int Only { get; set; }

    public static bool Is(Floor floor) => Specials.Of(Tower.Climb.Seed, floor.Number) == Special.LightsOut && Only >= 0 || Only == floor.Number && Only > 0;

    /// The candlesticks of a floor.
    public IReadOnlyList<Furniture.Spot> StandsOn(Floor floor) => _places.TryGetValue(floor, out var spots) ? spots : [];

    /// For the tests.
    public string Told => $"dark {_dark:0.0}, {_burn.Count(b => b > 0)} of {_burn.Length} burn, {_lights.Count} lights, shades {string.Join(" ", Shades().Select(s => $"{(int)s.GameType:X2}@{s.X - Tower.Here.ToWorldX(0)},{s.Y - Tower.Here.ToWorldY(0)}:{Lit(s):0.0}"))}";

    public override void Begin(bool resumed) => Forget();
    public override void End()
    {
        if (Tower.Shown is { } floor && _on)
        {
            Clear(floor);
        }
        Forget();
    }

    private void Forget()
    {
        (_burn, _glow) = ([], []);
        _lights.Clear();
        _sparks.Clear();
        _people.Clear();
        (_age, _back, _seen, _heard, _dark, _on) = (0, 0, 0, 0, 0, false);
        Array.Clear(_swung);
    }

    // ---- what stands where

    public override void Plan(Floor floor)
    {
        if (!Is(floor))
        {
            return;
        }
        // the room's own torches burn for ever: candlesticks stand in their places, and some more where there are few
        var s = floor.Storey;
        var needs = Furniture.Around(floor);
        needs.Others.AddRange(s.Pots.Select(p => (p.X, p.Y, 4)));
        var own = s.Torches.Select(t => new Furniture.Spot(t.X, t.Y, Furnishing.Pot, true)).ToList();
        s.Torches.Clear();
        _places.AddOrUpdate(floor, Furniture.Make(s, floor.Random("candles"), needs, own, Math.Max(Stands, own.Count), 11));
    }

    public override void Ready(Floor floor)
    {
        Forget();
        if (!_places.TryGetValue(floor, out var spots))
        {
            return;
        }
        _on = true;
        (_burn, _glow) = (new int[spots.Count], new float[spots.Count]);
        Lay(floor, TileBehavior.Solid);
        foreach (var at in new[] { Tower.Part<Gerald>().PlaceOn(floor), Tower.Part<Complaints>().PlaceOn(floor), Tower.Part<Rival>().PlaceOn(floor) is { } rival ? (rival.X, rival.Y) : null })
        {
            if (at is { } place)
            {
                _people.Add(place);
            }
        }
    }

    public override void Resume(Floor floor) => _again.Value = _places.TryGetValue(floor, out _);

    private void Lay(Floor floor, TileBehavior? what)
    {
        foreach (var spot in StandsOn(floor))
        {
            for (int k = 0; k < 4; k++)
            {
                floor.Tile((spot.Y + k / 2) * 64 + spot.X + k % 2, what);
            }
        }
    }

    private void Clear(Floor floor)
    {
        Lay(floor, null);
        foreach (var foe in Shades())
        {
            foe.Material = null;
        }
    }

    public override void Leave(Floor floor, Way way)
    {
        if (_on)
        {
            Clear(floor);
            Forget();
        }
    }

    // ---- every frame

    /// The stairs are still shut, or (where they never are) somebody still hides.
    private bool IsNight(Floor floor) => floor.Plan.Goal == Goal.Open ? _age < 200 || Shades().Any() : Tower.Part<Goals>().IsShut(floor);

    private static readonly string[] s_out =
    [
        "A fuse has blown. A candle is provided. It goes on the hat.", "No light again. The electrician left by the edge.", "The light bill was paid. We think.",
        "Dark again. Some of the staff prefer it.", "We are saving candles. You are not.", "The fuse says it needs a break.",
    ];

    public override void Frame(Floor floor)
    {
        if (!_on)
        {
            return;
        }
        if (_again.Value)
        {
            _again.Value = false;
            Lay(floor, TileBehavior.Solid);
        }
        if (_back == 0 && _age == 0 && !IsNight(floor))
        {
            _back = 999;   // (he has been here before, and it was mended)
        }
        if (FightTools.StandsStill)
        {
            return;
        }
        _age++;
        if (_back == 0)
        {
            Fuse(floor);
            if (_age > 90 && !IsNight(floor))
            {
                _back = 1;
            }
        }
        else if (++_back < 60)
        {
            // (a tube that thinks about it)
            _dark = _back is > 12 and < 16 or > 24 and < 27 or > 29 and < 34 ? .25f : _back < 40 ? 1 : Math.Max(0, 1 - (_back - 40) / 14f);
            if (_back is 13 or 25 or 30 or 40)
            {
                Game.Sound.PlayEffect(_back == 40 ? SoundEffect.Chime : SoundEffect.Blip);
            }
            if (_back == 50)
            {
                Tower.Announce(Tower.Climb.Notes.GetValueOrDefault(Met) < 2 ? "The light is back. Thank you for not screaming." : "The light is back. It was the switch.");
            }
        }
        else
        {
            _dark = 0;
        }
        for (int i = _sparks.Count - 1; i >= 0; i--)
        {
            _sparks[i] = _sparks[i] with { Left = _sparks[i].Left - 1 };
            if (_sparks[i].Left <= 0)
            {
                _sparks.RemoveAt(i);
            }
        }
        Kindle(floor);
        Shine(floor);
        Hide(floor);
    }

    // the light goes out a moment after he has seen the room, and who is in it
    private void Fuse(Floor floor)
    {
        const int at = 46;
        _dark = _age < at ? 0 : _age < at + 4 ? .8f : _age < at + 10 ? 0 : _age < at + 13 ? 1 : _age < at + 22 ? .3f : 1;
        if (_age is at or at + 10)
        {
            Game.Sound.PlayEffect(SoundEffect.Zap);
        }
        else if (_age == at + 22)
        {
            Game.Sound.PlayEffect(SoundEffect.Clank);
            int met = Tower.Climb.Notes[Met] = Tower.Climb.Notes.GetValueOrDefault(Met) + 1;
            Tower.Announce(s_out[(met - 1) % s_out.Length]);
        }
    }

    // ---- candlesticks

    private void Kindle(Floor floor)
    {
        var spots = StandsOn(floor);
        for (int i = 0; i < _burn.Length; i++)
        {
            if (_burn[i] > 0 && --_burn[i] == 0)
            {
                Game.Sound.PlayEffect(SoundEffect.Poof);
            }
            float want = _burn[i] == 0 ? 0 : _burn[i] > Burns * 2 / 3 ? 70 : _burn[i] > Burns / 3 ? 58 : 44;
            _glow[i] += (want - _glow[i]) * .12f;
        }
        Crew.Each(Strike, floor);
        foreach (var shot in Game.Actors.OfType<Ancilla>())
        {
            if (shot.Id is AncillaId.LampFlame or AncillaId.FireRodShot)
            {
                for (int i = 0; i < _burn.Length; i++)
                {
                    if (Math.Abs(shot.X - floor.ToWorldX(spots[i].X * 8)) < 18 && Math.Abs(shot.Y - floor.ToWorldY(spots[i].Y * 8)) < 18)
                    {
                        Fire(i);
                    }
                }
            }
        }
    }

    // his sword (or the button) lights the one he looks at
    private void Strike(Floor floor)
    {
        ref bool swung = ref _swung[Crew.Now];
        bool swing = Game.Link.IsSwingingSword || (Tower.Pressed & Buttons.A) != 0;
        if (swing && !swung)
        {
            var spots = StandsOn(floor);
            var (lx, ly) = floor.LinkAt;
            bool spin = Game.Link.State is LinkState.SpinAttacking or LinkState.SpinAttackMotion;
            for (int i = 0; i < _burn.Length; i++)
            {
                int dx = spots[i].X * 8 - lx, dy = spots[i].Y * 8 - ly - 8;
                if (spin ? dx * dx + dy * dy < 34 * 34 : Game.Link.Facing switch
                {
                    Facing.Up => dy is < 0 and > -32 && Math.Abs(dx) < 16,
                    Facing.Down => dy is > 0 and < 32 && Math.Abs(dx) < 16,
                    Facing.Left => dx is < 0 and > -32 && Math.Abs(dy) < 16,
                    _ => dx is > 0 and < 32 && Math.Abs(dy) < 16,
                })
                {
                    Fire(i);
                }
            }
        }
        swung = swing;
    }

    private void Fire(int i)
    {
        if (_burn[i] < Burns - 40)
        {
            Game.Sound.PlayEffect(SoundEffect.Flame);
        }
        _burn[i] = Burns;
    }

    // ---- all the light there is

    private void Shine(Floor floor)
    {
        _lights.Clear();
        if (_dark <= 0)
        {
            return;
        }
        int wx = floor.ToWorldX(0), wy = floor.ToWorldY(0);
        var goals = Tower.Part<Goals>();
        bool lantern = Game.Items[ItemId.Lamp].Has;
        foreach (var player in Crew.Standing)
        {
            _lights.Add(new(player.X + 8 - wx, player.Y + 12 - wy, goals.Carries(player) ? 76 : lantern ? 62 : 48, 1, Hue.Warm));
        }
        if (Crew.IsMany)
        {
            foreach (var player in Crew.All)
            {
                if (player.IsDown && !player.FellBelow && !player.IsSpectator)
                {
                    _lights.Add(new(player.X + 8 - wx, player.Y + 16 - wy, 30, .7f, Hue.Warm));   // (his candle lies beside him)
                }
            }
        }
        var spots = StandsOn(floor);
        for (int i = 0; i < _glow.Length; i++)
        {
            if (_glow[i] > 3)
            {
                _lights.Add(new(spots[i].X * 8 + 8, spots[i].Y * 8 + 6, _glow[i], 1, Hue.Warm));
            }
            else
            {
                _lights.Add(new(spots[i].X * 8 + 8, spots[i].Y * 8 + 4, 17, .5f, Hue.Cold));   // (brass: one can find it)
            }
        }
        foreach (var spark in _sparks)
        {
            _lights.Add(new(spark.X, spark.Y, spark.Reach, Math.Min(1, spark.Left / 5f), Hue.Warm));
        }
        // the ways out have a light of their own, as the rules want it
        var s = floor.Storey;
        if (s.HasUp)
        {
            _lights.Add(new(s.Up.X * 8 + 16, s.Up.Y * 8 + 44, 30, .8f, Hue.Green));
        }
        if (s.HasDown)
        {
            _lights.Add(new(s.Down.X * 8 + 16, s.Down.Y * 8 + 44, 26, .6f, Hue.Green));
        }
        // and what he has to find is never quite lost
        if (goals.SetupOf(floor) is { } set)
        {
            for (int i = 0; i < set.Lamps.Count; i++)
            {
                _lights.Add(goals.IsLit(i) ? new(set.Lamps[i].X * 8 + 8, set.Lamps[i].Y * 8 + 6, 60, 1, Hue.Warm) : new(set.Lamps[i].X * 8 + 8, set.Lamps[i].Y * 8 + 8, 15, .5f, Hue.Cold));
            }
            foreach (var (x, y) in set.Plates)
            {
                _lights.Add(new(x * 8 + 8, y * 8 + 8, 17, .5f, Hue.Cold));
            }
        }
        // who stands here to talk has brought something to read by
        foreach (var at in _people)
        {
            _lights.Add(new(at.X * 8 + 8, at.Y * 8 - 2, 44, .9f, Hue.Warm));
        }
        if (goals.KeyPlace is { } key)
        {
            _lights.Add(new(key.X + 8, key.Y + 8, 20, .7f, Hue.Cold));
        }
        if (goals.BlockPlace is { } block && goals.SetupOf(floor)?.Block != null)
        {
            _lights.Add(new(block.X + 8, block.Y + 8, 20, .5f, Hue.Cold));
        }
        foreach (var (x, y) in s.Chests)
        {
            _lights.Add(new(x * 8 + 8, y * 8 + 8, 15, .45f, Hue.Cold));
        }
        foreach (var shot in Game.Actors.OfType<Ancilla>())
        {
            int far = shot.Id switch
            {
                AncillaId.LampFlame or AncillaId.FireRodShot => 50, AncillaId.Bomb => 26, AncillaId.BigBombExplosion or AncillaId.Bombos or AncillaId.Ether => 110,
                AncillaId.SwordBeam or AncillaId.IceRodShot or AncillaId.SomariaBullet or AncillaId.ByrnaSpark => 30, AncillaId.Arrow or AncillaId.Boomerang => 16, _ => 0,
            };
            if (far > 0)
            {
                _lights.Add(new(shot.X + 8 - wx, shot.Y + 8 - wy, far, 1, Hue.Warm));
            }
        }
        // whatever flies at him can be seen
        foreach (var foe in Game.Actors.Sprites)
        {
            if (foe.Exists && foe.Kind == ActorKind.Hazard)
            {
                _lights.Add(new(foe.X + 8 - wx, foe.Y + 8 - wy, 18, .8f, Hue.Cold));
            }
        }
    }

    /// How much light falls on this place of the floor: 0 to 1.
    public float LightAt(float x, float y)
    {
        float sum = 1 - _dark;
        foreach (var light in _lights)
        {
            float dx = x - light.X, dy = y - light.Y, far = MathF.Sqrt(dx * dx + dy * dy);
            sum += light.Strong * Math.Clamp((light.Reach - far) / (light.Reach * .4f), 0, 1);
        }
        return Math.Min(1, sum);
    }

    // ---- shades

    private static IEnumerable<Sprite> Shades() => Game.Actors.Sprites.Where(s => s.Exists && s.Properties.Get(s_shade) == 1);

    private float Lit(Sprite foe) => LightAt(foe.X + 8 - Tower.Here.ToWorldX(0), foe.Y + 10 - Tower.Here.ToWorldY(0));

    /// This one is not there just now: nothing hits it (Foes asks).
    public bool Hides(Sprite foe) => _on && _dark > .5f && foe.Properties.Get(s_shade) == 1 && Lit(foe) < .3f;

    private static readonly EntityMaterial[] s_steps = [.. Enumerable.Range(0, 5).Select(k => new EntityMaterial { Opacity = k * 20, Hue = 20, Brightness = 10 })];

    private void Hide(Floor floor)
    {
        foreach (var foe in Game.Actors.Sprites)
        {
            if (!foe.Exists || foe.Kind != ActorKind.Enemy)
            {
                continue;
            }
            int what = foe.Properties.Get(s_shade);
            if (what == 0)
            {
                bool may = foe.ModType == null && Bestiary.Of(foe.GameType) is { Blows: > 0 } && (int)foe.GameType != 0xec && !Tower.Part<Foes>().IsElite(foe) && Tower.Part<Foes>().OddOne != foe;
                what = may && (_seen++ + floor.Number / 10) % 2 == 0 ? 1 : 2;
                foe.Properties.Set(s_shade, what);
            }
            if (what != 1)
            {
                continue;
            }
            float lit = Lit(foe);
            int step = (int)(lit * 5 + .2f);
            foe.Material = step >= 5 ? null : s_steps[Math.Max(0, step)];
            // one hears them come: eyes open near him
            if (lit < .2f && _dark >= 1 && _age - _heard > 150 && Crew.Standing.Any(l => Math.Abs(l.X - foe.X) < 92 && Math.Abs(l.Y - foe.Y) < 84))
            {
                _heard = _age;
                Game.Sound.PlayEffect(SoundEffect.RatSqueak);
            }
        }
    }

    // a blow that lands makes a spark
    public override void Hit(Sprite target, DamageArgs blow)
    {
        if (_on && _dark > 0 && !blow.Cancel && _sparks.Count < 6)
        {
            _sparks.Add(new(target.X + 8 - Tower.Here.ToWorldX(0), target.Y + 8 - Tower.Here.ToWorldY(0), 14, 54));
        }
    }

    // ---- what is seen

    public override void Always()
    {
        if (Tower.View == null)
        {
            return;
        }
        int near = (int)MathF.Round(Tower.Height);
        for (int f = near - 1; f <= near + 1; f++)
        {
            if (f >= 1 && f <= 100 && Tower.Known(f) is { } floor && _places.TryGetValue(floor, out var spots))
            {
                foreach (var spot in spots)
                {
                    Furniture.Show(floor, LightsOutArt.Stand, spot.X * 8, spot.Y * 8 - 4);
                }
            }
        }
        if (!_on || Tower.Here is not { } here)
        {
            return;
        }
        Flames(here);
        if (_dark > 0)
        {
            Candles();
            Night(here);
            Eyes(here);
        }
    }

    private void Flames(Floor floor)
    {
        var spots = StandsOn(floor);
        for (int i = 0; i < _burn.Length; i++)
        {
            // (from the left to the right they burn down: one sees how long it lasts)
            int many = _burn[i] == 0 ? 0 : 1 + _burn[i] * 3 / (Burns + 1);
            for (int k = 0; k < many; k++)
            {
                var flame = LightsOutArt.Flames[_burn[i] < 150 && Tower.Frame / 5 % 2 == 0 ? 2 : (Tower.Frame / 7 + k + i) % 2].Image;
                var (x, y) = LightsOutArt.Wicks[k];
                Game.Graphics.DrawWorldStanding(flame, 0, floor.ToWorldX(spots[i].X * 8 + x - 2), floor.ToWorldY(spots[i].Y * 8 - 4 + y - 4), floor.ToWorldY(spots[i].Y * 8 + 15));
            }
        }
    }

    private static void Candles()
    {
        var goals = Tower.Part<Goals>();
        foreach (var player in Crew.Standing)
        {
            if (goals.Carries(player))
            {
                continue;   // (he has a better one)
            }
            var candle = LightsOutArt.Candle.Image;
            var flame = LightsOutArt.Flames[Tower.Frame / 7 % 2].Image;
            Game.Graphics.DrawWorldInFront(candle, 0, player.X + 6, player.Y - 4, 2);
            Game.Graphics.DrawWorldInFront(flame, 0, player.X + 5, player.Y - 8, 2);
        }
    }

    private static readonly PictureStyle s_over = new() { InFront = true, Priority = 3, FootY = 9999 };

    private void Eyes(Floor floor)
    {
        if (_dark < 1)
        {
            return;
        }
        foreach (var foe in Shades())
        {
            if (Lit(foe) > .25f)
            {
                continue;
            }
            bool close = Crew.Standing.Any(l => Math.Abs(l.X - foe.X) < 84 && Math.Abs(l.Y - foe.Y) < 76);
            int t = (Tower.Frame + foe.Slot * 37) % (close ? 90 : 190), open = close ? 84 : 50;
            if (t < open)
            {
                Game.Graphics.DrawWorld(LightsOutArt.Eyes[t < 3 || t >= open - 3 ? 2 : t < 6 || t >= open - 6 ? 1 : 0].Image, 0, foe.X + 4, foe.Y + 3 - foe.Z, s_over);
            }
        }
    }

    // ---- the darkness: a picture over the room, two dots a piece

    private const int Cell = 2, More = 24, Steps = 6;
    private static readonly PictureStyle s_night = new() { InFront = true, Priority = 3, FootY = 9000, Scale = Cell, PivotX = 0, PivotY = 0 }, s_wideNight = s_night with { Scale = 2 * Cell };

    private byte[] Ground(Floor floor)
    {
        if (!s_ground.TryGetValue(floor, out var ground))
        {
            // over holes and outside it is not as dark: the day comes up there, and every edge can be seen
            var s = floor.Storey;
            ground = new byte[256 * 256];
            for (int i = 0; i < ground.Length; i++)
            {
                int sum = 0;
                for (int k = 0; k < 9; k++)
                {
                    int x = (i % 256 + k % 3 * 2 - 2) >> 2, y = (i / 256 + k / 3 * 2 - 2) >> 2;
                    sum += x is < 0 or > 63 || y is < 0 or > 63 || s.M[y * 64 + x] is Storey.Air or Storey.Pit ? 120 : s.M[y * 64 + x] == Storey.Wall ? 222 : 212;
                }
                ground[i] = (byte)(sum / 9);
            }
            s_ground.AddOrUpdate(floor, ground);
        }
        return ground;
    }

    private static readonly ConditionalWeakTable<Floor, byte[]> s_ground = new();
    private static float[] s_shine = [], s_warm = [];
    private static uint[] s_px = [];

    private void Night(Floor floor)
    {
        var shape = Game.Graphics.View.Current;
        int left = (Game.Camera.X + Machine.CameraShift() - shape.Sides - More) & ~1, top = (Game.Camera.Y - More) & ~1;
        int wide = 256 + 2 * shape.Sides + 2 * More, high = 240 + 2 * More, cell = Cell;
        if (Crew.IsMany)
        {
            // (all that they see together. Where the picture stands back, a piece is as small as ever with twice the dots)
            var seen = Game.World.View;
            cell = seen.Width > 500 || seen.Height > 300 ? 2 * Cell : Cell;
            (left, top) = ((seen.X - More) & ~3, (seen.Y - More) & ~3);
            (wide, high) = ((seen.Width + 2 * More + 3) & ~3, (seen.Height + 2 * More + 3) & ~3);
        }
        int w = wide / cell, h = high / cell;
        if (s_px.Length != w * h)
        {
            (s_px, s_shine, s_warm) = (new uint[w * h], new float[w * h], new float[w * h]);
        }
        Array.Clear(s_shine);
        Array.Clear(s_warm);
        int fx = left - floor.ToWorldX(0), fy = top - floor.ToWorldY(0);
        int n = 0;
        foreach (var light in _lights)
        {
            // (a flame is never quite still)
            float reach = light.Hue == Hue.Warm ? light.Reach + 1.5f * MathF.Sin(Tower.Frame * .21f + n * 2) + (Tower.Frame / 5 * 7 + n * 3) % 3 - 1 : light.Reach;
            n++;
            float cx = (light.X - fx) / cell, cy = (light.Y - fy) / cell, r = reach / cell, soft = 1 / (r * .5f);
            int x0 = Math.Max(0, (int)(cx - r)), x1 = Math.Min(w - 1, (int)(cx + r) + 1), y0 = Math.Max(0, (int)(cy - r)), y1 = Math.Min(h - 1, (int)(cy + r) + 1);
            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float far = (x - cx) * (x - cx) + (y - cy) * (y - cy);
                    if (far >= r * r)
                    {
                        continue;
                    }
                    float shine = light.Strong * Math.Min(1, (r - MathF.Sqrt(far)) * soft);
                    s_shine[y * w + x] += shine;
                    s_warm[y * w + x] += light.Hue == Hue.Warm ? shine : light.Hue == Hue.Green ? -shine : 0;
                }
            }
        }
        var ground = Ground(floor);
        for (int y = 0; y < h; y++)
        {
            int gy = fy + y * cell >> 1;
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x, gx = fx + x * cell >> 1;
                float night = (uint)gx < 256 && (uint)gy < 256 ? ground[gy * 256 + gx] : 120;
                // in steps, as a console does it
                float shade = MathF.Ceiling((1 - Math.Min(1, s_shine[i])) * Steps) / Steps;
                float warm = s_warm[i] > 0 ? Math.Min(1, s_warm[i]) : 0, green = s_warm[i] < 0 ? Math.Min(1, -s_warm[i]) : 0;
                float a = Math.Max(night * shade, 20 * warm + 26 * green) * _dark;
                float glow = (1 - shade) * (1 - shade);
                int red = (int)(9 + (246 * warm + 20 * green) * glow + 24 * warm), grn = (int)(8 + (140 * warm + 230 * green) * glow + 8 * warm), blu = (int)(28 + (20 * warm + 110 * green) * glow - 10 * warm);
                s_px[i] = (uint)a << 24 | (uint)blu << 16 | (uint)grn << 8 | (uint)red;
            }
        }
        Game.Graphics.DrawWorld(new ModImage(w, h, s_px), 0, left, top, cell == Cell ? s_night : s_wideNight);
    }
}
