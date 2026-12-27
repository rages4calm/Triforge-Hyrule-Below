using Triforge.Api;

namespace HyruleBelow;

/// The foes of a floor. STUB: puts in what is in Floor.Plan.Foes (nobody fills it yet) and who fell down here; shows a foe
/// that goes over an edge on his way to the floor below, where he waits.
internal sealed class Foes : Part
{
    // on their way down
    private sealed class Falling { public int Floor; public float X, Y, Deep, Speed; public uint[] Px; public int Width, Height; }

    private readonly List<Falling> _falling = new();
    private readonly SpriteFrame[] _looks = new SpriteFrame[16];   // by slot: how he looked while he still stood

    public override void Begin(bool resumed)
    {
        _falling.Clear();
        Array.Clear(_looks);
    }

    public override void Ready(Floor floor)
    {
        Array.Clear(_looks);
        for (int i = 0; i < floor.Plan.Foes.Count; i++)
        {
            var foe = floor.Plan.Foes[i];
            if ((floor.Record.Beaten >> i & 1) == 0)
            {
                Game.Enemies[(EnemyId)foe.Kind].Spawn(floor.ToWorldX(foe.X), floor.ToWorldY(foe.Y));
            }
        }
        foreach (var foe in floor.Record.Waiting)
        {
            Game.Enemies[(EnemyId)foe.Kind].Spawn(floor.ToWorldX(foe.X), floor.ToWorldY(foe.Y));
        }
        floor.Record.Waiting.Clear();
    }

    public override void Frame(Floor floor)
    {
        if (Tower.Frame % 3 != 0)
        {
            return;
        }
        foreach (var foe in Game.Actors.Sprites)
        {
            if (foe.Kind == ActorKind.Enemy && foe.ModType == null && foe.State is SpriteState.Active or SpriteState.Stunned && foe.Slot < 16)
            {
                _looks[foe.Slot] = LookOf(foe) ?? _looks[foe.Slot];
            }
        }
    }

    /// The picture a foe shows now; null: none.
    public static SpriteFrame LookOf(Sprite foe)
    {
        try
        {
            return Game.Sprites[foe.GameType].Pictures.Frame(foe.Frame, (int)Game.Memory.Get_sprite_D(foe.Slot));
        }
        catch (Exception)
        {
            return null;   // (a kind without pictures of its own)
        }
    }

    public override void Beaten(Sprite foe, Floor floor, bool pushed)
    {
        if (!pushed || floor.Number < 1)
        {
            return;
        }
        var below = Tower[floor.Number - 1];
        int x = foe.X - floor.ToWorldX(0), y = foe.Y - floor.ToWorldY(0);
        var (sx, sy) = below.NearestStand(x + floor.OffX - below.OffX, y + floor.OffY - below.OffY);
        below.Record.Waiting.Add(new WaitingFoe { Kind = (int)foe.GameType, X = sx, Y = sy });
        if (_looks[foe.Slot] is { } look)
        {
            _falling.Add(new Falling { Floor = below.Number, X = x - look.OriginX, Y = y - look.OriginY, Deep = 2, Speed = 1, Px = look.Image.GetPixels(), Width = look.Image.Width, Height = look.Image.Height });
        }
        foe.Remove();
    }

    public override void Always()
    {
        for (int i = _falling.Count - 1; i >= 0; i--)
        {
            var foe = _falling[i];
            foe.Deep = Math.Min(Tower.View.Step, foe.Deep + foe.Speed);
            foe.Speed += .13f;
            if (Tower.Here is { } here && foe.Floor == here.Number - 1)
            {
                int dark = (int)(112 * Math.Min(1, foe.Deep / Tower.View.Step));
                Tower.View.Things.Add(new(foe.Px, foe.Width, foe.Height, foe.X, foe.Y, foe.Deep, 1, dark, LandView.Rgb(16, 20, 40)));
            }
            else if (Tower.Here != null)
            {
                _falling.RemoveAt(i);   // (he has gone down to him, or away)
            }
        }
    }
}
