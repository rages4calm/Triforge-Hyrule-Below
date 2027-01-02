using Triforge.Api;

namespace HyruleBelow;

/// He runs into a wall at full speed. Somebody lives behind it.
internal sealed class Occupied : Part
{
    private const string Bonks = "gags.bonks";

    private static readonly string[] s_lines =
    [
        "OCCUPIED!", "We're sleeping!", "That was the load-bearing one.", "Who is it?", "Use the door!", "My soup!", "Again?!", "It's a WALL.",
        "Mum, he's back.", "Ow. Said the wall.", "No, thank you!", "The picture fell down!", "Harder. It nearly moved.", "Left. The door is LEFT.", "We gave at the office.", "Is this about the pots?", "I just painted that!",
    ];

    private string _text;
    private int _age, _x, _y, _paper = -1, _px, _py;
    private bool _bonked;
    private IDisposable _listening;

    public override void Begin(bool resumed)
    {
        Forget();
        _listening?.Dispose();
        _listening = Game.Events.Player.Bonked.Subscribe(_ => (_bonked, With) = (true, Crew.Now));
    }

    public override void End()
    {
        Forget();
        _listening?.Dispose();
        _listening = null;
    }

    private void Forget() => (_text, _paper, _bonked) = (null, -1, false);
    public override void Leave(Floor floor, Way way) => Forget();

    protected internal override bool IsTalking => _bonked || _paper >= 0;

    public override void Frame(Floor floor)
    {
        if (_bonked)
        {
            _bonked = false;
            Bonk(floor);
        }
        if (_paper >= 0 && ++_paper == 64)
        {
            bool pays = Game.Link.Rupees >= 5;
            if (pays)
            {
                Game.Link.Rupees -= 5;
                Game.Sound.PlayEffect(SoundEffect.RupeePickup);
            }
            (_text, _age, _x, _y) = (pays ? "INVOICE: 1 WALL, 5 RUPEES" : "INVOICE: 1 WALL. YOU OWE US.", -50, floor.LinkAt.X + 8, floor.LinkAt.Y - 8);
        }
    }

    private void Bonk(Floor floor)
    {
        int n = Extras.Count(Bonks);
        var (x, y) = floor.LinkAt;
        var (dx, dy) = Game.Link.Facing switch { Facing.Up => (0, -30), Facing.Down => (0, 44), Facing.Left => (-34, -16), _ => (34, -16) };
        // (17 lines, in an order of this tower's own, each once before the first comes again)
        (_text, _age, _x, _y) = (n == 1 ? s_lines[0] : s_lines[(int)((Tower.Climb.Seed % 16 + (ulong)(n - 1) * 5) % 17)], 0, x + 8 + dx, y + 8 + dy);
        if (n % 10 == 0)
        {
            (_paper, _px, _py) = (0, x + 8 + dx / 3, y + 20 + dy / 4);
        }
    }

    public override void Always()
    {
        if (Tower.Here is not { } floor || Tower.Riding)
        {
            return;
        }
        if (_text != null)
        {
            _age++;
            int shake = _age is > 0 and < 12 ? _age / 2 % 2 * 2 - 1 : 0;
            Extras.Bubble(floor, _text, _x + shake, _y, _paper >= 64 ? Numbers.Gold : 0xffc8c0c0);
            if (_age > 95)
            {
                (_text, _paper) = (null, _paper >= 64 ? -1 : _paper);
            }
        }
        if (_paper is >= 20)
        {
            // out of a crack, and down like a leaf
            int fall = Math.Min(44, _paper - 20);
            float sway = fall < 44 ? 7 * MathF.Sin(fall * .28f) : 0;
            Game.Graphics.DrawWorldInFront(Extras.Paper, 0, floor.ToWorldX((int)(_px - 5 + sway)), floor.ToWorldY(_py - 6 - (44 - fall) / 2), 2);
        }
    }
}
