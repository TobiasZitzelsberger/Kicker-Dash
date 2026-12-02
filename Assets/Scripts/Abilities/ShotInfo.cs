using UnityEngine;

/// <summary>A shot by one of the local player's figures. Created by <see cref="BallShotDetector"/>.</summary>
public class ShotInfo
{
    public KickerRodMotor Rod;
    public Rigidbody Ball;
    public Vector3 ContactPoint;

    /// <summary>Velocity of the figure at the contact point, projected onto the table.</summary>
    public Vector3 FigureVelocity;

    /// <summary>Direction towards the opponent goal (on the table plane).</summary>
    public Vector3 AttackDirection;

    /// <summary>Sideways direction: to the right of <see cref="AttackDirection"/>.</summary>
    public Vector3 LateralDirection;

    /// <summary>Figure speed towards the opponent goal at the contact point (units per second).</summary>
    public float ForwardSpeed;

    /// <summary>Sideways figure speed at the contact (includes the rod sliding), positive = <see cref="LateralDirection"/>.</summary>
    public float LateralSpeed;

    /// <summary>Where the figure hit the ball sideways: -1 = left edge, 0 = centre, 1 = right edge.</summary>
    public float ContactOffset;

    /// <summary>Direction of the swing (falls back to the attack direction).</summary>
    public Vector3 FigureDirection
    {
        get { return FigureVelocity.sqrMagnitude > 0.01f ? FigureVelocity.normalized : AttackDirection; }
    }
}
