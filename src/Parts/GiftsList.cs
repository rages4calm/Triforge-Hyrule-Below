using Triforge.Api;

namespace HyruleBelow;

/// Which gifts there are, when three of them are offered, what he owns.
internal sealed partial class Gifts
{
    public const string Chosen = "gifts.chosen";

    private static readonly Card[] s_all =
    [
        new("wide", "WIDE CUT", ["EVERY THIRD", "CUT GOES", "ALL ROUND"], "cut"),
        new("beam", "SWORD BEAM", ["ALWAYS.", "EVEN WHEN", "IT HURTS."], "cut"),
        new("spin", "WHIRL", ["WALK WHILE", "YOU SPIN"], "cut"),
        new("push", "BIG PUSH", ["CUTS PUSH", "TWICE AS FAR"], "cut"),
        new("dash", "NO BRAKES", ["DASH RIGHT", "THROUGH FOES"], "dash"),
        new("catch", "NOT TODAY", ["ONE THROW", "PER FLOOR", "IS FORGIVEN"], "cut"),
        new("decoy", "DECOY", ["WHEN HURT,", "FOES CHASE", "A COPY"], "cut"),
    ];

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
        if (IsOffering)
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
        _wait = due ? _wait + 1 : 0;
        // (a garden grows first, and what the boss left behind comes first)
        if (_wait > (floor.Kind == FloorKind.Boss ? 150 : 60) && Game.Link.State == LinkState.Ground && Game.Link.SwordFrames == 0 && !Game.Link.IsDashing && _hop == 0
            && !Tower.Part<Garden>().IsBusy && !Tower.Part<Prizes>().IsBusy && !Tower.Part<Voice>().IsSpeaking)
        {
            _wait = 0;
            OfferHere(floor);
        }
    }

    /// Three different gifts of this floor's own choice.
    public void OfferHere(Floor floor)
    {
        var chance = floor.Random("gifts");
        // new ones first; a second time only what he has once
        var left = s_all.Where(card => !Has(card.Id)).ToList();
        var again = s_all.Where(card => Count(card.Id) == 1).Select(card => card with { Lines = ["THE SAME", "AGAIN, BUT", "STRONGER"] }).ToList();
        var cards = new List<Card>();
        while (cards.Count < 3 && left.Count + again.Count > 0)
        {
            var from = left.Count > 0 ? left : again;
            var card = chance.Of(from);
            from.Remove(card);
            cards.Add(card);
        }
        if (cards.Count == 0)
        {
            floor.Record.Notes[Chosen] = 1;
            return;
        }
        Offer(cards.ToArray(), card =>
        {
            floor.Record.Notes[Chosen] = 1;
            Give(card.Id);
            Burst(Game.Link.X + 8, Game.Link.Y + 10, 14, 2.2f);
            Tower.Part<Numbers>().Show(card.Title, Numbers.Gold, Game.Link.X + 8, Game.Link.Y - 14);
        });
    }

    public override void Hit(Sprite target, DamageArgs blow) => Pushed(target, blow);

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
