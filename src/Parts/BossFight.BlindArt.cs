using Triforge.Api;

namespace HyruleBelow;

/// How Blind's fight looks: the night, the lamps' light on the floor, he himself in the light and in the dark.
internal sealed partial class BlindFight
{
    private const uint Violet = 0xffe85498, Dim = 0xff703050, Ink = 0xff20080c, Night = 0xff2a0c10, Warm = 0xff58b0ff, Red = 0xff4030f0;   // 0xAABBGGRR
    private const int Wide = 68, Tall = 52, FootX = 34, FootY = 47;      // his picture, and where his feet are in it
    private const int Cell = 2, Columns = 160, Rows = 132;              // the light's grid over the platform
    private const int GridX = 96, GridY = 206;

    // the game's own pieces of him, from his head's place: cloak, robe
    private static readonly (int X, int Y, int Word)[] s_cloak = [(-8, 7, 0x0d8e), (8, 7, 0x4d8e)];
    private static readonly (int Left, int Right)[] s_robe = [(0x0da0, 0x4da4), (0x0da2, 0x4da0), (0x0da4, 0x4da2)];
    private static readonly int[] s_hand = [0x0ba6, 0x0ba8, 0x0baa];
    private static readonly byte[] s_headTile = [0x86, 0x86, 0x84, 0x82, 0x80, 0x82, 0x84, 0x86, 0x86, 0x86, 0x88, 0x8a, 0x8c, 0x8a, 0x88, 0x86];
    // sinking into his robe, step by step: how far his head is down
    private static readonly int[] s_sunk = [2, 9, 16];

    private enum Pose { Stands, Hides, Sinks }

    private readonly Dictionary<int, (ModImage Lit, ModImage Dark, uint[] Shape)> _looks = new();
    private static readonly Dictionary<(int, int), ModImage> s_beads = new();
    private readonly uint[] _light = new uint[Columns * Rows];
    private ModImage _lamp, _cold, _glow;
    private float _night, _lit;                      // how far the night is there; how well he is seen
    private int _over;                               // frames since he is gone: the evening gives the light back
    private (float Night, float Dusk, float Dark) _own;

    private ModImage[] Fire() => _art == null ? [FightTools.Dot(8, Red)] : [Ball(0), Ball(1)];

    // a small ball of fire with a hot heart
    private static ModImage Ball(int beat)
    {
        const int size = 10;
        var px = new uint[size * size];
        for (int k = 0; k < px.Length; k++)
        {
            float dx = k % size - 4.5f, dy = k / size - 4.5f, far = MathF.Sqrt(dx * dx + dy * dy) + (beat == 0 ? 0 : .5f);
            px[k] = far < 1.8f ? 0xffd8ffff : far < 3 ? 0xff48c8ff : far < 4.1f ? 0xff2868f0 : far < 5 ? 0xff1828a0 : 0;
        }
        return new ModImage(size, size, px);
    }

    // the platform's own torch, as it burns and as it is cold
    private void MakeLamp(Floor floor)
    {
        var px = StoreyDraw.Torch(StoreyDraw.Read(floor.Storey, floor.Definition));
        _lamp = new ModImage(16, 16, (uint[])px.Clone());
        for (int k = 0; k < px.Length; k++)
        {
            if (px[k] >> 24 != 0)
            {
                int light = (int)((px[k] & 255) * 77 + (px[k] >> 8 & 255) * 150 + (px[k] >> 16 & 255) * 29 >> 8);
                bool flame = (px[k] & 255) > (px[k] >> 16 & 255) + 50;
                light = flame ? 26 + light / 8 : 18 + light * 5 / 12;
                px[k] = LandView.Rgb(light, light * 15 / 16, Math.Min(255, light * 5 / 4)) | 0xff000000;
            }
        }
        _cold = new ModImage(16, 16, px);
    }

