using UnityEngine;

/// <summary>
/// Bank shot: for a short time the ball keeps (and slightly gains) its speed when it bounces off
/// the side walls, so shots over the boards reach the goal. Aim still comes from the player.
/// </summary>
[CreateAssetMenu(menuName = "Kicker Dash/Abilities/Bank Shot", fileName = "BankShot")]
public class BankShotAbility : ShotAbility
{
    [SerializeField] private string displayName = "Bank Shot";
    [SerializeField] private string description = "Bounces off the walls without losing speed.";
    [SerializeField] private Color color = new Color(0.35f, 1f, 0.45f);
    [SerializeField] private float energyCost = 25f;
    [SerializeField] private float minSwingSpeed = 5f;

    [Header("Shot")]
    [SerializeField] private float speedMultiplier = 1.4f;
    [SerializeField] private float minShotSpeed = 20f;
    [SerializeField] private float maxShotSpeed = 36f;

    [Header("Bank")]
    [Tooltip("How long wall bounces keep their speed (seconds).")]
    [SerializeField] private float bankDuration = 2.5f;

    [Tooltip("Number of wall bounces that keep their speed.")]
    [SerializeField] private int bankBounces = 3;

    [Tooltip("Speed after a wall bounce relative to before. 1 = no loss.")]
    [SerializeField] private float bankSpeedFactor = 1.05f;

    public override string Id
    {
        get { return "bank"; }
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
        get { return bankDuration; }
    }

    public override void Apply(ShotInfo shot, BallEffects ball)
    {
        Vector3 velocity = ball.PlanarVelocity;
        Vector3 direction = ForwardShotDirection(shot, velocity);
        float speed = Mathf.Clamp(velocity.magnitude * speedMultiplier, minShotSpeed, maxShotSpeed);

        ball.Launch(direction * speed);
        ball.StartBank(bankDuration, bankBounces, bankSpeedFactor);
        ball.Highlight(color, bankDuration);
    }
}
