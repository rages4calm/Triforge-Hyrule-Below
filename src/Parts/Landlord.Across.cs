using Triforge.Api;

namespace HyruleBelow;

// The other side of the lawn: Hortensia's house. It has always one floor more than his. (Most of it is cardboard.)
// And what else the lawn shows on a special day: the auditor at the desk, paper in the air when she has sold.
internal sealed partial class Landlord
{
    // the middle of its door step, room pixels
    private const int HersX = 134, HersY = 424, HersWide = 40, HerDoor = 20, HerFloor = 8;

    private static readonly string[] s_shouts =
    [
        "One floor more than you. Count them.", "Furst. Like first. It is on the door.", "I have a balcony. You have a skeleton.", "That is not cardboard. Don't touch it.", "My guests never fall. They are not allowed in.",
        "I hold the record for curtains.", "Good morning! I was up first.", "Your lawn is on my lawn.", "Somebody called your stairs steep. It was me.",
    ];

    private static readonly string[] s_afterwards = ["It is yours. I am only standing here.", "I sold it in four seconds. A record.", "I could do a guided tour. I am very fast.", "Up here I am still first."];

    private bool _atHers;   // he stands before it

    private static int HerFloors => House.IsWon ? Blueprint.MostFloors + 1 : Math.Min(Blueprint.MostFloors, Tower.Blue.Floors.Count) + 1;

    private static void SetHers(Floor floor)
    {
        for (int tile = 0; floor.Number == 0 && tile < 3 * 5; tile++)
        {
            floor.Tile((HersY / 8 - 3 + tile / 5) * 64 + (HersX - HersWide / 2) / 8 + tile % 5, TileBehavior.Solid);
        }
    }

    private string Shouts() => House.IsWon ? s_afterwards[House.Day % s_afterwards.Length]
        : House.Today == Happening.Coupons ? "Coupons! Fall twice, pay once!" : s_shouts[House.Day % s_shouts.Length];

    private void DrawHers(Floor floor)
    {
        int floors = HerFloors;
        var house = Cached($"hers{floors}{House.IsWon}", () => MakeHers(floors, House.IsWon));
        int x = floor.ToWorldX(HersX) - house.Width / 2, y = floor.ToWorldY(HersY) - house.Height, lean = Lean(floors - 1);
        Game.Graphics.DrawWorldStanding(house, 0, x, y, floor.ToWorldY(HersY) - 2);
        var self = OwnArt.Of("rival");
        var (lx, ly) = floor.LinkAt;
        bool near = _atHers = Math.Abs(lx + 8 - HersX) < 84 && ly > HersY - 90;
        bool talks = _phase == Phase.Morning && Tower.Playing && !HasPage && (near || House.Today == Happening.Coupons && _since is > 360 and < 620);
        self.Draw(floor, talks ? "talk" : "stand", Tower.Frame, HersX + lean, HersY, house.Height - 14, lx < HersX, foot: HersY + 1);
        if (talks)
        {
            // (high up: where the top of the picture would hide it, it hangs beside the house)
            string line = Shouts();
            var words = Cached("hers" + line, () => GeraldArt.Bubble(line, false));
            int up = y - 30 - words.Height, top = (int)Game.World.View.Y + 44;
            int at = up >= top ? x + house.Width / 2 + lean - words.Width / 2 : x + house.Width + 2;
            Game.Graphics.DrawWorldStanding(words, 0, Machine.KeepIn(at, words.Width), Math.Max(up, top), y + 800, 3);
        }
    }

    // the higher, the more it leans to one side and back
    private static int Lean(int floor) => (int)MathF.Round(MathF.Sin(floor * .42f) * floor * .22f);

