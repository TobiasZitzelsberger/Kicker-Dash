using UnityEngine;

/// <summary>
/// Base class for abilities that change the next shot. Create tuned assets via
/// Assets > Create > Kicker Dash > Abilities and assign them to the <see cref="AbilityController"/>;
/// without assets the controller uses the default values from the code.
/// </summary>
public abstract class ShotAbility : ScriptableObject
{
    public abstract string DisplayName { get; }
    public abstract Color AbilityColor { get; }
    public abstract float EnergyCost { get; }

    /// <summary>Minimum figure speed towards the opponent goal (units/s) needed to trigger.</summary>
    public abstract float MinSwingSpeed { get; }

    /// <summary>Short slow motion when the ability fires (seconds, real time). 0 = none.</summary>
    public virtual float HitStopDuration
    {
        get { return 0f; }
    }

    public virtual float RumbleLow
    {
        get { return 0.25f; }
    }

    public virtual float RumbleHigh
    {
        get { return 0.45f; }
    }

    public virtual float RumbleDuration
    {
        get { return 0.15f; }
    }

    /// <summary>Called right after the figure hit the ball (the physics response is already applied).</summary>
    public abstract void Apply(ShotInfo shot, BallEffects ball);

    /// <summary>
    /// Direction of the ball after the hit if it goes forward (keeps the player's angle),
    /// otherwise the direction of the swing.
    /// </summary>
    protected static Vector3 ForwardShotDirection(ShotInfo shot, Vector3 ballVelocity)
    {
        if (ballVelocity.sqrMagnitude > 0.25f && Vector3.Dot(ballVelocity, shot.AttackDirection) > 0f)
        {
            return ballVelocity.normalized;
        }
        return shot.FigureDirection;
    }
}
