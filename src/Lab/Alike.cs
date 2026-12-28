using System.Runtime.InteropServices;
using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_ALIKE=1: one number for each kind of picture the tower takes from the game (all hundred floors, what their tiles do, the
/// burning lamp, every piece of the bosses), to compare two builds or two versions of Triforge. It also says which foes have no
/// first picture (it is empty in their first moment). HB_ALIKE=2: the pictures as raw files too (game data, never commit them).
internal sealed class Alike : Part
{
    private static readonly SpriteId[] s_bosses = [SpriteId.Lanmolas, SpriteId.HelmasaurKing, SpriteId.Arrghus, SpriteId.Blind, SpriteId.Kholdstare, SpriteId.Vitreous];
    private static readonly SpriteId[] s_hidden = [SpriteId.Geldman, SpriteId.Leever, SpriteId.Blob, SpriteId.Wizzrobe, SpriteId.StalfosKnight];
    private static readonly System.Reflection.FieldInfo s_kinds = typeof(Floor).GetField("_kinds", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
    private bool _done;

    public override void Begin(bool resumed)
    {
        if (Lab.Has("ALIKE"))
        {
            Tower.Say("ALIKE no first picture: " + string.Join(", ", s_hidden.Where(id => Game.Sprites[id].Pictures.Frame(0) == null)));
        }
    }

    public override void Arrive(Floor floor, Way way)
    {
        if (_done || !Lab.Has("ALIKE"))
        {
            return;
        }
        _done = true;
        ulong pictures = Start, kinds = Start;
        for (int f = 1; f <= 100; f++)
        {
            pictures = Sum(pictures, MemoryMarshal.AsBytes<uint>(Tower[f].Level.Px));
            Write($"floor{f}", Tower[f].Level.Px);
            kinds = Sum(kinds, (byte[])s_kinds.GetValue(Tower[f]));
        }
        Tower.Say($"ALIKE floors {pictures:X16}, what their tiles do {kinds:X16}");
        foreach (var id in s_bosses)
        {
            var art = BossArt.Of(id);
            ulong pieces = Start;
            var all = new List<uint>();
            for (int word = 0; art != null && word < 0x20000; word++)
            {
                if ((word & 0x3000) == 0)
                {
                    var piece = art.Piece(word & 0xffff, word > 0xffff).GetPixels();
                    pieces = Sum(pieces, MemoryMarshal.AsBytes<uint>(piece));
                    all.AddRange(piece);
                }
            }
            Tower.Say($"ALIKE {id} {pieces:X16}");
            Write(id.ToString(), [.. all]);
        }
    }

    private static void Write(string name, uint[] px)
    {
        if (Lab.Number("ALIKE", 0) == 2)
        {
            File.WriteAllBytes(Path.Combine(Game.Launch.Get("OUT") ?? ".", name + ".raw"), MemoryMarshal.AsBytes<uint>(px).ToArray());
        }
    }

    private const ulong Start = 14695981039346656037;

    private static ulong Sum(ulong sum, ReadOnlySpan<byte> bytes)
    {
        foreach (byte b in bytes)
        {
            sum = (sum ^ b) * 1099511628211;
        }
        return sum;
    }
}
