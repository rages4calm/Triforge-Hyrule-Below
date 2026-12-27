namespace HyruleBelow;

/// The tower's polite lift voice. STUB: it only keeps the last line. The real one queues the lines, types them in a box
/// of our own at the bottom of the screen, never shows two at once, and waits while a text of the game is open.
/// Everybody else calls Tower.Announce(text) and never this class.
internal sealed class Voice : Part
{
    public string LastLine { get; private set; }

    public override void Begin(bool resumed) => LastLine = null;

    public void Announce(string text) => LastLine = text;
}
