using Triforge.Api;

namespace HyruleBelow;

/// The files of the tower: the question at a new one, how they begin, how a climb is kept, and that a climb and an
/// adventure never get mixed up. It begins and ends the climbs of the Tower; files, save states and the title are nobody
/// else's business.
///
/// A climb is kept in the mod's own data of the game file (FileData) and in a second copy beside it. The file and its climb
/// know each other by a number (Climb.Id) that also stands in the game's own save: so an erased file, an older save or a
/// save state of another game is always recognised.
internal sealed class Files : Part
{
    private const int Slots = 3;
    private const string ToldKey = "told.ownProfile";
    private static readonly Func<StoryProgress> s_calm = () => StoryProgress.ZeldaRescued;

    private readonly byte[] _block = new byte[Block.Size];   // the file's block at the end of the last frame in the tower
    private readonly byte[] _world = new byte[Block.Size];   // the adventure's part of it, as the file was made: nothing up here changes it
    private int _entrance, _start;                           // our own way in: an entrance, and a starting point that uses it
    private int _file;                                       // the file that is played, 1 to 3
    private int _asked;                                      // the file the question is about
    private bool _known;                                     // this file has been looked at since the title
    private bool _aimed;                                     // our starting point is set, and the game has not used it yet
    private bool _borrowed;                                  // a replay runs or ran: until the title nothing is written
    private bool _unsure;                                    // a save state was loaded, and he has not gone on from it yet
    private bool _gameSaves, _stateCame, _justLoaded;
    private uint _moment;                                    // the frame of the climb; the same number stands in the game's memory
    private long _frame, _outAt = -10000;
    private int _outs;
    private Func<StoryProgress> _stepBefore;
    private FilePage _page;

    /// The climb of the file that is played; null: none.
    public Climb Current { get; private set; }

    private static ModContext Context => Tower.Context;

    /// This file is the tower's: also while it still loads, and before Begin. (The Cheats mod asks through CheatsLock.)
    public bool IsTowerFile => Current != null || !_known && Loading && Find(FileNumber, Block.OfGame()) != null;

    private static bool Loading => Game.World.Module == GameModule.LoadingFile;

    private static int FileNumber => Math.Clamp(Game.Memory.srm_var1 >> 1, 1, Slots);

    public override void Load()
    {
        // (both lead to the courtyard's room until a climb says where: see Aim)
        var way = Game.World.Entrances.AddLike(EntranceId.LinksHouse, Rooms.Of(0), DungeonId.None);
        _entrance = (int)way;
        _start = Game.Story.AddStartingPoint(way);

        var on = Game.Events;
        on.FileSelect.FileCreated.Subscribe(e => Created(e.File));
        on.FileSelect.FileCopied.Subscribe(e => Copied(e.From, e.To));
        on.FileSelect.FileErased.Subscribe(e => Erased(e.File));
        on.Game.FileStarted.Subscribe(_ => Started());
        on.Game.ModuleChanged.Subscribe(e => Changed(e.Previous, e.Current));
        on.Game.StateLoaded.Subscribe(_ =>
        {
            _stateCame = true;
            ReplayCame();
        });
        on.Input.Read.Subscribe(_ => ReplayCame(), HandlerOrder.Early);   // (Triforge says only after the state that a replay plays. The first frame's
        on.Frame.Starting.Subscribe(_ => ReplayCame());                   // buttons are already the recording's: a ride from before must not take them)
        on.Game.Saving.Subscribe(_ => _gameSaves = true);
        on.Game.Reset.Subscribe(_ => Title());
        on.Program.Quitting.Subscribe(_ => WriteLast());
        on.Program.WhilePaused.Subscribe(_ => KeepPage());
        on.Frame.Ended.Subscribe(_ => EachFrame());
        on.Input.Read.Subscribe(PressStart);
    }

    // ---- a new file: which game shall it be?

