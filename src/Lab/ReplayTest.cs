using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_REPLAY=from:frames: a replay is recorded from that frame of the climb on while he walks about and strikes, then it is
/// played (as a bug report is). With HB_ROBOT=1 the walker goes up floor by floor meanwhile.
/// In which frame is the first thing different: where he is, his hearts, the foes?
internal sealed class ReplayTest
{
    private readonly record struct Moment(int Floor, int Storey, int X, int Y, int Health, int Foes, int Rupees, int Loot);

    private static readonly List<Moment> s_first = new(), s_again = new();
    private static ReplayRecord s_record;

    /// The recording is being played.
    public static bool Again => s_record != null;

    // "3 at 0, 4 at 512": when he came to which floor
    private static string Floors(List<Moment> all) => string.Join(", ", all.Select((m, i) => (m.Storey, i)).Where(p => p.Storey >= 0 && (p.i == 0 || all.Take(p.i).LastOrDefault(b => b.Storey >= 0, new Moment()).Storey != p.Storey)).Select(p => $"{p.Storey} at {p.i}"));

    private static int s_t, s_from, s_frames;

    public static void Load()
    {
        var list = Lab.List("REPLAY")[0];
        (s_from, s_frames) = (list[0], list[1]);
        Game.Events.Frame.Ended.Subscribe(_ => Ended(), HandlerOrder.Late);   // (after the tower's own turn)
    }

    /// HB_REPLAYOPEN=file, with HB_BEGIN=0: a recording of another run (its saves/replays/walk), opened in a game that knows nothing of it.
    public static void Open()
    {
        int wait = 0, same = 0;
        string[] first = File.ReadAllLines(Lab.Text("REPLAYOPEN") + ".moments");
        Game.Events.Frame.Ended.Subscribe(_ =>
        {
            if (s_record == null)
            {
                if (Game.World.IsPlaying && ++wait == 40)
                {
                    s_record = ReplayRecord.Load(Lab.Text("REPLAYOPEN"));
                    Tower.Say($"REPLAY opened, {s_record?.Frames} frames; reasons against it: {string.Join("; ", Game.Replay.Play(s_record))}");
                }
                return;
            }
            if (s_again.Count >= first.Length)
            {
                return;
            }
            s_again.Add(Now());
            string now = s_again[^1].ToString();
            if (now == first[s_again.Count - 1])
            {
                same++;
            }
            else if (s_again.Count - same < 4)
            {
                Tower.Say($"   frame {s_again.Count - 1}: first {first[s_again.Count - 1]}, again {now}");
            }
            if (s_again.Count == first.Length)
            {
                Tower.Say($"REPLAY RESULT, opened afresh: {same} of {first.Length} frames the same");
            }
        }, HandlerOrder.Late);
    }

    // the lab's climb has no game file: here it gets one, as a player's has (replays only know those)
    private static void AsAFile()
    {
        var files = Tower.Now.Part<Files>();
        var climb = Tower.Now.Climb;
        climb.Id = 12345;
        climb.Counter = 1;
        var block = Block.OfGame();
        Block.SetMark(block, climb.Id);
        Block.ToGame(block);
        const System.Reflection.BindingFlags own = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
        block.CopyTo((byte[])typeof(Files).GetField("_block", own).GetValue(files), 0);
        block.CopyTo((byte[])typeof(Files).GetField("_world", own).GetValue(files), 0);
        typeof(Files).GetField("_file", own).SetValue(files, 1);
        typeof(Files).GetProperty("Current", own).SetValue(files, climb);
        typeof(Files).GetMethod("TellTime", own).Invoke(files, null);
        Tower.Say($"file mark {Block.MarkOf(Block.OfGame())}, module {Game.World.Module}, srm {Game.Memory.srm_var1}");
        if (Game.Memory.srm_var1 == 0)
        {
            Game.Memory.srm_var1 = 2;
        }
    }

    // every byte of the game's memory at some frames, as Triforge's own check sums it up
    private static readonly Dictionary<int, byte[]> s_bytes = new();
    private static readonly Dictionary<int, Dictionary<string, string>> s_mine = new();

    private static void Bytes(int frame, bool again)
    {
        if (frame > 24 && frame % 60 is not (1 or 57) || frame > 60 * 20)
        {
            return;
        }
        var mine = Snapshot.Take(Tower.Now) == null ? null : Snapshot.Fields(Tower.Now);
        if (!again)
        {
            s_mine[frame] = mine;
        }
        else if (s_mine.GetValueOrDefault(frame) is { } then && mine != null && then.Keys.Where(k => then[k] != mine.GetValueOrDefault(k)).ToList() is { Count: > 0 } differ)
        {
            Tower.Say($"MINE frame {frame}: " + string.Join(" ", differ.Select(k => then[k].Length < 40 ? $"{k}:{then[k]}>{mine[k]}" : k)));
        }
        byte[] now = [.. Game.Memory.g_ram, .. Game.Memory.sram];   // (from 20000 on: the save memory)
        if (!again)
        {
            s_bytes[frame] = now;
            return;
        }
        var was = s_bytes.GetValueOrDefault(frame);
        var other = Enumerable.Range(0, was?.Length ?? 0).Where(k => was[k] != now[k]).ToList();
        if (other.Count > 0)
        {
            Tower.Say($"BYTES (the list of pictures last) frame {frame}: {other.Count} other: " + string.Join(" ", other.OrderBy(k => k is >= 0x800 and < 0xA20).Take(40).Select(k => $"{k:X}:{was[k]:X2}>{now[k]:X2}")));
        }
    }

