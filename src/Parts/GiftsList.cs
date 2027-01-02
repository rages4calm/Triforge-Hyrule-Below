using Triforge.Api;

namespace HyruleBelow;

/// Which gifts there are, when three of them are offered, what he owns.
internal sealed partial class Gifts
{
    public const string Chosen = "gifts.chosen";

    /// How many he has paid for in a garden and not chosen yet (Climb.Notes).
    public const string Owed = "gifts.owed";

    /// A gift can be taken so often, each time it is stronger.
    public const int Most = 3;

    private static readonly Card[] s_all =
    [
        new("wide", "WIDE CUT", ["EVERY THIRD", "CUT GOES", "ALL ROUND"], "cut"),
        new("beam", "SWORD BEAM", ["ALWAYS.", "EVEN WHEN", "IT HURTS."], "cut"),
        new("spin", "WHIRL", ["WALK WHILE", "YOU SPIN"], "cut"),
        new("push", "BIG PUSH", ["CUTS PUSH", "TWICE AS FAR"], "cut"),
        new("dash", "NO BRAKES", ["DASH RIGHT", "THROUGH FOES"], "dash"),
        new("catch", "NOT TODAY", ["ONE THROW", "PER FLOOR", "IS FORGIVEN"], "cut"),
        new("decoy", "DECOY", ["WHEN HURT,", "FOES CHASE", "A COPY"], "cut"),
        new("orbit", "NIGHT LIGHT", ["A LIGHT RUNS", "ROUND YOU AND", "BURNS FOES"], "cut"),
        new("boom", "LOUD EXIT", ["BEATEN FOES", "GO OFF WITH", "A BANG"], "cut"),
        new("frost", "COLD STEEL", ["EVERY FIFTH", "HIT FREEZES", "A FOE"], "cut"),
        new("anger", "BAD MOOD", ["FEW HEARTS?", "YOU HIT MUCH", "HARDER"], "cut"),
        new("magnet", "MAGNET", ["COINS AND", "HEARTS COME", "TO YOU"], "cut"),
        new("breath", "DEEP BREATH", ["YOUR MAGIC", "COMES BACK", "BY ITSELF"], "cut"),
        new("ears", "GOOD EARS", ["HINTS COME", "THREE TIMES", "AS FAST"], "cut"),
        new("pass", "BACKSTAGE PASS", ["SKIP ONE", "RIDDLE, KEEP", "THE PRIZE"], "cut"),
        new("proud", "SHOW-OFF", ["SOLVE STUFF,", "HIT HARDER.", "UNTIL HURT"], "cut"),
        new("guard", "BODYGUARD", ["IT IS A", "CHICKEN. IT", "IS ANGRY"], "cut"),
        new("leech", "SECOND HELPING", ["EVERY TENTH", "FOE GIVES", "A HEART"], "cut"),
    ];