    // Named on the file select: he is asked. Made while another one is played (Triforge's option "New game with what you won"):
    // from an adventure it is one more adventure, and from a climb, at the same point, the climb a second time.
    private void Created(int file)
    {
        if (Game.World.Module < GameModule.Dungeon)
        {
            Ask(file);
        }
        else if (Block.MarkOf(Block.OfSlot(Game.Memory.sram, file)) != 0)
        {
            Copied(_file, file);
        }
    }

    private void Ask(int file)
    {
        _asked = file;
        string name = NameOf(file);
        var candidate = new Climb { Name = name, Seed = Rng.SeedOf(name) };
        string reason = Refusal(candidate);
        bool tell = !Context.Settings.Get<bool>(ToldKey) && Enumerable.Range(1, Slots).Any(n => n != file && IsAdventure(n));
        NewFilePage page = null;
        int next = NextTower(file, name);
        Show(page = new NewFilePage(name, next, reason, tell)
        {
            Told = () => Context.Settings.Set(ToldKey, true),
            Done = tower =>
            {
                if (tower)
                {
                    if (page.HasNumber)
                    {
                        (candidate.Name, candidate.Seed) = (Rng.NameOf(name, page.Number), Rng.SeedOf(name, page.Number));
                        Context.Settings.Set(TowersKey(name), Math.Max(page.Number, next - 1));
                    }
                    if (page.Mode == Mode.Guest && page.Friend is { } friend)
                    {
                        // (the same dice for everybody who climbs it)
                        (candidate.Blue, candidate.BlueId) = (friend.ToCode(), page.FriendId);
                        candidate.Seed = Rng.SeedOf(candidate.Blue);
                    }
                    Modes.Set(candidate, page.Mode, page.Day);
                    Create(file, candidate);
                }
            },
        });
    }

    // Which of his name's towers he has not climbed yet: a new file with the same name shall not be the same tower again.
    // (Towers of the time before they were counted are known by the files that are still there.)
    private int NextTower(int file, string name)
    {
        int last = Math.Max(0, Context.Settings.Get(TowersKey(name), 0));
        for (int other = 1; other <= Slots; other++)
        {
            foreach (var climb in new[] { First(other), Second(other) })
            {
                if (other == file || climb == null || climb.Notes == null || climb.Blue != null || Modes.Of(climb) is Mode.Day or Mode.Rush)
                {
                    continue;
                }
                for (int n = last + 1; n <= last + 9; n++)
                {
                    if (climb.Seed == Rng.SeedOf(name, n))
                    {
                        last = n;
                    }
                }
            }
        }
        return Math.Min(last + 1, NewFilePage.MostTowers);
    }

    private static string TowersKey(string name) => "keep.towers." + Rng.SeedOf(name).ToString("x16");

    // The file is the tower's from now on. (An answer "the normal adventure" changes nothing at all.)
    private void Create(int file, Climb climb)
    {
        var save = Game.Memory.sram;
        var block = Block.OfSlot(save, file);
        if (!Block.IsUsed(block))
        {
            return;   // (a save state was loaded while the question was there)
        }
        PutAside(file);
        climb.Id = (uint)Random.Shared.NextInt64(1, uint.MaxValue);
        climb.Born = Block.Print(block);
        Block.SetMark(block, climb.Id);
        Block.ToSlot(save, file, block);
        WriteSecond(file, climb.ToText());   // on the disk at once: the game writes its save memory only later
        Tower.Say($"file {file} is a climb now: {climb.Name}");
    }

    // Straight in, once the tower was chosen: the file is started for him while the page is dark.
    private void PressStart(InputArgs input)
    {
        if (_page is NewFilePage { Goes: true } && Game.World.Module == GameModule.FileSelect)
        {
            Game.Memory.SetByte(0xC8, (byte)(_asked - 1));   // the fairy, on this file
            input.Held = _frame % 8 < 2 ? Buttons.Start : Buttons.None;
        }
    }

    private bool IsAdventure(int file) => Block.OfSlot(Game.Memory.sram, file) is var block && Block.IsUsed(block) && Find(file, block) == null;

    private static string NameOf(int file) => (Game.Ui.FileSelect.FileName(file) ?? "").Trim() is { Length: > 0 } name ? name : "LINK";

    // ---- a file begins

