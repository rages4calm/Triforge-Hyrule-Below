using Triforge.Api;

namespace HyruleBelow;

/// Agahnim: only his own light sent back hurts him. He stands at the platform's edge, throws, shrinks to a spark and glides
/// to another place. The game's own code draws him, turns him to Link and lets him throw; where he goes, what he throws and
/// when is ours: his own places belong to another room, and his texts, his fades and both his ends stay out.
/// The third light seeks Link and splits, the sixth time it is lightning straight down from where he stands. From half of his
/// life on two copies stand with him: they throw too, and have no shadow. A light sent back into a copy blows it out until
/// the next time. (How his light, his lightning and his sparks look: BossFight.AgahnimArt.cs.)
internal sealed partial class AgahnimFight : BossFight
{
    // the steps of his own code (sprite_ai_state); Ours is none of them: then only we move him
    private const int Appears = 2, Casts = 3, Shrinks = 4, Arrived = 5, Ours = 11;
    private const int Spark = 16, Front = 0, Back = 2;                        // his pictures
    private const int Middle = 256;

    // where he may stand: his middle and his sprite's own y; the first one is where the lightning comes from, the second where he waits
    private static readonly (int X, int Y)[] s_places =
    [
        (Middle, 224), (Middle, 420), (190, 420), (322, 420), (124, 260), (124, 330), (124, 396), (388, 260), (388, 330), (388, 396),
        (158, 224), (354, 224),
    ];
    private const int Free = 10;                                              // the last two are only for the lightning of his copies
    private const int Hall = 196;                                             // Link over this line is in the hall: nobody throws

    // what comes out of his hands, in turn
    private enum Cast { Light, Seeker, Lightning }
    private static readonly Cast[] s_turn = [Cast.Light, Cast.Light, Cast.Seeker, Cast.Light, Cast.Light, Cast.Lightning];

    private sealed class Body
    {
        public Sprite Sprite;
        public bool IsCopy, IsOut;                                            // out: not there this time
        public (float X, float Y) From, To;
        public int Place, Head;                                               // Head: how far his light has grown, as his own code counts
    }

    private enum Step { Waits, Turns, Glides, Appears, Casts, Shrinks }

    private readonly List<Body> _all = new();
    private readonly HashSet<Sprite> _known = new(), _sent = new();            // lights that were looked at; those sent back
    private readonly Dice _dice = new();
    private Step _step;
    private Cast _cast;
    private int _age, _turn, _length, _held, _ending, _hurt, _back;           // _back: frames that a light sent back still counts, it is gone when it hurts him
    private int _from;                                                        // his own code's clock when he begins to cast; he throws at 112
    private IDisposable _pushes;
    private Action<int, int> _gone;

    public override int[] Floors => [50];
    public override string Name => "Agahnim";
    public override SpriteId Id => SpriteId.Agahnim;
    public override int Room => 32;
    public override int BlowsOn(int floor) => 7;
    public override string Greeting(Floor floor) => floor.Record.Wounds == 0 ? "Floor 50. A gentleman is enjoying the view." : null;

    // he himself has to be the first of the engine's sixteen: his lights look for him there
    public override (int X, int Y, int Subtype)[] Places => [(15, 26, 0), (15, 26, 0), (15, 26, 0)];

    public override void Ready(Floor floor, Boss boss)
    {
        End();
        _pushes = Game.Events.Player.PushedBack.Subscribe(Pushed);
        foreach (var sprite in Game.Actors.Sprites.Where(s => s.Exists && s.GameType == Id).OrderBy(s => s.Slot))
        {
            var body = new Body { Sprite = sprite, IsCopy = _all.Count > 0, Place = 1 };
            body.IsOut = body.IsCopy;
            _all.Add(body);
            Put(floor, body, s_places[1]);
            sprite.AiState = Ours;
            sprite.Frame = Back;
            sprite.Look = body.IsCopy ? s_nothing : s_himself;
        }
        Tower.Say($"Agahnim: {_all.Count} bodies in {string.Join(" ", _all.Select(b => b.Sprite.Slot))}");
    }

    public override void End()
    {
        _all.Clear();
        _known.Clear();
        _sent.Clear();
        _motes.Clear();
        _pushes?.Dispose();
        (_pushes, _gone) = (null, null);
        (_step, _age, _turn, _held, _ending, _hurt, _back) = (Step.Waits, 0, 0, 0, 0, 0, 0);
    }

