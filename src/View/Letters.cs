using Triforge.Api;

namespace HyruleBelow;

/// The letters of our own boxes, titles and names: the game's, as Game.Texts.Picture gives them. Except on the Japanese
/// version. Its font lies in another order and at another size, and Picture reads it as the American one: a line became
/// black scraps many times too wide, so the lift voice was a big dark box with nothing to read. There we write with
/// letters of our own, drawn here.
internal static class Letters
{
    public const int Height = 16;

    private const uint Edge = 0xff181818;
    private const int Top = 3, Rows = 10, Space = 4;   // the first row of a capital; rows of a letter with its tail

    private static readonly Dictionary<char, string[]> s_own = new();

    /// The version played has the Japanese font.
    public static bool AreOurs => Game.Edition.IsJapanese;

    /// A line of text, 16 pixels high, with a dark edge.
    public static ModImage Picture(string text, uint color = 0xfff8f8f8) => AreOurs ? Own(text ?? "", color) : Game.Texts.Picture(text, color);

    /// Every letter of this can be shown (a name in kana cannot, with ours).
    public static bool CanWrite(string text)
    {
        if (!AreOurs)
        {
            return true;
        }
        Read();
        return text.All(c => c == ' ' || Shape(c) != null);
    }

    private static ModImage Own(string text, uint color)
    {
        Read();
        text = text.Replace("\u2026", "...").Replace('\u2019', '\'').Replace('\u2018', '\'').Replace('\u201c', '"').Replace('\u201d', '"').Replace('\u2013', '-').Replace('\u2014', '-');
        int w = 2 + text.Sum(c => Shape(c) is { } s ? s[0].Length + 1 : Space);
        var px = new uint[w * Height];
        int left = 1;
        foreach (char c in text)
        {
            if (Shape(c) is not { } shape)
            {
                left += Space;
                continue;
            }
            for (int y = 0; y < Rows; y++)
            {
                for (int x = 0; x < shape[0].Length; x++)
                {
                    if (shape[y][x] == '#')
                    {
                        px[(Top + y) * w + left + x] = color;
                    }
                }
            }
            left += shape[0].Length + 1;
        }
        // the edge: every free pixel beside a letter's
        var letters = (uint[])px.Clone();
        for (int k = 0; k < px.Length; k++)
        {
            for (int n = 0; n < 9 && px[k] == 0; n++)
            {
                int x = k % w + n % 3 - 1, y = k / w + n / 3 - 1;
                if ((uint)x < w && (uint)y < Height && letters[y * w + x] != 0)
                {
                    px[k] = Edge;
                }
            }
        }
        return new ModImage(w, Height, px);
    }

    // (a letter with an accent is written without it; nothing known: a gap)
    private static string[] Shape(char c)
    {
        if (c == ' ')
        {
            return null;
        }
        return s_own.GetValueOrDefault(c) ?? s_own.GetValueOrDefault(c.ToString().Normalize(System.Text.NormalizationForm.FormD)[0]);
    }

    private static void Read()
    {
        if (s_own.Count > 0)
        {
            return;
        }
        foreach (var (letters, sheet) in s_sheets)
        {
            var rows = sheet.Split('\n').Select(r => r.Trim('\r').Split(' ')).ToArray();
            for (int k = 0; k < letters.Length; k++)
            {
                s_own[letters[k]] = rows.Select(r => r[k]).ToArray();
            }
        }
    }

