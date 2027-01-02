using Triforge.Api;

namespace HyruleBelow;

// The evening: what everybody wrote, the sums, what Gerald thinks, and what the house across the lawn did. By day: the book.
internal sealed partial class Landlord
{
    private const int SheetWide = 236, SheetHigh = 196;

    private ModImage[] _sheets;
    private int _sheet, _sheetAge;
    private bool _ends;            // after the last sheet it is morning
    private string[] _book;        // by day: a small list over the picture
    private int _bookAt;

    private static readonly uint s_line = GardenArt.C(40, 24, 16), s_ink = GardenArt.C(64, 40, 48), s_red = GardenArt.C(192, 48, 40), s_violet = GardenArt.C(88, 64, 136), s_green = GardenArt.C(40, 120, 56);

    private void OpenEvening()
    {
        Rivals();
        OpenSheets(true);
    }

    private void OpenSheets(bool ends)
    {
        var sheets = new List<ModImage>();
        var book = House.Book;
        for (int at = 0; at < book.Count;)
        {
            sheets.Add(ReviewSheet(ref at));
        }
        if (House.Last is { } night)
        {
            sheets.Add(SumSheet(night));
        }
        if (sheets.Count == 0)
        {
            return;
        }
        ClosePages();
        (_sheets, _sheet, _sheetAge, _ends, _age) = ([.. sheets], 0, 0, ends, 0);
        Game.Actors.AreHeld = true;
        Game.Sound.PlayEffect(SoundEffect.MapOpen);
    }

    private void SheetKeys(Buttons pressed)
    {
        int step = (pressed & (Buttons.A | Buttons.Right | Buttons.Down | Buttons.Start)) != 0 ? 1 : (pressed & (Buttons.Left | Buttons.Up)) != 0 ? -1 : 0;
        if ((pressed & Buttons.B) != 0)
        {
            step = _sheets.Length - _sheet;
        }
        if (step == 0 || _sheetAge < 12)
        {
            return;
        }
        Game.Sound.PlayEffect(SoundEffect.MenuCursor);
        if (_sheet + step < _sheets.Length)
        {
            _sheet = Math.Max(0, _sheet + step);
            return;
        }
        if ((pressed & (Buttons.Right | Buttons.Down)) != 0)
        {
            return;
        }
        bool ends = _ends;
        ClosePages();
        if (ends)
        {
            NextMorning();
        }
    }

    private void NextMorning()
    {
        House.Day++;
        To(Phase.Morning);
        (_talk, _talkFor) = (0, 0);
        Tower.Announce(Hello());
        Tower.SaveSoon();
    }

    // ---- what is drawn

    private void DrawPages()
    {
        if (_phase == Phase.Morning)
        {
            DrawLawn();
        }
        if (_sheets != null)
        {
            float t = 1 - Math.Min(1, ++_sheetAge / 14f);
            Draw(_sheets[_sheet], 128 - SheetWide / 2, 22 + (int)(210 * t * t * t));
        }
        else if (_lines != null)
        {
            DrawDesk();
        }
        else if (_book != null)
        {
            var list = Cached("book" + _bookAt + string.Join("|", _book), () => GardenArt.List($"Day {House.Day}    {House.Till} rupees", _book, _bookAt));
            Draw(list, 128 - list.Width / 2, 70);
        }
    }

    private static GardenArt.Pad Sheet(string title, string right)
    {
        var pad = new GardenArt.Pad(SheetWide, SheetHigh).Box(1, 0, SheetWide - 2, SheetHigh, s_line).Box(0, 1, SheetWide, SheetHigh - 2, s_line).Box(1, 1, SheetWide - 2, SheetHigh - 2, s_edge).Box(2, 2, SheetWide - 4, SheetHigh - 4, s_paper);
        var at = GeraldArt.Ink(right, s_ink);
        return pad.Put(GeraldArt.Ink(title, s_red), 12, 6).Put(at, SheetWide - 12 - at.Width, 6).Box(12, 21, SheetWide - 24, 1, s_edge);
    }

    // as many as there is room for
    private ModImage ReviewSheet(ref int at)
    {
        var pad = Sheet("What they wrote", $"Day {House.Last?.Day ?? House.Day}");
        int y = 25;
        for (; at < House.Book.Count; at++)
        {
            var told = House.Book[at];
            var rows = GeraldArt.Rows(told.Text, SheetWide - 34);
            int high = 13 + rows.Count * 12 + 5;
            if (y + high > SheetHigh - 16)
            {
                break;
            }
            pad.Put(GeraldArt.Ink($"{told.Name}, {Temper.Of((TemperKind)told.Kind).Name}", s_violet), 14, y);
            for (int k = 0; k < 5; k++)
            {
                pad.Put(k < told.Stars ? s_star : s_noStar, SheetWide - 14 - (5 - k) * 9, y + 2);
            }
            for (int k = 0; k < rows.Count; k++)
            {
                pad.Put(GeraldArt.Ink(rows[k]), 20, y + 12 + k * 12);
            }
            y += high;
        }
        return pad.Put(GeraldArt.Ink("A: on", s_green), SheetWide - 44, SheetHigh - 17).Image();
    }

