using Triforge.Api;

namespace HyruleBelow;

/// Small things more than one boss needs: Link's cut on what is not a sprite, light on the floor, sparks and smoke.
internal static class FightTools
{
    private static readonly Dictionary<(int, uint), ModImage> s_dots = new();

    /// The game stands still: the item menu, the map, a text, a potion that fills him up, a medallion.
    public static bool StandsStill => !Game.World.IsPlaying || Game.Memory.flag_unk1 != 0;

    /// What a boss does in each of his turns. The engine goes on calling them while the game stands still, only to draw him:
    /// a blow of those frames waits, and falls on Link the moment he closes the menu.
    public static Behavior Turns(Action act) => Behavior.From(_ =>
    {
        if (!StandsStill)
        {
            act();
        }
    });

    public static (int X, int Y) Feet(Floor floor) => (floor.LinkAt.X + 8, floor.LinkAt.Y + 18);

    public static float Far(float x, float y, float toX, float toY) => MathF.Sqrt((x - toX) * (x - toX) + (y - toY) * (y - toY));

    /// Is this place (its middle on the floor) in a cut just now, whoever's?
    public static bool IsCut(Floor floor, float x, float y, int reach = 36, int wide = 18) => FightCrew.WhoCuts(floor, x, y, reach, wide) != null;

    /// Is it in the cut of the one Game.Link is?
    public static bool IsHisCut(Floor floor, float x, float y, int reach = 36, int wide = 18)
    {
        if (!Game.Link.IsSwingingSword)
        {
            return false;
        }
        var (lx, ly) = floor.LinkAt;
        float dx = x - lx - 8, dy = y - ly - 14;
        if (Game.Link.State is LinkState.SpinAttacking or LinkState.SpinAttackMotion || Game.Link.SwordFrames >= 0x80)
        {
            return dx * dx + dy * dy < (reach + 2) * (reach + 2);
        }
        var (wx, wy) = Game.Link.Facing switch { Facing.Up => (0, -1), Facing.Down => (0, 1), Facing.Left => (-1, 0), _ => (1, 0) };
        return Game.Link.SwordFrames is > 0 and < 9 && dx * wx + dy * wy > -8 && dx * wx + dy * wy < reach && Math.Abs(dx * wy + dy * wx) < wide;
    }

    /// Is there floor at this place?
    public static bool IsFloor(Floor floor, float x, float y)
    {
        int tile = ((int)y >> 3) * 64 + ((int)x >> 3);
        return x >= 0 && (uint)tile < 4096 && floor.Storey.M[tile] == Storey.Floor;
    }

    /// A round spot of one colour.
    public static ModImage Dot(int size, uint color)
    {
        if (!s_dots.TryGetValue((size, color), out var dot))
        {
            var px = new uint[size * size];
            for (int k = 0; k < px.Length; k++)
            {
                float dx = k % size + .5f - size / 2f, dy = k / size + .5f - size / 2f;
                px[k] = dx * dx + dy * dy <= size * size / 4f + .1f ? color : 0;
            }
            s_dots[(size, color)] = dot = new ModImage(size, size, px);
        }
        return dot;
    }

    /// A colour of its own strength over another one, both 0xAABBGGRR with their own alpha.
    public static uint Over(uint under, uint over)
    {
        int a = (int)(under >> 24), b = (int)(over >> 24), all = a + b - a * b / 255;
        return all == 0 ? 0 : (uint)all << 24 | LandView.Mix(under, over, b * 256 / all) & 0xffffff;
    }
}

/// Sparks, smoke, drops: small spots that fly, get smaller and go out.
internal sealed class FightMotes
{
    private sealed class Mote { public float X, Y, Z, Dx, Dy, Dz, Pull; public int Age, Lives, Size; public uint Young, Old; public bool Falls; }

    private readonly List<Mote> _all = new();

    public void Clear() => _all.Clear();

    /// falls: it comes down to the floor and stays there a moment, over the edge it is gone.
    public void Add(float x, float y, float z, float dx, float dy, float dz, int lives, int size, uint young, uint old, bool falls = false) =>
        _all.Add(new Mote { X = x, Y = y, Z = z, Dx = dx, Dy = dy, Dz = dz, Lives = lives, Size = size, Young = young, Old = old, Falls = falls });

    public void Draw(Floor floor)
    {
        bool moves = Tower.Now.Playing;
        foreach (var mote in _all)
        {
            if (moves)
            {
                mote.Age++;
                (mote.X, mote.Y, mote.Z) = (mote.X + mote.Dx, mote.Y + mote.Dy, mote.Z + mote.Dz);
                if (mote.Falls)
                {
                    mote.Dz -= .14f;
                    if (mote.Z <= 0)
                    {
                        (mote.Z, mote.Dx, mote.Dy, mote.Dz) = (0, 0, 0, 0);
                        mote.Age += FightTools.IsFloor(floor, mote.X, mote.Y) ? 1 : 99;
                    }
                }
                else
                {
                    (mote.Dx, mote.Dy) = (mote.Dx * .96f, mote.Dy * .96f);
                }
            }
            if (mote.Age >= mote.Lives)
            {
                continue;
            }
            float part = mote.Age / (float)mote.Lives;
            var look = FightTools.Dot(Math.Max(1, (int)MathF.Ceiling(mote.Size * (1 - part * .8f))), part < .45f ? mote.Young : mote.Old);
            Game.Graphics.DrawWorldStanding(look, 0, floor.ToWorldX((int)mote.X - look.Width / 2), floor.ToWorldY((int)(mote.Y - mote.Z) - look.Height / 2), floor.ToWorldY((int)mote.Y + 4));
        }
        _all.RemoveAll(m => m.Age >= m.Lives);
    }
}
