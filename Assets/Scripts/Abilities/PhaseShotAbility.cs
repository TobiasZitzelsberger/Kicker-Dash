using UnityEngine;

/// <summary>
/// The ball passes through the opponent's field players for a short time. By default the
/// opponent goalkeeper can still block it, so the shot has to be placed well.
/// </summary>
[CreateAssetMenu(menuName = "Kicker Dash/Abilities/Phase Shot", fileName = "PhaseShot")]
public class PhaseShotAbility : ShotAbility
{
    [SerializeField] private string displayName = "Phase Shot";
    [SerializeField] private string description = "Passes through the opponent field players. The keeper still blocks.";
    [SerializeField] private Color color = new Color(0.75f, 0.4f, 1f);
    [SerializeField] private float energyCost = 60f;
    [SerializeField] private float minSwingSpeed = 6f;

    [Header("Shot")]
    [SerializeField] private float speedMultiplier = 1.3f;
    [SerializeField] private float minShotSpeed = 18f;
    [SerializeField] private float maxShotSpeed = 32f;

    [Header("Phase")]
    [Tooltip("How long the ball passes through opponent figures (seconds).")]
    [SerializeField] private float phaseDuration = 1.2f;

    [Tooltip("Off = the opponent goalkeeper can still block the ball.")]
    [SerializeField] private bool passGoalkeeper = false;

    public override string Id
    {
        get { return "phase"; }
    }

    public override string Description
    {
        get { return description; }
    }

    public override float VisualDuration
    {
        get { return phaseDuration; }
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
        float speed = Mathf.Clamp(velocity.magnitude * speedMultiplier, minShotSpeed, maxShotSpeed);

        ball.Launch(direction * speed);
        KickerTeam target = shot.Team.Other();
        ball.StartPhase(TeamRods.CollectColliders(target, shot.AttackDirection, shot.Shooter.position, passGoalkeeper), phaseDuration);
        ball.Highlight(color, phaseDuration);
    }
}