    private void Started()
    {
        _file = FileNumber;
        _borrowed = false;
        _justLoaded = false;
        if (_page is NewFilePage)
        {
            Drop();
        }
        _unsure = false;
        var block = Block.OfGame();
        var climb = Find(_file, block);
        _known = true;
        if (climb == null)
        {
            Forget();
            return;
        }
        var kept = Block.FromText(climb.Link);
        if (Refusal(climb) is { } reason)
        {
            SendAway(reason);
        }
        else if (kept != null && !Block.SameWorld(kept, block))
        {
            // It was played while the mod was away: the tower would write over that adventure, or the adventure over the tower.
            Show(new TextPage("This file was played without Hyrule Below.", $"Your climb on floor {climb.Floor} is still here. If it goes on, what you did in the adventure since then is lost.",
                "Go on with the adventure", "Back to the tower")
            {
                Done = tower =>
                {
                    if (!Loading)
                    {
                        return;   // (a save state was loaded over the question)
                    }
                    if (tower)
                    {
                        Enter(climb, kept);
                        Greet(climb);
                    }
                    else
                    {
                        BackToAdventure(climb);
                    }
                },
            });
        }
        else
        {
            Enter(climb, kept ?? block);
            Greet(climb);
        }
    }

    // A file with a climb already begun was chosen: which one was it? (Never after a loss, a save state or in a new climb.)
    private void Greet(Climb climb)
    {
        if (Current == climb && climb.Counter > 0)
        {
            Tower.Announce(Modes.Greeting(climb));
        }
    }

    // The climb whose file this is, the newer of its two copies. Null: the file is a normal adventure.
    private Climb Find(int file, byte[] block)
    {
        if (!Block.IsUsed(block))
        {
            return null;
        }
        uint mark = Block.MarkOf(block);
        uint print = mark == 0 ? Block.Print(block) : 0;
        Climb found = null;
        foreach (var climb in new[] { First(file), Second(file) })
        {
            // (no mark, but just as it was named: the program was closed before the game wrote the marked one)
            bool its = climb != null && climb.Id != 0 && (mark != 0 ? climb.Id == mark : climb.Born == print);
            if (its && (found == null || climb.Counter > found.Counter))
            {
                found = climb;
            }
        }
        return found ?? (mark != 0 ? Rescue(file, mark, block) : null);
    }

    // The file carries a tower's number, but its climb is gone or cannot be read. Without the mod the game copies a file, but
    // not its climb: then another file has it. Else the climb begins again, with what he has.
    private Climb Rescue(int file, uint mark, byte[] block)
    {
        for (int other = 1; other <= Slots; other++)
        {
            foreach (var climb in new[] { First(other), Second(other) })
            {
                if (other != file && climb?.Id == mark)
                {
                    return climb;
                }
            }
        }
        string name = NameOf(file);
        Tower.Say($"file {file}: its climb cannot be read, a new one begins with what he has");
        return new Climb { Id = mark, Name = name, Seed = Rng.SeedOf(name), Link = Block.ToText(block) };
    }

    // The climb takes over the file that is loading: his things from it, and into the tower instead of Link's house.
    private void Enter(Climb climb, byte[] block)
    {
        Leave();
        if (climb.Link == null)
        {
            Block.EmptyHands(block);
        }
        Block.Settle(block, climb.Id);
        block.CopyTo(_block, 0);
        block.CopyTo(_world, 0);
        Block.ToGame(block);
        Current = climb;
        TellTime();

        // The world he sees is the one after the rainy night, and the file's own story stays untouched. (With a story that has
        // gone on, the game would give out its own achievement for bringing Zelda to the sanctuary.)
        _stepBefore = Game.Story.WorldStepRule;
        Game.Story.WorldStepRule = s_calm;
        try
        {
            if (Tower.Begin(climb, climb.Counter > 0, true))
            {
                Aim(Tower.Bound.Value);
                return;
            }
        }
        catch (Exception e)
        {
            Tower.Say("the climb could not begin: " + e);
        }
        SendAway("Something went wrong in Hyrule Below. Your climb is safe. The mods' log says what it was.");
    }

