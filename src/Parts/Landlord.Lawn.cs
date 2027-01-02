using Triforge.Api;

namespace HyruleBelow;

// The morning: he walks about in his own house. The desk on the lawn (or L, wherever he is) has the plans, the price at the
// door, what was said yesterday, and the doors themselves.
internal sealed partial class Landlord
{
    // the desk beside the path, room pixels: its left upper corner
    private const int DeskX = 272, DeskY = 352;

    private static readonly string[] s_keys =
    [
        "There you are. I am Gerald. I came with the house.", "These are the keys. They all fit the same door.", "Three floors. Older than me. Older than stairs.",
        "People pay at the door, and a little on every floor. Falling is free.", "Plans, prices, doors: all on this desk. Open when you dare.",
    ];

    private bool _near_;           // he stands before the desk
    private enum Row { Open, Plans, Walk, Door, Event, Said }

    private string[] _lines;       // the desk's list is open
    private readonly List<Row> _rows = new();
    private int _line, _floor = 1, _age, _talk, _talkFor;
    private string _no;            // why not
    private IDisposable _listening;

    private void BeginLawn(bool resumed)
    {
        _listening?.Dispose();
        _listening = Crew.Listen((input, pressed, who) =>
        {
            if (_phase is not (Phase.Morning or Phase.Evening))
            {
                return;
            }
            if (HasPage)
            {
                if (who == 0)
                {
                    PageKeys(pressed);
                }
                input.Held = Buttons.None;
            }
            else if (_phase == Phase.Morning && Tower.Playing)
            {
                if ((pressed & Buttons.L) != 0 || _near_ && (pressed & Buttons.A) != 0)
                {
                    OpenDesk();
                }
                input.Held &= ~(_near_ ? Buttons.L | Buttons.A : Buttons.L);
            }
        });
    }

    private bool HasPage => _lines != null || _sheets != null;

    private void ClosePages()
    {
        if (HasPage)
        {
            Game.Actors.AreHeld = false;
        }
        (_lines, _sheets, _book, _no) = (null, null, null, null);
        _near_ = false;
    }

    private void MorningOn(Floor floor)
    {
        _near_ = false;
        if (floor.Number > 0)
        {
            _floor = Math.Min(floor.Number, Tower.Blue.Floors.Count);
        }
    }

    // the desk stands in the way, for everybody and all day
    private static void SetDesk(Floor floor)
    {
        for (int tile = 0; floor.Number == 0 && tile < 4 * 6; tile++)
        {
            floor.Tile((DeskY / 8 + 1 + tile / 6) * 64 + DeskX / 8 + tile % 6, TileBehavior.Solid);
        }
    }

    private string Hello()
    {
        string[] lines = [$"Day {House.Day}. Everything is where it fell.", $"Day {House.Day}. The coffee is on your desk. It is yesterday's.", $"Day {House.Day}. The lawn was mowed. Twice, by mistake.", $"Day {House.Day}. Somebody left a shoe."];
        return lines[House.Day % lines.Length];
    }

    private void Morning(Floor floor)
    {
        _near_ = false;
        if (floor.Number != 0 || HasPage)
        {
            return;
        }
        var (x, y) = floor.LinkAt;
        _near_ = Math.Abs(x + 8 - (DeskX + 24)) < 34 && Math.Abs(y + 16 - (DeskY + 20)) < 36;
        if (House.Day == 1 && !House.Notes.ContainsKey("keys"))
        {
            // he says it while he waits, line after line, for who is near enough to hear it (and after the one who greets him)
            if (Math.Abs(x - DeskX) < 130 && Math.Abs(y - DeskY) < 130 && !Tower.Part<Voice>().IsSpeaking && ++_talkFor > 210)
            {
                _talkFor = 0;
                if (++_talk == 2)
                {
                    Game.Sound.PlayEffect(SoundEffect.ItemGet);
                }
                if (_talk >= s_keys.Length)
                {
                    House.Notes["keys"] = 1;
                    Tower.SaveSoon();
                }
            }
        }
    }

    // ---- the list on the desk

    private void OpenDesk()
    {
        (_line, _age, _no) = (0, 0, null);
        Game.Actors.AreHeld = true;
        Game.Sound.PlayEffect(SoundEffect.MapOpen);
        Fill();
    }