    // ---- how he looks

    private sealed class Nothing : ILook { public void Draw(Actor actor, int priority) { } }
    private static readonly ILook s_nothing = new Nothing();

    // the game's own picture of him, every piece at its place: he was made for a room of one screen
    private sealed class Whole(Func<uint, uint> color, bool shadow) : ILook
    {
        private readonly Recolor _look = new(color);

        public void Draw(Actor actor, int priority)
        {
            int sx = actor.X - Game.Camera.X, sy = actor.Y - Game.Camera.Y;
            _look.Piece = piece => !shadow && piece.Tile == ShadowTile ? null
                : piece with { X = piece.X + 256 * (int)MathF.Round((sx - piece.X) / 256f), Y = piece.Y + 256 * (int)MathF.Round((sy - piece.Y) / 256f) };
            _look.Draw(actor, priority);
        }
    }

    private const int ShadowTile = 0x6c;
    private static readonly ILook s_himself = new Whole(c => c, true);

    // a copy: thinner, a little violet, and without a shadow
    private static readonly ILook s_copy = new Whole(c =>
    {
        int r = Recolor.Red(c), g = Recolor.Green(c), b = Recolor.Blue(c), light = (r * 3 + g * 6 + b) / 10;
        return Recolor.Rgb((r + light) / 2 + 12, (g + light) / 2 - 8, (b + light) / 2 + 40) & 0xffffff | 0xd0000000;
    }, false);

    private static void Put(Floor floor, Body body, (float X, float Y) at)
    {
        body.Sprite.X = floor.ToWorldX((int)at.X - 8);
        body.Sprite.Y = floor.ToWorldY((int)at.Y);
    }

    // ---- the fight

    private Body He => _all.Count > 0 ? _all[0] : null;
    private int Left(Floor floor) => BlowsOn(floor.Number) - floor.Record.Wounds;

    /// What comes next (0 to 5, see s_turn): for the tests.
    public int Turn { get => _turn; set => _turn = value; }

    private bool HasCopies(Floor floor) => Left(floor) <= 4 && _all.Count > 1;
    private bool IsAngry(Floor floor) => Left(floor) <= 2;

    public override void Frame(Floor floor, bool dying)
    {
        if (He is not { Sprite.Exists: true } he)
        {
            return;
        }
        _age++;
        Sparks(floor);
        // (his own health is only a sign for his own code: the bar shows the blows)
        Tower.Now.Part<Hud>().ShowFoe(Name, dying ? 0 : Left(floor), BlowsOn(floor.Number));
        if (dying)
        {
            Falls(floor, he);
            return;
        }
        var (lx, ly) = floor.LinkAt;
        switch (_step)
        {
            case Step.Waits:
                // he looks at the view until somebody disturbs him
                he.Sprite.Frame = Back;
                if (ly > 262 || _age > 420 && ly > 200 || floor.Record.Wounds > 0 && ly > 200)
                {
                    Next(Step.Turns);
                    he.Sprite.Frame = Front;
                    Game.Sound.PlayEffect(SoundEffect.AgahnimSpell);
                }
                break;
            case Step.Turns:
                he.Sprite.Frame = _age < 34 ? Back : _age < 44 ? 4 : Front;
                if (_age > 70)
                {
                    Next(Step.Shrinks);
                    he.Sprite.AiState = Shrinks;
                    he.Sprite.Timer = 39;
                }
                break;
            case Step.Shrinks:
                if (he.Sprite.AiState == Arrived || _age > 44)   // (out of the picture his own code stands still)
                {
                    Glide(floor);
                }
                break;
            case Step.Glides:
                Glides(floor);
                break;
            case Step.Appears:
                if (he.Sprite.AiState == Casts || _age > 44)
                {
                    Next(Step.Casts);
                    _held = 0;
                    _from = IsAngry(floor) ? _cast == Cast.Lightning ? 200 : 176 : HasCopies(floor) ? 200 : 212;
                    foreach (var body in _all.Where(b => !b.IsOut))
                    {
                        body.Sprite.AiState = Casts;
                        // (his own first and last frames there would darken the colours of the whole room)
                        body.Sprite.Timer = _from;
                        body.Sprite.Subtype = _cast == Cast.Lightning ? 4 : 0;   // (4: he looks straight down)
                    }
                }
                break;
            case Step.Casts:
                Throws(floor, he);
                break;
        }
        foreach (var body in _all)
        {
            body.Sprite.RecoilTimer = 0;   // (no blow pushes him over the edge)
            if (_step != Step.Glides)
            {
                int shake = _hurt > 0 && !body.IsCopy ? _hurt / 2 % 2 * 2 - 1 : 0;
                Put(floor, body, (s_places[body.Place].X + shake, s_places[body.Place].Y));
            }
        }
        _hurt = Math.Max(0, _hurt - 1);
        Charge(floor);
        Lightning(floor);
        Lights(floor);
    }