    public override void Draw(Floor floor)
    {
        // the night comes with him, and goes when he is gone
        bool here = _body != null;
        if (_over > 0 && Tower.Now.Playing)
        {
            _over++;
        }
        if (!here && _over is 0 or > 200)
        {
            Tower.Now.View.Gloom = default;
            return;
        }
        var view = Tower.Now.View;
        if (_night == 0)
        {
            _own = (view.Night, view.Dusk, view.Dark);
        }
        _night = here ? Math.Min(1, _night + 1 / 130f) : Math.Max(0, 1 - _over / 200f);
        float soft = Scene.Smooth(_night);
        Tower.Now.Part<Outside>().Instead = (_own.Night + (1 - _own.Night) * soft, _own.Dusk * (1 - soft), _own.Dark);
        view.Gloom = ((int)(170 * soft), Night);
        Light(floor, soft);
        if (here)
        {
            foreach (var lamp in _lamps)
            {
                DrawLamp(floor, lamp);
            }
            DrawHim(floor);
            foreach (var head in _heads)
            {
                DrawHead(floor, head);
            }
            if (_does is Does.Aims or Does.Glares)
            {
                DrawGlance(floor);
            }
        }
        _shots.Draw(floor);
        _motes.Draw(floor);
    }

    // ---- darkness and light on the floor

    private readonly List<(float X, float Y, float R, float Much, float Warm)> _lights = new();

    private void Light(Floor floor, float soft)
    {
        _lights.Clear();
        var (lx, ly) = floor.LinkAt;
        _lights.Add((lx + 8, ly + 16, 40, .62f, 0));                     // (Link always sees where he stands)
        _lights.Add((256, 196, 84, .8f, .25f));                          // (the hall's door)
        int now = Tower.Now.Frame;
        foreach (var lamp in _lamps)
        {
            float live = 1 + .05f * MathF.Sin(now * .21f + lamp.X) + .03f * MathF.Sin(now * .47f + lamp.Y);
            if (lamp.Flare > 0)
            {
                float fades = _does == Does.Blinded ? Math.Clamp((_lasts + 20 - _age) / 30f, 0, 1) : _does == Does.Dies ? 1 : Math.Clamp((70 - lamp.Flare) / 40f, 0, 1);
                _lights.Add((lamp.X, lamp.Y, (Radius(lamp) + 14) * live, .35f + .65f * fades, .3f + .7f * fades));
            }
            else if (lamp.Off == 0)
            {
                // (it gets small while he draws its breath)
                float left = _does == Does.Leans && lamp == _aim ? 1 - .45f * _age / _lasts : 1;
                _lights.Add((lamp.X, lamp.Y, 56 * live * left, .88f, .5f));
            }
        }
        foreach (var (x, y, _) in _shots.Dangers)
        {
            _lights.Add((x, y + 6, 20, .5f, .5f));
        }
        if (_does == Does.Glares && _body != null)
        {
            var (ex, ey) = Eyes;
            for (int k = 0; k < 9; k++)
            {
                _lights.Add((ex + k * 34 * MathF.Cos(_way), ey + 10 + k * 34 * MathF.Sin(_way), 34, .55f, 0));
            }
        }
        for (int row = 0; row < Rows; row++)
        {
            float y = GridY + (row + .5f) * Cell;
            for (int column = 0; column < Columns; column++)
            {
                int i = row * Columns + column;
                float x = GridX + (column + .5f) * Cell;
                byte cell = floor.Storey.M[((int)y >> 3) * 64 + ((int)x >> 3)];
                if (cell != Storey.Floor)
                {
                    // (through a hole one sees the floor below: nobody has a lamp there)
                    _light[i] = cell == Storey.Pit ? (uint)(150 * soft) << 24 | Night & 0xffffff : 0;
                    continue;
                }
                float dark = 1, warm = 0;
                foreach (var (px, py, r, much, heat) in _lights)
                {
                    float dx = x - px, dy = (y - py) * 1.12f, far = dx * dx + dy * dy;
                    if (far >= r * r)
                    {
                        continue;
                    }
                    float part = 1 - far / (r * r);
                    part = MathF.Min(1, part * part * 2);
                    dark *= 1 - much * part;
                    warm = Math.Max(warm, heat * part);
                }
                int a = (int)(190 * dark * soft), b = (int)(84 * warm * soft);
                _light[i] = FightTools.Over((uint)a << 24 | Night & 0xffffff, (uint)b << 24 | Warm & 0xffffff);
            }
        }
        Tower.Now.View.Things.Add(new(_light, Columns, Rows, GridX, GridY, 0, Cell, 0, 0) { Soft = true });
        // the front of a lamp's light runs over the floor as a bright line
        foreach (var lamp in _lamps)
        {
            if (lamp.Flare is > 1 and < 22)
            {
                float r = Radius(lamp);
                int count = (int)(r * .9f);
                for (int k = 0; k < count; k++)
                {
                    float turn = (k + lamp.Flare * .37f) * MathF.Tau / count, x = lamp.X + r * MathF.Cos(turn), y = lamp.Y + r * .9f * MathF.Sin(turn);
                    if (FightTools.IsFloor(floor, x, y) && y > 210)
                    {
                        var dot = FightTools.Dot(k % 3 == 0 ? 3 : 2, k % 2 == 0 ? 0xffc0f8ff : 0xff60c0ff);
                        Game.Graphics.DrawWorldStanding(dot, 0, floor.ToWorldX((int)x), floor.ToWorldY((int)y), floor.ToWorldY(0));
                    }
                }
            }
        }
    }

