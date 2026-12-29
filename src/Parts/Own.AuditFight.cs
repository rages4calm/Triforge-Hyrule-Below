using Triforge.Api;

namespace HyruleBelow;

/// Count Taxula, a thin vampire in grey flannel. He has audited the climb: he reads its real numbers from a receipt, and
/// each of them becomes an attack (Own.AuditFight.Items.cs). The numbers make the show; how hard it is they do not decide.
/// 1. After each number he turns into bats and stands there four times. Three are paper copies: those cast a shadow.
/// 2. The receipt burns on the floor, and he sends burning forms. Struck back, he files them; only the one whose sum is
///    wrong hurts him. He can stand anything but an error.
/// 3. The final demand: he takes all of Link's rupees and gets fat with them. His wings stay as they were: he falls down and
///    has to get his breath back. Each blow knocks coins out of him; what lies about too long he takes back.
/// At last everything adds up, and a loophole pulls him in. Every rupee comes back: see Hold and Refund.
/// How he looks: Own.AuditFight.Look.cs.
internal sealed partial class AuditFight : OwnFight
{
    private const int Second = 12, Third = 6;          // so many blows are left when the second and the third part begin
    private const int Opens = 34;                      // frames until the bats have become men
    private const int Stays = 210;                     // and so long the four stand there
    private const string Held = "audit.held";          // Climb.Notes: the rupees he has now

    private enum Does { Waits, Reads, Watches, Goes, Stands, Whips, Sends, Woe, Takes, Rises, Hangs, Falls, Lands, Pants, Aims, Darts, Comes }

    private sealed class Copy { public float X, Y, FromX, FromY; public bool Flip, Gone; }
    private sealed class Form { public float X, Y, Dx, Dy; public int Age, A, B, Says; public bool Back; public bool IsWrong => A + B != Says; }
    private sealed class Coin { public float X, Y, Z, Dx, Dy, Dz; public int Age, Kind; public bool Back; }

    private readonly List<Copy> _copies = new();       // (the first one is himself)
    private readonly List<Form> _forms = new();
    private readonly List<Coin> _coins = new();
    private readonly Queue<int> _order = new();        // the numbers still to be read
    private Does _does;
    private int _lasts, _part, _calm, _hinted, _guards, _sent, _wrongAt, _missed, _drops, _dropsDone, _meal, _share, _filed, _numbers, _girth;
    private bool _flip, _whipNext;
    private float _dx, _dy, _fromX, _fromY, _toX, _toY;
    private Floor _home;

    public override int[] Floors => [90];
    public override (string File, double Again) Song => (_part == 3 ? "audit_fat" : "audit", 0);
    public override string Name => "Count Taxula";
    public override string Greeting(Floor floor) => "Floor 90. The audit is now open.";

    private void Do(Does what, int lasts) => (_does, Age, _lasts) = (what, 0, lasts);

    /// 0 the thin one, 1 round, 2 very round.
    private int Size => _part < 3 || _does == Does.Takes && Age < 50 ? 0 : _does == Does.Takes ? Age < 100 ? 1 : 2 : _girth;

    // so fat as what he still has makes him, and a size more when he got his coins back
    private void Weigh() => _girth = Math.Min(2, (Left > 4 ? 2 : Left > 2 ? 1 : 0) + (_meal >= 4 ? 1 : 0));

    private bool IsSolid => _does is not (Does.Goes or Does.Stands or Does.Rises or Does.Hangs or Does.Falls or Does.Darts or Does.Comes) || _does == Does.Stands && Age >= Opens;

    protected override bool IsOpen => _does == Does.Stands && Age >= Opens || _does is Does.Woe or Does.Pants && Age > 6;
    protected override int MostHits => 2;
    protected override bool Bites => false;   // (he does not touch the clients: what hurts here is paper, and it can be seen coming)
    protected override (int X, int Y, int Wide, int High) Flesh => Size switch { 0 => (-12, -36, 24, 38), 1 => (-20, -38, 40, 40), _ => (-32, -44, 64, 46) };

