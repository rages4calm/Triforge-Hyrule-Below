using Triforge.Api;

namespace HyruleBelow;

/// A jukebox in the corner of every garden. A before it: the next record. It plays until he leaves. What it has is our own
/// songs, one record that is no good, and some of the player's own music: each garden has got hold of others.
internal sealed class Jukebox : Part
{
    private const int X = 160, Y = 230, Wide = 24, High = 34;    // in the garden's room: the free corner beside the left tree
    private const int HisOwn = 12;                               // so many of the player's files in one garden
    public const string Dud = "song:dud";

    // (two rows of 28 letters at most: the narrow picture has no room for more)
    private static readonly string[] s_lines =
    [
        "It takes no coins.|It has seen your purse.", "The bed is right there.|It knows.", "Nobody carried it up here.|Do not ask.", "The seller hums along.|Badly.",
        "Dancing is allowed|as far as the hedge.", "Best heard sitting.|There are no chairs.",
    ];

    // (what is heard is no part of the climb: not in the part's own fields, so no bug report's snapshot holds it)
    private static List<string> s_records;
    private static int s_at = -1, s_told, s_age;
    private static string s_title, s_line;

    private bool _near;
    private IDisposable _listening;

    public override void Begin(bool resumed)
    {
        Quiet();
        _near = false;
        _listening = Crew.Listen((input, _, who) =>
        {
            if (_near && Tower.Playing && IsFrom(who))
            {
                input.Held &= ~Buttons.A;
            }
        });
    }

    public override void End()
    {
        _near = false;
        _listening?.Dispose();
        _listening = null;
    }

    private static void Quiet() => (s_records, s_at, s_title, s_line) = (null, -1, null, null);

    public override void Leave(Floor floor, Way way)
    {
        Quiet();
        _near = false;
    }

    /// There is room for it (a garden with another plan would go without).
    public static bool Fits(Storey storey)
    {
        for (int k = 0; k < 12; k++)
        {
            int x = X / 8 + k % 3, y = Y / 8 + 1 + k / 3;
            if (storey.At(x, y) != Storey.Floor || storey.Solid.Contains(y * 64 + x))
            {
                return false;
            }
        }
        return true;
    }

    private static bool Stands(Floor floor) => Garden.StandsOn(floor) && Fits(floor.Storey);

    public override void Drawn(Floor floor)
    {
        if (Stands(floor))
        {
            Firm(floor);
        }
    }

    // nobody walks through it
    private static void Firm(Floor floor)
    {
        for (int k = 0; k < 12; k++)
        {
            floor.Tile((Y / 8 + 1 + k / 3) * 64 + X / 8 + k % 3, TileBehavior.Solid);
        }
    }

    /// He stands before it and looks at it: A is for the records, not for whoever stands beside it.
    public static bool IsFaced(Floor floor)
    {
        var (lx, ly) = floor.LinkAt;
        return Math.Abs(lx + 8 - X - Wide / 2) <= 16 && ly + 16 >= Y + High && ly <= Y + High + 6 && Game.Link.Facing == Facing.Up && Stands(floor);
    }

    public override (int X, int Y)? About(Floor floor) => (floor.ToWorldX(X + Wide / 2), floor.ToWorldY(Y + High + 8));

    public override void Frame(Floor floor)
    {
        _near = false;
        if (!Stands(floor))
        {
            return;
        }
        var (lx, ly) = floor.LinkAt;
        if (floor.Kind == FloorKind.Boss && Tower.Frame % 30 == 0 && (lx < X - 24 || lx > X + Wide + 8 || ly > Y + High + 8))
        {
            Firm(floor);   // (this garden has only just grown around him)
        }
        if (!IsFaced(floor) || HyruleBelow.Quiet.IsBusy())
        {
            return;
        }
        _near = true;
        With = Crew.Now;
        if ((Tower.Pressed & Buttons.A) != 0)
        {
            Game.Sound.PlayEffect(SoundEffect.Thud);   // (the same for everybody, whatever comes next)
            Next(floor);
        }
        else if (s_title == null)
        {
            Say(floor, s_at < 0 ? "A: Play something" : "A: Next record", Numbers.White, 14);
        }
    }

    private static void Next(Floor floor)
    {
        s_records ??= Stock(floor);
        s_at = s_at + 1 < s_records.Count ? s_at + 1 : -1;
        s_age = 0;
        if (s_at < 0)
        {
            (Tunes.Record, s_title, s_line) = (null, "The garden's own", "That was all it has.");
            return;
        }
        string record = s_records[s_at];
        Tunes.Record = record;
        (s_title, s_line) = ($"{s_at + 1}. {Short(Soundtrack.TitleOf(record))}", record == Dud ? "Somebody has sat on this one." : s_told % 3 == 0 ? s_lines[s_told / 3 % s_lines.Length] : null);
        s_told++;
    }

    private static string Short(string title) => title.Length <= 24 ? title : title[..22] + "...";

    // what this garden has: always the same as long as the files are
    private static List<string> Stock(Floor floor)
    {
        var dice = floor.Random("jukebox");
        var all = Soundtrack.Songs().Tracks.Select(track => track.Choice).Where(choice => choice != Dud).ToList();
        var his = Soundtrack.Files().SelectMany(source => source.Tracks).Select(track => track.Choice).ToList();
        for (int k = 0; k < HisOwn && his.Count > 0; k++)
        {
            int one = dice.Below(his.Count);
            all.Add(his[one]);
            his.RemoveAt(one);
        }
        for (int k = all.Count - 1; k > 0; k--)
        {
            int other = dice.Below(k + 1);
            (all[k], all[other]) = (all[other], all[k]);
        }
        all.Insert(Math.Min(2, all.Count), Dud);
        return all;
    }

