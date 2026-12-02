/// <summary>
/// Tuning values for mouse, keyboard and controller. Static like <see cref="GameVariables"/>,
/// so a settings menu can change them at runtime (persist them via PlayerData once there is UI).
/// </summary>
public static class ControlSettings
{
    // ---------------------------------------------------------------- Mouse (relative, like touch)

    /// <summary>Degrees of rod rotation per pixel of horizontal mouse movement.</summary>
    public static float MouseRotationSensitivity = 0.75f;

    /// <summary>World units of rod movement per pixel of vertical mouse movement (touch uses 0.035).</summary>
    public static float MouseSlideSensitivity = 0.035f;

    // ---------------------------------------------------------------- Controller (absolute angle)

    /// <summary>Figure angle at full horizontal stick deflection. 90 = figures lifted horizontally.</summary>
    public static float StickMaxAngle = 90f;

    /// <summary>Slide speed in world units per second at full vertical stick deflection.</summary>
    public static float StickSlideSpeed = 24f;

    /// <summary>Response curve for sliding. Values above 1 give finer control around the centre.</summary>
    public static float StickSlideExponent = 1.5f;

    /// <summary>Horizontal stick deflection that counts as "the player is rotating with the stick".</summary>
    public static float StickActivityThreshold = 0.15f;

    // ---------------------------------------------------------------- Keyboard (second hand)

    /// <summary>Figure angle while A/D (or the arrow keys) are held.</summary>
    public static float KeyboardMaxAngle = 90f;

    /// <summary>Slide speed in world units per second while W/S (or the arrow keys) are held.</summary>
    public static float KeyboardSlideSpeed = 18f;
}