    private void Next(Step step) => (_step, _age) = (step, 0);

    // off to another place: he himself as a spark, and his copies out of him
    private void Glide(Floor floor)
    {
        Next(Step.Glides);
        _cast = s_turn[_turn++ % s_turn.Length];
        var taken = new List<int>();
        foreach (var body in _all)
        {
            body.From = s_places[body.IsCopy && body.IsOut ? He.Place : body.Place];
            body.IsOut = body.IsCopy && !HasCopies(floor);
            body.Place = body.IsOut ? taken[0] : _cast == Cast.Lightning ? !body.IsCopy ? 0 : Free + taken.Count - 1 : Choose(floor, body.Place, taken);
            taken.Add(body.Place);
            body.To = s_places[body.Place];
            body.Sprite.AiState = Ours;
            body.Sprite.Frame = Spark;
            body.Sprite.Look = body.IsOut ? s_nothing : body.IsCopy ? s_copy : s_himself;
        }
        // (nobody knows which spark is he)
        float far = _all.Where(b => !b.IsOut).Max(b => MathF.Sqrt((b.To.X - b.From.X) * (b.To.X - b.From.X) + (b.To.Y - b.From.Y) * (b.To.Y - b.From.Y)));
        _length = (int)Math.Clamp(far / (IsAngry(floor) ? 6.5f : 4.5f), 24, 58);
        Game.Sound.PlayEffect(SoundEffect.Teleport);
    }

    // not where he was, not beside Link, near enough for a light to come back, and the floor is there
    private int Choose(Floor floor, int now, List<int> taken)
    {
        var (lx, ly) = floor.LinkAt;
        int best = now;
        float most = float.MinValue;
        for (int k = 1; k < Free; k++)
        {
            var (x, y) = s_places[k];
            if (k == now || taken.Contains(k) || !floor.Stand(x - 8, y) || floor.Platform is { } platform && platform.Missing.Exists(m => x + 14 > m.X && x - 14 < m.X + 32 && y + 24 > m.Y && y < m.Y + 32))
            {
                continue;
            }
            float far = MathF.Sqrt((x - lx - 8) * (x - lx - 8) + (y - ly) * (y - ly));
            // (straight from one side is what a sword can meet)
            float slant = Math.Min(Math.Abs(x - lx - 8), Math.Abs(y + 4 - ly - 12));
            float worth = -slant - Math.Abs(far - 118) - (far < 70 ? 200 : 0) + 60 * _dice.NextSingle();
            foreach (int other in taken)
            {
                var (ox, oy) = s_places[other];
                worth -= Math.Abs(x - ox) + Math.Abs(y - oy) < 90 ? 40 : 0;
            }
            if (worth > most)
            {
                (most, best) = (worth, k);
            }
        }
        return best;
    }

    private void Glides(Floor floor)
    {
        float t = Scene.Smooth(_age / (float)_length);
        foreach (var body in _all.Where(b => !b.IsOut))
        {
            float x = body.From.X + (body.To.X - body.From.X) * t, y = body.From.Y + (body.To.Y - body.From.Y) * t;
            Put(floor, body, (x, y));
            if (_age % 2 == 0 && _age < _length)
            {
                Mote(x + _dice.Next(-4, 5), y + 8 + _dice.Next(-4, 5), 0, 0, 22);
            }
        }
        // (he does not throw into the hall: he waits as a spark until Link comes out)
        if (_age < _length || floor.LinkAt.Y < Hall)
        {
            return;
        }
        Next(Step.Appears);
        foreach (var body in _all.Where(b => !b.IsOut))
        {
            body.Sprite.AiState = Appears;
            body.Sprite.Timer = 39;
            body.Sprite.HeadDirection = 0;
            Burst(body.To.X, body.To.Y + 8, 8);
        }
    }

