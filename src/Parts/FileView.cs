namespace HyruleBelow;

/// The picture behind the question at a new file: the very tower his name makes, seen beside its wall, with Hyrule below.
/// Whoever chooses the normal adventure goes down to the ground with it.
internal sealed class FileView
{
    private const int Highest = 42;

    private readonly int High;   // what is seen of it: so many floors

    private readonly Scene _scene = new();
    private readonly Task<TowerView.Level>[] _levels = new Task<TowerView.Level>[Highest + 1];
    private float _height, _speed;
    private int _frame;
    private bool _told;
    private readonly int _down;   // the tower lies lower in the picture: words stand above it

    /// Only on the game's own thread. The storeys' pictures are made on others: until they are there one sees only the land.
    public FileView(ulong seed) : this(Highest, f => Storeys.Make(seed, f, Storeys.TenLooks.Split(',')))
    {
    }

    /// What somebody built, with its roof.
    public FileView(Blueprint tower) : this(tower.Roof, tower.Make) => _down = 44;

    private FileView(int high, Func<int, Storey> make)
    {
        _height = High = high;
        var world = _scene.Land.LightMips[0];
        for (int f = High; f > 0; f--)
        {
            var storey = make(f);
            var drawn = StoreyDraw.Read(storey, StoreyDraw.Define(storey));
            _levels[f] = Task.Run(() =>
            {
                var level = TowerView.Make(StoreyDraw.Picture(storey, drawn, world, true), storey.M, StoreyDraw.Ours(storey));
                level.Bays = storey.Well.Bays;
                return level;
            });
        }
    }

    private bool IsReady => Array.TrueForAll(_levels, t => t == null || t.IsCompletedSuccessfully);

    /// 1: up there. 0: on the ground.
    public float Up => _height / High;

    /// One frame on the way up or down: slowly off, fast, softly there.
    public void Move(bool up)
    {
        _frame++;
        float to = up ? High : 0;
        _speed += Math.Clamp((to - _height) * .012f - _speed * .16f, -.09f, .09f);
        _height = Math.Clamp(_height + _speed, 0, High);
    }

    /// Scene.Width x Scene.Height pixels, 0xAABBGGRR; from Scene.Left, Scene.Top of the game's own picture.
    public uint[] Render()
    {
        var view = _scene.View;
        _scene.Clear(_frame);
        _scene.Eye(_height);
        view.Vp = Scene.VanishBeside;
        _scene.Land.TowerY = Scene.LowTowerY;
        view.CamX = 248 + 10 * MathF.Sin(_frame * .008f);
        view.CamY = 579 - 66 * Scene.Smooth(Up * 1.6f);   // (up there more of its wall in the picture)
        view.CamY -= _down;
        if (Array.Find(_levels, t => t is { IsFaulted: true }) is { } bad && !_told)
        {
            _told = true;
            Tower.Say("a floor of the file select's tower: " + bad.Exception?.GetBaseException());
        }
        int up = IsReady ? (int)MathF.Ceiling(_height - .001f) : 0;
        _scene.Between(_height, up);
        _scene.Floors(_height, up, true, f => _levels[f].Result);
        _scene.Render();
        return _scene.Pixels;
    }
}
