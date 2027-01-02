using Triforge.Api;

namespace HyruleBelow;

/// Three guards, one key, and not all of them tell the truth. What they say always has exactly one answer.
internal sealed class LiarsRiddle : Riddle
{
    private static readonly string[] s_names = ["Bob", "Rob", "Kevin"];
    private static readonly SpriteId[] s_looks = [SpriteId.GreenSwordSoldier, SpriteId.BlueSwordSoldier, SpriteId.RedSpearSoldier];
    private static readonly string[] s_gifts = ["This is a fish.", "It's a button. Not that kind.", "It's my lunch. Give it back.", "A used napkin. Enjoy.", "Another fish.", "It's a drawing of a key."];

    private int _key, _honest, _made, _wrong, _wait;
    private string[] _says = ["", "", ""];
    private readonly bool[] _held = new bool[Crew.Most];

    public override string Hello => _honest == 1 ? "One of these three has the key. Only one of them tells the truth." : "One of these three has the key. Two of them tell the truth.";
    public override string Help => "Walk up to each guard and read. Then ask yourself who can be right.";
    public override string More => $"I should not say this. It is not {s_names[Enumerable.Range(0, 3).First(k => k != _key)]}.";
    public override string Bravo => Slips == 0 ? "They have never been so embarrassed." : null;

    public override void Start()
    {
        Count = Hard switch { 0 => 1, 1 or 2 => 2, _ => 3 };
        Make();
    }

    // a statement: 0 I have it, 1 I don't, 2+n: n has it, 5+n: n does not have it, 8+n: n lies
    private static bool True(int what, int who, int key, bool[] honest) => what switch
    {
        0 => key == who, 1 => key != who, < 5 => key == what - 2, < 8 => key != what - 5, _ => !honest[what - 8],
    };

    private void Make()
    {
        var r = Floor.Random("liars" + _made++);
        _honest = Hard == 0 || r.Chance(50) ? 1 : 2;
        while (true)
        {
            var says = new int[3];
            for (int i = 0; i < 3; i++)
            {
                int other = (i + 1 + r.Below(2)) % 3;
                says[i] = r.Below(Hard == 0 ? 4 : 5) switch { 0 => 0, 1 => 1, 2 => 2 + other, 3 => 5 + other, _ => 8 + other };
            }
            int keys = 0, ways = 0, found = 0;
            for (int key = 0; key < 3; key++)
            {
                bool any = false;
                for (int m = 0; m < 8; m++)
                {
                    bool[] honest = [(m & 1) != 0, (m & 2) != 0, (m & 4) != 0];
                    if (honest.Count(h => h) == _honest && Enumerable.Range(0, 3).All(i => honest[i] == True(says[i], i, key, honest)))
                    {
                        any = true;
                        ways++;
                    }
                }
                if (any)
                {
                    keys++;
                    found = key;
                }
            }
            if (keys == 1 && ways == 1 && says.Distinct().Count() == 3)
            {
                _key = found;
                _says = says.Select(w => w switch
                {
                    0 => "I have the key.", 1 => "I don't have it.", < 5 => $"{s_names[w - 2]} has it.", < 8 => $"{s_names[w - 5]} doesn't have it.", _ => $"{s_names[w - 8]} is lying.",
                }).ToArray();
                return;
            }
        }
    }

    private static float X(int k) => 184 + 72 * k;

    protected override void Work()
    {
        if (_wait > 0)
        {
            if (--_wait == 0 && Done < Count)
            {
                Make();
                Tower.Announce(_honest == 1 ? "New shift. One tells the truth." : "New shift. Two tell the truth.");
            }
            return;
        }
        Everybody(Ask);
    }

    // who stands before one of them hears what he says, and may ask for the key
    private void Ask()
    {
        ref bool was = ref _held[Crew.Now];
        for (int k = 0; k < 3 && _wait == 0; k++)
        {
            if (!In(X(k) - 22, 214, 44, 34))
            {
                continue;
            }
            Tower.Part<Riddles>().Asks = true;
            Say(_says[k], X(k), 188, 3);
            Say("A: Hand it over", X(k), 262, 3, Numbers.Gold);
            bool held = (Tower.Pressed & Buttons.A) != 0;
            if (!held || was)
            {
                was = held;
                return;
            }
            was = true;
            if (k == _key)
            {
                Done++;
                Say("Fine. Take it.", X(k), 188, 100, Numbers.Gold);
                Game.Sound.PlayEffect(SoundEffect.KeyPickup);
            }
            else
            {
                Slip();
                Say(s_gifts[_wrong++ % s_gifts.Length], X(k), 188, 120);
            }
            _wait = 125;
            return;
        }
        was = false;
    }

    public override void Draw(bool here)
    {
        for (int k = 0; k < 3; k++)
        {
            Put(RiddleArt.Slab(k == 2 ? 48 : 34, 22, 0x6c6478), X(k) - (k == 2 ? 24 : 17), 222);
            Stand(RiddleArt.Creature(s_looks[k], 0, 2), X(k), 216);
            Put(new[] { s_a, s_b, s_c }[k], X(k) - new[] { s_a, s_b, s_c }[k].W / 2, 228);
        }
    }

    private static readonly Pic s_a = Name(0), s_b = Name(1), s_c = Name(2);

    private static Pic Name(int k)
    {
        var words = Numbers.Words(s_names[k], Numbers.White);
        return new Pic(words.Width, words.Height, words.GetPixels());
    }

#if LAB
    public override int Play(Func<float, float, Func<int, int, bool>, int> walk)
        => _wait > 0 ? 0 : In(X(_key) - 10, 226, 20, 18) ? _held[0] ? 0 : (int)Buttons.A : walk(X(_key), 236, null);
#endif
}
