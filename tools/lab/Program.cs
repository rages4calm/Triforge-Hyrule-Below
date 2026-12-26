using System.Diagnostics;
using System.IO.Compression;
using Triforge;
using Triforge.Api;
using Triforge.Host;
using Triforge.Host.DevTools;
using Triforge.Modding;
using Triforge.ZeldaGame;

// lab PROFILE ASSETS FRAMES [--SHOT=F;F.. --OUT=DIR --HOLD=from-to:mask;.. --DRAW=1 --anything the mod reads]
internal static class Lab
{
    sealed class Services : IHostServices
    {
        public bool PortAdditions => true; public void OpenOptions() { } public void ResetToTitle() => ZeldaRtl.Reset(true); public void Quit() => Stop = true;
        public void ImposeViewShape((int Sides, bool Taller, bool WideCamera)? shape) { } public void NoteViewShift(int x, int y) { } public (int X, int Y) ViewShiftOffset() => (0, 0);
        public (int X, int Y) Bg1ShiftOffset(int quarters, ref int partX, ref int partY) => (0, 0); public bool HudMoved => false; public (int X, int Y) HudShift(HudPiece piece) => (0, 0);
        public (int X, int Y) HudPictureShift(int x, int y, int width, int height, string of) => (0, 0);
    }
    static bool Stop;
    static System.Reflection.FieldInfo s_keys, s_done; static bool s_looked;   // a robot in the mod: the public static int Keys of its mod class
    static int RobotKeys() { if (!s_looked) { s_looked = true; foreach (var m in AppDomain.CurrentDomain.GetAssemblies()) if (m.GetType("HyruleBelowMod")?.GetField("Keys") is { } k) { s_keys = k; s_done = m.GetType("HyruleBelowMod").GetField("Finished"); } } return s_keys == null ? 0 : (int)s_keys.GetValue(null); }
    static string Get(string n, string d = "") => LaunchArgs.Get(n) ?? d;

    static int Main(string[] a)
    {
        LaunchArgs.Use(a.Skip(3)); var t = Stopwatch.StartNew(); int frames = int.Parse(a[2]);
        GameFolders.PlayProfile(Path.GetFullPath(a[0])); GameFolders.UseAssets(Path.GetFullPath(a[1]));
        var runner = new GameRunner(new AudioOutput(), new AutoTest(false));
        GameHost.Services = new Services(); ModHost.Connect(); GameHost.Events = new Triforge.Engine.Settings.GameFileEvents(GameHost.Events);
        Triforge.Engine.Settings.SettingsStore.Applied += runner.ApplySettings;
        var cfg = GameStartup.LoadSettings(); GameStartup.LoadGame(cfg); runner.ApplySettings(); GameStartup.ConfigureGame(cfg); GameStartup.ApplyPictureShape(cfg);
        ModImage.Decoder = Png.Read; ModLoader.LoadAll(); if (!ModLoading.Finished) ModLoading.Finish(); ModStartup.FinishMods(); if (!ModHooks.Started) ModHooks.Start();
        foreach (var e in ModLoader.Entries) if (e.Problem.Length != 0) Console.WriteLine($"mod not loaded: {e.Folder}: {e.Problem}");
        long boot = t.ElapsedMilliseconds; var shots = Get("SHOT").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToHashSet(); string dir = Get("OUT", ".");
        var hold = Get("HOLD").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(h => { var r = h.Split(':'); var f = r[0].Split('-'); return (From: int.Parse(f[0]), To: int.Parse(f[1]), Mask: int.Parse(r[1])); }).ToArray();
        int w = 256 + ZeldaRtl.Env.ppu.extraLeftRight * 2, h = cfg.ExtendY ? 240 : 224; var buf = new byte[w * h * 4]; bool all = Get("DRAW") == "1"; double draw = 0, run = 0; int drawn = 0, bad = 0; t.Restart();
        // the frames counted (shots, buttons, FRAMES) start once Link is at the place asked (TF_TESTHERE)
        bool wait = LaunchArgs.Has("TF_TESTHERE"); int start = 0; while (wait && !EditorTest.IsReady && !EditorTest.HasFailed && start < 6000) { runner.RunFrame(0); start++; if (ZeldaRtl.RunFrameExceptionCount != bad && bad++ < 5) Console.WriteLine($"start frame {start}: {ZeldaRtl.LastRunFrameException}"); }
        if (wait) Console.WriteLine($"lab: {(EditorTest.IsReady ? "there" : "NOT there")} after {start} frames, {t.ElapsedMilliseconds} ms"); t.Restart();
        for (int f = 1; f <= frames && !Stop; f++)
        {
            if (s_done != null && (bool)s_done.GetValue(null)) { Console.WriteLine($"lab: finished at frame {f}"); frames = f; break; }
            int keys = RobotKeys(); foreach (var x in hold) if (f >= x.From && f <= x.To) keys |= x.Mask;
            double t0 = t.Elapsed.TotalMilliseconds; int before = ZeldaRtl.RunFrameExceptionCount; runner.RunFrame(keys); double t1 = t.Elapsed.TotalMilliseconds; run += t1 - t0;
            if (ZeldaRtl.RunFrameExceptionCount != before && bad++ < 5) Console.WriteLine($"frame {f}: {ZeldaRtl.LastRunFrameException}");
            if (all || shots.Contains(f)) { Array.Clear(buf); ZeldaRtl.DrawPpuFrame(buf, w * 4, runner.RenderFlags); draw += t.Elapsed.TotalMilliseconds - t1; drawn++; }
            if (shots.Contains(f)) { Directory.CreateDirectory(dir); Png.Write(Path.Combine(dir, $"f{f}.png"), buf, w, h); }
        }
        if (dir != ".") { Array.Clear(buf); ZeldaRtl.DrawPpuFrame(buf, w * 4, runner.RenderFlags); Directory.CreateDirectory(dir); Png.Write(Path.Combine(dir, "last.png"), buf, w, h); }
        Console.WriteLine($"lab: boot {boot} ms, {frames} frames in {t.ElapsedMilliseconds} ms ({run / Math.Max(1, frames):F2} ms a frame, picture {draw / Math.Max(1, drawn):F2} ms), {w}x{h}, module {Ram.main_module_index:X}/{Ram.submodule_index:X} room {Ram.dungeon_room_index:X} link {Ram.link_x_coord},{Ram.link_y_coord}, errors {ZeldaRtl.RunFrameExceptionCount}");
        try { ModLoader.UnloadAll(); } catch (Exception e) { Console.WriteLine("unload: " + e.Message); }
        return ZeldaRtl.RunFrameExceptionCount == 0 ? 0 : 1;
    }
}

