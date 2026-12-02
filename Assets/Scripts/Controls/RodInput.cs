/// <summary>
/// Which "hand" drives a rod. Mirrors the touch split of the mobile version:
/// left / right half of the screen, left / right stick, mouse / keyboard.
/// </summary>
[System.Flags]
public enum KickerHand
{
    None = 0,
    Left = 1,
    Right = 2,
    Both = Left | Right
}

/// <summary>The device family the player used last (cursor handling, button hints, rumble).</summary>
public enum InputScheme
{
    Touch,
    MouseKeyboard,
    Gamepad
}

/// <summary>How the rotation of a rod is controlled in the current frame.</summary>
public enum RodRotationMode
{
    /// <summary>Touch / mouse: deltas are added to the current angle, the rod can spin freely.</summary>
    Relative,

    /// <summary>Stick / keys: the input is a target angle (0 = upright, released = back to upright).</summary>
    Absolute
}

/// <summary>
/// Input for one rod in the current frame. Values are already converted into rod space
/// (degrees / world units) and respect the invert settings in <see cref="GameVariables"/>.
/// Built by <see cref="KickerInput.GetRodInput"/>, consumed by <see cref="KickerRodMotor"/>.
/// </summary>
public struct RodInput
{
    public RodRotationMode RotationMode;

    /// <summary>Horizontal touch swipe in pixels (sign adjusted). Multiplied with the rod's touch factor.</summary>
    public float TouchRotationPixels;

    /// <summary>Touch slide in world units. Applied 1:1 like in the mobile version.</summary>
    public float TouchSlide;

    /// <summary>Mouse rotation in degrees. Speed limited by the motor.</summary>
    public float PointerRotation;

    /// <summary>Mouse slide in world units. Speed limited by the motor.</summary>
    public float PointerSlide;

    /// <summary>Target angle in degrees, used in <see cref="RodRotationMode.Absolute"/>.</summary>
    public float AbsoluteAngle;

    /// <summary>Slide velocity in world units per second (stick / keys).</summary>
    public float SlideVelocity;
}
