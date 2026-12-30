using System.Reflection;
using Triforge.Api;

namespace HyruleBelow.Lab;

/// HB_WON=frames: so long after he came to a floor, Triforge's "New game with what you won" makes file 2 (the same adventure) and
/// file 3 (the story from its beginning) out of the climb. (A Triforge from 1.11.0 on only.)
internal sealed class WonTest : Part
{
    private int _age;

    public override void Always()
    {
        if (Lab.List("WON") is not [[var when, ..], ..] || !Tower.Playing || ++_age != when)
        {
            return;
        }
        var make = Type.GetType("Triforge.Engine.Play.WonGame, Triforge.Engine")?.GetMethod("Make", BindingFlags.Public | BindingFlags.Static);
        Tower.Say($"WON begins, the engine has it: {make != null}");
        make?.Invoke(null, new object[] { 2, true });
        make?.Invoke(null, new object[] { 3, false });
        for (int file = 1; file <= 3; file++)
        {
            Tower.Say($"WON file {file}: mark {Block.MarkOf(Block.OfSlot(Game.Memory.sram, file)) != 0}");
        }
    }
}
