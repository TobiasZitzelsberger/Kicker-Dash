using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sits on the ball and reports contacts with the rods of both teams. A contact counts as a
/// shot when the figure moves towards the goal its team attacks fast enough at the contact point.
/// Player rods are measured by <see cref="KickerRodMotor"/>, AI and remote rods by
/// <see cref="RodVelocityTracker"/>. Added by <see cref="AbilityController"/> (single player and host).
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
public class BallShotDetector : MonoBehaviour
{
    [Tooltip("Minimum figure speed (units/s) towards the attacked goal that counts as a shot.")]
    [SerializeField] private float minShotSpeed = 4f;

    [Tooltip("Ignore further shots by the same rod for this long (seconds).")]
    [SerializeField] private float shotCooldown = 0.2f;

    [Header("Experimental: shot power from swing speed (player rods)")]
    [Tooltip("Off = previous behaviour (constant push). On = a fast swing gives the ball at least SwingTransfer x figure speed. Try it in play mode on the ball.")]
    [SerializeField] private bool swingSpeedShots = false;

    [SerializeField] private float swingTransfer = 0.35f;
    [SerializeField] private float maxSwingShotSpeed = 30f;

    /// <summary>First contact between the ball and a figure of the given team.</summary>
    public event Action<KickerTeam, Transform> Touched;

    /// <summary>A real shot (fast enough towards the attacked goal).</summary>
    public event Action<ShotInfo> Shot;

    private Rigidbody body;
    private float radius = 0.5f;
    private readonly Dictionary<Transform, float> lastShotTime = new Dictionary<Transform, float>();

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        SphereCollider sphere = GetComponent<SphereCollider>();
        if (sphere != null)
        {
            Vector3 scale = transform.lossyScale;
            radius = sphere.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        HandleContact(collision, true);
    }

    // Also check ongoing contacts: a figure resting against the ball can still shoot it.
    private void OnCollisionStay(Collision collision)
    {
        HandleContact(collision, false);
    }

    private void HandleContact(Collision collision, bool firstContact)
    {
        if (collision.contactCount == 0)
        {
            return;
        }
        Vector3 point = collision.GetContact(0).point;

        KickerTeam team;
        Transform shooter;
        Vector3 attack;
        Vector3 figureVelocity;

        KickerRodMotor motor = collision.collider.GetComponentInParent<KickerRodMotor>();
        if (motor != null && motor.IsDriven)
        {
            team = KickerTeam.Player;
            shooter = motor.transform;
            attack = motor.AttackDirection;
            figureVelocity = motor.GetPointVelocity(point);
        }
        else
        {
            RodVelocityTracker tracker = collision.collider.GetComponentInParent<RodVelocityTracker>();
            if (tracker == null)
            {
                return;
            }
            team = KickerTeam.Opponent;
            shooter = tracker.transform;
            attack = tracker.AttackDirection;
            figureVelocity = tracker.GetPointVelocity(point);
        }

        if (firstContact && Touched != null)
        {
            Touched(team, shooter);
        }

        figureVelocity.y = 0f;
        float forwardSpeed = Vector3.Dot(figureVelocity, attack);
        if (forwardSpeed < minShotSpeed)
        {
            return;
        }

        float lastTime;
        if (lastShotTime.TryGetValue(shooter, out lastTime) && Time.time - lastTime < shotCooldown)
        {
            return;
        }
        lastShotTime[shooter] = Time.time;

        Vector3 lateral = Vector3.Cross(Vector3.up, attack);
        Vector3 toContact = point - body.position;
        ShotInfo shot = new ShotInfo
        {
            Team = team,
            Shooter = shooter,
            Ball = body,
            ContactPoint = point,
            FigureVelocity = figureVelocity,
            AttackDirection = attack,
            LateralDirection = lateral,
            ForwardSpeed = forwardSpeed,
            LateralSpeed = Vector3.Dot(figureVelocity, lateral),
            ContactOffset = radius > 0f ? Mathf.Clamp(Vector3.Dot(toContact, lateral) / radius, -1f, 1f) : 0f
        };

        if (swingSpeedShots && team == KickerTeam.Player)
        {
            ApplySwingSpeed(shot);
        }
        if (Shot != null)
        {
            Shot(shot);
        }
    }

    private void ApplySwingSpeed(ShotInfo shot)
    {
        Vector3 velocity = body.velocity;
        velocity.y = 0f;
        float wanted = Mathf.Min(shot.ForwardSpeed * swingTransfer, maxSwingShotSpeed);
        if (velocity.magnitude >= wanted)
        {
            return;
        }
        Vector3 direction = Vector3.Dot(velocity, shot.AttackDirection) > 0.1f ? velocity.normalized : shot.FigureDirection;
        body.velocity = direction * wanted;
    }
}