    // what the second and the third one of it add
    private static readonly Dictionary<string, (string[] Two, string[] Three)> s_more = new()
    {
        ["wide"] = (["THE WAVE", "GOES WIDER"], ["THE WAVE GOES", "WIDER STILL"]),
        ["beam"] = (["THE BEAM", "CUTS DEEPER"], ["THE BEAM IS", "AS GOOD AS", "A CUT"]),
        ["spin"] = (["THE SPIN IS", "READY SOONER"], ["THE SPIN IS", "READY AT ONCE"]),
        ["push"] = (["THEY FLY", "EVEN FARTHER"], ["THEY FLY OUT", "OF SIGHT"]),
        ["dash"] = (["YOU SWEEP", "MORE FOES", "ASIDE"], ["NOBODY STAYS", "IN YOUR WAY"]),
        ["catch"] = (["TWO THROWS", "PER FLOOR"], ["THREE THROWS", "PER FLOOR"]),
        ["decoy"] = (["THE COPY", "STAYS LONGER"], ["THE COPY STAYS", "LONGER STILL"]),
        ["orbit"] = (["TWO LIGHTS"], ["THREE LIGHTS"]),
        ["boom"] = (["A BIGGER", "BANG"], ["THE BIGGEST", "BANG"]),
        ["frost"] = (["EVERY FOURTH", "HIT, AND", "FOR LONGER"], ["EVERY THIRD", "HIT, AND", "FOR LONGER"]),
        ["anger"] = (["AN EVEN WORSE", "MOOD"], ["THE WORST", "MOOD OF ALL"]),
        ["magnet"] = (["IT PULLS FROM", "FARTHER AWAY"], ["IT PULLS FROM", "EVERYWHERE"]),
        ["breath"] = (["MAGIC COMES", "BACK FASTER"], ["MAGIC COMES", "BACK FASTER", "STILL"]),
        ["ears"] = (["HINTS COME", "FIVE TIMES", "AS FAST"], ["YOU HEAR THEM", "ALMOST AT", "ONCE"]),
        ["pass"] = (["TWO RIDDLES", "IN EVERY", "TEN FLOORS"], ["THREE RIDDLES", "IN EVERY", "TEN FLOORS"]),
        ["proud"] = (["EVEN HARDER.", "EVEN PROUDER"], ["NOBODY CAN", "STAND YOU"]),
        ["guard"] = (["TWO CHICKENS"], ["THREE", "CHICKENS. YOU", "WERE WARNED"]),
        ["leech"] = (["EVERY EIGHTH", "FOE GIVES", "A HEART"], ["EVERY SIXTH", "FOE GIVES", "A HEART"]),
    };

    private readonly List<string> _owned = new();
    private int _wait;

    /// The gifts he owns, in the order he took them, each once. (Count says how often he took it.)
    public IReadOnlyList<string> Owned
    {
        get
        {
            var gifts = Tower.Climb?.Gifts;
            int count = gifts == null ? 0 : gifts.Distinct().Count();
            if (_owned.Count != count)
            {
                _owned.Clear();
                _owned.AddRange(gifts?.Distinct() ?? []);
            }
            return _owned;
        }
    }

    /// For the tests.
    public static Card CardOf(string id) => s_all.First(card => card.Id == id);

    /// He has it from now on.
    public void Give(string id)
    {
        Tower.Climb.Gifts.Add(id);
        Apply();
        Tower.SaveSoon();
        Tower.Say($"gift: {id} ({Count(id)})");
    }

    public override void Frame(Floor floor)
    {
        if (IsOffering || Landlord.Is)   // (in his own house nobody is given anything)
        {
            return;
        }
        if (_wait > 0 || _now == null || Has("decoy") && Tower.Frame % 3 == 0 && Game.Link.Blinking == 0)
        {
            _now = Game.Link.Picture() ?? _now;   // (the first time it is asked for, there is none yet)
        }
        Record();
        Effects(floor);
        bool due = (floor.Kind is FloorKind.Captain or FloorKind.Boss && floor.Record.Open || floor.Kind == FloorKind.Garden && floor.LinkAt.Y > 220) && !floor.Record.Notes.ContainsKey(Chosen);
        bool owed = !due && Tower.Climb.Notes.GetValueOrDefault(Owed) > 0;   // (paid for: also on another floor, if he left too soon)
        due |= owed;
        _wait = due ? _wait + 1 : 0;
        // (a garden grows first, and what the boss left behind comes first)
        if (_wait > (owed ? 24 : floor.Kind == FloorKind.Boss ? 150 : 60) && Game.Link.State == LinkState.Ground && Game.Link.SwordFrames == 0 && !Game.Link.IsDashing && Array.TrueForAll(_all, one => one.Hop == 0)
            && !Tower.Part<Garden>().IsBusy && !Tower.Part<Prizes>().IsBusy && !Tower.Part<Voice>().IsSpeaking)
        {
            _wait = 0;
            OfferHere(floor, owed);
        }
    }