    // The game itself puts him there: a file that loads goes to its starting point, and ours leads into the tower.
    private void Aim((Floor Floor, int X, int Y) to)
    {
        Point("kEntranceData_", _entrance, to.Floor, (to.X, to.Y));
        Point("kStartingPoint_", _start, to.Floor, (to.X, to.Y));
        var m = Game.Memory;
        m.which_starting_point = (byte)_start;
        m.death_var4 = 1;       // by the starting point, not by the last door
        m.mosaic_level = 1;     // a file that loads with this one set is not asked where to start (the game clears it by itself)
        _aimed = true;
    }

    // One row of the game's own tables, for a room with the whole of it as the camera's bounds.
    private static void Point(string table, int row, Floor floor, (int X, int Y) place)
    {
        int room = (int)floor.Room;
        int left = (room & 15) * 512, top = (room >> 4 & 0x7F) * 512;                          // where the room is, in the world's pixels
        int cameraX = Math.Clamp(place.X - 128, 0, 256), cameraY = Math.Clamp(place.Y - 112, 0, 272);
        int right = place.X >= 256 ? 1 : 0, lower = place.Y >= 256 ? 1 : 0;                    // the quarter he is in
        int x = left >> 8, y = top >> 8;
        Put("rooms", 2, room);
        Put("playerX", 2, left + place.X);
        Put("playerY", 2, top + place.Y);
        Put("scrollX", 2, left + cameraX);
        Put("scrollY", 2, top + cameraY);
        Put("cameraX", 2, cameraX + 127);
        Put("cameraY", 2, cameraY + 119);
        Put("relativeCoords", 1, y + lower, y, y + lower, y + 1, x + right, x, x + right, x + 1);
        Put("quadrant1", 1, 0x22);
        Put("quadrant2", 1, right << 4 | lower * 2);
        Put("startingBg", 1, 0);
        Put("blockset", 1, Game.Data.Assets.Get("kEntranceData_blockset")[9]);   // the walls' graphics the engine draws room pictures with
        Put("doorwayOrientation", 1, 0);
        Put("doorSettings", 2, 0);
        Put("musicTrack", 1, 0xFF);   // no song: the part for the tunes begins with its own

        void Put(string name, int size, params int[] values)
        {
            var bytes = Game.Data.Assets.Get(table + name);
            int at = row * size * values.Length;
            foreach (int value in values)
            {
                bytes[at++] = (byte)value;
                if (size == 2)
                {
                    bytes[at++] = (byte)(value >> 8);
                }
            }
            Game.Data.Assets.Replace(table + name, bytes);
        }
    }

    // ---- each frame

    private void EachFrame()
    {
        bool first = _frame++ == 0;
        if (Game.Replay.IsPlaying)
        {
            _borrowed = true;
        }
        if (_stateCame)
        {
            _stateCame = false;
            StateCame(first);
        }
        KeepPage();
        if (Current == null || Loading)
        {
            return;
        }
        if (_aimed)
        {
            _aimed = false;
            Game.Memory.which_starting_point = 0;   // the game has used it: one frame is all it ever stands there
        }
        if (IsOut())
        {
            BringBack();
            return;
        }
        Note();
        TellTime();
    }

    // (here too, just after the frame was counted: which of us hears of a frame first is another thing in a replay)
    public override void Always()
    {
        if (Current != null && !IsSwapped)
        {
            TellTime();
        }
    }

    private void TellTime() => Block.MomentOfGame = _moment = (uint)Current.Frames;

    // A save state was loaded a moment ago, and the mods have not heard of it yet. The program asks for our data at that very
    // moment (its bug log keeps a state of its own then), and in our data stands the climb of the state: it must stay.
    private bool IsSwapped => Block.MomentOfGame != _moment;

    // He is somewhere else: another mod's travel, a hole that leads nowhere, whatever took him.
    private static bool IsOut()
    {
        return Game.World.Module switch
        {
            GameModule.Dungeon => Rooms.FloorOf(Game.Memory.dungeon_room_index) < 0,
            GameModule.PreOverworld or GameModule.Overworld or GameModule.PreOverworldSpecial or GameModule.OverworldSpecial => true,
            _ => false,
        };
    }

