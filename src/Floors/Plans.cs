namespace HyruleBelow;

/// The plans of the hundred floors, thought out ahead on a thread of its own. For some floors many drafts are made before one
/// is right, and that takes far longer than a frame lasts. It is pure logic: on any thread the same floors come out.
internal sealed class Plans
{
    private readonly Lazy<Storey>[] _floors;
    private volatile bool _over;

    /// from: the floor he is on. What is near is thought out first.
    public Plans(ulong seed, string[] looks, int from)
    {
        // (a floor that both threads want at once is made by one of them, and the other one waits)
        _floors = Enumerable.Range(0, Rooms.Count).Select(f => new Lazy<Storey>(() => LootPlaces.Furnish(Storeys.Make(seed, f, looks), seed, f, looks))).ToArray();
        int[] order = Enumerable.Range(1, Rooms.Count - 1).OrderBy(f => f > from ? (f - from) * 2 - 1 : (from - f) * 2).ToArray();
        new Thread(() => Think(order)) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "Hyrule Below: plans" }.Start();
    }

    /// The floors of a tower somebody built.
    public Plans(Blueprint blue, int from)
    {
        _floors = Enumerable.Range(0, Rooms.Count).Select(f => new Lazy<Storey>(() => blue.Make(f))).ToArray();
        int[] order = Enumerable.Range(1, blue.Roof).OrderBy(f => Math.Abs(f - from)).ToArray();
        new Thread(() => Think(order)) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "Hyrule Below: plans" }.Start();
    }

    /// Asking for it takes no time.
    public bool IsReady(int floor) => floor == 0 || _floors[floor].IsValueCreated;

    /// At once, whatever it takes. Not for floor 0: that is the castle's yard.
    public Storey this[int floor] => _floors[floor].Value;

    public void Stop() => _over = true;

    private void Think(int[] order)
    {
        foreach (int f in order)
        {
            if (_over)
            {
                return;
            }
            try
            {
                _ = _floors[f].Value;
            }
            catch (Exception)
            {
                // (whoever asks for this floor gets the same exception, on the game's own thread)
            }
        }
    }
}
