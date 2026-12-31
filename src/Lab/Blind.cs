using System.Runtime.CompilerServices;
using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_BLIND=seed: somebody who has read nothing. He walks up to the boss, now from one side, now from another, and strikes; now
/// and then he walks somewhere else. He steps out of the way of what comes at him, half of the time. That is all he knows.
/// With HB_SIGNS=1 he can see: once the show is there (Show) he goes where the footprints lead and strikes where its sword does.
/// He understands no more than that, and forgets it when it is gone. HB_SIGNS=2: he sees it from the beginning.
internal sealed class Blind : Part
{
#pragma warning disable CA2255   // (so it joins the parts by itself, and the list in Lab.cs stays as it is)
    [ModuleInitializer]
    internal static void Join() => Parts.All.Add(new Blind());
#pragma warning restore CA2255

    private const int Up = (int)Buttons.Up, Down = (int)Buttons.Down, Left = (int)Buttons.Left, Right = (int)Buttons.Right, Sword = (int)Buttons.B;

    private Random _dice;
    private bool _listens;
    private int? _keys;
    private int _rest, _lasts, _side;
    private (float X, float Y) _place;

    public override void Begin(bool resumed)
    {
        if (!Lab.Has("BLIND") || _listens)
        {
            return;
        }
        _listens = true;
        _dice = new Random(Lab.Number("BLIND", 1));
        Game.Events.Input.Read.Subscribe(input =>
        {
            if (_keys is { } keys && Tower.Playing)
            {
                input.Held = (Buttons)keys;
            }
        });
    }

    public override void Frame(Floor floor)
    {
        _keys = null;
        if (_dice == null || Tower.Part<HyruleBelow.Boss>().Fight is not { } fight || Game.Actors.Sprites.FirstOrDefault(s => s.Exists && fight.IsHis(s)) is not { } him)
        {
            return;
        }
        _rest = Math.Max(0, _rest - 1);
        if (floor.LinkAt.Y < 222)
        {
            int off = floor.LinkAt.X - 248;
            _keys = Math.Abs(off) > 3 && floor.LinkAt.Y < 200 ? off > 0 ? Left : Right : Down;
            return;
        }
        float x = him.X + 8 - floor.ToWorldX(0), y = him.Y + 16 - floor.ToWorldY(0);
        var (fx, fy) = FightTools.Feet(floor);
        if (Lab.Has("SIGNS") && fight is OwnFight own && (own.ShowIsOn || Lab.Text("SIGNS") == "2"))
        {
            _keys = Follow(floor, own, fx, fy);
            return;
        }
        if (--_lasts <= 0)
        {
            _side = _dice.Next(5);
            _lasts = _side == 4 ? 50 + _dice.Next(60) : 150 + _dice.Next(150);
            _place = (130 + _dice.Next(250), 250 + _dice.Next(170));
        }
        var to = _side switch { 0 => (X: x - 48, Y: y - 4), 1 => (X: x + 48, Y: y - 4), 2 => (X: x, Y: y + 32), 3 => (X: x, Y: y - 44), _ => (X: _place.X, Y: _place.Y) };
        bool careful = Tower.Frame / 40 % 2 == 0;
        var dangers = careful ? fight.Dangers(floor).Where(d => FightTools.Far(d.X, d.Y, x, y) > 24).ToArray() : [];
        if (_side < 4 && FightTools.Far(fx, fy, x, y - 8) < 62 && !dangers.Any(d => FightTools.Far(fx, fy, d.X, d.Y) < d.Near))
        {
            float dx = x - fx, dy = y - 8 - fy;
            var (face, key) = Math.Abs(dx) > Math.Abs(dy) ? dx > 0 ? (Facing.Right, Right) : (Facing.Left, Left) : dy > 0 ? (Facing.Down, Down) : (Facing.Up, Up);
            if (FightTools.Far(fx, fy, to.X, to.Y) < 14 || Math.Min(Math.Abs(dx), Math.Abs(dy)) < 14)
            {
                _keys = Game.Link.Facing != face ? key : _rest == 0 ? Sword : 0;
                if (_keys == Sword)
                {
                    _rest = 16 + _dice.Next(10);
                }
                return;
            }
        }
        float best = float.MaxValue;
        _keys = 0;
        for (int k = 0; k < 9; k++)
        {
            int dx = k % 3 - 1, dy = k / 3 - 1;
            float px = fx + dx * 12, py = fy + dy * 12;
            if (!FightTools.IsFloor(floor, px - 7, py - 6) || !FightTools.IsFloor(floor, px + 7, py - 6) || !FightTools.IsFloor(floor, px - 7, py + 5) || !FightTools.IsFloor(floor, px + 7, py + 5))
            {
                continue;
            }
            float cost = FightTools.Far(px, py, to.X, to.Y) + dangers.Sum(d => Math.Max(0, d.Near - FightTools.Far(px, py, d.X, d.Y)) * 3);
            if (cost < best)
            {
                (best, _keys) = (cost, (dx > 0 ? Right : dx < 0 ? Left : 0) | (dy > 0 ? Down : dy < 0 ? Up : 0));
            }
        }
    }