    // Back to his floor, with what he has now. This is seen in the first frame of the other place, before the game shows it.
    private void BringBack()
    {
        _outs = _frame - _outAt < 600 ? _outs + 1 : 1;
        _outAt = _frame;
        Tower.Say($"he was taken out of the tower ({Game.World.Module}, room {Game.Memory.dungeon_room_index:x}): back to floor {Current.Floor}");
        if (_outs > 4)
        {
            Tower.Say("again and again: to the title");
            SendAway("Something keeps taking Link out of the tower. Your climb is saved. Is there another mod that sends him somewhere?");
            return;
        }
        Again();
    }

    // The climb once more from its start place, as the game does it after a death: the file "loads" again.
    private void Again()
    {
        Note();
        var climb = Current;
        climb.Link = Block.ToText(_block);
        var m = Game.Memory;
        m.main_module_index = (byte)GameModule.LoadingFile;
        m.submodule_index = 0;
        m.subsubmodule_index = 0;
        m.nmi_load_bg_from_vram = 0;
        Enter(climb, (byte[])_block.Clone());
    }

    /// Another climb takes this one's place in the file, and begins as in a new one (a boss rush once more). False: no file is played.
    public bool Renew(Climb fresh)
    {
        if (Current == null)
        {
            return false;
        }
        (fresh.Id, fresh.Born, fresh.Counter) = (Current.Id, Current.Born, Current.Counter);
        Note();
        var m = Game.Memory;
        m.main_module_index = (byte)GameModule.LoadingFile;
        m.submodule_index = 0;
        m.subsubmodule_index = 0;
        m.nmi_load_bg_from_vram = 0;
        Enter(fresh, (byte[])_block.Clone());
        return true;
    }

    private void Changed(GameModule before, GameModule now)
    {
        // The game's own game over, if a blow got through: "continue" loads the file again, without FileStarted.
        if (now == GameModule.LoadingFile && before > GameModule.LoadingFile && Current != null)
        {
            Again();
        }
    }

    private void Note()
    {
        Block.ReadGame(_block);
        Block.TakeWorld(_world, _block);
        Block.Settle(_block, Current.Id);
    }

    // ---- a climb is kept

    /// Writes the climb into the game file, in both copies. Any time in the climb: on every staircase, after every boss.
    public void SaveNow()
    {
        if (Current == null)
        {
            return;
        }
        if (_justLoaded)
        {
            _justLoaded = false;   // (he only stands where the save state put him: the newer climb in the file stays until he goes on)
            return;
        }
        if (!Loading)
        {
            Note();
        }
        _unsure = false;
        Write();
    }

    private void Write()
    {
        if (_borrowed || Game.Replay.IsPlaying)
        {
            return;
        }
        Current.Counter++;
        if (Current.Born != 0 && Block.MarkOf(Block.OfSlot(OnDisk(), _file) ?? _block) == Current.Id)
        {
            Current.Born = 0;   // (the marked file is on the disk: a new game with the same name must not be taken for this one)
        }
        string text = Pack();
        var data = Context.FileData;
        string before = data.GetOf<string>(_file, Climb.Key);
        data.Set(Climb.Key, text);
        try
        {
            data.Save();
        }
        catch (UnauthorizedAccessException e)
        {
            Tower.Say("the climb could not be written: " + e.Message);
        }
        if (data.GetOf<string>(_file, Climb.Key) == before)
        {
            Tower.Say("the climb was not written: this is somebody else's game, or the file is locked");
            return;
        }
        WriteSecond(_file, text);
        Block.ToSlot(Game.Memory.sram, _file, _block);   // so the file select shows his hearts; the game writes it with its next save
    }

