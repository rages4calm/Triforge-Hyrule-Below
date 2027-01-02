using System.IO.Compression;
using System.Text;

namespace HyruleBelow;

// A tower as text, for the clipboard and for a post: bytes, deflated, in letters that survive every chat (A-Z a-z 0-9 - _ .),
// with a version and a checksum. The text may come from anywhere. Whatever it is, reading it ends with a tower or with a
// reason, never with an exception, and it never takes more memory than a tower of twenty floors does.
internal sealed partial class Blueprint
{
    public const int LongestCode = 9000, LongestName = 24, MostThings = 60;

    private const string Mark = "HB1.";
    private const int Version = 1;

    // the worst that twenty floors can be: two names, and for each floor its head, its squares and its things
    private const int MostBytes = 8 + 2 * (1 + 4 * LongestName) + MostFloors * (4 + Wide * High / 2 + 3 * MostThings);

    // ---- names

    /// What may stand in a name: the letters the game can show and the post office takes.
    public static bool IsLetter(char c) => c is >= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '0' and <= '9' or ' ' or '\'' or '.' or ',' or '!' or '?' or '-' or 'ー' or >= 'ぁ' and <= 'ゖ' or >= 'ァ' and <= 'ヺ' or >= '一' and <= '鿿';

    /// A name from anywhere, as it may be shown: without what the game has no letter for, and not too long.
    public static string Tidy(string name, string otherwise)
    {
        var kept = new StringBuilder();
        foreach (char c in name ?? "")
        {
            if (kept.Length >= LongestName)
            {
                break;
            }
            if (IsLetter(c) && !(c == ' ' && (kept.Length == 0 || kept[^1] == ' ')))
            {
                kept.Append(c);
            }
        }
        string tidy = kept.ToString().Trim();
        return tidy.Any(char.IsLetterOrDigit) && Letters.CanWrite(tidy) ? tidy : otherwise;
    }

    // ---- to text

    public string ToCode() => Pack(Bytes());

    /// Plain bytes, before they are packed.
    internal byte[] Bytes()
    {
        var bytes = new MemoryStream();
        void Put(int value) => bytes.WriteByte((byte)value);
        void Text(string text)
        {
            var letters = Encoding.UTF8.GetBytes(text);
            Put(letters.Length);
            bytes.Write(letters);
        }
        Put(Version);
        Text(Tidy(Name, "A tower"));
        Text(Tidy(Author, "Somebody"));
        int floors = Math.Min(Floors.Count, MostFloors);
        Put(floors);
        foreach (var floor in Floors.Take(floors))
        {
            Put((int)floor.Shape);
            Put(floor.Look | (int)floor.Machine << 4);
            Put((int)floor.Goal);
            int things = Math.Min(floor.Things.Count, MostThings);
            Put(things);
            for (int k = 0; k < floor.Squares.Length; k += 2)
            {
                Put((int)floor.Squares[k] | (int)floor.Squares[k + 1] << 4);
            }
            // (one byte of each after the other: alike ones lie together, and that packs better)
            foreach (var t in floor.Things.Take(things))
            {
                Put((int)t.What);
            }
            foreach (var t in floor.Things.Take(things))
            {
                Put(t.Y * 2 * Wide + t.X & 255);
            }
            foreach (var t in floor.Things.Take(things))
            {
                Put(t.Kind << 1 | (t.Y * 2 * Wide + t.X) >> 8);
            }
        }
        return bytes.ToArray();
    }

    internal static string Pack(byte[] plain)
    {
        var packed = new MemoryStream();
        using (var deflate = new DeflateStream(packed, CompressionLevel.SmallestSize, true))
        {
            deflate.Write(plain);
        }
        return Mark + In64(packed.ToArray()) + "." + In64(BitConverter.GetBytes(Sum(plain)));
    }

    private static string In64(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    // ---- from text

    /// The code that is somewhere in this text (somebody copied the whole line, or a chat broke it in two); null: none is.
    public static string FindCode(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }
        int from = text.AsSpan(0, Math.Min(text.Length, 4 * LongestCode)).IndexOf(Mark);
        if (from < 0)
        {
            return null;
        }
        var code = new StringBuilder(Mark);
        bool end = false;
        for (int i = from + Mark.Length, sum = 0; i < text.Length && code.Length < LongestCode && sum < 6; i++)
        {
            char c = text[i];
            if (char.IsWhiteSpace(c) || c is '>' or '\u200b')
            {
                continue;
            }
            if (c == '.' && !end)
            {
                end = true;
            }
            else if (!(c is >= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '0' and <= '9' or '-' or '_'))
            {
                break;
            }
            else if (end)
            {
                sum++;
            }
            code.Append(c);
        }
        return code.ToString();
    }

