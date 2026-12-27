using Triforge.Api;

namespace HyruleBelow;

/// Agahnim's light, his lightning and his sparks: drawn here, not by the game, whose own ones only fit his own room.
internal sealed partial class AgahnimFight
{
    private const int Wide = 24;                                              // half of the lightning's width
    private const int Edge = 462;                                             // so far down it goes: the platform's rim
    private const int Strikes = 36;                                           // so many frames it burns

    private sealed class Spark_ { public float X, Y, Dx, Dy; public int Age, Lives; }

    private static readonly ModImage[] s_sparks = MakeSparks();
    private static readonly Dictionary<(int, uint), ModImage> s_lights = new();
    private static ModImage[] s_lane;

    private readonly List<Spark_> _motes = new();
    private readonly ModImage[] _bolts = new ModImage[3];
    private int _bolt;                                                        // frames since it struck; 0: it has not
    private bool _burned;

    // ---- sparks

    private void Mote(float x, float y, float dx, float dy, int lives) => _motes.Add(new Spark_ { X = x, Y = y, Dx = dx, Dy = dy, Lives = lives });

    private void Burst(float x, float y, int count)
    {
        for (int k = 0; k < count; k++)
        {
            float way = (k + _dice.NextSingle()) * MathF.Tau / count, fast = .7f + 1.1f * _dice.NextSingle();
            Mote(x + 4 * MathF.Cos(way), y + 4 * MathF.Sin(way), fast * MathF.Cos(way), fast * MathF.Sin(way), 18 + _dice.Next(12));
        }
    }

    private void Sparks(Floor floor)
    {
        foreach (var mote in _motes)
        {
            (mote.X, mote.Y, mote.Dx, mote.Dy) = (mote.X + mote.Dx, mote.Y + mote.Dy, mote.Dx * .94f, mote.Dy * .94f);
            mote.Age++;
            var look = s_sparks[Math.Min(s_sparks.Length - 1, mote.Age * s_sparks.Length / mote.Lives)];
            Game.Graphics.DrawWorldInFront(look, 0, floor.ToWorldX((int)mote.X - look.Width / 2), floor.ToWorldY((int)mote.Y - look.Height / 2), 3);
        }
        _motes.RemoveAll(mote => mote.Age >= mote.Lives);
    }

    // a star that gets smaller
    private static ModImage[] MakeSparks()
    {
        const uint core = 0xffffffff, near = 0xffff9ce0, far = 0xffd050a8;
        return
        [
            new ModImage(5, 5, [0, 0, far, 0, 0, 0, 0, near, 0, 0, far, near, core, near, far, 0, 0, near, 0, 0, 0, 0, far, 0, 0]),
            new ModImage(3, 3, [0, near, 0, near, core, near, 0, near, 0]),
            new ModImage(3, 3, [0, far, 0, far, near, far, 0, far, 0]),
            new ModImage(1, 1, [far]),
        ];
    }

    // ---- the light in his hands: two small ones that grow and become one. What it will be is seen in it: blue and orange
    // can be sent back, four blue ones round each other seek and split, red ones are the lightning

    private void Charge(Floor floor)
    {
        const uint blue = 0xffff8048, orange = 0xff3070ff, red = 0xff4038f0;   // 0xAABBGGRR
        int[] frontX = [0, 11, 9, 0, -11, -9], frontY = [-10, -2, -2, 2, -2, -2];
        foreach (var body in _all)
        {
            body.Sprite.HeadDirection = 0;   // (his own code draws no light)
        }
        if (_step != Step.Casts || _bolt > 0)
        {
            return;
        }
        foreach (var body in _all.Where(b => !b.IsOut && b.Sprite.Exists))
        {
            float grown = (_from - body.Sprite.Timer) / (_from - 113f);
            if (grown <= 0 || body.Sprite.Timer < 112)
            {
                continue;
            }
            int way = Math.Min((int)Game.Memory.Get_sprite_D(body.Sprite.Slot), 5), size = 2 + (int)(5.5f * grown);
            var (x, y) = s_places[body.Place];
            float apart = 13 * (1 - Scene.Smooth(grown * 1.15f)), cx = x + frontX[way], cy = y + 6 + frontY[way];
            bool across = way is 0 or 3;
            if (_cast == Cast.Seeker && grown > .5f)
            {
                for (int k = 0; k < 4; k++)
                {
                    float turn = _age * .16f + k * MathF.Tau / 4;
                    Light(cx + 7 * MathF.Cos(turn), cy + 7 * MathF.Sin(turn), 3, blue, way == 0);
                }
                continue;
            }
            uint color = _cast switch { Cast.Seeker => blue, Cast.Lightning => _age / 3 % 2 == 0 ? red : 0xffa0a0ff, _ => _age / 4 % 2 == 0 ? blue : orange };
            Light(cx - (across ? apart : 0), cy - (across ? 0 : apart), size, color, way == 0);
            Light(cx + (across ? apart : 0), cy + (across ? 0 : apart), size, color, way == 0);
        }

        void Light(float x, float y, int size, uint color, bool behind)
        {
            var look = Round(size, color);
            int wx = floor.ToWorldX((int)x - look.Width / 2), wy = floor.ToWorldY((int)y - look.Height / 2);
            if (behind)
            {
                Game.Graphics.DrawWorld(look, 0, wx, wy - 4, 2);
            }
            else
            {
                Game.Graphics.DrawWorldInFront(look, 0, wx, wy, 3);
            }
        }
    }