    // The climb with everything in it, as text.
    private string Pack()
    {
        Parts.Each("Save", part => part.Save(Current));
        if (Tower.Part<Landlord>().ToKeep is var (morning, block))
        {
            // (guests are in his house: files and states keep the morning, or half a day's money would be his twice)
            block.CopyTo(_block, 0);
            Block.TakeWorld(_world, _block);
            Block.Settle(_block, Current.Id);
            var kept = Climb.FromText(morning);
            (kept.Id, kept.Counter, kept.Born, kept.Link) = (Current.Id, Current.Counter, Current.Born, Block.ToText(_block));
            return kept.ToText();
        }
        Current.Link = Block.ToText(_block);
        return Current.ToText();
    }

    /// The mod's OnSaving: the game saves, or a save state is made. Both take the climb as it is now with them.
    public void OnSaving(ModFileData data)
    {
        bool game = _gameSaves;
        _gameSaves = false;
        if (Current == null || !game && IsSwapped)
        {
            return;
        }
        if (game && Current.Counter > 0)
        {
            Current.Counter++;
        }
        string text = Pack();
        data.Set(Climb.Key, text);
        KeepSnapshot(data, game);
        if (game && !_borrowed && !Game.Replay.IsPlaying)
        {
            _unsure = false;
            WriteSecond(_file, text);
        }
    }

    // Into a state also goes what the climb's own text does not hold, so that a bug report plays the same again.
    private void KeepSnapshot(ModFileData data, bool game)
    {
        string text = null;
        try
        {
            text = game || Tower.Part<Landlord>().ToKeep != null ? null : Snapshot.Take(Tower);
        }
        catch (Exception e)
        {
            Tower.Say("no snapshot of the tower: " + e.Message);
        }
        if (text != null)
        {
            data.Set(Snapshot.Key, text);
        }
        else if (data.Has(Snapshot.Key))
        {
            data.Remove(Snapshot.Key);
        }
    }

    // The title came or the program closes, whatever the player chose: a climb never loses anything. Two cases are left
    // alone: a climb that was never saved begins again from its first moment, and a save state that was loaded and left at
    // once does not write its older climb over the newer one.
    private void WriteLast()
    {
        if (Current != null && Current.Counter > 0 && !_unsure)
        {
            Write();
        }
    }

    private void Title()
    {
        WriteLast();
        Leave();
        _known = false;
    }

    private void Leave()
    {
        if (Current == null)
        {
            return;
        }
        // (first of all: whatever goes wrong from here on, nothing is written into the file that is played next)
        Current = null;
        Tower.End();
        if (Game.Story.WorldStepRule == s_calm)
        {
            Game.Story.WorldStepRule = _stepBefore;
        }
        if (_aimed)
        {
            _aimed = false;
            Game.Memory.which_starting_point = 0;
        }
    }

    // ---- save states

    // A save state holds the whole game, the save memory of all three files too. So it can bring back a game that is not in its
    // file any more, or an old copy of a climb in another file. What is on the disk decides.
    private void StateCame(bool autosave)
    {
        if (_page is NewFilePage)
        {
            Drop();   // the file it asked about is not the one that is there now
        }
        _known = true;
        var module = Game.World.Module;
        bool inFile = module > GameModule.LoadingFile && module != GameModule.Attract && Game.Memory.srm_var1 is >= 2 and <= 2 * Slots;
        var block = inFile ? Block.OfGame() : null;
        uint mark = inFile ? Block.MarkOf(block) : 0;
        var climb = Climb.Read(Context.FileData);
        if (climb?.Id != mark)
        {
            climb = null;
        }
        if (_borrowed)
        {
            // a replay: it is played as it is, whatever is in our own files
            Leave();
            bool whole = false;
            if (climb != null)
            {
                _file = FileNumber;
                whole = GoOn(climb, Context.FileData.Get<string>(Snapshot.Key));
                if (!whole)
                {
                    Resume(climb);
                }
            }
            Tower.Say(climb == null ? $"a replay's state without a climb (mark {mark}, module {module})" : $"a replay's state: floor {climb.Floor}, " + (whole ? "goes on as it was" : "begins at the floor's entry"));
            return;
        }

        var disk = OnDisk();
        int file = inFile ? FileNumber : 0;
        var there = inFile && disk != null ? Find(file, Block.OfSlot(disk, file)) : null;
        bool empty = !inFile || !Block.IsUsed(Block.OfSlot(disk, file));
        if (mark == 0 && there != null)
        {
            Reject(disk, $"File {file} is a climb now. This save state is of the adventure that was in it before.");
        }
        else if (mark != 0 && climb == null)
        {
            Reject(disk, "This save state was made without Hyrule Below. It does not know the tower.");
        }
        else if (mark != 0 && !empty && there?.Id != mark)
        {
            Reject(disk, $"This save state is of a climb that is not in file {file} any more.");
        }
        else
        {
            Mend(disk, file);
            Leave();
            if (climb == null)
            {
                Forget();
                return;
            }
            _file = file;
            if (autosave && there != null && there.Counter > climb.Counter)
            {
                climb = there;   // the program did not close by itself last time: what was saved since then is newer
            }
            climb.Counter = Math.Max(climb.Counter, there?.Counter ?? 0);
            climb.Helped |= !autosave;
            _unsure = _justLoaded = !autosave;
            Resume(climb);
        }
    }