    // drawn by hand for this mod: '#' is the letter, '.' is free, a space parts two letters
    private static readonly (string Letters, string Sheet)[] s_sheets =
    {
        ("ABCDEFGHIJKLM",
            """
            .##. ###. .### ###. #### #### .### #..# ### ..## #..# #... #...#
            #..# #..# #... #..# #... #... #... #..# .#. ...# #..# #... ##.##
            #..# #..# #... #..# #... #... #... #..# .#. ...# #.#. #... ##.##
            #..# ###. #... #..# ###. ###. #... #### .#. ...# ##.. #... #.#.#
            #### #..# #... #..# #... #... #.## #..# .#. ...# ##.. #... #.#.#
            #..# #..# #... #..# #... #... #..# #..# .#. ...# #.#. #... #...#
            #..# #..# #... #..# #... #... #..# #..# .#. #..# #..# #... #...#
            #..# ###. .### ###. #### #... .### #..# ### .##. #..# #### #...#
            .... .... .... .... .... .... .... .... ... .... .... .... .....
            .... .... .... .... .... .... .... .... ... .... .... .... .....
            """),
        ("NOPQRSTUVWXYZ",
            """
            #...# .##. ###. .##. ###. .### ##### #..# #...# #...# #...# #...# ####
            ##..# #..# #..# #..# #..# #... ..#.. #..# #...# #...# #...# #...# ...#
            ##..# #..# #..# #..# #..# #... ..#.. #..# #...# #...# .#.#. #...# ...#
            #.#.# #..# #..# #..# #..# .##. ..#.. #..# #...# #.#.# ..#.. .#.#. ..#.
            #.#.# #..# ###. #..# ###. ...# ..#.. #..# #...# #.#.# ..#.. ..#.. .#..
            #..## #..# #... #..# #.#. ...# ..#.. #..# .#.#. #.#.# .#.#. ..#.. #...
            #..## #..# #... #.#. #..# ...# ..#.. #..# .#.#. ##.## #...# ..#.. #...
            #...# .##. #... .#.# #..# ###. ..#.. .##. ..#.. #...# #...# ..#.. ####
            ..... .... .... .... .... .... ..... .... ..... ..... ..... ..... ....
            ..... .... .... .... .... .... ..... .... ..... ..... ..... ..... ....
            """),
        ("abcdefghijklm",
            """
            .... #... ... ...# .... .## .... #... # .# #... #. .....
            .... #... ... ...# .... #.. .... #... . .. #... #. .....
            .... #... ... ...# .... #.. .... #... . .. #... #. .....
            .##. ###. .## .### .##. ### .### ###. # .# #..# #. ##.#.
            ...# #..# #.. #..# #..# #.. #..# #..# # .# #.#. #. #.#.#
            .### #..# #.. #..# #### #.. #..# #..# # .# ##.. #. #.#.#
            #..# #..# #.. #..# #... #.. #..# #..# # .# #.#. #. #.#.#
            .### ###. .## .### .### #.. .### #..# # .# #..# .# #.#.#
            .... .... ... .... .... ... ...# .... . .# .... .. .....
            .... .... ... .... .... ... .##. .... . #. .... .. .....
            """),
        ("nopqrstuvwxyz",
            """
            .... .... .... .... ... ... .#. .... ..... ..... .... .... ....
            .... .... .... .... ... ... .#. .... ..... ..... .... .... ....
            .... .... .... .... ... ... .#. .... ..... ..... .... .... ....
            ###. .##. ###. .### #.# .## ### #..# #...# #...# #..# #..# ####
            #..# #..# #..# #..# ##. #.. .#. #..# #...# #.#.# #..# #..# ...#
            #..# #..# #..# #..# #.. .#. .#. #..# #...# #.#.# .##. #..# .##.
            #..# #..# #..# #..# #.. ..# .#. #..# .#.#. #.#.# #..# #..# #...
            #..# .##. ###. .### #.. ##. .## .### ..#.. .#.#. #..# .### ####
            .... .... #... ...# ... ... ... .... ..... ..... .... ...# ....
            .... .... #... ...# ... ... ... .... ..... ..... .... .##. ....
            """),
        ("0123456789.,:",
            """
            .##. .#. .##. ###. #..# #### .##. #### .##. .##. . .. .
            #..# ##. #..# ...# #..# #... #... ...# #..# #..# . .. .
            #..# .#. ...# ...# #..# #... #... ...# #..# #..# . .. .
            #..# .#. ...# .##. #..# ###. ###. ..#. .##. .### . .. #
            #..# .#. ..#. ...# #### ...# #..# ..#. #..# ...# . .. .
            #..# .#. .#.. ...# ...# ...# #..# .#.. #..# ...# . .. .
            #..# .#. #... ...# ...# #..# #..# .#.. #..# ...# . .. .
            .##. ### #### ###. ...# .##. .##. .#.. .##. .##. # .# #
            .... ... .... .... .... .... .... .... .... .... . #. .
            .... ... .... .... .... .... .... .... .... .... . .. .
            """),
        (";!?'\"-+/()%&*",
            """
            .. # .##. # #.# ... ... ...# .# #. #..# .#.. ...
            .. # #..# # #.# ... ... ...# #. .# ...# #.#. ...
            .. # ...# . ... ... ... ..#. #. .# ..#. #.#. #.#
            .# # ..#. . ... ... .#. ..#. #. .# ..#. .#.. .#.
            .. # .#.. . ... ### ### .#.. #. .# .#.. #.## #.#
            .. # .... . ... ... .#. .#.. #. .# .#.. #.#. ...
            .. . .... . ... ... ... #... #. .# #... #.#. ...
            .# # .#.. . ... ... ... #... .# #. #..# .#.# ...
            #. . .... . ... ... ... .... .. .. .... .... ...
            .. . .... . ... ... ... .... .. .. .... .... ...
            """),
        ("#=<>",
            """
            ..... ... ... ...
            .#.#. ... ... ...
            ##### ... ..# #..
            .#.#. ### .#. .#.
            .#.#. ... #.. ..#
            ##### ### .#. .#.
            .#.#. ... ..# #..
            ..... ... ... ...
            ..... ... ... ...
            ..... ... ... ...
            """),
    };
}
