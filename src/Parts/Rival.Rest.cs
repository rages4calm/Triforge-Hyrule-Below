using Triforge.Api;

namespace HyruleBelow;

/// In the gardens they have tea. There one can talk to them, and four times they want a race to the next garden's floor.
/// Once the tower is won they stand on the lawn.
internal sealed partial class Rival
{
    private const int Rope = 130;              // so many frames down from a cloud
    private const string Asked = "rival.asked", Offered = "rival.offered", Comforted = "rival.comforted";

    // room pixels: beside the great tree, where nobody else stands; on the lawn beside the path
    private static readonly (int X, int Y) s_tea = (314, 340), s_lawn = (298, 372);
    private static readonly int[] s_races = [10, 30, 50, 70];

    private int _seat;     // 1: on the way down the rope, 2: there
    private int _comes;    // frames until then

    private static bool IsWon => Tower.Climb.Floors.TryGetValue(100, out var roof) && (roof.Open || roof.Wounds >= LastFight.All);

    private void ArriveToRest(Floor floor, Way way)
    {
        int n = floor.Number;
        if (n == 0)
        {
            if (IsWon)
            {
                (_meet, _comes, (_x, _y)) = (Meet.Lawn, 280, s_lawn);   // (after the last two words)
            }
            return;
        }
        bool comforts = false;
        if (way == Way.Loss && Note(Top) > n && Note(Race) == 0 && Note(Known) > 0)
        {
            int times = Notes[Comforted] = Note(Comforted) + 1;
            comforts = times is 1 or 3 or 6 or 10;
        }
        if (Note(Top) == n || comforts)
        {
            (_meet, (_x, _y)) = (Meet.Rests, s_tea);
            // (there already; on a boss's floor they come when it is a garden)
            (_seat, _comes) = Garden.StandsOn(floor) ? (2, 0) : (0, 150);
            _which = comforts ? 1 : 0;
            if (_seat == 2)
            {
                Sits(floor);
            }
        }
    }

    private void Sits(Floor floor)
    {
        _seat = 2;
        _age = 0;
        if (Note(Race) == 0)
        {
            Notes[At] = floor.Number * Mille + 500;
        }
        if (Note(Result) == 2)
        {
            Do("gloat", 200);
        }
    }

    private void Rests(Floor floor)
    {
        if (_seat == 0)
        {
            if (_meet == Meet.Rests && !Garden.StandsOn(floor) || Quiet.IsBusy() || --_comes > 0)
            {
                return;
            }
            _seat = 1;
            _age = 0;
        }
        if (_seat == 1)
        {
            if (_meet == Meet.Lawn || _age >= Rope)
            {
                Sits(floor);
                Game.Sound.PlayEffect(SoundEffect.Land);
            }
            return;
        }
        _right = From(floor, _x, _y).X > 0;
        if (_act == "eat")
        {
            return;
        }
        if (IsStruck(floor))
        {
            return;
        }
        if (_which == 1 && _text == null && _age is > 60 and < 70)
        {
            Say(Next("comforts", RivalLines.Comforts));
            _age = 70;
            return;
        }
        if (!IsClose(floor, _x, _y, 32, 28) || !Asks(floor, _phase == 1 ? "Deal" : "Talk", 60))
        {
            return;
        }
        Say(_meet == Meet.Lawn ? Tale("lawn", RivalLines.Lawn, 0) : Answer(floor));
        Tower.SaveSoon();
    }

