using UnityEngine;

/// <summary>A shot by a figure of either team. Created by <see cref="BallShotDetector"/>.</summary>
public class ShotInfo
{
    public KickerTeam Team;

    /// <summary>Root of the rod that shot.</summary>
    public Transform Shooter;

    public Rigidbody Ball;
    public Vector3 ContactPoint;

    /// <summary>Velocity of the figure at the contact point, projected onto the table.</summary>
    public Vector3 FigureVelocity;

    /// <summary>Direction towards the goal the shooting team attacks (on the table plane).</summary>
    public Vector3 AttackDirection;

    /// <summary>Sideways direction: to the right of <see cref="AttackDirection"/>.</summary>
    public Vector3 LateralDirection;

    /// <summary>Figure speed towards the attacked goal at the contact point (units per second).</summary>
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

    /// <summary>
    /// Side for curve / fake shots: the sideways movement of the rod, or - without it - the hit
    /// position on the ball (a hit on the left half pushes the ball to the right). +1 = right.
    /// </summary>
    public float SideSign(float lateralSpeedThreshold)
    {
        float side = Mathf.Abs(LateralSpeed) >= lateralSpeedThreshold ? LateralSpeed : -ContactOffset;
        return side >= 0f ? 1f : -1f;
    }
}
