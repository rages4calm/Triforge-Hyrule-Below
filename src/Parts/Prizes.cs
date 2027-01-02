using Triforge.Api;

namespace HyruleBelow;

/// What a big boss leaves behind, for certain: one more heart, and after floors 20, 50 and 80 a better sword. It rises
/// where he fell and comes to Link by itself, so nobody can walk past it. The gifts wait until this is over.
internal sealed class Prizes : Part
{
    private const string Given = "prize.given";                               // bit 0: the heart, bit 1: the sword
    private const int Rises = 46, Hangs = 40, Flies = 34, Held = 74;          // frames of its way

    private enum Prize { None, Heart, Sword }

    private sealed class Mote { public float X, Y, Dx, Dy; public int Age, Life; }

    private readonly List<Mote> _motes = new();
    private readonly Dice _dice = new();
    private Prize _now;
    private int _age, _wait;
    private float _fromX, _fromY, _x, _y;                                     // world pixels, the middle of the picture
    private bool _holds;

    /// A prize is still to come or on its way.
    public bool IsBusy => _now != Prize.None || Next(Tower.Here) != Prize.None;

    /// The sword that lies on this floor (2 to 4 as the game counts them); 0: none.
    public static int SwordOf(int floor) => floor switch { 20 => 2, 50 => 3, 80 => 4, _ => 0 };

    public override void Begin(bool resumed) => Forget();

    public override void End() => Forget();

    private void Forget()
    {
        LetGo();
        _motes.Clear();
        _now = Prize.None;
        _age = _wait = 0;
    }

    private void LetGo()
    {
        if (_holds)
        {
            Game.Link.Pose = null;
        }
        _holds = false;
    }

    private static Prize Next(Floor floor)
    {
        if (floor is not { Kind: FloorKind.Boss } || !floor.Record.Open)
        {
            return Prize.None;
        }
        int given = floor.Record.Notes.GetValueOrDefault(Given);
        return (given & 1) == 0 ? Prize.Heart : (given & 2) == 0 && SwordOf(floor.Number) > Game.Memory.link_sword_type ? Prize.Sword : Prize.None;
    }

    // he goes before it has reached him (the balcony, the lift): it is his all the same
    public override void Leave(Floor floor, Way way)
    {
        while (Next(floor) is not Prize.None and var prize)
        {
            Take(floor, prize);
        }
        Forget();
    }

    public override void Frame(Floor floor)
    {
        if (Tower.Part<FirstEnding>().IsShown)
        {
            return;
        }
        if (_now == Prize.None)
        {
            _now = Next(floor);
            _age = 0;
            if (_now == Prize.None)
            {
                return;
            }
            _wait = _now == Prize.Heart ? 46 : 12;
            var (x, y) = floor.Platform is { } platform && platform.FromX > 0 ? ((float)platform.FromX, (float)platform.FromY) : (256, 330);
            (_fromX, _fromY) = (floor.ToWorldX((int)x), floor.ToWorldY((int)y));
        }
        if (_wait > 0)
        {
            _wait--;
            return;
        }
        Fly(floor);
    }

