using UnityEngine;

/// <summary>
/// Fake shot: the ball first heads to one side, then breaks to the other side after a moment,
/// so a goalkeeper that reacts early moves the wrong way. The side follows the rod's sideways
/// movement (or the hit position), like the spin shot. Any contact before the break cancels it.
/// </summary>
[CreateAssetMenu(menuName = "Kicker Dash/Abilities/Fake Shot", fileName = "FakeShot")]
public class FakeShotAbility : ShotAbility
{
    [SerializeField] private string displayName = "Fake Shot";
    [SerializeField] private string description = "Heads one way, then breaks to the other side.";
    [SerializeField] private Color color = new Color(1f, 0.9f, 0.3f);
    [SerializeField] private float energyCost = 30f;
    [SerializeField] private float minSwingSpeed = 5f;

    [Header("Shot")]
    [SerializeField] private float speedMultiplier = 1.3f;
    [SerializeField] private float minShotSpeed = 18f;
    [SerializeField] private float maxShotSpeed = 32f;

    [Header("Fake")]
    [Tooltip("Angle of the first direction (degrees).")]
    [SerializeField] private float fakeAngle = 22f;

    [Tooltip("Time until the ball breaks to the other side (seconds).")]
    [SerializeField] private float breakDelay = 0.18f;

    [Tooltip("How long the break takes (seconds).")]
    [SerializeField] private float breakDuration = 0.1f;

    [SerializeField] private float lateralSpeedThreshold = 1f;

    public override string Id
    {
        get { return "fake"; }
    }

    public override string DisplayName
    {
        get { return displayName; }
    }

    public override string Description
    {
        get { return description; }
    }

    public override Color AbilityColor
    {
        get { return color; }
    }

    public override float EnergyCost
    {
        get { return energyCost; }
    }

    public override float MinSwingSpeed
    {
        get { return minSwingSpeed; }
    }

    public override float VisualDuration
    {
        get { return breakDelay + breakDuration + 0.6f; }
    }

    public override void Apply(ShotInfo shot, BallEffects ball)
    {
        Vector3 velocity = ball.PlanarVelocity;
        Vector3 direction = ForwardShotDirection(shot, velocity);
        float sign = shot.SideSign(lateralSpeedThreshold);

        // Positive angle around "up" turns a direction to its right.
        direction = Quaternion.AngleAxis(sign * fakeAngle, Vector3.up) * direction;
        float speed = Mathf.Clamp(velocity.magnitude * speedMultiplier, minShotSpeed, maxShotSpeed);

        ball.Launch(direction * speed);
        ball.ScheduleTurn(breakDelay, -sign * 2f * fakeAngle, breakDuration);
        ball.Highlight(color, VisualDuration);
    }
}
