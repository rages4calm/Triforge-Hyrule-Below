namespace HyruleBelow;

/// How a visit ended.
internal enum Leaves { None, Roof, Enough, Fainted, Fell, Broke, Closing }

/// One who visits the house, and his diary: only what really happened to him. His review is made of it (Opinion.cs).
internal sealed class Visit
{
    public string Name;
    public TemperKind Kind;
    public int Color;         // PlayerColor
    public int Purse;         // what he has on him
    public int Hearts;        // eighths, at the door
    public int Tour;          // with whom he comes

    public int Frames;        // in the house
    public int Top;           // the highest floor he was on
    public int Falls, FellFrom, SameHole;   // how often; from which floor last; the same floor again
    public int Beaten, Chests, Found;       // foes; chests; rupees he found here
    public int Spent, Door;                 // all he paid, and at the door
    public int Drinks, Nights, Songs, Sits, Talks, Signs, Kept;   // Kept: the machine kept it
    public int Hurt;          // eighths of hearts, all in all
    public string HurtBy;     // who hurt him most, and how much
    public int HurtMost;
    public string FaintedBy;
    public int Waited;        // frames in which he did not know on
    public int Helped, Teased;   // by the landlord's hand
    public int Umbrella;      // 1: lent to him, 2: sold
    public bool Strikes;      // nobody was at work
    public int Stones, Stars_, Belts;   // stones that broke under him...
    public Leaves How;
    public int Floors;        // so many were open
    public int Stars;         // what he gave, and wrote
    public string Review;

    // ---- while he is here
    public string Says;       // what stands over him
    public int SaysFor;       // frames
    public string Later;      // what he wants to say, when the others are through
    public int LaterFor;      // for so long it is still worth it
    public string Said;       // the last one
    public int Quiet;         // so long he says nothing new
    public int HurtTold;
    public int Before;        // so long he has stood before a thing
    public readonly HashSet<int> Used = new();   // floor * 256 + the thing's place
    public readonly Dice Dice = new();

    public readonly Dictionary<string, int> Blows = new();
    public readonly Brain Brain;

    public Visit(TemperKind kind)
    {
        Kind = kind;
        Brain = new Brain(kind);
    }

    public Temper Temper => Temper.Of(Kind);

    public bool IsGone => How != Leaves.None;

    public void HurtOf(string who, int by)
    {
        Hurt += by;
        int all = Blows[who] = Blows.GetValueOrDefault(who) + by;
        if (all > HurtMost)
        {
            (HurtBy, HurtMost) = (who, all);
        }
    }

    public void FellOff(int floor)
    {
        Falls++;
        SameHole = floor == FellFrom ? SameHole + 1 : 0;
        FellFrom = floor;
    }

    public void Say(string words, int frames = 150)
    {
        if (words != null)
        {
            (Says, Said, SaysFor, Quiet, Later) = (words, words, frames, 420, null);
        }
    }

    /// When nobody else talks; after a while he keeps it to himself.
    public void Wants(string words)
    {
        if (words != null)
        {
            (Later, LaterFor) = (words, 360);
        }
    }

    /// Pays, if he has it.
    public bool Pays(int price)
    {
        if (Purse < price)
        {
            return false;
        }
        Purse -= price;
        Spent += price;
        return true;
    }
}