    private static ModImage MakeHers(int floors, bool sold)
    {
        uint line = GardenArt.C(48, 24, 48), wall = GardenArt.C(216, 144, 176), light = GardenArt.C(240, 184, 208), shade = GardenArt.C(168, 96, 136), gold = GardenArt.C(232, 184, 72), glass = GardenArt.C(255, 232, 144), dark = GardenArt.C(88, 48, 96), tape = GardenArt.C(208, 176, 120), brown = GardenArt.C(176, 128, 80);
        const int wide = HersWide + 16, roof = 12;
        int high = HerDoor + (floors - 1) * HerFloor + roof;
        var pad = new GardenArt.Pad(wide, high);
        int left = 8, foot = high;
        // the ground floor: a door with a canopy
        pad.Box(left, foot - HerDoor, HersWide, HerDoor, line).Box(left + 1, foot - HerDoor + 1, HersWide - 2, HerDoor - 2, wall).Box(left + 1, foot - HerDoor + 1, 2, HerDoor - 2, light).Box(left + HersWide - 4, foot - HerDoor + 1, 3, HerDoor - 2, shade);
        pad.Box(left + 14, foot - 14, 12, 14, line).Box(left + 15, foot - 13, 10, 12, dark).Box(left + 23, foot - 8, 1, 2, gold);
        for (int k = 0; k < 8; k++)
        {
            pad.Box(left + 12 + k * 2, foot - 17, 2, 4, k % 2 == 0 ? GardenArt.C(200, 56, 72) : GardenArt.C(248, 240, 232));
        }
        pad.Box(left + 11, foot - 18, 18, 1, line);
        pad.Box(left + 4, foot - 13, 7, 7, line).Box(left + 5, foot - 12, 5, 5, glass).Box(left + 29, foot - 13, 7, 7, line).Box(left + 30, foot - 12, 5, 5, glass);
        // the floors above it: four windows each, and on many of them a strip of tape where it was glued
        for (int n = 1; n < floors; n++)
        {
            int y = foot - HerDoor - n * HerFloor, x = left + Lean(n);
            bool card = n > 3 && n % 3 == 1;
            pad.Box(x, y, HersWide, HerFloor, line).Box(x + 1, y, HersWide - 2, HerFloor - 1, card ? brown : wall).Box(x + 1, y, 2, HerFloor - 1, card ? tape : light).Box(x + HersWide - 4, y, 3, HerFloor - 1, card ? GardenArt.C(136, 96, 64) : shade).Box(x + 1, y + HerFloor - 1, HersWide - 2, 1, gold);
            for (int k = 0; k < 4; k++)
            {
                bool lit = (n * 7 + k * 5) % 4 != 0;
                pad.Box(x + 5 + k * 8, y + 1, 5, 5, line).Box(x + 6 + k * 8, y + 2, 3, 3, lit ? glass : dark);
            }
            if (card)
            {
                pad.Box(x + 10 + n % 5 * 3, y - 1, 9, 3, tape).Box(x + 10 + n % 5 * 3, y - 1, 9, 1, GardenArt.C(232, 208, 160));
            }
        }
        // a balcony on top, and a flag: hers, later his
        int top = Lean(floors - 1) + left, edge = foot - HerDoor - (floors - 1) * HerFloor;
        pad.Box(top - 2, edge - 1, HersWide + 4, 2, line).Box(top - 1, edge - 1, HersWide + 2, 1, gold);
        for (int k = 0; k < 11; k++)
        {
            pad.Box(top + k * 4 - 1, edge - 5, 1, 4, gold);
        }
        pad.Box(top - 2, edge - 6, HersWide + 4, 1, gold);
        uint flag = sold ? GardenArt.C(64, 144, 80) : GardenArt.C(136, 72, 168);
        pad.Box(top + HersWide - 3, edge - 11, 1, 11, line);
        return pad.Box(top + HersWide - 2, edge - 11, 7, 5, line).Box(top + HersWide - 2, edge - 10, 6, 3, flag).Image();
    }

    // ---- the auditor beside the desk

    private static ModImage s_audit;

    private void DrawAudit(Floor floor)
    {
        if (House.Today != Happening.Audit || _phase != Phase.Morning || HouseArt.Of(Thing.Vending) is not { } machine)
        {
            return;
        }
        s_audit ??= machine.Pad.Image();
        const int ax = DeskX - 50, ay = DeskY - 14;
        int x = floor.ToWorldX(ax), y = floor.ToWorldY(ay) - (_since % 90 < 8 ? 1 : 0);
        Game.Graphics.DrawWorldStanding(s_audit, 0, x, y, y + s_audit.Height - 2);
        if (Tower.Playing && !HasPage && _since is > 360 and < 640)
        {
            var words = Cached("audit", () => GeraldArt.Bubble("EXACT CHANGE. AUDITS. INSERT BOOKS.", false));
            Game.Graphics.DrawWorldInFront(words, 0, Machine.KeepIn(x + 14 - words.Width / 2, words.Width), y - words.Height - 1, 3);
        }
    }

    // ---- paper in the air, the morning after

    private static readonly ModImage[] s_paperBits = [Bit(232, 72, 88), Bit(248, 208, 88), Bit(96, 184, 120), Bit(112, 152, 240), Bit(240, 240, 248)];

    private static ModImage Bit(int r, int g, int b) => new GardenArt.Pad(3, 2).Box(0, 0, 3, 2, GardenArt.C(r, g, b)).Image();

    private void DrawPaper()
    {
        if (!House.IsWon || House.Day - House.Notes["won"] > 1 || _since > 1500)
        {
            return;
        }
        var view = Game.World.View;
        for (int k = 0; k < 70; k++)
        {
            int began = k * 13 % 240, t = _since - began;
            if (t < 0)
            {
                continue;
            }
            int high = (int)view.Height + 20, y = (int)(t * (.55f + k % 7 * .09f)) % high, x = (k * 97 + (int)(MathF.Sin((t + k * 31) * .045f) * 9)) % Math.Max(1, (int)view.Width);
            Game.Graphics.DrawWorldInFront(s_paperBits[k % s_paperBits.Length], 0, (int)view.X + x, (int)view.Y - 10 + y, 3);
        }
    }
}