    // ---- the money: it is never in danger

    // What he has stands in the climb itself, and the climb is written together with Link's things: whatever is saved, and
    // whenever, both numbers in it add up to what the player had.
    private void Hold()
    {
        var notes = Tower.Now.Climb.Notes;
        notes[Held] = notes.GetValueOrDefault(Held) + Game.Link.Rupees;
        Game.Link.Rupees = 0;
        _share = (notes[Held] + 17) / 18;
    }

    private static int Refund(int most = int.MaxValue)
    {
        if (Tower.Now.Climb?.Notes is not { } notes || notes.GetValueOrDefault(Held) is not (> 0 and var held))
        {
            return 0;
        }
        int back = Math.Min(most, held);
        Game.Link.Rupees += back;
        if (back == held)
        {
            notes.Remove(Held);
        }
        else
        {
            notes[Held] = held - back;
        }
        return back;
    }

    // Link is on another floor now: he fell off, was thrown out or used the lift. While the climb itself ends (the title, a
    // loading file) the note stays as it is: the game's memory may be another game's by then. It is paid back when he loads.
    protected override void Leave()
    {
        if (_home != null && Tower.Now.Shown != _home)
        {
            Refund();
        }
        _home = null;
        _copies.Clear();
        _forms.Clear();
        _coins.Clear();
        _order.Clear();
        ClearItems();
        _printed.Clear();
    }