    // A replay counts frames: the tower must be there before the first of them.
    private void ReplayCame()
    {
        if (_stateCame && (_borrowed || Game.Replay.IsPlaying))
        {
            (_borrowed, _stateCame) = (true, false);
            StateCame(false);
        }
    }

    // A replay's state: he stands where he stood, and nothing begins again. False: this state holds no snapshot (he was on a
    // ride, or it is of another version of the mod).
    private bool GoOn(Climb climb, string snapshot)
    {
        if (Snapshot.FloorOf(snapshot) is not { } floor || Rooms.FloorOf((int)(Game.World.Room ?? 0)) != floor)
        {
            return false;
        }
        var memory = Game.Memory.g_ram;
        var before = (byte[])memory.Clone();
        try
        {
            var block = Block.FromText(climb.Link) ?? Block.OfGame();
            block.CopyTo(_block, 0);
            block.CopyTo(_world, 0);
            Current = climb;
            _stepBefore = Game.Story.WorldStepRule;
            Game.Story.WorldStepRule = s_calm;
            if (Tower.Begin(climb, true) && Tower.StandHere(floor, snapshot))
            {
                before.CopyTo(memory, 0);
                TellTime();
                return true;
            }
        }
        catch (Exception e)
        {
            Tower.Say("the replay's climb begins again: " + e);
        }
        before.CopyTo(memory, 0);
        Leave();
        return false;
    }

    // The room is built again: a save state has nothing of a mod's room.
    private void Resume(Climb climb)
    {
        var m = Game.Memory;
        m.main_module_index = (byte)GameModule.LoadingFile;
        m.submodule_index = 0;
        m.subsubmodule_index = 0;
        m.nmi_load_bg_from_vram = 0;
        Enter(climb, Block.FromText(climb.Link) ?? Block.OfGame());
    }

    // The save memory is put back as it is on the disk, so nothing of the state can be saved, and then comes the title.
    private void Reject(byte[] disk, string reason)
    {
        Leave();
        disk?.CopyTo(Game.Memory.sram, 0);
        Forget();
        SendAway(reason);
    }

    // The other files, where the tower is in them: as they are on the disk, not as they were when the state was made. (Files of
    // normal adventures stay as the game itself handles them.)
    private void Mend(byte[] disk, int playing)
    {
        if (disk == null)
        {
            return;
        }
        var save = Game.Memory.sram;
        for (int file = 1; file <= Slots; file++)
        {
            var now = Block.OfSlot(save, file);
            var kept = Block.OfSlot(disk, file);
            if (file != playing && !now.AsSpan().SequenceEqual(kept) && (Block.MarkOf(now) != 0 || Find(file, kept) != null))
            {
                Block.ToSlot(save, file, kept);
            }
        }
    }

    // ---- the climb and the adventure go different ways

    // The game file holds no climb: an old one in the mod's data of it goes with the game's next save.
    private void Forget()
    {
        if (Context.FileData.Has(Climb.Key))
        {
            Context.FileData.Remove(Climb.Key);
        }
    }

