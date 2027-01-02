using Triforge.Api;

namespace HyruleBelow;

// What the hand lets down onto the floor: pots, hens, foes, signs, lanterns, a rope, a fairy.
internal sealed partial class Hand
{
    private const int Down = 16;          // frames a thing falls
    private const int HenFor = 620, SignFor = 900, LightFor = 2400, LightReach = 62, RopeFor = 110;

    private sealed class Thing
    {
        public HandAct What;
        public float X, Y;      // where it stands: the middle of its foot, room pixels
        public int Age, Lands;  // it is there from this age on
        public int Line;        // which sentence, which foe
        public float Dx, Dy;
        public int Busy, Who = -1;
        public bool Angry;
    }

    private readonly List<Thing> _things = new();
    private readonly Dice _dice = new();
    private int _said;

    private static readonly string[] s_signs =
    [
        "Mind the floor.", "It gets worse.", "Left. The other left.", "You are doing fine.", "Nobody has to jump.", "There was a door here.", "Look up.", "Almost. Not quite.", "This way is as good as any.", "I saw that.",
    ];

    /// What the next sign says.
    public string NextSign => s_signs[_said % s_signs.Length];

    /// The lanterns that burn here now (room pixels) and how far they shine.
    public IEnumerable<(int X, int Y, int Reach)> Lights => _things.Where(t => t.What == HandAct.Light && t.Age >= t.Lands).Select(t => ((int)t.X, (int)t.Y - 8, LightReach));

    private void Bring(Floor floor, HandAct act, int x, int y)
    {
        var thing = new Thing { What = act, X = x, Y = y, Lands = Warn(floor, act switch { HandAct.Pot => 62, HandAct.Foe => 74, HandAct.Hen => 46, _ => 26 }) };
        if (act == HandAct.Sign)
        {
            thing.Line = _said++ % s_signs.Length;
        }
        if (act == HandAct.Foe)
        {
            thing.Line = KindFor(floor);
        }
        _things.Add(thing);
        Game.Sound.PlayEffect(act is HandAct.Pot or HandAct.Hen or HandAct.Foe ? SoundEffect.Swish : SoundEffect.Throw);
    }

    // one of those who belong here, never a big one, and one the floor's sprite places have room for
    private int KindFor(Floor floor)
    {
        var fits = floor.Plan.Foes.Where(f => f.Odd == 0 && Bestiary.Of(f.Kind) is { Blows: > 0, CanFall: true, Role: FoeRole.Small or FoeRole.Soldier, Places: < 3 }).Select(f => f.Kind).Distinct().Order().ToList();
        if (fits.Count == 0)
        {
            fits = Bestiary.Kinds.Where(k => k.Blocks.Contains(floor.Block) && k is { Blows: > 0, CanFall: true, Role: FoeRole.Small or FoeRole.Soldier, Places: < 3 } && k.Id is not (SpriteId.Geldman or SpriteId.Blob)).Select(k => (int)k.Id).ToList();
        }
        return fits.Count == 0 ? (int)SpriteId.Rat : fits[_dice.Next(fits.Count)];
    }

    private void Things(Floor floor)
    {
        for (int k = _things.Count - 1; k >= 0; k--)
        {
            var thing = _things[k];
            thing.Age++;
            if (thing.Age == thing.Lands && !Land(floor, thing))
            {
                _things.RemoveAt(k);
                continue;
            }
            if (thing.Age < thing.Lands)
            {
                continue;
            }
            bool stays = thing.What switch
            {
                HandAct.Hen => Hen(floor, thing),
                HandAct.Sign => thing.Age < SignFor,
                HandAct.Light => thing.Age < LightFor,
                HandAct.Rope => Rope(floor, thing),
                _ => false,
            };
            // (what stood where a hole is now is gone too)
            if (stays && thing.What != HandAct.Hen && Foes.IsOpen(floor, (int)thing.X, (int)thing.Y))
            {
                stays = false;
            }
            if (!stays)
            {
                if (thing.What is HandAct.Sign or HandAct.Light)
                {
                    Puff(thing.X, thing.Y - 6);
                }
                _things.RemoveAt(k);
            }
        }
    }

    private void Puff(float x, float y)
    {
        for (int k = 0; k < 8; k++)
        {
            float way = k * MathF.Tau / 8;
            _motes.Add(x, y, 4, MathF.Cos(way) * .7f, MathF.Sin(way) * .45f, .2f, 22, 6, 0xffe8f0f0, 0xffa0a8b0);
        }
    }

