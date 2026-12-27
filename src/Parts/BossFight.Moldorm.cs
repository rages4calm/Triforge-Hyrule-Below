using Triforge.Api;

namespace HyruleBelow;

/// Moldorm: only his tail is hurt. (On floor 10 of version 1.0 the Armos Knights shall stand.)
internal sealed class MoldormFight : BossFight
{
    private const int Fast = 2;                                               // so many blows before the end he gets angry

    private (int X, int Y) _last;
    private int _still;

    public override int[] Floors => [10, 30];
    public override string Name => "Moldorm";
    public override SpriteId Id => SpriteId.Moldorm;
    public override int Room => 7;
    public override int BlowsOn(int floor) => floor == 10 ? 8 : 8 + floor / 10;
    public override string Greeting(Floor floor) => floor.Number == 10 ? "Some floors are temporary." : null;

    // (his own code: below 3 he is twice as fast)
    public override void Wounded(Floor floor, Sprite foe, DamageArgs blow, int left)
    {
        foe.Health = left <= Fast ? 3 : 100;
        blow.Amount = 1;
    }

    public override void Frame(Floor floor, bool dying)
    {
        if (!dying && Game.Actors.Sprites.FirstOrDefault(s => s.Exists && IsHis(s)) is { } foe)
        {
            KeepMoving(floor, foe);
        }
    }

    public override IEnumerable<(int X, int Y)> Bodies(Floor floor)
    {
        if (Game.Actors.Sprites.FirstOrDefault(s => s.Exists && IsHis(s)) is { } foe)
        {
            for (int back = 0; back <= 48; back += 12)
            {
                yield return PartOf(floor, foe, back);
            }
        }
    }

    public override (int X, int Y)? Target(Floor floor)
    {
        if (Game.Actors.Sprites.FirstOrDefault(s => s.Exists && s.IsAlive && IsHis(s)) is not { } foe)
        {
            return null;
        }
        var (x, y) = PartOf(floor, foe, 48);
        return (x + 8, y + 8);
    }

    public override IEnumerable<(int X, int Y, int Near)> Dangers(Floor floor)
    {
        if (Game.Actors.Sprites.FirstOrDefault(s => s.Exists && s.IsAlive && IsHis(s)) is { } foe)
        {
            var (x, y) = PartOf(floor, foe, 0);
            yield return (x + 8, y + 8, 46);
        }
    }

    /// Where this part of him is (room pixels, left upper corner): 0 the head, 48 the tail. Moldorm's rings follow his
    /// head's own way, which his code keeps for 128 frames.
    private static (int X, int Y) PartOf(Floor floor, Sprite boss, int back)
    {
        int x = boss.X, y = boss.Y;
        if (boss.GameType == SpriteId.Moldorm && back > 0)
        {
            var m = Game.Memory;
            int at = m.Get_sprite_subtype2(boss.Slot) - back & 0x7f;
            // (only the low bytes: no ring is farther from the head than 128 pixels)
            x += (sbyte)(m.Get_moldorm_x_lo(at) - (x & 0xff));
            y += (sbyte)(m.Get_moldorm_y_lo(at) - (y & 0xff));
        }
        return (x - floor.ToWorldX(0), y - floor.ToWorldY(0));
    }

    // In a corner he may find no way out: every direction ends at an edge or at a lamp. Then he is moved toward the middle,
    // a pixel a frame, until he goes by himself again.
    private void KeepMoving(Floor floor, Sprite foe)
    {
        bool moves = (foe.X, foe.Y) != _last || foe.RecoilTimer > 0;
        _still = moves ? 0 : _still + 1;
        if (_still > 24)
        {
            foe.X += Math.Sign(floor.ToWorldX(248) - foe.X);
            foe.Y += Math.Sign(floor.ToWorldY(328) - foe.Y);
        }
        _last = (foe.X, foe.Y);
    }
}
