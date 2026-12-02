/// <summary>
/// Rod driven by the "right hand": right half of the touch screen, right stick, and in
/// two-handed mode the mouse (right-handed setting) or the keyboard (left-handed setting).
/// Movement: <see cref="KickerRodMotor"/>, input: <see cref="KickerInput"/>.
/// </summary>
public class Kicker_Controls_Right : KickerControlsBase
{
    public override KickerHand Hand
    {
        get { return KickerHand.Right; }
    }
}
