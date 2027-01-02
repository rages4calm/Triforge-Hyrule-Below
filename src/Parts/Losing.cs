using Triforge.Api;

namespace HyruleBelow;

/// Out of hearts: no game over. He falls past the floors he climbed into the last garden, his rupees around him, and wakes
/// with all hearts. His rupees stay where he lost, as a purse he can fetch once.
internal sealed class Losing : Part
{
    private sealed class Coin { public float Dx, Dy, Lag; public int Kind; }

    private static readonly string[] s_lines =
    [
        "That was the short way down.", "Gravity won. It usually does.", "You found the ground. Again.", "The floor caught you. Good floor.", "Nothing broken. Try the stairs.",
        "The view was nice, I hope.", "Same stairs, same foes, new hearts.", "Down is included in the ticket.", "We kept your place up there.", "Almost. We have a scale for that.",
        "The grass is softer here. We checked.", "Take a breath. The tower waits.",
    ];

    private readonly List<Coin> _coins = new();
    private (int X, int Y) _purseAt;
    private bool _lies;
    private int _breath;   // the floor where his one breath ended, until it was said
    private SpriteFrame[] _pictures;

    public override void Hurt(DamageArgs blow)
    {
        if (blow.Amount < Game.Memory.link_health_current)
        {
            return;
        }
        blow.Cancel = true;
        Game.Memory.countdown_for_blink = 58;
        if (Tower.Part<Visitors>() is { IsOn: true } guests)
        {
            guests.Faints(blow.Attacker?.Name ?? "a shot");   // (in a landlord's house he is carried out)
            return;
        }
        if (Game.Items.Bottles.FirstOrDefault(b => b.Content == BottleContent.Fairy) is { } bottle)
        {
            bottle.Content = BottleContent.Empty;   // (as in the game: she comes by herself)
            Game.Memory.link_health_current = (byte)Math.Min((int)Game.Memory.link_health_capacity, 56);
            Game.Sound.PlayEffect(SoundEffect.HeartRefill);
            return;
        }
        if (Companions.OthersStand())
        {
            blow.Cancel = false;   // (he lies down and gets up again: Companions)
            Game.Memory.countdown_for_blink = 0;
            return;
        }
        Lose();
    }

    /// The fall into the last garden begins, whatever the reason.
    public void Lose()
    {
        var climb = Tower.Climb;
        var floor = Tower.Here;
        if (floor == null)
        {
            return;
        }
        if (Tower.Part<BossRush>().Lost(floor))
        {
            return;
        }
        var mode = Modes.Of(climb);
        int garden = mode switch { Mode.Walk => Math.Max(0, floor.Number - 1), Mode.OneBreath => 0, _ => LastGarden(floor.Number) };
        if (Tower.Blue != null)
        {
            garden = Math.Max(garden, floor.Number - 3);   // (few have gardens: three floors are enough)
        }
        var (x, y) = floor.LinkAt;
        Throw();
        if (!Tower.Ride(new Journey(garden, Way.Loss) { Each = Rain, Done = Wake }))
        {
            return;
        }
        climb.Losses++;
        BossTips.LostOn(floor);
        Game.Sound.PlayEffect(SoundEffect.LinkDies);
        Tower.Say($"floor {floor.Number}: out of hearts, down to {garden} ({mode})");
        if (mode == Mode.Walk)
        {
            return;   // (one floor, and he keeps his purse)
        }
        if (mode == Mode.OneBreath)
        {
            Modes.Set(climb, Mode.Climb);
            _breath = floor.Number;
        }
        climb.Notes[Garden.Fell] = floor.Number == garden ? 0 : floor.Number;
        int rupees = Game.Link.Rupees;
        climb.Purse = rupees > 0 ? new Purse { Floor = floor.Number, X = x, Y = y, Rupees = rupees } : null;   // (one that still lay somewhere is gone)
        Game.Link.Rupees = 0;
    }

    // the highest garden he has reached that is not above him; 0: the lawn
    private int LastGarden(int from)
    {
        for (int n = from; n > 0; n--)
        {
            if (Tower.Climb.Floors.TryGetValue(n, out var record) && record.Seen && Tower[n].IsGarden)
            {
                return n;
            }
        }
        return 0;
    }