    // what the show says, and nothing else
    private int Follow(Floor floor, OwnFight fight, float fx, float fy)
    {
        var cues = fight.Asked(floor);
        Show.Cue? walk = null, cut = null;
        foreach (var cue in cues)
        {
            (walk, cut) = (walk ?? (cue.What == Show.Does.Walks ? cue : null), cut ?? (cue.What == Show.Does.Cuts ? cue : null));
        }
        var dangers = fight.Dangers(floor).ToArray();
        if (walk == null && cut == null)
        {
            return Steer(floor, fx, fy, fx, fy, dangers);
        }
        bool level = cut is { } c && Math.Abs(c.Dx) > Math.Abs(c.Dy);
        (float X, float Y) to = walk is { } w ? (w.X, w.Y) : level ? (cut.Value.X + 24 * Math.Sign(cut.Value.Dx), cut.Value.Y + 17) : (cut.Value.X, cut.Value.Y + (cut.Value.Dy > 0 ? 36 : -18));
        if (cut is { } blow)
        {
            float dx = blow.X - fx, dy = blow.Y + 12 - fy;
            var (face, key) = level ? blow.Dx < 0 ? (Facing.Right, Right) : (Facing.Left, Left) : blow.Dy > 0 ? (Facing.Up, Up) : (Facing.Down, Down);
            bool near = level ? Math.Abs(dx) is > 6 and < 31 && Math.Abs(dy) < 14 : Math.Abs(dx) < 14 && Math.Abs(dy) < 28;
            if (near && Math.Sign(level ? dx : dy) == (level ? -Math.Sign(blow.Dx) : -Math.Sign(blow.Dy)))
            {
                if (Game.Link.Facing != face)
                {
                    return key;
                }
                if (_rest > 0 || blow.At is >= 0 and < .9f)
                {
                    return 0;
                }
                _rest = 18;
                return Sword;
            }
        }
        // (round whatever stands in the way, as the footprints go)
        var step = fight.StepTo(floor, walk ?? new Show.Cue(Show.Does.Walks, to.X, to.Y));
        return Steer(floor, fx, fy, step.X, step.Y, dangers.Where(d => !fight.Bodies(floor).Any(b => FightTools.Far(d.X, d.Y, b.X + 8, b.Y + 8) < 30)).ToArray());
    }

    private static int Steer(Floor floor, float fx, float fy, float x, float y, (int X, int Y, int Near)[] dangers)
    {
        float best = float.MaxValue;
        int keys = 0;
        for (int k = 0; k < 9; k++)
        {
            int dx = k % 3 - 1, dy = k / 3 - 1;
            float px = fx + dx * 12, py = fy + dy * 12;
            if (!FightTools.IsFloor(floor, px - 7, py - 6) || !FightTools.IsFloor(floor, px + 7, py - 6) || !FightTools.IsFloor(floor, px - 7, py + 5) || !FightTools.IsFloor(floor, px + 7, py + 5))
            {
                continue;
            }
            float far = FightTools.Far(px, py, x, y), cost = (dx == 0 && dy == 0 && far < 5 ? 0 : far) + dangers.Sum(d => Math.Max(0, d.Near - FightTools.Far(px, py, d.X, d.Y)) * 3);
            if (cost < best)
            {
                (best, keys) = (cost, (dx > 0 ? Right : dx < 0 ? Left : 0) | (dy > 0 ? Down : dy < 0 ? Up : 0));
            }
        }
        return keys;
    }
}
