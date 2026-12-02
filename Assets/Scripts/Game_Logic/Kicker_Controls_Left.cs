/// <summary>
/// Rod driven by the "left hand": left half of the touch screen, left stick, and in two-handed
/// mode the mouse (left-handed setting) or the keyboard (right-handed setting).
/// Movement: <see cref="KickerRodMotor"/>, input: <see cref="KickerInput"/>.
/// </summary>
public class Kicker_Controls_Left : KickerControlsBase
{
    public override KickerHand Hand
    {
        get { return KickerHand.Left; }
    }
}