    private void Throws(Floor floor, Body he)
    {
        int timer = he.Sprite.Timer;
        if (he.Sprite.IsOffScreen && _age > 20)
        {
            timer = 0;   // (Link has walked away from him: he comes after him)
        }
        // he waits to see what becomes of his light: so it always finds him when it comes back
        if (timer < 90 && _held < 110 && AnyLight())
        {
            _held++;
            timer = 90;
        }
        // his own code would throw now: the lightning is ours
        if (_cast == Cast.Lightning && timer is < 116 and > 90 && _bolt == 0)
        {
            Strike(floor);
            timer = 111;
        }
        if (IsAngry(floor) && timer is < 80 and > 30 && !AnyLight())
        {
            timer = 30;
        }
        foreach (var body in _all.Where(b => !b.IsOut))
        {
            body.Sprite.Timer = timer;
            if (timer <= 17)
            {
                body.Sprite.AiState = Shrinks;
                body.Sprite.Timer = 39;
            }
        }
        if (timer <= 17)
        {
            Next(Step.Shrinks);
            _bolt = 0;
        }
    }

    // ---- his lights

    private static IEnumerable<Sprite> Flying() => Game.Actors.Sprites.Where(s => s.Exists && s.GameType == SpriteId.AgahnimBalls && s.AiState == 0);

    private static bool AnyLight() => Flying().Any(s => s.VarB == 0);

    private void Lights(Floor floor)
    {
        _back = Flying().Any(s => s.VarA != 0 && Math.Abs(s.X - He.Sprite.X) < 40 && Math.Abs(s.Y - He.Sprite.Y) < 44) ? 14 : Math.Max(0, _back - 1);   // (the game takes the blow some frames after the light is gone)
        foreach (var light in Flying().ToArray())
        {
            int x = light.X - floor.ToWorldX(0), y = light.Y - floor.ToWorldY(0);
            if (_known.Add(light))
            {
                if (_cast == Cast.Seeker)
                {
                    light.VarB = 1;   // (his own code: it steers for half a second, and splits when it meets something)
                    light.Timer = 32;
                }
                else if (IsAngry(floor))
                {
                    light.VelocityX = light.VelocityX * 5 / 4;
                    light.VelocityY = light.VelocityY * 5 / 4;
                }
            }
            // sent back: it finds him who stands about where it was sent (the game sends it straight away from Link, which only
            // hits when he stands in one line with both)
            if (light.VarA != 0 && _sent.Add(light))
            {
                float way = MathF.Atan2(light.VelocityY, light.VelocityX), least = 1.15f;
                foreach (var body in _all.Where(b => !b.IsOut && _step == Step.Casts))
                {
                    float to = MathF.Atan2(s_places[body.Place].Y + 4 - y, s_places[body.Place].X - 8 - x), off = Math.Abs(MathF.IEEERemainder(to - way, MathF.Tau));
                    if (off < least)
                    {
                        least = off;
                        (light.VelocityX, light.VelocityY) = ((int)(52 * MathF.Cos(to)), (int)(52 * MathF.Sin(to)));
                    }
                }
            }
            // far out over the land it goes out
            if (x < -10 || x > 506 || y > 520)
            {
                light.Remove();
                continue;
            }
            // one that came back meets a copy: both are gone
            if (light.VarA != 0 && _step == Step.Casts && _all.Find(b => b.IsCopy && !b.IsOut && Math.Abs(b.Sprite.X - light.X) < 14 && Math.Abs(b.Sprite.Y + 6 - light.Y) < 18) is { } copy)
            {
                copy.IsOut = true;
                copy.Sprite.AiState = Ours;
                copy.Sprite.Look = s_nothing;
                light.Remove();
                Burst(s_places[copy.Place].X, s_places[copy.Place].Y + 8, 18);
                Game.Sound.PlayEffect(SoundEffect.Pop);
            }
        }
        _known.RemoveWhere(s => !s.Exists);
        _sent.RemoveWhere(s => !s.Exists);
    }

    // only a light of his own that was sent back
    public override int Count(Floor floor, Sprite foe, DamageArgs blow)
    {
        bool counts = foe == He?.Sprite && _hurt == 0 && (blow.IsUnknownSource || _back > 0);
        _back = counts ? 0 : _back;
        return counts ? 1 : 0;
    }

    public override void Wounded(Floor floor, Sprite foe, DamageArgs blow, int left)
    {
        base.Wounded(floor, foe, blow, left);
        _hurt = 26;
        Burst(foe.X - floor.ToWorldX(0) + 8, foe.Y - floor.ToWorldY(0) + 8, 16);
    }