    /// The tower of a code. why: what is wrong with it, for the player; null: nothing.
    public static Blueprint FromCode(string text, out string why)
    {
        try
        {
            return Read(text, out why);
        }
        catch (Exception)
        {
            why = Broken;
            return null;
        }
    }

    private const string Broken = "This code is damaged. Copy it once more.", Newer = "This tower is from a newer Hyrule Below. Update first.";

    private static Blueprint Read(string text, out string why)
    {
        why = "There is no tower in this text.";
        if (FindCode(text) is not { } code)
        {
            return null;
        }
        why = Broken;
        int dot = code.LastIndexOf('.');
        if (dot <= Mark.Length || code.Length - dot != 7 || From64(code[Mark.Length..dot]) is not { } packed || From64(code[(dot + 1)..]) is not { Length: 4 } sum)
        {
            return null;
        }
        // (never more than a tower can be, whatever the packed bytes promise)
        var plain = new byte[MostBytes + 1];
        int length = 0;
        using (var inflate = new DeflateStream(new MemoryStream(packed), CompressionMode.Decompress))
        {
            for (int n; length < plain.Length && (n = inflate.Read(plain, length, plain.Length - length)) > 0;)
            {
                length += n;
            }
        }
        if (length is 0 or > MostBytes || Sum(plain.AsSpan(0, length)) != BitConverter.ToUInt32(sum))
        {
            return null;
        }
        int at = 0;
        int Next() => at < length ? plain[at++] : throw new EndOfStreamException();
        string Name()
        {
            int n = Next();
            if (at + n > length)
            {
                throw new EndOfStreamException();
            }
            at += n;
            return Encoding.UTF8.GetString(plain, at - n, n);
        }
        if (Next() != Version)
        {
            why = Newer;
            return null;
        }
        var tower = new Blueprint { Name = Tidy(Name(), "A tower"), Author = Tidy(Name(), "Somebody") };
        int floors = Next();
        if (floors > MostFloors)
        {
            return null;
        }
        why = Newer;   // (what is unknown from here on is something newer)
        for (int f = 0; f < floors; f++)
        {
            var floor = new BlueFloor { Shape = (BlueShape)Next() };
            int look = Next(), goal = Next(), things = Next();
            (floor.Look, floor.Machine, floor.Goal) = ((byte)(look & 15), (Trick)(look >> 4), (Goal)goal);
            if (!Enum.IsDefined(floor.Shape) || floor.Look > 9 || !Enum.IsDefined(floor.Machine) || floor.Goal is not (Goal.Open or Goal.Foes or Goal.Captain or Goal.Boss or Goal.Switch or Goal.Lamps or Goal.Key) || things > MostThings)
            {
                return null;
            }
            for (int k = 0; k < floor.Squares.Length; k += 2)
            {
                int two = Next();
                (floor.Squares[k], floor.Squares[k + 1]) = ((Ground)(two & 15), (Ground)(two >> 4));
                if (!Enum.IsDefined(floor.Squares[k]) || !Enum.IsDefined(floor.Squares[k + 1]))
                {
                    return null;
                }
            }
            var all = new BlueThing[things];
            for (int k = 0; k < things; k++)
            {
                all[k].What = (Thing)Next();
            }
            var places = Enumerable.Range(0, things).Select(_ => Next()).ToArray();
            for (int k = 0; k < things; k++)
            {
                int kind = Next(), place = places[k] | (kind & 1) << 8;
                (all[k].X, all[k].Y, all[k].Kind) = ((byte)(place % (2 * Wide)), (byte)(place / (2 * Wide)), (byte)(kind >> 1));
                if (!Enum.IsDefined(all[k].What) || all[k].What == Thing.None || all[k].Y >= 2 * High || all[k].Kind >= BuildItems.KindsOf(all[k].What))
                {
                    return null;
                }
            }
            floor.Things.AddRange(all);
            tower.Floors.Add(floor);
        }
        why = at == length ? null : Broken;
        return why == null ? tower : null;
    }

    private static byte[] From64(string text)
    {
        var bytes = new byte[text.Length * 3 / 4 + 3];
        return Convert.TryFromBase64String(text.Replace('-', '+').Replace('_', '/').PadRight((text.Length + 3) / 4 * 4, '='), bytes, out int n) ? bytes[..n] : null;
    }

    // (a checksum against a letter lost on the way, no seal: who wants to change a tower may do so)
    private static uint Sum(ReadOnlySpan<byte> bytes)
    {
        uint sum = 0xffffffff;
        foreach (byte b in bytes)
        {
            sum ^= b;
            for (int k = 0; k < 8; k++)
            {
                sum = (sum & 1) != 0 ? sum >> 1 ^ 0xedb88320 : sum >> 1;
            }
        }
        return ~sum;
    }
}
