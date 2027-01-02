using System.Reflection;
using Triforge.Api;

namespace HyruleBelow.Lab;

/// The music. (Write what is heard with --WAV=file.)
/// HB_CHOOSE=block0=tune:21,garden=file:Test/test-2.wav: what the places have. HB_MUSICFILES=1: files to choose, in Music/Test:
/// test-1 to test-6.wav (steady tones of 300, 400 ... Hz), nothing.wav (silence), broken.ogg, cut.ogg.
/// HB_BEND=climbs:falls, each 0 or 1: the two switches. HB_MUTE=1: the bender takes all music away: what is left does not cancel out.
/// HB_NOBUS=1: other mods have taken all buses. HB_BENDER=folder: the bender alone, with made-up music, as raw floats.
/// HB_PAGES=folder: the soundtrack's page as pictures, 256 and 398 wide. HB_SHUFFLE=1: the mix. HB_SAYMUSIC=1: which song the sound chip plays (0: none, a file does), at each change.
internal sealed class SoundTest : Part
{
    private const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    public override bool OnStage => true;

    public override void Begin(bool resumed)
    {
        if (Lab.Has("MUSICFILES"))
        {
            Files();
        }
        foreach (string choice in Lab.Text("CHOOSE").Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            int k = choice.IndexOf('=');
            Soundtrack.Choose(choice[..k], choice[(k + 1)..]);
        }
        if (Lab.Has("SHUFFLE"))
        {
            Soundtrack.Shuffle();
            Tower.Say("SHUFFLE " + string.Join(", ", Soundtrack.Places.Select(p => p.Id + "=" + Soundtrack.For(p.Id))));
        }
        if (Lab.List("BEND") is [var bend, ..])
        {
            typeof(Options).GetProperty("MusicClimbs").SetValue(null, bend[0] != 0);
            typeof(Options).GetProperty("MusicFalls").SetValue(null, bend[1] != 0);
        }
        if (Lab.Has("BENDER"))
        {
            Bender(Lab.Text("BENDER"));
        }
    }

    public override void Load()
    {
        for (int k = 0; k < 4 && Lab.Has("NOBUS"); k++)
        {
            Game.Sound.CreateBus(Tower.Context, "taken");
        }
    }

    private static void MuteAndPages()
    {
        if (Lab.Has("MUTE"))
        {
            MusicClimbs.Loud(0, .01f);
        }
        if (Tower.Frame == 30)
        {
            Tower.Say("JUKEBOX has room on " + string.Join(" ", Enumerable.Range(1, 19).Select(k => k * 5).Where(f => Tower[f] != null && (f % 10 == 0 || f == 95) && Jukebox.Fits(Tower[f].Storey))));
        }
        if (Tower.Frame == 30 && Lab.Has("PAGES") && !char.IsDigit(Lab.Text("PAGES")[0]))
        {
            Pages(Lab.Text("PAGES"));
        }
    }

    private int _chip = -1;

    public override void Always()
    {
        if (Lab.Has("SAYMUSIC") && Game.Memory.Byte(0x648) != _chip)
        {
            _chip = Game.Memory.Byte(0x648);
            Tower.Say($"{Tower.Frame}: the chip plays {_chip}, asked {(int)Game.Sound.LastMusic}, bus {MusicClimbs.HasBus}, music off {Game.Sound.MusicOff}");
        }
        MuteAndPages();
    }

    private static void Files()
    {
        string folder = Path.Combine(Soundtrack.Home, "Test");
        Directory.CreateDirectory(folder);
        for (int k = 1; k <= 7; k++)
        {
            const int frames = 44100 * 6;
            using var to = new BinaryWriter(File.Create(Path.Combine(folder, k == 7 ? "nothing.wav" : $"test-{k}.wav")));
            to.Write("RIFF"u8); to.Write(36 + frames * 4); to.Write("WAVEfmt "u8); to.Write(16); to.Write((short)1); to.Write((short)2); to.Write(44100); to.Write(176400); to.Write((short)4); to.Write((short)16);
            to.Write("data"u8); to.Write(frames * 4);
            for (int i = 0; i < frames; i++)
            {
                short s = (short)(k == 7 ? 0 : 6000 * Math.Sin(Math.Tau * (200 + 100 * k) * i / 44100));
                to.Write(s); to.Write(s);
            }
        }
        File.WriteAllBytes(Path.Combine(folder, "broken.ogg"), new byte[500]);
        // a real one, torn off after its first page: it looks like music and is none
        File.WriteAllBytes(Path.Combine(folder, "cut.ogg"), File.ReadAllBytes(Tower.Context.PathOf("Content/Music/disco.ogg"))[..100]);
    }

