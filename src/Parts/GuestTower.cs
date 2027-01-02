using Triforge.Api;

namespace HyruleBelow;

/// A tower somebody built (Climb.Blue): what makes a house of it, the flag on its roof, and the page at its end.
internal sealed partial class GuestTower : Part
{
    public const string Done = "blue.done", Time = "blue.time";

    /// On the roof: the pole's middle and its foot, in room pixels.
    public const int PoleX = 256, PoleY = 336;

    private bool _near;           // A is for what he stands before
    private int _hoist;           // frames since the flag began to rise; 0: it has not
    private IDisposable _listening;

    private static bool Is => Tower.Blue != null;

    // (a landlord's own house has no end, and his guests have their own hands)
    private static bool IsOwn => Landlord.Is;

    public override string Refuse(Climb climb) => climb.Blue == null ? null : WhyNot(Blueprint.FromCode(climb.Blue, out string why), why, Modes.Of(climb) == Mode.Guest);

    /// Why nobody can climb this tower; null: he can. A code can say anything: what the inspector would not let through is not
    /// built (so many foes that the game has no room for them, stairs nobody can get to).
    public static string WhyNot(Blueprint tower, string why, bool inspect)
    {
        if (tower == null)
        {
            return why ?? "This tower cannot be read.";
        }
        if (inspect)
        {
            if (tower.Floors.Count == 0)
            {
                return "This tower has no floors yet.";
            }
            for (int n = 1; n <= tower.Floors.Count; n++)
            {
                foreach (var word in tower.Check(n))
                {
                    if (word.Bad)
                    {
                        return $"The inspector closed floor {n}. {word.Text}";
                    }
                }
            }
        }
        return null;
    }

    public override void Begin(bool resumed)
    {
        (_near, _hoist, s_sent) = (false, 0, false);
        ClosePage();
        if (!Is)
        {
            return;
        }
        _listening = Game.Events.Input.Read.Subscribe(input =>
        {
            if (_near && Tower.Playing)
            {
                input.Held &= ~Buttons.A;
            }
        });
    }

    public override void End()
    {
        _near = false;
        ClosePage();
        _listening?.Dispose();
        _listening = null;
    }

    private static string BuiltBy => Tower.Blue.Author is { Length: > 0 } author ? author : "somebody";

    public override void Leave(Floor floor, Way way)
    {
        (_near, _hoist, _says, _sign) = (false, 0, null, null);
        ClosePage();
    }

    public override void Arrive(Floor floor, Way way)
    {
        if (Is && !IsOwn && floor.Number == 1 && floor.Record.Notes.TryAdd("blue.hello", 1))
        {
            Tower.Announce($"{Tower.Blue.Name}. Built by {BuiltBy}. {(Tower.Blue.Floors.Count == 1 ? "One floor" : Tower.Blue.Floors.Count + " floors")}, one flag.");
        }
    }

    public override void Frame(Floor floor)
    {
        _near = false;
        _sign = null;
        if (!Is || IsShowing || Tower.Part<Visitors>().IsOn)
        {
            return;
        }
        if (floor.IsCalmRoof)
        {
            if (!IsOwn)
            {
                OnRoof(floor);
            }
        }
        else if (floor.Blue != null && !Quiet.IsBusy())
        {
            InHouse(floor);
        }
    }

    // ---- the roof

    private const int Rises = 96;