    private string Answer(Floor floor)
    {
        int n = floor.Number;
        if (Note(Result) is > 0 and var result)
        {
            Notes[Result] = 0;
            int race = Math.Clamp(n / 20 - 1, 0, 3);
            return result == 2 ? RivalLines.Won[race] : Loses(floor, race);
        }
        if (_phase == 2)
        {
            _phase = 0;
            Pay(floor, 60);
            return RivalLines.Ate[1];
        }
        if (_phase == 1)
        {
            _phase = 0;
            Notes[Race] = n + 10;
            Notes[At] = n * Mille;
            Notes[Since] = Seconds;
            Notes[Spoke] = n;
            Notes[Lead] = 0;
            Tower.Say($"RIVAL: a race from {n} to {n + 10}, pace {Note(Pace)}");
            Do("gloat", 60);
            return RivalLines.Deals[Array.IndexOf(s_races, n)];
        }
        if (!IsTold("meets", RivalLines.Meets[..2]))
        {
            return Tale("meets", RivalLines.Meets, n);   // (a climb from before they came: they have not met yet)
        }
        if (Note(Debts) > Note(Paid))
        {
            int debt = Notes[Paid] = Note(Paid) + 1;
            Pay(floor, 30);
            return RivalLines.Pays[Math.Min(debt - 1, RivalLines.Pays.Length - 1)];
        }
        int asked = floor.Record.Notes[Asked] = floor.Record.Notes.GetValueOrDefault(Asked) + 1;
        if (asked >= 2 && Array.IndexOf(s_races, n) is >= 0 and var next && Note(Top) == n && Note(Race) == 0 && Notes.TryAdd(Offered + n, 1))
        {
            _phase = 1;
            return string.Format(RivalLines.Offers[next], n + 10);
        }
        return (asked % 3 == 0 ? null : State(n)) ?? Next("chats", RivalLines.Chats, n);
    }

    private string Loses(Floor floor, int race)
    {
        switch (race)
        {
            case 1 when Game.Items.Bottles.FirstOrDefault(b => b.Content == BottleContent.Empty) is { } bottle:
                bottle.Content = BottleContent.RedPotion;
                Game.Sound.PlayEffect(SoundEffect.ItemGet);
                break;
            case 1:
                Pay(floor, 60);
                return RivalLines.LostNoBottle[0];
            case 2:
                Do("eat", 150);
                _phase = 2;
                Notes[Bitten] = 1;
                break;
            default:
                Pay(floor, race == 0 ? 40 : 100);
                break;
        }
        return RivalLines.Lost[race];
    }

    // what is true now and was not said yet
    private static string State(int n)
    {
        for (int k = 0; k < RivalLines.States.Length; k++)
        {
            var (when, text) = RivalLines.States[k];
            if (Notes.ContainsKey("rival.s." + k) || !Holds(when, n, out int number))
            {
                continue;
            }
            Notes["rival.s." + k] = 1;
            return string.Format(text, number);
        }
        return null;
    }

    private static bool Holds(string when, int n, out int number)
    {
        var climb = Tower.Climb;
        var mode = Modes.Of(climb);
        number = when.StartsWith("falls") ? climb.Falls : when == "losses3" ? climb.Losses : n;
        return when switch
        {
            "desk" => HasBeaten<ReceptionFight>(n),
            "vacuum" => HasBeaten<VacuumFight>(n),
            "hen" => HasBeaten<HenFight>(n),
            "disco" => HasBeaten<DiscoFight>(n),
            "audit" => HasBeaten<AuditFight>(n),
            "breath" => mode == Mode.OneBreath,
            "hard" => mode == Mode.Hard,
            "puzzle" => mode == Mode.Puzzles,
            "walk" => mode == Mode.Walk,
            "falls0" => climb.Falls == 0 && n >= 20,
            "falls3" => climb.Falls >= 3,
            "falls9" => climb.Falls >= 9,
            "losses3" => climb.Losses >= 3,
            "pots" => Gerald.Broken >= 20,
            "umbrella" => Umbrella.Has,
            "behind" => Note(Lead) == 2,
            "ahead" => Note(Lead) == 1,
            "ninety" => n == 90,
            "kind" => Note(Kind) > 0 && n > 70,
            "last" => n == 95,
            _ => false,
        };
    }

    // the boss of this floor, just now (or any floor's, once he is gone)
    private static bool HasBeaten<T>(int n) where T : BossFight => Tower.Climb.Of(n).Open && n % 10 == 0 && Boss.Of(Tower[n]) is T;
}