    private void BackToAdventure(Climb climb)
    {
        PutAside(_file);
        Remove(SecondCopy(_file));
        Forget();
        var block = Block.OfGame();
        Block.SetMark(block, 0);
        Block.ToGame(block);
        Block.ToSlot(Game.Memory.sram, _file, block);
        Tower.Say($"file {_file} is an adventure again, its climb of floor {climb.Floor} is kept in climb{_file}.old.json");
    }

    private static string Refusal(Climb climb) => Parts.Refusal(climb);

    // ---- the files on the disk

    /// The one place on the disk this mod writes to, among the player's saves.
    public static string Folder => Path.Combine(Path.GetDirectoryName(GameReplay.Folder), "mods", Tower.Context.Mod.Id);

    private string SecondCopy(int file) => Path.Combine(Folder, $"climb{file}.json");

    private Climb First(int file) => Climb.FromText(Context.FileData.GetOf<string>(file, Climb.Key));

    private Climb Second(int file) => Climb.FromText(Read(SecondCopy(file)));

    // All three files as the game last wrote them; null: never.
    private static byte[] OnDisk()
    {
        try
        {
            string path = Path.Combine(Path.GetDirectoryName(GameReplay.Folder), "sram.dat");
            return File.Exists(path) && File.ReadAllBytes(path) is { Length: >= 0x2000 } save ? save : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Tower.Say("the game's save file cannot be read: " + e.Message);
            return null;
        }
    }

    private static string Read(string path)
    {
        try
        {
            return File.Exists(path) ? File.ReadAllText(path) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Tower.Say($"{Path.GetFileName(path)} cannot be read: {e.Message}");
            return null;
        }
    }

    // First beside it, then moved over it in one step: a crash leaves the old copy or the new one, never half of one.
    private void WriteSecond(int file, string text)
    {
        string path = SecondCopy(file);
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(path + ".new", text);
            File.Move(path + ".new", path, true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Tower.Say("the second copy of the climb could not be written: " + e.Message);
        }
    }

    private static void Remove(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Tower.Say($"{Path.GetFileName(path)} cannot be deleted: {e.Message}");
        }
    }

    // A climb whose file becomes another game stays beside the others: in case it was a mistake.
    private void PutAside(int file)
    {
        string text = Read(SecondCopy(file)) ?? Context.FileData.GetOf<string>(file, Climb.Key);
        if (Climb.FromText(text) is not { Counter: > 0 })
        {
            return;
        }
        try
        {
            File.WriteAllText(Path.Combine(Folder, $"climb{file}.old.json"), text);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Tower.Say("the old climb could not be put aside: " + e.Message);
        }
    }

    // (The game copies and erases the mod's data of the file itself; this is for our second copy.)
    private void Copied(int from, int to)
    {
        if (Read(SecondCopy(from)) is { } text)
        {
            WriteSecond(to, text);
        }
        else
        {
            Remove(SecondCopy(to));
        }
    }

    private void Erased(int file)
    {
        Remove(SecondCopy(file));
        Remove(Path.Combine(Folder, $"climb{file}.old.json"));
    }

    // ---- pages

    private void SendAway(string reason)
    {
        WriteLast();
        Leave();
        Show(new TextPage("The climb cannot go on.", reason, "To the title") { Done = _ => Game.Ui.Title.Show() });
    }

    private void Show(FilePage page)
    {
        _page = page;
        KeepPage();
    }

    private void Drop()
    {
        _page.Done = null;
        _page.Close();
        _page = null;
    }

    // Only one mod's screen can be open, and the last one wins: ours waits for the others, and comes again if one took its place.
    private void KeepPage()
    {
        var screens = Game.Ui.Screens;
        if (_page != null && _page.IsClosed)
        {
            _page = null;
        }
        if (_page == null || screens.IsOpen)
        {
            return;
        }
        if (_page.Shown++ > 3)
        {
            var page = _page;   // (it cannot be shown: the answer that changes nothing)
            _page = null;
            page.Answer(false);
            return;
        }
        screens.Open(_page);
    }
}