    private ModImage SumSheet(Night night)
    {
        var pad = Sheet($"Evening of day {night.Day}", night.Guests == 1 ? "1 guest" : $"{night.Guests} guests");
        int y = 25;
        Row("At the door", night.Door);
        Row("On the floors", night.Tolls);
        Row("Machines and beds", night.Things);
        if (night.Extra != 0)
        {
            Row(night.ExtraFor ?? "Other", night.Extra);
        }
        Row("In the chests", -night.Chests);
        Row("Wages", -night.Wages);
        pad.Box(120, y, SheetWide - 132, 1, s_ink);
        y += 2;
        Row(night.Total >= 0 ? "That was worth it" : "That was not worth it", night.Total, night.Total >= 0 ? s_green : s_red);
        y += 3;
        pad.Box(12, y, SheetWide - 24, 1, s_edge);
        y += 4;
        pad.Put(GeraldArt.Ink($"Today {Stars(night.Today)} stars. The house: {Stars(night.Before)}, now {Stars(night.After)}."), 12, y);
        y += 15;
        foreach (string row in GeraldArt.Rows(Gerald(night), SheetWide - 50))
        {
            pad.Put(GeraldArt.Ink(row, s_violet), 32, y);
            y += 12;
        }
        if (GeraldArt.Him() is { } him)
        {
            pad.Put(him.Head, 12, y - 20);
        }
        y += 3;
        foreach (string row in GeraldArt.Rows(_hortensia ?? "", SheetWide - 26))
        {
            pad.Put(GeraldArt.Ink(row), 12, y);
            y += 12;
        }
        return pad.Image();

        void Row(string what, int rupees, uint? color = null)
        {
            var sum = GeraldArt.Ink(rupees > 0 ? "+" + rupees : rupees.ToString(), color ?? (rupees < 0 ? s_red : s_ink));
            pad.Put(GeraldArt.Ink(what, color ?? s_ink), 12, y).Put(sum, SheetWide - 12 - sum.Width, y);
            y += 12;
        }
    }

    private static string Stars(int hundredths) => $"{hundredths / 100}.{hundredths / 10 % 10}";

    private string Gerald(Night night)
    {
        string[] lines = night.Today switch
        {
            >= 440 => ["They smiled. I checked the doors twice.", "Somebody said thank you. I did not know what to do.", "Good day. I will not say it again."],
            >= 340 => ["They left on their own feet. Most of them.", "A decent day. The stairs are tired.", "Nobody cried. I counted."],
            >= 240 => ["I have seen better. I have also seen worse. I was there.", "Average. I know average. I am average height.", "The holes were busy today."],
            _ => ["I swept up a hat. It was still talking.", "They ran. At least they ran outside.", "We could call it an adventure park. Legally."],
        };
        if (night.Total < 0)
        {
            lines = ["We paid them to come. That is one way to do it.", "The till is light. I lifted it.", "My wages are in there. They were in there."];
        }
        return lines[(night.Day * 7 + night.Guests) % lines.Length];
    }

    // ---- the book: what he can do while they climb

    private void OpenBook()
    {
        _book = ["Go on", _near ? "See the whole floor" : "See them from near", _fast > 0 ? "The clock as it is" : "A faster clock", "Close for today"];
        _bookAt = 0;
        Game.Actors.AreHeld = true;
        Game.Sound.PlayEffect(SoundEffect.MapOpen);
    }

    private void BookKeys(Buttons pressed)
    {
        int step = (pressed & Buttons.Down) != 0 ? 1 : (pressed & Buttons.Up) != 0 ? -1 : 0;
        if (step != 0)
        {
            _bookAt = (_bookAt + step + _book.Length) % _book.Length;
            Game.Sound.PlayEffect(SoundEffect.MenuCursor);
        }
        if ((pressed & (Buttons.A | Buttons.B | Buttons.Start)) == 0)
        {
            return;
        }
        int chosen = (pressed & Buttons.A) != 0 ? _bookAt : 0;
        _book = null;
        Game.Actors.AreHeld = false;
        Game.Sound.PlayEffect(SoundEffect.MenuCursor);
        switch (chosen)
        {
            case 1:
                _near = !_near;
                break;
            case 2:
                _fast = 1 - _fast;
                Game.Controls.Turbo = _fast > 0;
                break;
            case 3:
                CloseEarly();
                break;
        }
    }
}