    private static Moment Now()
    {
        int foes = 17;
        for (int k = 0; k < 16; k++)
        {
            foes = foes * 31 + (Game.Memory.Get_sprite_state(k) == 0 ? 0 : 1 + Game.Memory.Get_sprite_type(k) + 256 * (Game.Memory.Get_sprite_x_lo(k) + 256 * Game.Memory.Get_sprite_y_lo(k)));
        }
        return new Moment((int)(Game.World.Room ?? 0), Tower.Now.Here?.Number ?? -1, Game.Link.X, Game.Link.Y, Game.Memory.link_health_current, foes, Game.Link.Rupees, Tower.Now.Climb?.Xp ?? -1);
    }

    private static void Ended()
    {
        if (s_record == null)
        {
            if (!Tower.Now.Climbing || Tower.Now.Here == null && s_t == 0 || s_t == 0 && Tower.Now.Frame < s_from)
            {
                return;
            }
            if (s_t++ == 0)
            {
                AsAFile();
                Tower.Say($"REPLAY recording from frame {Tower.Now.Frame}, floor {Tower.Now.Here.Number}, Link at {Tower.Now.Here.LinkAt}, mode {Modes.IsHard}");
                for (int k = 0; k < 4; k++)
                {
                    var watch = System.Diagnostics.Stopwatch.StartNew();
                    int size = Snapshot.Take(Tower.Now)?.Length ?? 0;
                    Tower.Say($"SNAPSHOT {size} letters in {watch.Elapsed.TotalMilliseconds:F1} ms");
                }
                Game.Replay.Record();
            }
            else
            {
                Bytes(s_first.Count, false);
                s_first.Add(Now());
            }
            int way = (int)((uint)(s_t / 37 * 2654435761L) >> 13) & 3;
            if (Lab.Text("ROBOT") != "1" && !Lab.Has("HOLD") && !Lab.Has("DUEL"))
            {
                Robot.Keys = (16 << way) | (s_t % 23 < 3 ? (int)Buttons.B : 0);
            }
            if (s_t > s_frames)
            {
                s_record = Game.Replay.StopRecording();
                File.WriteAllLines(s_record.Save("walk") + ".moments", s_first.Select(m => m.ToString()));   // (to open it in a game started afresh: HB_REPLAYOPEN)
                Robot.Keys = 0;
                var why = Game.Replay.Play(s_record);
                Tower.Say($"REPLAY {s_record.Frames} frames recorded, now played; reasons against it: {string.Join("; ", why)}");
            }
            return;
        }
        Bytes(s_again.Count, true);
        s_again.Add(Now());
        if (Game.Replay.IsPlaying && s_again.Count < s_frames + 60)
        {
            return;
        }
        // (one frame more or less between the two lists: the better of them counts)
        int best = -1, shift = 0, same = 0;
        foreach (int d in new[] { 0, 1, -1, 2 })
        {
            int n = 0, all = 0;
            bool still = true;
            for (int i = 2; i < s_first.Count; i++)
            {
                if (i + d >= 0 && i + d < s_again.Count)
                {
                    bool equal = s_first[i] == s_again[i + d];
                    all += equal ? 1 : 0;
                    still &= equal;
                    n += still ? 1 : 0;
                }
            }
            if (n > best || n == best && all > same)
            {
                (best, shift, same) = (n, d, all);
            }
        }
        Tower.Say($"REPLAY RESULT: {s_first.Count} frames; the same from the start for {best} frames, {same} frames the same in all (shift {shift})");
        if (Enumerable.Range(2, Math.Max(0, Math.Min(s_first.Count, s_again.Count) - 2)).Where(i => s_first[i] != s_again[i]).ToList() is { Count: > 0 } others)
        {
            Tower.Say($"   without a shift {others.Count} are other, the first is {others[0]}: {s_first[others[0]]}, again {s_again[others[0]]}");
        }
        for (int i = best + 2; i < s_first.Count && i < best + 5; i++)
        {
            Tower.Say($"   frame {i}: first {s_first[i]}, again {(i + shift < s_again.Count ? s_again[i + shift] : null)}");
        }
        Tower.Say($"FLOORS first: {Floors(s_first)}");
        Tower.Say($"FLOORS again: {Floors(s_again)}");
        Tower.Say($"   end: first {s_first[^1]}, again {s_again[^1]}");
        Robot.Finished = true;
        s_from = int.MaxValue;
    }
}
