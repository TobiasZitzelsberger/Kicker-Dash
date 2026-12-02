using UnityEngine;

/// <summary>
/// Shot with heavy spin (curve). Like a real snake / pull shot, the sideways movement of the
/// rod at the moment of the hit decides the side: the ball leaves towards that side and then
/// bends back, so it can go around a blocking figure. Without sideways movement the hit
/// position on the ball decides.
/// </summary>
[CreateAssetMenu(menuName = "Kicker Dash/Abilities/Spin Shot", fileName = "SpinShot")]
public class SpinShotAbility : ShotAbility
{
    [SerializeField] private string displayName = "Spin Shot";
    [SerializeField] private string description = "Leaves to the side you slide to, then curves back around a blocker.";
    [SerializeField] private Color color = new Color(0.3f, 0.85f, 1f);
    [SerializeField] private float energyCost = 30f;
    [SerializeField] private float minSwingSpeed = 5f;

    [Header("Shot")]
    [SerializeField] private float speedMultiplier = 1.3f;
    [SerializeField] private float minShotSpeed = 18f;
    [SerializeField] private float maxShotSpeed = 34f;

    [Header("Curve")]
    [Tooltip("The ball first leaves towards the side the rod was sliding to (degrees)...")]
    [SerializeField] private float launchAngle = 16f;

    [Tooltip("...and then bends back. Initial turn rate in degrees per second.")]
    [SerializeField] private float curveRate = 55f;

    [Tooltip("How quickly the spin wears off (per second).")]
    [SerializeField] private float curveDecay = 1.2f;

    [SerializeField] private float curveDuration = 1.6f;

    [Tooltip("Sideways figure speed (units/s) needed to pick the side; below it the hit position decides.")]
    [SerializeField] private float lateralSpeedThreshold = 1f;

    public override string Id
    {
        get { return "spin"; }
    }

    public override string Description
    {
        get { return description; }
    }

    public override float VisualDuration
    {
        get { return curveDuration; }
    }

    public override string DisplayName
    {
        get { return displayName; }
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

    public override void Apply(ShotInfo shot, BallEffects ball)
    {
        Vector3 velocity = ball.PlanarVelocity;
        Vector3 direction = ForwardShotDirection(shot, velocity);

        float sign = shot.SideSign(lateralSpeedThreshold);

        // Positive angle around "up" turns a direction to its right (= LateralDirection).
        direction = Quaternion.AngleAxis(sign * launchAngle, Vector3.up) * direction;
        float speed = Mathf.Clamp(velocity.magnitude * speedMultiplier, minShotSpeed, maxShotSpeed);

        ball.Launch(direction * speed);
        ball.StartSpin(-sign * curveRate, curveDecay, curveDuration);
        ball.Highlight(color, curveDuration);
    }
}