    /// Three different gifts of this floor's own choice.
    public void OfferHere(Floor floor, bool bought = false)
    {
        int number = Tower.Climb.Gifts.Count;
        var chance = floor.Random(bought ? "gifts" + number : "gifts");
        // two he has not and a stronger one of what he has: he can go for many or for a few good ones
        var left = s_all.Where(card => !Has(card.Id) && PerkCards.Comes(card.Id)).ToList();
        var again = s_all.Where(card => Count(card.Id) is > 0 and < Most).Select(card => card with { Lines = Count(card.Id) == 1 ? s_more[card.Id].Two : s_more[card.Id].Three }).ToList();
        var cards = new List<Card>();
        while (cards.Count < 3 && left.Count + again.Count > 0)
        {
            var from = left.Count == 0 || cards.Count == 2 && again.Count > 0 ? again : left;
            var card = chance.Of(from);
            from.Remove(card);
            cards.Add(card);
        }
        if (DayTower.Is)
        {
            // (the same three for everybody; what he has already is offered as the stronger one)
            cards = DayTower.Cards(floor, bought, s_all, Count).ConvertAll(card => Count(card.Id) == 0 ? card : card with { Lines = Count(card.Id) == 1 ? s_more[card.Id].Two : s_more[card.Id].Three });
        }
        if (cards.Count == 0)
        {
            Done();
            if (bought)
            {
                Game.Link.Rupees += 300;
                Tower.Announce("You have every gift three times. Here is your money.");
            }
            return;
        }
        Offer(cards.ToArray(), card =>
        {
            Done();
            Give(card.Id);
            Burst(Game.Link.X + 8, Game.Link.Y + 10, 14, 2.2f);
            Tower.Part<Numbers>().Show(card.Title, Numbers.Gold, Game.Link.X + 8, Game.Link.Y - 14);
        });

        void Done()
        {
            if (bought)
            {
                DayTower.Took(bought);
                Tower.Climb.Notes[Owed] = Math.Max(0, Tower.Climb.Notes.GetValueOrDefault(Owed) - 1);
            }
            else
            {
                floor.Record.Notes[Chosen] = 1;
            }
        }
    }

    public override void Hit(Sprite target, DamageArgs blow)
    {
        Pushed(target, blow);
        Chill(target, blow);
    }

    public override void Beaten(Sprite foe, Floor floor, bool pushed)
    {
        Bang(foe, pushed);
        Feed(foe);
    }

    public override void Hurt(DamageArgs blow)
    {
        if (_hop > 0 || _dashed && blow.Attacker != null)
        {
            blow.Cancel = true;
            return;
        }
        if (Has("decoy") && !blow.Cancel && blow.Amount > 0 && blow.Amount < Game.Memory.link_health_current)
        {
            LeaveCopy();
        }
    }

    public override void Leave(Floor floor, Way way) => Calm();

    // ---- Link's own cuts and steps, taken down while he makes them

    private List<ActorPicture> _taking;
    private string _takingAs;

    private void Record()
    {
        var link = Game.Link;
        bool cut = link.SwordFrames is > 0 and < 9 && link.State == LinkState.Ground && link.Blinking == 0;
        string name = cut ? "cut." + link.Facing : link.IsWalking && link.SwordFrames == 0 && link.Blinking == 0 && !link.IsDashing ? "walk." + link.Facing : null;
        if (_taking != null && name != _takingAs)
        {
            if (_taking.Count >= (_takingAs[0] == 'c' ? 8 : 6))
            {
                Moves[_takingAs] = _taking;
            }
            _taking = null;
        }
        if (name == null || Moves.ContainsKey(name))
        {
            return;
        }
        (_taking, _takingAs) = (_taking ?? new List<ActorPicture>(), name);
        if (_taking.Count < 32 && link.Picture() is { } look)
        {
            _taking.Add(look);
        }
        if (_taking.Count == 32)
        {
            Moves[name] = _taking;
            _taking = null;
        }
    }
}