    // it is down. False: nothing is left of it
    private bool Land(Floor floor, Thing thing)
    {
        switch (thing.What)
        {
            case HandAct.Pot:
                Game.Sound.PlayEffect(SoundEffect.Shatter);
                for (int k = 0; k < 9; k++)
                {
                    float way = k * MathF.Tau / 9 + .3f;
                    _motes.Add(thing.X, thing.Y, 3, MathF.Cos(way) * 1.3f, MathF.Sin(way) * .8f, 1.6f + k % 3 * .5f, 34, 3 + k % 2, k % 4 == 3 ? GardenArt.C(224, 64, 72) : GardenArt.C(232, 128, 72), k % 4 == 3 ? GardenArt.C(48, 128, 64) : GardenArt.C(150, 70, 40), true);
                }
                Crew.Each(Struck, floor, thing);
                foreach (var foe in Game.Actors.Sprites)
                {
                    // (his own staff is not spared either)
                    if (foe is { Kind: ActorKind.Enemy, ModType: null, State: SpriteState.Active, Z: <= 0 } && Near(floor, foe.X + 8, foe.Y + 10, thing, 14) && !Captain.Is(foe))
                    {
                        foe.Push(thing.X + floor.ToWorldX(0) > foe.X + 8 ? -6 : 6, 0, false);
                        Game.Memory.Set_sprite_stunned(foe.Slot, 90);
                    }
                }
                return false;
            case HandAct.Foe:
                Puff(thing.X, thing.Y - 4);
                Game.Sound.PlayEffect(SoundEffect.EnemyAlert);
                Tower.Part<Foes>().Send(floor, thing.Line, (int)thing.X - 8, (int)thing.Y - 12);
                return false;
            case HandAct.Fairy:
                Game.Sound.PlayEffect(SoundEffect.Fairy);
                Game.Sprites[SpriteId.Fairy].Spawn(floor.ToWorldX((int)thing.X - 8), floor.ToWorldY((int)thing.Y - 12));
                return false;
            case HandAct.Hen:
                Game.Sound.PlayEffect(SoundEffect.Cucco);
                return true;
            default:
                Game.Sound.PlayEffect(SoundEffect.Thud);
                return true;
        }
    }

    private static bool Near(Floor floor, int worldX, int worldY, Thing thing, int within)
    {
        float dx = worldX - floor.ToWorldX(0) - thing.X, dy = (worldY - floor.ToWorldY(0) - thing.Y) * 1.3f;
        return dx * dx + dy * dy < within * within;
    }

    private void Struck(Floor floor, Thing thing)
    {
        if (Game.Link.Blinking == 0 && Near(floor, Game.Link.X + 8, Game.Link.Y + 18, thing, 14))
        {
            Game.Link.Damage(8);   // (how much it is on this floor, Foes says)
            Glad();
        }
    }

    private void Glad() => _by?.Cheer();

    // ---- a hen: after the nearest Link, over everything, and she pecks. Who strikes her sends her to whoever sent her

    private bool Hen(Floor floor, Thing hen)
    {
        int age = hen.Age - hen.Lands;
        hen.Busy = Math.Max(0, hen.Busy - 1);
        if (age >= HenFor || hen.Angry)
        {
            if (hen.Angry && hen.Busy == 0)
            {
                hen.Busy = 1;
            }
            return ++hen.Who < 70;   // (up and away)
        }
        hen.Who = 0;
        if (age < 18)
        {
            return true;
        }
        float ox = hen.X, oy = hen.Y;
        var (lx, ly) = floor.NearestLink((int)hen.X - 8, (int)hen.Y - 16);
        float dx = lx + 8 - hen.X, dy = ly + 19 - hen.Y, far = MathF.Sqrt(dx * dx + dy * dy);
        // she runs in starts, as hens do, and never quite straight
        float speed = age % 70 < 46 ? 1.15f + floor.Number * .004f : 0;
        if (far > 7 && speed > 0 && hen.Busy < 24)
        {
            float way = MathF.Atan2(dy, dx) + .5f * MathF.Sin(age * .09f);
            (hen.Dx, hen.Dy) = (MathF.Cos(way) * speed, MathF.Sin(way) * speed);
            if (floor.Storey.At((int)(hen.X + hen.Dx * 5) >> 3, (int)hen.Y >> 3) != Storey.Wall)
            {
                hen.X += hen.Dx;
            }
            if (floor.Storey.At((int)hen.X >> 3, (int)(hen.Y + hen.Dy * 5) >> 3) != Storey.Wall)
            {
                hen.Y += hen.Dy;
            }
        }
        if (Crew.Is(static (f, h) => FightTools.IsCut(f, h.X, h.Y - 6, 30, 16), floor, hen))
        {
            hen.Angry = true;
            _by?.Fill(-12);
            _by?.Scare();
            Feathers(hen);
            Game.Sound.PlayEffect(SoundEffect.EnemyHit);
            Game.Sound.PlayEffect(SoundEffect.Cucco);
            return true;
        }
        if (hen.Busy == 0)
        {
            Crew.Each(Peck, floor, hen);
        }
        if (age % 150 == 90)
        {
            Game.Sound.PlayEffect(SoundEffect.Cucco);
        }
        (hen.Dx, hen.Dy) = (hen.X - ox, hen.Y - oy);
        return true;
    }