    // ---- what is seen

    public override void Always()
    {
        if (Tower.Here is not { } floor || Tower.Riding || !Stands(floor))
        {
            return;
        }
        bool plays = s_at >= 0;
        int look = plays ? 1 + Tower.Frame / 10 % 4 : 0;
        Game.Graphics.DrawWorld(s_looks[look], 0, floor.ToWorldX(X), floor.ToWorldY(Y));   // (under everybody: nobody can get behind it)
        if (plays && s_records[s_at] != Dud)
        {
            for (int k = 0; k < 2; k++)
            {
                int age = (Tower.Frame + k * 40) % 80;
                Game.Graphics.DrawWorldInFront(s_note, 0, floor.ToWorldX(X + (k == 0 ? -4 : Wide - 2) + (int)(3 * MathF.Sin(age * .12f + k))), floor.ToWorldY(Y + 8 - age / 4), age > 60 ? 2 : 3);
            }
        }
        if (s_title != null)
        {
            Say(floor, s_title, Numbers.Gold, 14);
            var rows = s_line?.Split('|') ?? [];
            for (int k = 0; k < rows.Length; k++)
            {
                Say(floor, rows[k], Numbers.White, -2 - 14 * k);
            }
            if (++s_age > 200)
            {
                (s_title, s_line) = (null, null);
            }
        }
    }

    // (below it: above it are his hearts and rupees)
    private static void Say(Floor floor, string text, uint color, int up)
    {
        var sign = GardenArt.Sign(text, color);
        Game.Graphics.DrawWorldInFront(sign, 0, Machine.KeepIn(floor.ToWorldX(X + Wide / 2 - sign.Width / 2), sign.Width), floor.ToWorldY(Y + High + 38 - up), 3);
    }

    private static readonly ModImage[] s_looks = [.. Enumerable.Range(-1, 5).Select(Look)];
    private static readonly ModImage s_note = Note();

    // Drawn by hand, dot by dot: a round-headed box of dark wood with two glass tubes, the record in its window, a row of keys.
    internal static ModImage Look(int light)
    {
        uint line = GardenArt.C(32, 20, 24), wood = GardenArt.C(136, 64, 40), bright = GardenArt.C(192, 104, 56), deep = GardenArt.C(88, 40, 32);
        uint brass = GardenArt.C(232, 184, 72), dark = GardenArt.C(24, 24, 48), vinyl = GardenArt.C(56, 56, 80), shine = GardenArt.C(248, 240, 208);
        uint[] glow = [GardenArt.C(248, 96, 88), GardenArt.C(248, 200, 80), GardenArt.C(96, 224, 136), GardenArt.C(104, 176, 248)];
        var pad = new GardenArt.Pad(Wide, High).Round(12, 12, 12, 12, line).Box(0, 12, 24, 20, line).Round(12, 12, 11, 11, wood).Box(1, 12, 22, 19, wood)
            .Box(2, 32, 5, 2, line).Box(17, 32, 5, 2, line).Box(1, 29, 22, 2, deep);
        // the tubes: their light climbs up both sides and meets at the top
        for (int k = 0; k < 40; k++)
        {
            float turn = MathF.PI * Math.Clamp((k - 12) / 15f, 0, 1);
            float x = 12 - 9.5f * MathF.Cos(turn), y = k < 12 ? 27 - k * 1.25f : k > 27 ? 12 + (k - 27) * 1.25f : 12 - 9.5f * MathF.Sin(turn);
            int up = k < 20 ? k : 39 - k;
            uint color = light < 0 ? GardenArt.C(152, 120, 104) : glow[(up / 5 - light + 8) % 4];
            pad.Box((int)(x - .5f), (int)(y - .5f), 2, 2, color);
        }
        // the window and the record
        pad.Round(12, 12, 7, 7, line).Round(12, 12, 6, 6, dark).Round(12, 13, 5, 4, vinyl).Round(12, 13, 1.8f, 1.4f, light < 0 ? bright : glow[light]);
        pad.Box(8 + Math.Max(0, light) * 2, 10, 2, 1, shine);
        // the keys and the slit nobody needs
        pad.Box(5, 20, 14, 4, line);
        for (int k = 0; k < 6; k++)
        {
            pad.Box(6 + k * 2, 21, 1, 2, k == light + 1 ? brass : shine);
        }
        return pad.Box(6, 25, 12, 4, deep).Box(7, 26, 10, 1, bright).Box(7, 28, 10, 1, bright).Box(11, 25, 2, 4, brass).Image();
    }

    private static ModImage Note()
    {
        uint line = GardenArt.C(32, 20, 24), white = GardenArt.C(255, 248, 224);
        return new GardenArt.Pad(8, 9).Box(3, 0, 5, 4, line).Box(2, 1, 3, 7, line).Box(0, 4, 5, 5, line).Box(4, 1, 1, 6, white).Box(5, 1, 2, 2, white).Box(1, 5, 3, 3, white).Image();
    }
}