    private void DrawLamp(Floor floor, Lamp lamp)
    {
        bool cold = lamp.Off > 0;
        BossArt.Shadow(floor, lamp.X, lamp.Y + 5, 16, 6, 70);
        Game.Graphics.DrawWorldStanding(cold ? _cold : _lamp, 0, floor.ToWorldX((int)lamp.X - 8), floor.ToWorldY((int)lamp.Y - 10), floor.ToWorldY((int)lamp.Y + 4));
        if (lamp.Flare > 0)
        {
            var flame = GoalsArt.Flames[Tower.Now.Frame / 4 % 2];
            Game.Graphics.DrawWorldStanding(flame.Image, 0, floor.ToWorldX((int)lamp.X - 5), floor.ToWorldY((int)lamp.Y - 18), floor.ToWorldY((int)lamp.Y + 5));
        }
    }

    // ---- he himself

    // 0 left, 4 to us, 8 right, 12 away from us
    private static int Way(float dx, float dy) => 8 - (int)MathF.Round(MathF.Atan2(dy, dx) / MathF.Tau * 16) & 15;

    private void DrawHim(Floor floor)
    {
        if (_art == null)
        {
            return;
        }
        var (lx, ly) = FightTools.Feet(floor);
        int now = Tower.Now.Frame, way = _does is Does.Aims or Does.Glares ? Way(MathF.Cos(_way), MathF.Sin(_way)) : Way(lx - _x, ly - _y);
        var pose = Pose.Stands;
        int step = now / 8 % 3;
        bool head = true;
        switch (_does)
        {
            case Does.Waits:
                way = 12;                                                // (he looks at the view)
                break;
            case Does.Leans:
                way = _aim is { } at && at.X < _x ? 1 : 7;
                break;
            case Does.Blinded or Does.Dies:
                (pose, way) = (Pose.Hides, 4);
                break;
            case Does.Sheds:
                // without a head his robe sinks down; then there is another one
                int sunk = _age < 22 ? -1 : _age < 30 ? 0 : _age < 38 ? 1 : _age < 74 ? 2 : _age < 82 ? 1 : _age < 90 ? 0 : -1;
                head = _age < 22 || _age > 86;
                (pose, step, way) = sunk < 0 ? (_age < 22 ? Pose.Hides : Pose.Stands, step, 4) : (Pose.Sinks, sunk, 4);
                break;
        }
        bool lit = _does is Does.Blinded or Does.Dies or Does.Sheds;
        if (Tower.Now.Playing)
        {
            _lit = _does == Does.Waits ? 1 - Scene.Smooth(_night) : lit ? 1 : Math.Max(0, _lit - .05f);
        }
        var look = Of(pose, way, step, head);
        float hover = _does is Does.Blinded or Does.Sheds or Does.Dies ? 0 : 3 + 2 * MathF.Sin(now * .07f);
        float shake = _body.HitFlash > 0 && _does is Does.Blinded or Does.Dies ? now / 2 % 2 * 2 - 1 : 0;
        int x = (int)MathF.Round(_x + shake) - FootX, y = (int)MathF.Round(_y - hover) - FootY;
        BossArt.Shadow(floor, _x, _y + 1, 34, 11, 110);
        bool seen = _lit >= 1 || _lit > 0 && now % 4 < _lit * 4;
        if (!seen)
        {
            // a darker place in the dark, its violet line, and his eyes
            Tower.Now.View.Things.Add(new(look.Shape, Wide, Tall, x, y, 0, 1, 0, 0) { Seen = 150 });
        }
        Game.Graphics.DrawWorldStanding(seen ? look.Lit : look.Dark, 0, floor.ToWorldX(x), floor.ToWorldY(y), floor.ToWorldY((int)_y + 4));
    }