    // no blow of his throws Link further than two tiles
    private static void Pushed(PushBackArgs push)
    {
        if (push.Sprite is { GameType: SpriteId.Agahnim or SpriteId.AgahnimBalls or SpriteId.FireballZora })
        {
            push.VelocityX = Math.Clamp(push.VelocityX, -24, 24);
            push.VelocityY = Math.Clamp(push.VelocityY, -24, 24);
        }
    }

    // ---- his end

    public override void Die(Floor floor, Sprite foe, Action<int, int> gone)
    {
        _gone = gone;
        _ending = 0;
        foreach (var body in _all.Where(b => b.IsCopy))
        {
            body.Sprite.Remove();
        }
        foreach (var shot in Game.Actors.Sprites.Where(s => s.Exists && s != foe && s.GameType is SpriteId.AgahnimBalls or SpriteId.FireballZora).ToArray())
        {
            shot.Remove();
        }
        foe.AiState = Ours;
        foe.HeadDirection = 0;
        foe.Harmless = true;
    }

    // he turns faster and faster, and his light leaves him
    private void Falls(Floor floor, Body he)
    {
        int[] turn = [0, 8, 10, 2, 6, 4];
        _ending++;
        if (_ending < 110)
        {
            int each = Math.Max(2, 12 - _ending / 10);
            he.Sprite.Frame = turn[_ending / each % turn.Length];
            he.Sprite.RecoilTimer = 0;
            float way = _dice.NextSingle() * MathF.Tau;
            Mote(s_places[he.Place].X + 6 * MathF.Cos(way), s_places[he.Place].Y + 8 + 8 * MathF.Sin(way), 1.6f * MathF.Cos(way), -.8f + 1.2f * MathF.Sin(way), 34);
            if (_ending % 12 == 1)
            {
                Game.Sound.PlayEffect(SoundEffect.Swish);
            }
        }
        else if (_ending == 110)
        {
            var (x, y) = (s_places[he.Place].X, s_places[he.Place].Y + 10);
            var gone = _gone;
            Game.Effects.DefeatBoss(he.Sprite, heartContainer: false, died: () => gone(x, y), explosions: 7);
        }
    }

    // ---- for the playing robot

    public override IEnumerable<(int X, int Y)> Bodies(Floor floor)
    {
        foreach (var body in _all.Where(b => !b.IsOut && b.Sprite.Exists))
        {
            yield return (body.Sprite.X - floor.ToWorldX(0), body.Sprite.Y - floor.ToWorldY(0) + 6);
            yield return ((int)body.To.X - 8, (int)body.To.Y + 6);
        }
    }

    // a light on its way to him, when it is near
    public override (int X, int Y)? Target(Floor floor)
    {
        var (lx, ly) = floor.LinkAt;
        foreach (var light in Flying().Where(s => s.VarA == 0 && s.VarB == 0))
        {
            // (where it will be when the sword is out)
            int x = light.X - floor.ToWorldX(0) + 8 + light.VelocityX * 7 / 16, y = light.Y - floor.ToWorldY(0) + 8 + light.VelocityY * 7 / 16;
            int dx = Math.Abs(x - lx - 8), dy = Math.Abs(y - ly - 16);
            if (Math.Max(dx, dy) < 31 && Math.Min(dx, dy) < 13)
            {
                return (x, y);
            }
        }
        // (else he stands on the open floor and waits, not in the gate to the hall)
        return ly < 250 && !Flying().Any() && _step != Step.Casts ? (Middle, 330) : null;
    }

    public override IEnumerable<(int X, int Y, int Near)> Dangers(Floor floor)
    {
        if (He is { Sprite.Exists: true } he)
        {
            yield return (he.Sprite.X - floor.ToWorldX(0) + 8, he.Sprite.Y - floor.ToWorldY(0) + 8, 50);
        }
        foreach (var light in Flying().Where(s => s.VarB != 0))
        {
            yield return (light.X - floor.ToWorldX(0) + 8, light.Y - floor.ToWorldY(0) + 8, 40);
        }
        if (_step == Step.Casts && _cast == Cast.Lightning)
        {
            foreach (var body in _all.Where(b => !b.IsOut))
            {
                yield return (s_places[body.Place].X, floor.LinkAt.Y + 16, Wide + 10);
            }
        }
    }
}
