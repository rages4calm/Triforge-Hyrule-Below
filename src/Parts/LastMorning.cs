using Triforge.Api;

namespace HyruleBelow;

/// After the last fight the roof is quiet: morning, a little music, the chicken. There are three ways down, the same as in
/// the night before the climb: he hits the chicken, he walks over the edge, or he waits until somebody loses patience. All
/// lead into the GreatFall, and this time the names ride along. The tower is won when he is in the air.
internal sealed class LastMorning : Part
{
    public override bool OnlyInHundred => true;

    private const int Thanks = 46, Asks = 210, Patience = 900, Silence = 84, TheEnd = 250;

    private Wardrobe _looks;
    private Chickens _chickens;
    private int _at, _calm, _held, _hitAt, _end;
    private bool _comes, _leaving;
    private IDisposable _reading;
    private static ModImage s_end;

    public override bool OnStage => true;

    /// The scene has the tower for itself, from the light on until he has landed.
    public bool IsOn { get; private set; }

    /// The roof's end is over: with what is needed for the way down.
    public void Comes(Wardrobe looks, Chickens chickens)
    {
        (_looks, _chickens, _comes, IsOn) = (looks, chickens, true, true);
    }

    public override void Begin(bool resumed)
    {
        Forget();
        _reading = Crew.Listen((input, _, _) =>
        {
            if (IsOn && Tower.Stage)
            {
                const Buttons his = Buttons.Up | Buttons.Down | Buttons.Left | Buttons.Right | Buttons.B;
                input.Held &= _hitAt < 0 && !_leaving && !_comes && Tower.Here != null ? his : Buttons.None;
            }
        });
    }

    public override void End()
    {
        _reading?.Dispose();
        _reading = null;
        if (IsOn)
        {
            Game.Link.Pose = null;
            Opening.ShowHud(true);
        }
        Forget();
    }

    private void Forget()
    {
        _chickens?.Remove();
        (_looks, _chickens, _comes, _leaving, IsOn, _end, _hitAt) = (null, null, false, false, false, 0, -1);
    }

    public override void Arrive(Floor floor, Way way)
    {
        if (_comes)
        {
            (_comes, _leaving, _at, _calm, _held, _hitAt) = (false, false, 0, 0, 0, -1);
            Tower.Builder.WantAll();
            Opening.OpenAir(floor);
            Keepsakes.Won(Tower.Climb);
        }
        else if (!Tower.Stage && !BossRush.Is && floor.Number == 100 && (floor.Record.Open || floor.Record.Wounds >= LastFight.All))
        {
            Tower.Ride(new LastLight());   // (won already: the same morning again)
        }
        else if (IsOn && way == Way.Dive)
        {
            Tower.Builder.WantNear();
            Opening.ShowHud(true);
            Forget();
            _end = TheEnd;
        }
    }

    public override void Hit(Sprite target, DamageArgs blow)
    {
        if (IsOn && _chickens?.Is(target) == true)
        {
            _chickens.Hit(blow);
            if (_hitAt < 0)
            {
                _hitAt = _at;
            }
        }
    }

    public override void Frame(Floor floor)
    {
        if (!IsOn || !Tower.Stage || _looks == null)
        {
            return;
        }
        _at++;
        _chickens.Stand();
        Tower.Part<Outside>().Instead = (0, .45f, 0);
        if (_at == Thanks)
        {
            Tower.Announce("Thank you for climbing.");
        }
        if (_at == Asks && _hitAt < 0)
        {
            Tower.Announce("Going down?");
        }
        if (_leaving)
        {
            return;
        }
        _held = (Tower.HeldByAny & Buttons.A) != 0 ? _held + 1 : 0;
        var (x, y) = floor.LinkAt;
        var walks = Crew.IsMany && _hitAt < 0 ? Company.OverTheEdge(floor) : null;
        _calm += _hitAt < 0 && y > 216 ? 1 : 0;   // (in the hall nobody can push him down)
        if ((Tower.PressedByAny & Buttons.Start) != 0 || _held > 24)
        {
            Leave(GreatFall.Start_.Skipped);
        }
        else if (_hitAt >= 0)
        {
            if (_at > _hitAt + Silence)
            {
                Leave(GreatFall.Start_.Chickens);
            }
        }
        else if (Crew.IsMany ? walks != null : Opening.InTheAir(floor, x, y))
        {
            Crew.As(walks, () => Leave(GreatFall.Start_.Walked));
        }
        else if (_calm > Patience)
        {
            Leave(GreatFall.Start_.Shoved);
        }
    }

    private void Leave(GreatFall.Start_ how)
    {
        _leaving = Tower.Ride(new GreatFall(how, _looks, _chickens, true));
    }

    // when he stands in the yard again
    public override void Always()
    {
        if (_end <= 0 || Tower.Here is not { Number: 0 })
        {
            _end = 0;
            return;
        }
        _end--;
        var words = TheEndPicture;
        int away = Math.Max(0, 24 - _end);
        if (Crew.IsMany)
        {
            Machine.InFront(words, 128 - words.Width / 2, 40 - away * 4);
            return;
        }
        Game.Graphics.DrawScreenInFront(words, 128 - words.Width / 2, 40 - away * 4);
    }

    /// The two last words, large, with a dark rim.
    public static ModImage TheEndPicture => s_end ??= Names.Picture("THE END", Numbers.Gold, 2);
}