    private void Wake()
    {
        Companions.EverybodyUp();
        Garden.Refresh();
        Game.Sound.PlayEffect(SoundEffect.Land);
        Tower.Part<Garden>().Puff(Tower.Here);
        if (_breath > 0)
        {
            Tower.Announce($"One breath, {_breath} floors. From here it is an ordinary climb.");
            _breath = 0;
        }
        else
        {
            Tower.Announce(s_lines[(Tower.Climb.Losses - 1) % s_lines.Length]);
        }
        Modes.Unlock(Mode.Walk);
        Tower.Part<DayTower>().Lost();
    }

    public override void Arrive(Floor floor, Way way)
    {
        var climb = Tower.Climb;
        if (floor.Number > climb.Notes.GetValueOrDefault(Garden.Fell))
        {
            climb.Notes[Garden.Fell] = 0;   // (he has passed it)
        }
        _lies = climb.Purse is { } purse && purse.Floor == floor.Number;
        if (_lies)
        {
            var (x, y) = floor.NearestStand(climb.Purse.X, climb.Purse.Y + 8);
            _purseAt = (x, y - 8);
        }
    }

    public override void Leave(Floor floor, Way way) => _lies = false;

    public override void Frame(Floor floor)
    {
        if (!_lies || Tower.Climb.Purse is not { } purse)
        {
            return;
        }
        Crew.Each(Fetch, floor);
    }

    private void Fetch(Floor floor)
    {
        if (!_lies || Tower.Climb.Purse is not { } purse)
        {
            return;
        }
        var (x, y) = floor.LinkAt;
        if (Math.Abs(x - _purseAt.X) > 14 || Math.Abs(y - _purseAt.Y) > 14)
        {
            return;
        }
        _lies = false;
        Game.Link.Rupees += purse.Rupees;
        Tower.Climb.Purse = null;
        Game.Sound.PlayEffect(SoundEffect.RupeePickup);
        Tower.Part<Numbers>().Show("+" + purse.Rupees, Numbers.Green, Game.Link.X + 8, Game.Link.Y - 8);
        Tower.Announce("Your purse. Nobody took a rupee.");
        Tower.SaveSoon();
    }

    public override void Always()
    {
        if (!_lies || Tower.Here is not { } floor)
        {
            return;
        }
        Game.Graphics.DrawWorld(GardenArt.Purse, 0, floor.ToWorldX(_purseAt.X), floor.ToWorldY(_purseAt.Y + 8));
        int age = Tower.Frame % 50;
        if (age < 18)
        {
            int spot = Tower.Frame / 50 % 3;
            Game.Graphics.DrawWorldInFront(Numbers.Spark(age), 0, floor.ToWorldX(_purseAt.X + 1 + spot * 5), floor.ToWorldY(_purseAt.Y + 7 + spot * 4 % 7), 3);
        }
    }

    private void Throw()
    {
        _pictures ??= new[] { SpriteId.GreenRupee, SpriteId.BlueRupee, SpriteId.RedRupee }.Select(id => Game.Sprites[id].Pictures.Frame(0)).ToArray();
        _coins.Clear();
        var dice = new Dice();
        for (int k = 0; k < 22; k++)
        {
            float way = dice.NextSingle() * MathF.Tau, speed = .5f + 1.4f * dice.NextSingle();
            _coins.Add(new Coin { Dx = MathF.Cos(way) * speed, Dy = MathF.Sin(way) * speed, Lag = .5f + 1.6f * dice.NextSingle(), Kind = k % 7 == 0 ? 2 : k % 3 == 0 ? 1 : 0 });
        }
    }

    // they fall a little slower than he does: they rise past us
    private void Rain(Journey fall)
    {
        foreach (var coin in _coins)
        {
            float deep = -coin.Lag * fall.Frame * (.55f + .012f * fall.Frame);
            if (deep <= -330 || _pictures[coin.Kind] is not { } look)
            {
                continue;
            }
            float x = fall.LinkAt.X + 4 + coin.Dx * fall.Frame * .9f, y = fall.LinkAt.Y + 6 + coin.Dy * fall.Frame * .7f;
            Tower.View.Things.Add(new(look.Image.GetPixels(), look.Image.Width, look.Image.Height, x, y, deep, 1, 0, 0));
        }
    }
}