    private void Fill()
    {
        _floor = Math.Clamp(_floor, 1, Math.Max(1, Tower.Blue.Floors.Count));
        var lines = new List<string>();
        _rows.Clear();
        Add(Row.Open, "Open the doors");
        Add(Row.Plans, $"Plans: < floor {_floor} >");
        Add(Row.Walk, $"Walk there: < floor {_floor} >");
        Add(Row.Door, House.Door == 0 ? "At the door: < free >" : $"At the door: < {House.Door} rupees >");
        if (House.Today != Happening.None)
        {
            Add(Row.Event, $"{Events.Question(House.Today)}: < {Events.Answers(House.Today)[House.Answer]} >");
        }
        if (House.Book.Count > 0)
        {
            Add(Row.Said, "What they said");
        }
        _lines = [.. lines];

        void Add(Row row, string line)
        {
            _rows.Add(row);
            lines.Add(line);
        }
    }

    private void PageKeys(Buttons pressed)
    {
        if (++_age < 6)
        {
            return;
        }
        if (_sheets != null)
        {
            SheetKeys(pressed);
            return;
        }
        int step = (pressed & Buttons.Down) != 0 ? 1 : (pressed & Buttons.Up) != 0 ? -1 : 0, side = (pressed & Buttons.Right) != 0 ? 1 : (pressed & Buttons.Left) != 0 ? -1 : 0;
        if (step != 0)
        {
            (_line, _no) = ((_line + step + _lines.Length) % _lines.Length, null);
            Game.Sound.PlayEffect(SoundEffect.MenuCursor);
        }
        var row = _rows[_line];
        if (side != 0 && row is Row.Plans or Row.Walk)
        {
            _floor += side;
            int most = Math.Max(1, Tower.Blue.Floors.Count);
            _floor = _floor < 1 ? most : _floor > most ? 1 : _floor;
            Game.Sound.PlayEffect(SoundEffect.MenuCursor);
            Fill();
        }
        else if (side != 0 && row == Row.Event)
        {
            House.Answer = 1 - House.Answer;
            Game.Sound.PlayEffect(SoundEffect.MenuCursor);
            Fill();
        }
        else if (side != 0 && row == Row.Door)
        {
            int at = Array.FindIndex(HouseBooks.Doors, d => d >= House.Door);
            House.Door = HouseBooks.Doors[Math.Clamp(at + side, 0, HouseBooks.Doors.Length - 1)];
            Game.Sound.PlayEffect(SoundEffect.MenuCursor);
            Fill();
        }
        if ((pressed & (Buttons.B | Buttons.L)) != 0)
        {
            Game.Sound.PlayEffect(SoundEffect.MenuCursor);
            ClosePages();
            Tower.SaveSoon();
            return;
        }
        if ((pressed & (Buttons.A | Buttons.Start)) != 0)
        {
            Chosen();
        }
    }

    private void Chosen()
    {
        switch (_rows[_line])
        {
            case Row.Open:
                _no = OpenDoors();
                Game.Sound.PlayEffect(_no == null ? SoundEffect.SwordShine : SoundEffect.Error);
                break;
            case Row.Plans:
                Plans(_floor);
                break;
            case Row.Walk when _floor <= Tower.Blue.Floors.Count:
                int to = _floor;
                ClosePages();
                Tower.Go(to, Tower.Now[to].Entry.X, Tower.Now[to].Entry.Y);
                break;
            case Row.Said:
                OpenSheets(false);
                break;
            default:
                Game.Sound.PlayEffect(SoundEffect.Error);
                break;
        }
    }

    /// The building page for a floor. Another floor is added there.
    private void Plans(int number)
    {
        ClosePages();
        var blue = Blueprint.FromCode(Tower.Climb.Blue, out _);
        string before = Tower.Climb.Blue;
        BuildPage.Open(new BuildJob
        {
            Tower = blue, Floor = number, Rupees = () => House.Till, Pay = rupees => House.Till -= rupees, Refuse = item => Refuses(item, blue.Floors.Count),
            Closed = () =>
            {
                if (blue.ToCode() != before)
                {
                    Tower.Rebuild(blue);
                }
                Tower.SaveSoon();
            },
        });
    }

    // ---- what is seen of it