    protected override void Begin(Floor floor)
    {
        Refund();   // (saved in the middle of the last part)
        _home = floor;
        _part = Left > Second ? 1 : Left > Third ? 2 : 3;
        (_calm, _hinted, _guards, _sent, _missed, _drops, _dropsDone, _meal, _share, _filed, _numbers) = (0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
        (X, Y, _flip, _whipNext) = (256, 306, false, false);
        Do(Does.Waits, 60);
    }

    // ---- the fight

    protected override void Act(Floor floor, (int X, int Y) feet)
    {
        _calm++;
        _guards = Math.Max(0, _guards - 1);
        _filed = Math.Max(0, _filed - 1);
        Items(floor, feet);
        Forms(floor, feet);
        Coins(floor, feet);
        Hint();
        if (_does is Does.Waits or Does.Reads or Does.Sends)
        {
            _flip = feet.X < X;
        }
        switch (_does)
        {
            case Does.Waits when Age >= _lasts && feet.Y > 226:
                Next(floor, feet);
                break;
            case Does.Reads when Age >= _lasts:
                Launch(floor, feet);
                Do(Does.Watches, 0);
                break;
            case Does.Watches when Age > 40 && IsItemOver:
                if (_part == 1)
                {
                    Go(floor);
                }
                else
                {
                    Send();
                }
                break;
            case Does.Goes when Age >= _lasts:
                Split(floor, feet);
                break;
            case Does.Stands:
                Stand(floor, feet);
                break;
            case Does.Whips:
                Whip(floor, feet);
                break;
            case Does.Sends:
                Sending(floor, feet);
                break;
            case Does.Woe when Age >= _lasts || Hits >= MostHits && Age > 24 && Hurt == 0:
                Next(floor, feet);
                break;
            case Does.Takes:
                Take(floor, feet);
                break;
            case Does.Rises or Does.Hangs or Does.Falls or Does.Lands:
                Fly(floor, feet);
                break;
            case Does.Pants when Age >= _lasts:
                CallBack();
                Next(floor, feet);
                break;
            case Does.Comes:
                if (Age > ComesAt)
                {
                    float t = Math.Min(1, (Age - ComesAt) / 26f);
                    (X, Y) = (_fromX + (_toX - _fromX) * t, _fromY + (_toY - _fromY) * t);
                }
                if (Age >= _lasts)
                {
                    Next(floor, feet);
                }
                break;
            case Does.Aims or Does.Darts:
                Dart(floor, feet);
                break;
        }
    }

    private const int ComesAt = 16;

    // what comes now: here he also goes over into the next part
    private void Next(Floor floor, (int X, int Y) feet)
    {
        Hits = 0;
        if (IsAtTheStairs(floor))
        {
            Do(Does.Waits, 30);
            return;
        }
        int part = Left > Second ? 1 : Left > Third ? 2 : 3;
        // too far away to be seen well: as bats he comes to Link's side first
        if (_does is not (Does.Comes or Does.Waits) && (part < 3 || _part < 3) && (Y < feet.Y - 30 || Y > feet.Y + 70 || Math.Abs(X - feet.X) is < 40 or > 130))
        {
            (_fromX, _fromY) = (X, Y);
            (_toX, _toY) = Carried(floor, feet.X + (feet.X > 256 ? -88 : 88), feet.Y + 6);
            Do(Does.Comes, ComesAt + 30);
            Game.Sound.PlayEffect(SoundEffect.WingFlap);
            return;
        }
        if (part == 3)
        {
            if (_part != 3 || _share == 0)
            {
                _part = 3;
                Do(Does.Takes, 190);
                Says("Final demand.", 84);
                return;
            }
            _dropsDone = 0;
            Weigh();
            _drops = Size == 2 ? 2 : Size == 1 ? 3 : 4;
            if (Size == 0)
            {
                Aim(feet);
            }
            else
            {
                Rise();
            }
            return;
        }
        if (part == 2 && _part != 2)
        {
            Says("Very well. In writing.", 84);
        }
        _part = part;
        if (part == 2 && _whipNext)
        {
            _whipNext = false;
            Do(Does.Whips, WhipLasts);
            Game.Sound.PlayEffect(SoundEffect.EnemyThrow);
            return;
        }
        _whipNext = true;
        Read();
    }

    // after a long time without a wound somebody says a word; in each part once
    private void Hint()
    {
        if (_calm < 2400 || _hinted >= _part)
        {
            return;
        }
        _hinted = _part;
        Tower.Now.Announce(_part switch
        {
            1 => "Paper casts a shadow. Vampires do not.",
            2 => "He can stand anything but an error. Check his sums.",
            _ => "His wings did not grow with him. Wait until he lands.",
        });
    }

    protected override void Struck(Floor floor)
    {
        _calm = 0;
        Scraps(X, Y - 20, 6);
        if (_does == Does.Stands)
        {
            foreach (var copy in _copies.Skip(1).Where(c => !c.Gone))
            {
                Crumple(copy);
            }
            _lasts = Math.Min(_lasts, Age + 70);
            Says(Dice.Next(4) switch { 0 => "Objection!", 1 => "That was not itemised.", 2 => "I bruise like paper.", _ => "Who signed for that?" }, 84, 70);
        }
        else if (_does == Does.Pants)
        {
            _meal = 0;
            Weigh();
            Spill(6);
            _lasts = Hits >= MostHits ? Age + 84 : Math.Max(_lasts, Age + 84);   // (time enough to pick them up)
            Says(Left == 4 ? "My assets!" : Left == 2 ? "I have a liquidity problem." : Dice.Next(3) switch { 0 => "Not the savings!", 1 => "That was rounded up!", _ => "Withdrawal denied!" }, 84, 70);
        }
        else
        {
            Says("This is irregular!", 84, 60);
        }
    }

    protected override void Clinked(Floor floor)
    {
        if (!IsSolid || _does == Does.Waits && Age < 30)
        {
            return;
        }
        Game.Sound.PlayEffect(SoundEffect.Clank);
        _guards = 26;
        if (Dice.Next(3) == 0)
        {
            Says(Dice.Next(3) switch { 0 => "By appointment only.", 1 => "Not deductible.", _ => "Take a number." }, 84, 60);
        }
    }

    // ---- 1: which of them is it?

    private void Go(Floor floor)
    {
        Do(Does.Goes, 16);
        Game.Sound.PlayEffect(SoundEffect.WingFlap);
    }

    // four places round Link, each with floor under it and none beside another
    private void Split(Floor floor, (int X, int Y) feet)
    {
        _copies.Clear();
        float turn = Dice.NextSingle() * MathF.Tau;
        for (int k = 0; k < 60 && _copies.Count < 4; k++)
        {
            // (rather beside and below him than above: up there the hearts would hide a face)
            float way = turn + k * 1.7f, far = 74 + 9 * (k % 7);
            var (x, y) = Carried(floor, feet.X + far * MathF.Cos(way), feet.Y + 18 + far * .55f * MathF.Sin(way), 14);
            float apart = k < 40 ? 72 : 46;
            if (FightTools.Far(x, y, feet.X, feet.Y) > 42 && _copies.TrueForAll(c => FightTools.Far(c.X, c.Y, x, y) > apart))
            {
                _copies.Add(new Copy { X = x, Y = y, FromX = X, FromY = Y, Flip = x > feet.X });
            }
        }
        if (_copies.Count == 0)
        {
            _copies.Add(new Copy { X = X, Y = Y, FromX = X, FromY = Y });
        }
        int real = Dice.Next(_copies.Count);
        (_copies[0], _copies[real]) = (_copies[real], _copies[0]);
        (X, Y, _flip) = (_copies[0].X, _copies[0].Y, _copies[0].Flip);
        Hits = 0;
        Do(Does.Stands, Opens + Stays);
        if (_numbers == 1)
        {
            Says("In four copies, please.", 84, 80);
        }
    }

    private void Stand(Floor floor, (int X, int Y) feet)
    {
        if (Age == Opens)
        {
            Game.Sound.PlayEffect(SoundEffect.Poof);
        }
        if (Age > Opens)
        {
            foreach (var copy in _copies.Skip(1).Where(c => !c.Gone && FightTools.IsCut(floor, c.X, c.Y - 10, 34, 22)))
            {
                // paper; and it was an important one
                Crumple(copy);
                Says(Dice.Next(3) switch { 0 => "Copy.", 1 => "Carbon copy.", _ => "That one was for my files." }, 84, 60);
                for (int k = 0; k < 2; k++)
                {
                    AddBill(copy.X, copy.Y, copy.X + 34 * k - 17, copy.Y - 14, 40 + 16 * k);
                }
                break;
            }
        }
        // time is up: each of them sends something after Link and is gone
        if (Age == _lasts - 40 && Hits == 0)
        {
            foreach (var copy in _copies.Where(c => !c.Gone))
            {
                AddBill(copy.X, copy.Y, copy.X, copy.Y - 40, 44);
            }
            Says("Time is money.", 84, 60);
        }
        if (Age >= _lasts || Hits >= MostHits && Hurt == 0)
        {
            _copies.Clear();
            Next(floor, feet);
        }
    }

    private void Crumple(Copy copy)
    {
        copy.Gone = true;
        Scraps(copy.X, copy.Y - 20, 12);
        Game.Sound.PlayEffect(SoundEffect.GrassRustle);
    }

    // ---- 2: forms

    private void Send()
    {
        Do(Does.Sends, 0);
        _sent = 0;
        _wrongAt = 1 + Dice.Next(3);   // (never the first one: one sees how a right one is filed)
        _missed++;
    }

    private const int Beat = 84, Shown = 54;   // from form to form; so long he holds one up to be read

    private void Sending(Floor floor, (int X, int Y) feet)
    {
        if (_sent < 4 && Age % Beat == 18)
        {
            int a = 1 + Dice.Next(4), b = 1 + Dice.Next(4), sum = a + b;
            if (_sent == _wrongAt)
            {
                sum += sum > 7 || Dice.Next(2) == 0 ? -1 : 1;
            }
            _forms.Add(new Form { X = X + (_flip ? -18 : 18), Y = Y - 26, A = a, B = b, Says = sum });
            _sent++;
            Game.Sound.PlayEffect(SoundEffect.EnemyFireball);
        }
        if (_sent >= 4 && _forms.Count == 0)
        {
            Next(floor, feet);
        }
    }

    private void Forms(Floor floor, (int X, int Y) feet)
    {
        for (int k = _forms.Count - 1; k >= 0; k--)
        {
            var form = _forms[k];
            form.Age++;
            if (form.Back)
            {
                float far = FightTools.Far(form.X, form.Y, X, Y - 16);
                if (far < 10)
                {
                    _forms.RemoveAt(k);
                    if (Arrives(floor, form))
                    {
                        return;   // (all the others are gone, too)
                    }
                    continue;
                }
                form.X += (X - form.X) / far * 3.4f;
                form.Y += (Y - 16 - form.Y) / far * 3.4f;
                continue;
            }
            if (form.Age <= Shown)
            {
                form.X += _flip ? -.4f : .4f;
                if (form.Age == Shown)
                {
                    float way = Math.Max(1, FightTools.Far(form.X, form.Y, feet.X, feet.Y - 6));
                    (form.Dx, form.Dy) = ((feet.X - form.X) / way * 1.75f, (feet.Y - 6 - form.Y) / way * 1.75f);
                    Game.Sound.PlayEffect(SoundEffect.Swish);
                }
                continue;
            }
            // (it turns after Link a little, but slowly: a step aside is enough)
            float to = Math.Max(1, FightTools.Far(form.X, form.Y, feet.X, feet.Y - 6));
            if (form.Age < Shown + 60)
            {
                form.Dx += (feet.X - form.X) / to * .012f;
                form.Dy += (feet.Y - 6 - form.Y) / to * .012f;
            }
            form.X += form.Dx;
            form.Y += form.Dy;
            if (FightTools.IsCut(floor, form.X, form.Y, 40, 29))
            {
                form.Back = true;
                Game.Sound.PlayEffect(SoundEffect.Bonk);
                continue;
            }
            if (BossArt.Meets(floor, form.X, form.Y, 15, 6) && Game.Link.Blinking == 0)
            {
                Burn(floor);
                Scraps(form.X, form.Y, 5);
                _forms.RemoveAt(k);
            }
            else if (form.Age > 260 || form.Y < 190)
            {
                _forms.RemoveAt(k);
            }
        }
    }

    // a form comes back to him; true: it was the wrong one
    private bool Arrives(Floor floor, Form form)
    {
        if (!form.IsWrong)
        {
            _filed = 36;
            Game.Sound.PlayEffect(SoundEffect.DoorShut);
            Says(Dice.Next(3) switch { 0 => "Filed.", 1 => "Correct. Filed.", _ => "In order." }, 84, 50);
            return false;
        }
        Game.Sound.PlayEffect(SoundEffect.Shatter);
        Scraps(X, Y - 30, 14);
        (_calm, _missed, _filed, _guards) = (0, 0, 0, 0);
        _forms.Clear();
        if (Boss.Wound(Body, 1, "an error"))
        {
            return true;
        }
        Left = All - floor.Record.Wounds;
        (Hits, Hurt) = (0, 24);
        Do(Does.Woe, 130);
        Says($"{form.Says}?! {(form.Says == 1 ? "ONE" : new[] { "TWO", "THREE", "FOUR", "FIVE", "SIX", "SEVEN", "EIGHT", "NINE" }[Math.Clamp(form.Says, 2, 9) - 2])}?! In MY books?!", 84, 110);
        Game.Sound.PlayEffect(SoundEffect.BossHit);
        return true;
    }

    // ---- 3: the final demand

    private void Take(Floor floor, (int X, int Y) feet)
    {
        if (Age == 40)
        {
            bool poor = Game.Link.Rupees == 0;
            Hold();
            _share = Math.Max(1, _share);
            if (poor && Tower.Now.Climb.Notes.GetValueOrDefault(Held) == 0)
            {
                Says("Nothing? Then I bill the future.", 84);
            }
        }
        if (Age is > 40 and < 136 && Age % 4 == 0)
        {
            _coins.Add(new Coin { X = feet.X, Y = feet.Y, Z = 10, Dz = 2.2f, Dx = Dice.NextSingle() - .5f, Kind = Dice.Next(3), Back = true });
            if (Age % 12 == 0)
            {
                Game.Sound.PlayEffect(SoundEffect.RupeePickup);
            }
        }
        if (Age is 50 or 100)
        {
            Game.Sound.PlayEffect(SoundEffect.BigFlap);
        }
        if (Age == 150)
        {
            Says("I feel... solvent.", 84, 70);
        }
        if (Age >= _lasts)
        {
            (_dropsDone, _drops) = (0, 2);
            Rise();
        }
    }

    private void Rise()
    {
        Weigh();
        Do(Does.Rises, Size == 2 ? 96 : 76);
        Game.Sound.PlayEffect(SoundEffect.WingFlap);
    }

    // up, after Link, a moment in which he sees that it does not work, and down
    private void Fly(Floor floor, (int X, int Y) feet)
    {
        int size = Size;
        switch (_does)
        {
            case Does.Rises:
                Z = Math.Min(40, Age * 1.8f) + 3 * MathF.Sin(Age * .35f);
                float far = FightTools.Far(X, Y, feet.X, feet.Y), speed = size == 2 ? 1.3f : 1.65f;
                if (far > 4 && !IsAtTheStairs(floor))
                {
                    (X, Y) = (X + (feet.X - X) / far * speed, Y + (feet.Y - Y) / far * speed);
                }
                (X, Y) = (Math.Clamp(X, 116, 396), Math.Clamp(Y, 236, 452));
                if (Age % 24 == 0)
                {
                    Game.Sound.PlayEffect(SoundEffect.WingFlap);
                }
                if (Age >= _lasts)
                {
                    (X, Y) = Carried(floor, X, Y);
                    Do(Does.Hangs, size == 2 ? 32 : 26);
                    Game.Sound.PlayEffect(SoundEffect.EnemyAlert);
                }
                break;
            case Does.Hangs when Age >= _lasts:
                Do(Does.Falls, 12);
                Game.Sound.PlayEffect(SoundEffect.Fall);
                break;
            case Does.Falls:
                Z = 40 * (1 - Age / 12f * (Age / 12f));
                if (Age >= _lasts)
                {
                    Z = 0;
                    _dropsDone++;
                    Do(Does.Lands, 38);
                    Game.Sound.PlayEffect(SoundEffect.HammerPound);
                    Game.Sound.PlayEffect(SoundEffect.Quake);
                    for (int k = 0; k < 12; k++)
                    {
                        float way = k * MathF.Tau / 12;
                        Motes.Add(X + 26 * MathF.Cos(way), Y + 9 * MathF.Sin(way), 2, 1.9f * MathF.Cos(way), 1.2f * MathF.Sin(way), .5f, 26, 7, 0xffd8d4e0, 0xff8c8498);
                    }
                }
                break;
            case Does.Lands:
                if (Age < 5 && !IsAtTheStairs(floor) && InTheRing(feet.X, feet.Y))
                {
                    Strike(floor, X, Y - 4, 60, 40);
                }
                if (Age >= _lasts)
                {
                    if (_dropsDone < _drops)
                    {
                        Rise();
                    }
                    else
                    {
                        Pant();
                    }
                }
                break;
        }
    }

    /// Where the floor shakes when he comes down: as wide as the red ring that was there before.
    private (int Wide, int High) Ring => Size == 2 ? (52, 32) : (42, 26);

    private bool InTheRing(float x, float y)
    {
        var (wide, high) = Ring;
        float dx = (x - X) / wide, dy = (y - Y) / high;
        return dx * dx + dy * dy < 1;
    }

    private void Pant()
    {
        Hits = 0;
        Do(Does.Pants, Size == 0 ? 84 : 112);
        Game.Sound.PlayEffect(SoundEffect.Thud);
    }

    // thin again and quick again: as a swarm straight through the place where Link is, a line shows it first
    private void Aim((int X, int Y) feet)
    {
        Do(Does.Aims, 27);
        (_fromX, _fromY) = (X, Y);
        float far = Math.Max(1, FightTools.Far(X, Y, feet.X, feet.Y));
        (_dx, _dy) = ((feet.X - X) / far, (feet.Y - Y) / far);
        _flip = _dx < 0;
        Game.Sound.PlayEffect(SoundEffect.SwordShine);
    }

    private const float Rush = 5f;

    private void Dart(Floor floor, (int X, int Y) feet)
    {
        if (_does == Does.Aims)
        {
            if (Age >= _lasts)
            {
                // so far along his line as there is floor to stand on
                int most = 0;
                for (int step = 8; step < 260; step += 4)
                {
                    float x = _fromX + _dx * step, y = _fromY + _dy * step;
                    if (x is < 112 or > 400 || y is < 236 or > 450)
                    {
                        break;
                    }
                    most = FightTools.IsFloor(floor, x - 12, y) && FightTools.IsFloor(floor, x + 12, y) ? step : most;
                }
                Do(Does.Darts, Math.Max(6, (int)(most / Rush)));
                Game.Sound.PlayEffect(SoundEffect.Swish);
            }
            return;
        }
        (X, Y) = (X + _dx * Rush, Y + _dy * Rush);
        if (BossArt.Meets(floor, X, Y - 6, 8, 6))
        {
            Burn(floor);   // (small bats: no push)
        }
        if (Age < _lasts)
        {
            return;
        }
        if (++_dropsDone < _drops)
        {
            if (_dropsDone % 2 == 1)
            {
                AddBill(X, Y - 10, X, Math.Max(216, Y - 40), 48);   // (one that he leaves behind)
            }
            Aim(feet);
        }
        else
        {
            (X, Y) = Carried(floor, X, Y);
            Pant();
        }
    }

    // ---- coins

    private void Spill(int count)
    {
        Game.Sound.PlayEffect(SoundEffect.RupeeCounter);
        for (int k = 0; k < count; k++)
        {
            float way = (k + Dice.NextSingle() * .6f) * MathF.Tau / count;
            _coins.Add(new Coin { X = X, Y = Y - 2, Z = 22, Dx = 1.1f * MathF.Cos(way), Dy = .8f * MathF.Sin(way), Dz = 2.4f, Kind = Dice.Next(3) });
        }
    }

    // when he has his breath again he wants back what still lies there
    private void CallBack()
    {
        int back = 0;
        foreach (var coin in _coins.Where(c => !c.Back))
        {
            coin.Back = true;
            coin.Age = 0;
            back++;
        }
        if (back > 0)
        {
            Says(back > 3 ? "Interest!" : "Every bit counts.", 84, 70);
        }
    }

    private void Coins(Floor floor, (int X, int Y) feet)
    {
        for (int k = _coins.Count - 1; k >= 0; k--)
        {
            var coin = _coins[k];
            coin.Age++;
            if (coin.Back)
            {
                float far = Math.Max(1, FightTools.Far(coin.X, coin.Y - coin.Z, X, Y - Z - 26)), pull = Math.Min(5, .4f + coin.Age * .09f);
                coin.X += (X - coin.X) / far * pull + coin.Dx * Math.Max(0, 1 - coin.Age / 20f);
                coin.Y += (Y - Z - 26 - coin.Y + coin.Z) / far * pull;
                if (far < 9)
                {
                    _coins.RemoveAt(k);
                    _meal += _does == Does.Takes ? 0 : 1;
                }
                continue;
            }
            (coin.X, coin.Y, coin.Z, coin.Dz) = (coin.X + coin.Dx, coin.Y + coin.Dy, coin.Z + coin.Dz, coin.Dz - .14f);
            if (coin.Z <= 0)
            {
                (coin.Z, coin.Dz) = (0, Math.Max(0, -coin.Dz * .5f - .3f));
                (coin.Dx, coin.Dy) = coin.Dz == 0 ? (0, 0) : (coin.Dx * .7f, coin.Dy * .7f);
                if (!FightTools.IsFloor(floor, coin.X, coin.Y))
                {
                    _coins.RemoveAt(k);   // (over the edge; he has it in his books all the same, and so it comes back)
                    continue;
                }
            }
            if (coin.Age > 24 && FightTools.Far(coin.X, coin.Y, feet.X, feet.Y - 4) < 15)
            {
                _coins.RemoveAt(k);
                int back = Refund(_share);
                Game.Sound.PlayEffect(SoundEffect.RupeePickup);
                if (back > 0)
                {
                    Tower.Now.Part<Numbers>().Show("+" + back, Numbers.Green, Game.Link.X + 8, Game.Link.Y - 8);
                }
            }
        }
    }

    // ---- small things

    // something burning or falling meets Link: no push
    private static void Burn(Floor floor)
    {
        if (Game.Link.Blinking == 0 && !IsAtTheStairs(floor))
        {
            Game.Link.Damage(8);   // (Foes says how much it is on this floor)
        }
    }

    private void Scraps(float x, float y, int count)
    {
        for (int k = 0; k < count; k++)
        {
            Motes.Add(x + Dice.Next(-8, 9), y + 20, 14 + Dice.Next(18), Dice.NextSingle() * 2.4f - 1.2f, Dice.NextSingle() - .5f, 1 + Dice.NextSingle(), 50, 4, 0xffecf8fc, 0xffc4ccd4, true);
        }
    }

    // ---- his end: it all adds up

    private float _loopX, _loopY;

    protected override bool Dies(Floor floor)
    {
        if (Age == 0)
        {
            ClearItems();
            _copies.Clear();
            _forms.Clear();
            _coins.Clear();
            Z = 0;
            (_fromX, _fromY) = (X, Y);
            (_loopX, _loopY) = Carried(floor, X + (X < 256 ? 62 : -62), Y - 6, 26);
            Says("It adds up. It ALL adds up.", 84, 66);
        }
        if (Age == 44)
        {
            Game.Sound.PlayEffect(SoundEffect.Warp);
        }
        if (Age == 72)
        {
            Says("A loophole?! I closed those!", 84, 60);
        }
        if (Age is > 60 and < 150 && Age % 3 == 0)
        {
            // all paper goes first
            float x = X + Dice.Next(-40, 41), y = Y + Dice.Next(-10, 11);
            Motes.Add(x, y, 20, (_loopX - x) / 26, (_loopY - y) / 26, .8f, 26, 5, 0xffecf8fc, 0xff80d8ff);
        }
        if (Age is > 90 and <= 140)
        {
            float t = (Age - 90) / 50f;
            (X, Y) = (_fromX + (_loopX - _fromX) * t * t, _fromY + (_loopY + 1 - _fromY) * t * t);
        }
        if (Age > 140)
        {
            Z = Math.Min(28, (Age - 140) * 1.2f);
        }
        if (Age == 168)
        {
            Game.Sound.PlayEffect(SoundEffect.Pop);
            (X, Y, Z) = (_loopX, _loopY, 0);
        }
        if (Age == 232)
        {
            int back = Refund();
            Game.Sound.PlayEffect(SoundEffect.ItemGet);
            Tower.Now.Part<Numbers>().Show(back > 0 ? "+" + back : "PAID", Numbers.Green, Game.Link.X + 8, Game.Link.Y - 8);
            Tower.Now.Announce("The audit is closed. He found no fault with you, and one with himself.");
        }
        return Age >= 240;
    }
}