    private void Peck(Floor floor, Thing hen)
    {
        if (hen.Busy == 0 && Game.Link.Blinking == 0 && Game.Link.Z <= 4 && Near(floor, Game.Link.X + 8, Game.Link.Y + 18, hen, 11))
        {
            hen.Busy = 80;
            _mild = true;
            Game.Link.Damage(2);
            _mild = false;
            Feathers(hen);
            Glad();
        }
    }

    private void Feathers(Thing hen)
    {
        for (int k = 0; k < 7; k++)
        {
            float way = k * MathF.Tau / 7;
            _motes.Add(hen.X, hen.Y - 6, 6, MathF.Cos(way) * .9f, MathF.Sin(way) * .5f, .5f, 40, 3, 0xffffffff, 0xffc8d0d8);
        }
    }

    // ---- the rope: whoever falls next hangs on it, and it pulls him up

    private readonly ActorPicture[] _looks = new ActorPicture[Crew.Most];

    private bool Rope(Floor floor, Thing rope)
    {
        if (rope.Who < 0)
        {
            return true;
        }
        if (rope.Who >= Crew.Count || !Crew.All[rope.Who].FellBelow)
        {
            // up again: he stands at the coil
            if (rope.Busy < 0 && rope.Who < Crew.Count && Crew.Stands(Crew.All[rope.Who]))
            {
                var (x, y) = floor.NearestStand((int)rope.X - 8, (int)rope.Y - 16);
                Crew.All[rope.Who].Do(link => (link.X, link.Y) = (floor.ToWorldX(x), floor.ToWorldY(y)));
                Game.Sound.PlayEffect(SoundEffect.Land);
            }
            return false;
        }
        rope.Busy--;
        if (rope.Busy % 24 == 0)
        {
            Game.Sound.PlayEffect(SoundEffect.DashStep);
        }
        return true;
    }

    /// He falls, and a rope lies on this floor: it holds him, no heart is lost. (Companions asks, before Gerald takes his rod.)
    public bool Catches(Floor floor, FallingBelowArgs fall)
    {
        if (_on != floor || _things.Find(t => t.What == HandAct.Rope && t.Who < 0 && t.Age >= t.Lands) is not { } rope)
        {
            return false;
        }
        fall.StaysHere = true;
        fall.Frames = RopeFor;
        (rope.Who, rope.Busy) = (fall.Player.Number - 1, 0);
        (rope.Dx, rope.Dy) = (fall.Player.X + 8 - floor.ToWorldX(0), fall.Player.Y + 14 - floor.ToWorldY(0));
        Game.Sound.PlayEffect(SoundEffect.Throw);
        Glad();
        Tower.Say($"floor {floor.Number}: {fall.Player} hangs on the rope");
        return true;
    }

    // ---- what is seen of them

    private static readonly ModImage[] s_shadows = [.. Enumerable.Range(1, 6).Select(k => new ModImage(4 + k * 3, 3 + k * 3 / 2, HandArt.Oval(4 + k * 3, 3 + k * 3 / 2, 0x38000000u + (uint)k * 0x0a000000u)))];

    private static void Shadow(Floor floor, float x, float y, float size)
    {
        var shadow = s_shadows[Math.Clamp((int)(size * 6), 0, 5)];
        Game.Graphics.DrawWorldStanding(shadow, 0, floor.ToWorldX((int)x) - shadow.Width / 2, floor.ToWorldY((int)y) - shadow.Height / 2, floor.ToWorldY(0) + 2);
    }