    private void OnRoof(Floor floor)
    {
        var (lx, ly) = floor.LinkAt;
        bool isNear = Math.Abs(lx + 8 - PoleX) < 30 && ly + 24 > PoleY - 26 && ly + 8 < PoleY + 22;
        if (_hoist > 0 || Quiet.IsBusy())
        {
            return;
        }
        bool done = Tower.Climb.Notes.ContainsKey(Done);
        if (!done && isNear && Game.Link.State == LinkState.Ground)
        {
            _hoist = 1;
            Tower.Climb.Notes[Done] = 1;
            Tower.Climb.Notes[Time] = (int)Math.Min(int.MaxValue, Tower.Climb.Frames);
            floor.Record.Open = true;
            Game.Actors.AreHeld = true;
            Game.Sound.PlayMusic(MusicTrack.BossBeaten);
            Tower.Say($"GUEST: the flag of {Tower.Blue.Name} after {Tower.Climb.Frames} frames, {Tower.Climb.Falls} falls, lost {Tower.Climb.Losses} times");
            Tower.SaveSoon();
        }
        else if (done && isNear && ly + 8 >= PoleY - 4 && Game.Link.Facing == Facing.Up)
        {
            _near = true;
            _sign = ("A: The page", PoleX, PoleY - 72);
            if ((Tower.Pressed & Buttons.A) != 0)
            {
                _near = false;
                ShowPage();
            }
        }
    }

    public override void Always()
    {
        if (!Is)
        {
            return;
        }
        if (Tower.Here is { } floor && !Tower.Riding)
        {
            if (floor.IsCalmRoof)
            {
                Flag(floor);
            }
            else if (floor.Blue != null)
            {
                House(floor);
            }
            if (_sign is var (text, x, y) && Tower.Playing)
            {
                Say(floor, text, x, y);
            }
        }
        if (_hoist > 0 && ++_hoist > Rises + 50)
        {
            _hoist = 0;
            ShowPage();
        }
        ThePage();
    }

    // the colour of the last floor's walls
    private static readonly uint[] s_cloths = [GardenArt.C(200, 48, 56), GardenArt.C(64, 144, 72), GardenArt.C(184, 72, 72), GardenArt.C(168, 128, 48), GardenArt.C(216, 128, 48), GardenArt.C(96, 72, 168), GardenArt.C(160, 56, 120), GardenArt.C(56, 120, 200), GardenArt.C(208, 72, 40), GardenArt.C(72, 72, 112)];

    private void Flag(Floor floor)
    {
        bool up = IsOwn || Tower.Climb.Notes.ContainsKey(Done);   // (the landlord's flies always)
        float part = !up ? 0 : _hoist > 0 ? Math.Clamp((_hoist - 16) / (float)(Rises - 16), 0, 1) : 1;
        part = part * part * (3 - 2 * part);
        int x = floor.ToWorldX(PoleX - 9), foot = floor.ToWorldY(PoleY);
        Game.Graphics.DrawWorldStanding(HouseArt.Pole, 0, x, foot - HouseArt.Pole.Height, foot - 1);
        var cloth = HouseArt.Flag(s_cloths[Tower.Blue.Floors.Count > 0 ? Tower.Blue.Floors[^1].Look % 10 : 0]);
        Game.Graphics.DrawWorldStanding(cloth[Tower.Frame / 5 % cloth.Length], 0, x + 11, foot - 32 - (int)(part * 30), foot);
        if (!up && !IsOwn && Tower.Playing && floor.LinkAt.Y > PoleY - 110)
        {
            Say(floor, $"{Tower.Blue.Name}|by {BuiltBy}", PoleX, PoleY - 88);
        }
    }

    // words on small dark plates under something (its middle; the lower edge of the first line). '|': a new line
    private static void Say(Floor floor, string text, int x, int y, uint color = Numbers.White)
    {
        int line = 0;
        foreach (string part in text.Split('|'))
        {
            foreach (string row in Rows(part, 28))
            {
                Extras.Bubble(floor, row, x, y + 15 * line++, color);
            }
        }
    }

    private static readonly Dictionary<string, string[]> s_rows = new();

    public static string[] Rows(string text, int most)
    {
        if (s_rows.TryGetValue(most + text, out var known))
        {
            return known;
        }
        var rows = new List<string>();
        string row = "";
        foreach (string word in text.Split(' '))
        {
            if (row.Length > 0 && row.Length + 1 + word.Length > most)
            {
                rows.Add(row);
                row = "";
            }
            row += (row.Length > 0 ? " " : "") + word;
        }
        rows.Add(row);
        if (s_rows.Count > 200)
        {
            s_rows.Clear();
        }
        return s_rows[most + text] = [.. rows];
    }
}