    private static void Bender(string folder)
    {
        Directory.CreateDirectory(folder);
        const int rate = 44100, each = 735, blocks = 60 * 24;
        var block = (SoundBusBlock)Activator.CreateInstance(typeof(SoundBusBlock), true);
        var set = typeof(SoundBusBlock).GetMethod("Set", All);
        var bender = new MusicBender();
        float[] input = new float[each * 2], output = new float[each * 2];
        set.Invoke(block, [null, input, output, each, rate]);
        using var ins = new BinaryWriter(File.Create(Path.Combine(folder, "in.raw")));
        using var outs = new BinaryWriter(File.Create(Path.Combine(folder, "out.raw")));
        double phase = 0;
        long bytes = 0, ticks = 0;
        var dice = new Random(5);
        for (int b = 0; b < blocks; b++)
        {
            for (int i = 0; i < each; i++)
            {
                double t = (b * each + i) / (double)rate;
                phase += (220 + 180 * Math.Sin(t * .7)) / rate;
                float tone = (float)(.25 * Math.Sin(Math.Tau * phase) + .02 * (dice.NextDouble() - .5));
                (input[i * 2], input[i * 2 + 1]) = (tone, tone * .8f);
            }
            // 0-4 s nothing; 4-6 a short fall; 6-9 nothing; 9-18 a very long one; from 19 at the top
            double s = b / 60.0;
            bender.Backwards = s is >= 4 and < 6 or >= 9 and < 18;
            bender.Height = s >= 19 ? 1 : 0;
            Array.Clear(output);
            long before = GC.GetAllocatedBytesForCurrentThread(), start = System.Diagnostics.Stopwatch.GetTimestamp();
            bender.Bend(block);
            ticks += System.Diagnostics.Stopwatch.GetTimestamp() - start;
            bytes += b == 0 ? 0 : GC.GetAllocatedBytesForCurrentThread() - before;
            foreach (float v in input) ins.Write(v);
            foreach (float v in output) outs.Write(v);
        }
        Tower.Say($"BENDER: {blocks} blocks, {bytes} bytes made, {ticks * 1000.0 / System.Diagnostics.Stopwatch.Frequency / blocks:F3} ms each");
    }

    private static void Pages(string folder)
    {
        Directory.CreateDirectory(folder);
        var input = (ScreenInput)Activator.CreateInstance(typeof(ScreenInput), true);
        foreach (int wide in new[] { 256, 398 })
        {
            var page = new SoundtrackPage();
            typeof(ScreenInput).GetProperty("Frame").SetValue(input, 2);
            Shot("places");
            Press(Buttons.Down, 2);
            Press(Buttons.A, 1);
            Shot("game");
            Press(Buttons.Right, 1);
            Press(Buttons.Down, 3);
            Press(Buttons.A, 1);
            Shot("songs");
            Press(Buttons.Left, 2);
            Press(Buttons.Down, 2);
            Press(Buttons.A, 1);
            Shot("files");
            page.OnClose();

            void Press(Buttons button, int times)
            {
                for (int k = 0; k < times; k++)
                {
                    typeof(ScreenInput).GetProperty("Pressed").SetValue(input, button);
                    page.Update(input);
                    typeof(ScreenInput).GetProperty("Pressed").SetValue(input, Buttons.None);
                }
            }

            void Shot(string name)
            {
                var canvas = (Canvas)Activator.CreateInstance(typeof(Canvas), All, null, [wide, 224], null);
                page.Draw(canvas);
                var pixels = (Microsoft.Xna.Framework.Color[])typeof(Canvas).GetField("Pixels", All).GetValue(canvas);
                using var to = new BinaryWriter(File.Create(Path.Combine(folder, $"{name}_{wide}.rgb")));
                foreach (var c in pixels)
                {
                    to.Write(c.R); to.Write(c.G); to.Write(c.B);
                }
            }
        }
    }
}