    private (ModImage Lit, ModImage Dark, uint[] Shape) Of(Pose pose, int way, int step, bool head)
    {
        int key = (int)pose << 12 | way << 4 | step << 1 | (head ? 1 : 0);
        if (_looks.TryGetValue(key, out var known))
        {
            return known;
        }
        var px = new uint[Wide * Tall];
        void Put(int x, int y, int word)
        {
            var piece = _art.Piece(word).GetPixels();
            for (int k = 0; k < 256; k++)
            {
                int i = (y + k / 16 + FootY - 39) * Wide + x + k % 16 + FootX - 8;
                if (piece[k] >> 24 != 0 && (uint)i < px.Length)
                {
                    px[i] = piece[k];
                }
            }
        }
        int face = 0x0b00 | s_headTile[way] | (way is >= 5 and <= 11 ? 0x4000 : 0) | 0x0100;
        bool front = way < 9;
        void Hands()
        {
            int up = pose == Pose.Hides ? -3 : 3, out_ = pose == Pose.Hides ? 7 : 19;
            Put(-out_, up, s_hand[pose == Pose.Hides ? 0 : step]);
            Put(out_, up, s_hand[pose == Pose.Hides ? 0 : step] | 0x4000);
        }
        if (pose == Pose.Sinks)
        {
            int down = s_sunk[step];
            Put(-8, 23, 0x0dae);
            Put(8, 23, 0x4dae);
            if (step < 2)
            {
                Put(-8, down + 7, 0x0d8e);
                Put(8, down + 7, 0x4d8e);
            }
        }
        else
        {
            Put(-8, 23, s_robe[step].Left);
            Put(8, 23, s_robe[step].Right);
            if (front)
            {
                foreach (var (x, y, word) in s_cloak)
                {
                    Put(x, y, word);
                }
                if (pose == Pose.Stands)
                {
                    Hands();
                }
                if (head)
                {
                    Put(0, 0, face);
                }
                if (pose == Pose.Hides)
                {
                    Hands();
                }
            }
            else
            {
                Hands();
                Put(0, 0, face);
                foreach (var (x, y, word) in s_cloak)
                {
                    Put(x, y, word);
                }
            }
        }
        var dark = Outline(px, Wide, Tall);
        if (head && front)
        {
            Glint(dark, way);
        }
        var shape = px.Select(c => c >> 24 != 0 ? Ink : 0u).ToArray();
        return _looks[key] = (new ModImage(Wide, Tall, px), new ModImage(Wide, Tall, dark), shape);
    }

    // two of them glow, seen from the side only one
    private static void Glint(uint[] px, int way)
    {
        int turn = way - 4, y = FootY - 39 + 6;
        foreach (int side in new[] { -4, 3 })
        {
            int x = FootX + side + turn * 3 / 2;
            if (Math.Abs(turn) > 2 && Math.Sign(side) == Math.Sign(turn))
            {
                continue;   // (that one is round the corner)
            }
            for (int k = 0; k < 16; k++)
            {
                bool rim = k % 4 is 0 or 3, line = k / 4 is 0 or 3;
                if (!(rim && line))
                {
                    px[(y + k / 4) * Wide + Math.Clamp(x + k % 4 - 1, 0, Wide - 1)] = rim || line ? Red : 0xffffffff;
                }
            }
        }
    }

