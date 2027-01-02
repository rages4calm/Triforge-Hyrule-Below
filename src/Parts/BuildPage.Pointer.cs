using Triforge.Api;

namespace HyruleBelow;

/// The mouse (or a finger) and the keyboard on a page of ours, in the page's own pixels: read at one place, so that the lab can
/// make them up.
internal struct Pointer
{
    /// It is over the page. Moved: he points, and does not choose with the buttons.
    public bool IsThere, Moved;
    public int X, Y, Wheel;
    public bool Left, LeftPressed, Right, RightPressed;
    public string Text;

    public static Pointer Read(ScreenInput input)
    {
#if LAB
        if (Lab.BuildTest.Mouse is { } made)
        {
            return made;
        }
#endif
        return new Pointer
        {
            IsThere = input.PointerIsOver, Moved = input.PointerMoved, X = (int)MathF.Floor(input.PointerX), Y = (int)MathF.Floor(input.PointerY), Wheel = input.Wheel,
            Left = input.Left.IsHeld, LeftPressed = input.Left.IsPressed, Right = input.Right.IsHeld, RightPressed = input.Right.IsPressed, Text = input.Text,
        };
    }
}