    // white inside, its colour round it, thin at its rim
    private static ModImage Round(int size, uint color)
    {
        if (s_lights.TryGetValue((size, color), out var known))
        {
            return known;
        }
        int wide = size * 2 + 5;
        var px = new uint[wide * wide];
        for (int i = 0; i < px.Length; i++)
        {
            float dx = i % wide - wide / 2, dy = i / wide - wide / 2, far = MathF.Sqrt(dx * dx + dy * dy) - size;
            px[i] = far < -size * .38f ? 0xffffffff : far < 0 ? Numbers.Mix(color, 0xffffffff, .35f) : far < 1 ? color : far < 2 ? color & 0xffffff | 0x60000000 : 0;
        }
        return s_lights[(size, color)] = new ModImage(wide, wide, px);
    }

    // ---- the lightning: a lane on the floor says where it will be, long before

    private void Lightning(Floor floor)
    {
        if (_step != Step.Casts || _cast != Cast.Lightning)
        {
            return;
        }
        int timer = He.Sprite.Timer;
        foreach (var (body, k) in _all.Select((b, k) => (b, k)).Where(b => !b.b.IsOut))
        {
            var (x, y) = s_places[body.Place];
            int top = y + 22;
            if (_bolt == 0)
            {
                s_lane ??= Enumerable.Range(0, 4).Select(Lane).ToArray();
                if (timer < 228)
                {
                    Game.Graphics.DrawWorld(s_lane[_age / (timer > 150 ? 5 : 2) % 4], 0, floor.ToWorldX(x - Wide), floor.ToWorldY(top), 1);
                }
                continue;
            }
            if (_bolt < Strikes)
            {
                if (_bolt % 3 == 1 || _bolts[k] == null)
                {
                    _bolts[k] = Bolt(Edge - top);
                }
                Game.Graphics.DrawWorldInFront(_bolts[k], 0, floor.ToWorldX(x - _bolts[k].Width / 2), floor.ToWorldY(top), 3);
                var (lx, ly) = floor.LinkAt;
                if (_bolt is > 2 and < Strikes - 8 && !_burned && Game.Link.Blinking == 0 && Math.Abs(lx + 8 - x) < Wide + 3 && ly + 20 > top)
                {
                    _burned = true;
                    Game.Link.Damage(8);   // (how much it is, Foes says)
                }
            }
        }
        _bolt += _bolt > 0 ? 1 : 0;
    }

    private void Strike(Floor floor)
    {
        (_bolt, _burned) = (1, false);
        Game.Sound.PlayEffect(SoundEffect.Zap);
        Game.Sound.PlayEffect(SoundEffect.Thunder);
        Tower.Now.Part<Outside>().Strike(Tower.Now.View.CamX, Tower.Now.View.CamY + 260);
    }

    // a loose net of red points between two broken lines; it runs down, faster and faster
    private static ModImage Lane(int step)
    {
        const int w = Wide * 2, h = Edge - 246;
        var px = new uint[w * h];
        for (int i = 0; i < px.Length; i++)
        {
            int side = Math.Min(i % w, w - 1 - i % w), row = i / w;
            int arrow = (row - side / 2 - step * 4 + 64) % 16;   // (rows of arrow heads, pointing down)
            px[i] = side < 2 ? (row - step * 4 + 64) % 16 < 9 ? 0xff7060e8 : 0 : arrow < 3 && (i % w + row) % 2 == 0 ? 0xff5848c8 : 0;
        }
        return new ModImage(w, h, px);
    }

    // three jagged lines from his hands down to the rim
    private ModImage Bolt(int high)
    {
        const int w = Wide * 2 + 12;
        var px = new uint[w * high];
        for (int line = 0; line < 3; line++)
        {
            float x = w / 2f, aim = x;
            for (int y = 0; y < high; y++)
            {
                if (y % 9 == 0)
                {
                    float room = Math.Min(Wide, 5 + y * .6f);
                    aim = w / 2f + room * (2 * _dice.NextSingle() - 1);
                }
                x += Math.Clamp(aim - x, -3.2f, 3.2f);
                int thick = line == 0 ? 2 : 1;
                for (int i = -thick - 2; i <= thick + 2; i++)
                {
                    int at = y * w + (int)x + i, far = Math.Abs(i) - thick;
                    if ((int)x + i is >= 0 and < w && px[at] != 0xffffffff)
                    {
                        px[at] = far <= 0 && (thick == 2 || i == 0) ? 0xffffffff : far <= 1 || px[at] != 0 ? 0xffffa8a0 : (y + i & 1) == 0 ? 0xfff05870 : 0;
                    }
                }
            }
        }
        return new ModImage(w, high, px);
    }
}