    private void Fly(Floor floor)
    {
        int t = _age++;
        float headX = Game.Link.X + 8, headY = Game.Link.Y - 7;
        if (t == 0)
        {
            Game.Sound.PlayEffect(SoundEffect.SwordShine);
            Ring(_fromX, _fromY, 16, 1.5f);
        }
        if (t < Rises + Hangs)
        {
            float up = Smooth(t / (float)Rises);
            _x = _fromX;
            _y = _fromY - 34 * up + (t > Rises ? 1.6f * MathF.Sin((t - Rises) * .16f) : 0);
            if (t % 3 == 0)
            {
                // sparks go round it and rise with it
                float way = t * .21f;
                _motes.Add(new Mote { X = _x + 13 * MathF.Cos(way), Y = _y + 6 * MathF.Sin(way), Dy = -.35f, Life = 24 });
            }
            return;
        }
        if (t < Rises + Hangs + Flies)
        {
            float part = (t - Rises - Hangs) / (float)Flies, fast = part * part * (3 - 2 * part), startY = _fromY - 34;
            _x = _fromX + (headX - _fromX) * fast;
            _y = startY + (headY - startY) * fast - 22 * MathF.Sin(MathF.PI * fast);
            _motes.Add(new Mote { X = _x + 5 * (_dice.NextSingle() - .5f), Y = _y + 5 * (_dice.NextSingle() - .5f), Dy = .25f, Life = 20 });
            return;
        }
        if (t == Rises + Hangs + Flies)
        {
            Take(floor, _now);
            _holds = true;
            Game.Sound.PlayEffect(SoundEffect.ItemGet);
            Ring(headX, headY, 20, 2.1f);
            Tower.Part<Numbers>().Show(_now == Prize.Heart ? "ONE MORE HEART" : "A BETTER SWORD", Numbers.Gold, Game.Link.X + 8, Game.Link.Y - 26);
            if (_now == Prize.Sword)
            {
                Tower.Announce(floor.Number switch
                {
                    20 => "A better sword. It was under the boss.",
                    50 => "A better sword. Wizards never look after theirs.",
                    _ => "The best sword there is. Mind the furniture.",
                });
            }
        }
        // he holds it up; a step ends it early
        bool walks = (Tower.Held & (Buttons.Up | Buttons.Down | Buttons.Left | Buttons.Right)) != 0;
        if (t > Rises + Hangs + Flies + (walks ? 28 : Held))
        {
            LetGo();
            _now = Prize.None;
            return;
        }
        Game.Link.Facing = Facing.Down;
        Game.Link.Pose = _now == Prize.Heart ? BodyPose.HoldingUpBothHands : BodyPose.HoldingUpOneHand;
        var picture = Picture(_now, floor.Number);
        _x = headX - (_now == Prize.Heart ? 0 : 4);
        _y = Game.Link.Y - picture.Height / 2 + 1;
    }

    private static void Take(Floor floor, Prize prize)
    {
        var notes = floor.Record.Notes;
        notes[Given] = notes.GetValueOrDefault(Given) | (prize == Prize.Heart ? 1 : 2);
        if (prize == Prize.Heart)
        {
            Game.Link.MaxHealth = Math.Min(160, Game.Link.MaxHealth + 8);
            Crew.Each(_ => Game.Memory.link_health_current = BossRush.Is ? BossRush.Breath() : Game.Memory.link_health_capacity);
        }
        else
        {
            Game.Memory.link_sword_type = (byte)Math.Max(Game.Memory.link_sword_type, SwordOf(floor.Number));
        }
        Tower.Say($"floor {floor.Number}: {prize}, hearts {Game.Link.MaxHealth / 8}, sword {Game.Memory.link_sword_type}");
        Tower.SaveSoon();
    }

    private static ModImage Picture(Prize prize, int floor) => Game.Items.ReceiptIcon(prize == Prize.Heart ? ReceiptId.HeartContainer
        : SwordOf(floor) switch { 2 => ReceiptId.MasterSword, 3 => ReceiptId.TemperedSword, _ => ReceiptId.GoldenSword });

    private static float Smooth(float t)
    {
        t = Math.Clamp(t, 0, 1);
        return t * t * (3 - 2 * t);
    }

    private void Ring(float x, float y, int count, float fast)
    {
        for (int k = 0; k < count; k++)
        {
            float way = k * MathF.Tau / count;
            _motes.Add(new Mote { X = x, Y = y, Dx = fast * MathF.Cos(way), Dy = fast * .8f * MathF.Sin(way), Life = 26 });
        }
    }

    public override void Always()
    {
        if (Tower.Here is not { } floor || Tower.Riding)
        {
            return;
        }
        foreach (var mote in _motes)
        {
            mote.X += mote.Dx;
            mote.Y += mote.Dy;
            (mote.Dx, mote.Dy) = (mote.Dx * .95f, mote.Dy * .97f);
            mote.Age++;
            Game.Graphics.DrawWorldInFront(Numbers.Spark(mote.Age + mote.Life), 0, (int)mote.X - 2, (int)mote.Y - 2, 3);
        }
        _motes.RemoveAll(mote => mote.Age > mote.Life);
        if (_now == Prize.None || _wait > 0 || _age == 0)
        {
            return;
        }
        var picture = Picture(_now, floor.Number);
        Game.Graphics.DrawWorldInFront(picture, 0, (int)(_x - picture.Width / 2f), (int)(_y - picture.Height / 2f), 3);
        Game.World.Lights.Glow((int)_x, (int)_y, 46, LightColor.Lantern, 0, .8f);
    }
}
