using Triforge.Api;

namespace HyruleBelow;

/// The climb in the game file. STUB: one copy, written each time the Tower asks. To come: the second copy, the file's own
/// block (hearts, sword, things), the climb that begins again by itself when its file is loaded.
internal sealed class Files : Part
{
    public override void Load()
    {
        // a save state from inside the tower, loaded while nobody climbs: its room is not there without the climb
        Game.Events.Game.StateLoaded.Subscribe(_ =>
        {
            if (Tower.Climbing || !Game.World.IsIndoors || Rooms.FloorOf((int)(Game.World.Room ?? 0)) < 0)
            {
                return;
            }
            var climb = Read();
            if (climb == null)
            {
                Game.Ui.Title.Show();
                return;
            }
            climb.Helped = true;
            Tower.Begin(climb, true);
        });
    }

    /// The climb as the file has it; null: none.
    public Climb Read() => Climb.Read(Tower.Context.FileData);

    /// The Tower calls it after Tower.SaveSoon, once every part has put in what it keeps (Part.Save).
    public void Write(Climb climb)
    {
        climb.Write(Tower.Context.FileData);
        Tower.Context.FileData.Save();
    }
}