    private void DrawLawn()
    {
        if (Tower.Here is not { Number: 0 } floor || Tower.Riding)
        {
            return;
        }
        DrawHers(floor);
        DrawAudit(floor);
        DrawPaper();
        int x = floor.ToWorldX(DeskX), y = floor.ToWorldY(DeskY), foot = y + s_desk.Height;
        if (GeraldArt.Whole() is { } him)
        {
            // (he stands behind it, whatever the hour)
            int gx = x + 24 - him.Width / 2, gy = y + 9 - him.Height;
            Game.Graphics.DrawWorldStanding(him, 0, gx, gy, foot - 3, 2, true);
            if (Says() is { } line && Tower.Playing && !HasPage)
            {
                var words = Cached("gerald" + line, () => GeraldArt.Bubble(line, false, 0, 210));
                Game.Graphics.DrawWorldInFront(words, 0, Machine.KeepIn(gx + 8 - words.Width / 2, words.Width), gy - words.Height - 1, 3);
            }
        }
        Game.Graphics.DrawWorldStanding(s_desk, 0, x, y, foot - 2);
        if (_near_ && Tower.Playing && !HasPage)
        {
            Extras.Bubble(floor, "A: The desk", DeskX + 24, DeskY + 58);
        }
    }

    private string Says() => _phase != Phase.Morning || _atHers || Tower.Part<Voice>().IsSpeaking ? null : House.Day == 1 ? _talk < s_keys.Length && !House.Notes.ContainsKey("keys") ? s_keys[_talk] : null : _since is > 40 and < 340 ? Events.Morning(House.Today) ?? Hello() : null;

    // a desk from above and before: papers, an ink pot, the big plan
    private static readonly ModImage s_desk = MakeDesk();

    private static ModImage MakeDesk()
    {
        uint line = GardenArt.C(40, 24, 16), wood = GardenArt.C(168, 104, 48), light = GardenArt.C(216, 152, 80), deep = GardenArt.C(112, 64, 32), paper = GardenArt.C(248, 240, 208), blue = GardenArt.C(72, 112, 184), chalk = GardenArt.C(200, 224, 248);
        return new GardenArt.Pad(48, 34).Box(0, 2, 48, 22, line).Box(1, 3, 46, 19, wood).Box(1, 3, 46, 1, light).Box(1, 21, 46, 1, deep)
            .Box(2, 23, 5, 11, line).Box(3, 23, 3, 10, wood).Box(41, 23, 5, 11, line).Box(42, 23, 3, 10, wood).Box(8, 24, 32, 5, line).Box(8, 24, 32, 4, deep)
            .Box(6, 5, 20, 14, line).Box(7, 6, 18, 12, blue).Box(9, 8, 14, 1, chalk).Box(9, 15, 14, 1, chalk).Box(9, 8, 1, 8, chalk).Box(22, 8, 1, 8, chalk).Box(15, 8, 1, 4, chalk).Box(12, 12, 2, 1, chalk)
            .Box(29, 6, 9, 11, line).Box(30, 7, 7, 9, paper).Box(31, 9, 5, 1, deep).Box(31, 11, 4, 1, deep).Box(31, 13, 5, 1, deep)
            .Box(40, 0, 5, 8, line).Box(41, 3, 3, 4, GardenArt.C(56, 48, 96)).Box(42, 0, 1, 3, paper).Image();
    }

    private void DrawDesk()
    {
        string title = $"Day {House.Day}    {House.Till} rupees    {House.Said / 100}.{House.Said / 10 % 10} stars";
        var list = Cached($"desk{title}{_line}{string.Join("|", _lines)}", () => GardenArt.List(title, _lines, _line));
        int y = 60;
        Draw(list, 128 - list.Width / 2, y);
        var on = _rows[_line];
        string foot = _no ?? (on is Row.Open or Row.Door ? People() : on == Row.Event ? Events.Morning(House.Today) : on == Row.Plans ? Tower.Blue.Floors.Count < House.Room ? $"Room for {House.Room} floors" : "More room with more guests and stars" : null);
        if (foot != null)
        {
            int k = 0;
            foreach (string row in GuestTower.Rows(foot, 30))
            {
                var words = GardenArt.Sign(row, _no != null ? Numbers.Red : Numbers.White);
                Draw(words, 128 - words.Width / 2, y + list.Height + 4 + 15 * k++);
            }
        }
    }

    private string People()
    {
        int want = Events.Crowd(House, Tower.Blue.Floors.Count);
        return want == 1 ? "One guest is waiting" : $"{want} guests are waiting";
    }

    private static readonly Dictionary<string, ModImage> s_pictures = new();

    private static ModImage Cached(string key, Func<ModImage> make)
    {
        if (!s_pictures.TryGetValue(key, out var picture))
        {
            if (s_pictures.Count > 80)
            {
                s_pictures.Clear();
            }
            s_pictures[key] = picture = make();
        }
        return picture;
    }
}
