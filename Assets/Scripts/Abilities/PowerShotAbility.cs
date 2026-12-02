using UnityEngine;

/// <summary>
/// Much harder shot. The player's angle is kept and only slightly straightened towards the
/// opponent goal; a faster swing gives a faster ball.
/// </summary>
[CreateAssetMenu(menuName = "Kicker Dash/Abilities/Power Shot", fileName = "PowerShot")]
public class PowerShotAbility : ShotAbility
{
    [SerializeField] private string displayName = "Power Shot";
    [SerializeField] private string description = "Much harder shot. Keeps your angle.";
    [SerializeField] private Color color = new Color(1f, 0.45f, 0.1f);
    [SerializeField] private float energyCost = 35f;
    [SerializeField] private float minSwingSpeed = 6f;

    [Header("Shot")]
    [Tooltip("Ball speed right after the hit is multiplied by this.")]
    [SerializeField] private float speedMultiplier = 2f;

    [Tooltip("Share of the figure speed at the contact point that ends up in the ball.")]
    [SerializeField] private float swingTransfer = 0.5f;

    [SerializeField] private float minShotSpeed = 24f;
    [SerializeField] private float maxShotSpeed = 42f;

    [Tooltip("0 = keep the player's angle, 1 = straight towards the opponent goal.")]
    [Range(0f, 1f)]
    [SerializeField] private float aimAssist = 0.25f;

    [Header("Feedback")]
    [SerializeField] private float hitStop = 0.06f;
    [SerializeField] private float effectDuration = 0.8f;

    public override string Id
    {
        get { return "power"; }
    }

    public override string Description
    {
        get { return description; }
    }

    public override float VisualDuration
    {
        get { return effectDuration; }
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

    public override float HitStopDuration
    {
        get { return hitStop; }
    }

    public override float RumbleLow
    {
        get { return 0.6f; }
    }

    public override float RumbleHigh
    {
        get { return 0.9f; }
    }

    public override float RumbleDuration
    {
        get { return 0.22f; }
    }

    public override void Apply(ShotInfo shot, BallEffects ball)
    {
        Vector3 velocity = ball.PlanarVelocity;
        Vector3 direction = ForwardShotDirection(shot, velocity);
        direction = Vector3.Slerp(direction, shot.AttackDirection, aimAssist).normalized;

        float speed = Mathf.Max(velocity.magnitude * speedMultiplier, shot.ForwardSpeed * swingTransfer);
        speed = Mathf.Clamp(speed, minShotSpeed, maxShotSpeed);

        ball.Launch(direction * speed);
        ball.Highlight(color, effectDuration);
    }
}