    private void DrawThings(Floor floor)
    {
        if (Tower.Frame % 8 == 0 && _things.Exists(t => t.What == HandAct.Rope && t.Who < 0))
        {
            for (int k = 0; k < Crew.Count; k++)
            {
                _looks[k] = Crew.Stands(Crew.All[k]) && Crew.PictureOf(Crew.All[k]) is { } look ? look : _looks[k];
            }
        }
        foreach (var thing in _things)
        {
            float coming = thing.Lands - thing.Age;
            int x = floor.ToWorldX((int)thing.X), y = floor.ToWorldY((int)thing.Y);
            if (coming > 0)
            {
                // the shadow first, larger and larger, and blinking at the end; then the thing itself
                Shadow(floor, thing.X, thing.Y, .2f + .8f * thing.Age / thing.Lands);
                if (coming <= Down)
                {
                    int high = (int)(coming * coming * .7f);
                    if (thing.What == HandAct.Hen)
                    {
                        DrawHen(floor, thing, (int)(coming * 5), true);
                    }
                    else if (thing.What != HandAct.Foe)
                    {
                        Game.Graphics.DrawWorldStanding(HandArt.Icons[(int)thing.What], 0, x - 8, y - 14 - high, y + 2);
                    }
                }
                continue;
            }
            switch (thing.What)
            {
                case HandAct.Hen:
                    DrawHen(floor, thing, thing.Who > 0 ? thing.Who * thing.Who / 12 : 0, thing.Who > 0);
                    break;
                case HandAct.Sign:
                    Shadow(floor, thing.X, thing.Y, .5f);
                    var post = HandArt.Icons[(int)HandAct.Sign];
                    Game.Graphics.DrawWorldStanding(post, 0, x - 8, y - 15, y);
                    if (Crew.Standing.Any(p => p.DistanceTo(x - 8, y - 16) < 84))
                    {
                        var words = GeraldArt.Board(s_signs[thing.Line]);
                        Game.Graphics.DrawWorldInFront(words, 0, Machine.KeepIn(x - words.Width / 2, words.Width), y - 14 - words.Height, 2);
                    }
                    break;
                case HandAct.Light:
                    Shadow(floor, thing.X, thing.Y, .5f);
                    if (thing.Age < LightFor - 90 || thing.Age % 8 < 5)
                    {
                        Game.Graphics.DrawWorldStanding(HandArt.Glow[Tower.Frame / 7 % 3], 0, x - HandArt.Glow[0].Width / 2, y - 7 - HandArt.Glow[0].Height / 2, floor.ToWorldY(0) + 3);
                    }
                    Game.Graphics.DrawWorldStanding(HandArt.Icons[(int)HandAct.Light], 0, x - 8, y - 15, y);
                    break;
                case HandAct.Rope:
                    DrawRope(floor, thing, x, y);
                    break;
            }
        }
    }

    private void DrawRope(Floor floor, Thing rope, int x, int y)
    {
        Game.Graphics.DrawWorldStanding(HandArt.Icons[(int)HandAct.Rope], 0, x - 8, y - 9, floor.ToWorldY(0) + 4);
        if (rope.Who < 0)
        {
            return;
        }
        // the rope runs over the edge, and he comes up along it
        int hx = floor.ToWorldX((int)rope.Dx), hy = floor.ToWorldY((int)rope.Dy);
        float up = Math.Clamp(-rope.Busy / (float)RopeFor, 0, 1);
        int steps = Math.Max(4, (int)(MathF.Sqrt((hx - x) * (hx - x) + (hy - y) * (hy - y)) / 4));
        for (int k = 0; k <= steps; k++)
        {
            float t = k / (float)steps;
            Game.Graphics.DrawWorldInFront(HandArt.Strand[k % 2], 0, (int)(x + (hx - x) * t), (int)(y - 4 + (hy - y + 4) * t + 5 * MathF.Sin(MathF.PI * t)), 2);
        }
        for (int k = 0; k < (int)((1 - up) * 7); k++)
        {
            Game.Graphics.DrawWorldInFront(HandArt.Strand[k % 2], 0, hx, hy + k * 4, 2);
        }
        if (_looks[rope.Who] is { } look && up > .35f)
        {
            int ly = hy - 12 + (int)((1 - up) * 26);
            Game.Graphics.DrawWorldInFront(look.Image, 0, hx - 8 + look.OffsetX + (-rope.Busy / 12 % 2), ly + look.OffsetY, 2);
        }
    }

    // the game's own hen, in our hands
    private static ModImage[] s_hen;

    private static void DrawHen(Floor floor, Thing hen, int high, bool flaps)
    {
        s_hen ??= [.. Enumerable.Range(0, 2).Select(k => Game.Sprites[SpriteId.Cucco].Pictures.Frame(k).Image)];
        bool over = Foes.IsOpen(floor, (int)hen.X, (int)hen.Y), runs = hen.Dx * hen.Dx + hen.Dy * hen.Dy > .1f;
        high += over ? 9 + (int)(2 * MathF.Sin(hen.Age * .3f)) : 0;
        if (!over)
        {
            Shadow(floor, hen.X, hen.Y, high > 30 ? .2f : .5f);
        }
        var look = s_hen[flaps || over ? hen.Age / 3 % 2 : runs ? hen.Age / 5 % 2 : 0];
        int y = floor.ToWorldY((int)hen.Y);
        if (high > 24)
        {
            Game.Graphics.DrawWorldInFront(look, 0, floor.ToWorldX((int)hen.X) - look.Width / 2, y - look.Height - high, 3, hen.Dx > 0);
        }
        else
        {
            Game.Graphics.DrawWorldStanding(look, 0, floor.ToWorldX((int)hen.X) - look.Width / 2, y - look.Height - high, y, 2, hen.Dx > 0);
        }
    }
}