internal static class Png
{
    static readonly uint[] Crc = Enumerable.Range(0, 256).Select(n => { uint c = (uint)n; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xedb88320 ^ c >> 1 : c >> 1; return c; }).ToArray();
    static void Chunk(Stream s, string type, byte[] d)
    {
        void U(uint v) { s.WriteByte((byte)(v >> 24)); s.WriteByte((byte)(v >> 16)); s.WriteByte((byte)(v >> 8)); s.WriteByte((byte)v); }
        U((uint)d.Length); uint c = 0xffffffff; foreach (byte b in type.Select(x => (byte)x).Concat(d)) { s.WriteByte(b); c = Crc[(c ^ b) & 255] ^ c >> 8; } U(~c);
    }
    static byte[] Int2(int a, int b, params byte[] more) => new[] { (byte)(a >> 24), (byte)(a >> 16), (byte)(a >> 8), (byte)a, (byte)(b >> 24), (byte)(b >> 16), (byte)(b >> 8), (byte)b }.Concat(more).ToArray();
    public static void Write(string file, byte[] bgrx, int w, int h)
    {
        var raw = new byte[(w * 3 + 1) * h]; for (int y = 0, o = 0; y < h; y++) { raw[o++] = 0; for (int x = 0; x < w; x++) { int i = (y * w + x) * 4; raw[o++] = bgrx[i + 2]; raw[o++] = bgrx[i + 1]; raw[o++] = bgrx[i]; } }
        using var m = new MemoryStream(); using (var z = new ZLibStream(m, CompressionLevel.Fastest, true)) z.Write(raw);
        using var f = File.Create(file); f.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }); Chunk(f, "IHDR", Int2(w, h, 8, 2, 0, 0, 0)); Chunk(f, "IDAT", m.ToArray()); Chunk(f, "IEND", []);
    }
    // the plain kinds: 8 bits, grey / RGB / palette / RGBA, not interlaced
    public static (int, int, uint[]) Read(Stream s)
    {
        using var ms = new MemoryStream(); s.CopyTo(ms); var b = ms.ToArray(); int p = 8, w = 0, h = 0, type = 0; var data = new MemoryStream(); byte[] pal = null, tr = null; int I(int o) => b[o] << 24 | b[o + 1] << 16 | b[o + 2] << 8 | b[o + 3];
        while (p < b.Length) { int n = I(p); string k = System.Text.Encoding.ASCII.GetString(b, p + 4, 4); int o = p + 8; if (k == "IHDR") { w = I(o); h = I(o + 4); type = b[o + 9]; } else if (k == "PLTE") pal = b[o..(o + n)]; else if (k == "tRNS") tr = b[o..(o + n)]; else if (k == "IDAT") data.Write(b, o, n); p += n + 12; }
        data.Position = 0; using var z = new ZLibStream(data, CompressionMode.Decompress); using var r = new MemoryStream(); z.CopyTo(r); var d = r.ToArray(); int c = type switch { 0 => 1, 2 => 3, 3 => 1, 4 => 2, _ => 4 }, row = w * c; var line = new byte[row]; var px = new uint[w * h];
        for (int y = 0, q = 0; y < h; y++)
        {
            int f = d[q++]; var old = (byte[])line.Clone();
            for (int x = 0; x < row; x++) { int l = x >= c ? line[x - c] : 0, u = y > 0 ? old[x] : 0, ul = y > 0 && x >= c ? old[x - c] : 0, v = d[q++]; int pa = Math.Abs(u - ul), pb = Math.Abs(l - ul), pc = Math.Abs(l + u - 2 * ul); line[x] = (byte)(v + f switch { 1 => l, 2 => u, 3 => (l + u) / 2, 4 => pa <= pb && pa <= pc ? l : pb <= pc ? u : ul, _ => 0 }); }
            for (int x = 0; x < w; x++) { int i = x * c; px[y * w + x] = type switch { 0 => 0xff000000u | (uint)line[i] * 0x10101, 2 => 0xff000000u | (uint)(line[i + 2] << 16 | line[i + 1] << 8 | line[i]), 3 => (uint)((tr != null && line[i] < tr.Length ? tr[line[i]] : 255) << 24 | pal[line[i] * 3 + 2] << 16 | pal[line[i] * 3 + 1] << 8 | pal[line[i] * 3]), 4 => (uint)line[i + 1] << 24 | (uint)line[i] * 0x10101, _ => (uint)(line[i + 3] << 24 | line[i + 2] << 16 | line[i + 1] << 8 | line[i]) }; }
        }
        return (w, h, px);
    }
}