    // only the line round it
    private static uint[] Outline(uint[] px, int wide, int tall)
    {
        var line = new uint[px.Length];
        for (int k = 0; k < px.Length; k++)
        {
            int x = k % wide, y = k / wide;
            bool on = px[k] >> 24 != 0;
            bool edge = on && (x == 0 || y == 0 || x == wide - 1 || y == tall - 1 || px[k - 1] >> 24 == 0 || px[k + 1] >> 24 == 0 || px[k - wide] >> 24 == 0 || px[k + wide] >> 24 == 0);
            line[k] = edge ? (x + y) % 5 == 0 ? Dim : Violet : 0;
        }
        return line;
    }

    // a loose net of red round a head
    private static ModImage Glow()
    {
        var px = FightTools.Dot(24, Red).GetPixels();
        for (int k = 0; k < px.Length; k++)
        {
            px[k] = (k % 24 + k / 24) % 2 == 0 ? px[k] : 0;
        }
        return new ModImage(24, 24, px);
    }

    private void DrawHead(Floor floor, Head head)
    {
        if (_art == null)
        {
            return;
        }
        int word = 0x0b00 | s_headTile[head.Look] | (head.Look is >= 5 and <= 11 ? 0x4000 : 0);
        bool warns = head.Dazed == 0 && head.Wait < 30 && head.Age > 90;
        BossArt.Shadow(floor, head.X, head.Y + 6, 16, 7, 110);
        if (warns)
        {
            // (it fills its cheeks: a glow round it)
            var glow = _glow ??= Glow();
            if (head.Wait % 6 < 3)
            {
                Game.Graphics.DrawWorldStanding(glow, 0, floor.ToWorldX((int)head.X - 12), floor.ToWorldY((int)(head.Y - head.Z) - 12), floor.ToWorldY((int)head.Y + 6));
            }
        }
        _art.Draw(floor, word, head.X - 8, head.Y - head.Z - 8, head.Y + 8);
    }

    // ---- his glance: a thin line that follows Link and then holds still, and the beam along it

    private void DrawGlance(Floor floor)
    {
        var (x, y) = Eyes;
        float dx = MathF.Cos(_way), dy = MathF.Sin(_way);
        if (_does == Does.Aims)
        {
            bool held = _age >= _lasts - 18;
            int apart = held ? 5 : 9;
            for (int k = 2; k < 330 / apart; k++)
            {
                float far = k * apart + (held ? 0 : _age * 2 % apart);
                if (held ? _age % 4 < 3 : _age * apart > far)
                {
                    Put(FightTools.Dot(held ? 3 : 2, held ? 0xffb0b0ff : Red), x + far * dx, y + far * dy);
                }
            }
            return;
        }
        int size = _age < 4 ? _age * 3 : _age > 20 ? Math.Max(2, (27 - _age) * 2) : 11 + _age / 2 % 2 * 2;
        for (int pass = 0; pass < 3; pass++)
        {
            var dot = Bead(Math.Max(1, size - pass * 4), pass);
            for (int k = 1; k < 80; k++)
            {
                Put(dot, x + k * 5 * dx, y + k * 5 * dy);
            }
        }

        // (what ends lower lies in front: the white heart has empty rows round it, so that no red one covers it)
        static ModImage Bead(int size, int pass)
        {
            if (!s_beads.TryGetValue((size, pass), out var bead))
            {
                var dot = FightTools.Dot(size, pass switch { 0 => 0xff2820c8, 1 => 0xff7070ff, _ => 0xffffffff }).GetPixels();
                int tall = 20 + 24 * pass;
                var px = new uint[size * tall];
                Array.Copy(dot, 0, px, (tall - size) / 2 * size, dot.Length);
                s_beads[(size, pass)] = bead = new ModImage(size, tall, px);
            }
            return bead;
        }

        void Put(ModImage look, float px, float py) => Game.Graphics.DrawWorldInFront(look, 0, floor.ToWorldX((int)px - look.Width / 2), floor.ToWorldY((int)py - look.Height / 2), 3);
    }
}
