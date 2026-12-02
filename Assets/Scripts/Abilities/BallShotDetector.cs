using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sits on the ball and reports contacts with the local player's rods. A contact counts as a
/// shot when the figure moves towards the opponent goal fast enough at the contact point
/// (measured by <see cref="KickerRodMotor.GetPointVelocity"/>). Added by <see cref="AbilityController"/>.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
public class BallShotDetector : MonoBehaviour
{
    [Tooltip("Minimum figure speed (units/s) towards the opponent goal that counts as a shot.")]
    [SerializeField] private float minShotSpeed = 4f;

    [Tooltip("Ignore further shots by the same rod for this long (seconds).")]
    [SerializeField] private float shotCooldown = 0.2f;

    [Header("Experimental: shot power from swing speed")]
    [Tooltip("Off = previous behaviour (constant push). On = a fast swing gives the ball at least SwingTransfer x figure speed. Try it in play mode on the ball.")]
    [SerializeField] private bool swingSpeedShots = false;

    [SerializeField] private float swingTransfer = 0.35f;
    [SerializeField] private float maxSwingShotSpeed = 30f;

    /// <summary>Any first contact between the ball and a figure of the local player.</summary>
    public event Action<KickerRodMotor> PlayerTouched;

    /// <summary>A real shot (fast enough towards the opponent goal) by the local player.</summary>
    public event Action<ShotInfo> PlayerShot;

    private Rigidbody body;
    private float radius = 0.5f;
    private readonly Dictionary<KickerRodMotor, float> lastShotTime = new Dictionary<KickerRodMotor, float>();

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
        KickerRodMotor rod = collision.collider.GetComponentInParent<KickerRodMotor>();
        if (rod == null || !rod.IsDriven)
        {
            return;
        }

        if (firstContact && PlayerTouched != null)
        {
            PlayerTouched(rod);
        }
        if (collision.contactCount == 0)
        {
            return;
        }

        Vector3 point = collision.GetContact(0).point;
        Vector3 figureVelocity = rod.GetPointVelocity(point);
        figureVelocity.y = 0f;

        Vector3 attack = rod.AttackDirection;
        float forwardSpeed = Vector3.Dot(figureVelocity, attack);
        if (forwardSpeed < minShotSpeed)
        {
            return;
        }

        float lastTime;
        if (lastShotTime.TryGetValue(rod, out lastTime) && Time.time - lastTime < shotCooldown)
        {
            return;
        }
        lastShotTime[rod] = Time.time;

        Vector3 lateral = Vector3.Cross(Vector3.up, attack);
        Vector3 toContact = point - body.position;
        ShotInfo shot = new ShotInfo
        {
            Rod = rod,
            Ball = body,
            ContactPoint = point,
            FigureVelocity = figureVelocity,
            AttackDirection = attack,
            LateralDirection = lateral,
            ForwardSpeed = forwardSpeed,
            LateralSpeed = Vector3.Dot(figureVelocity, lateral),
            ContactOffset = radius > 0f ? Mathf.Clamp(Vector3.Dot(toContact, lateral) / radius, -1f, 1f) : 0f
        };

        if (swingSpeedShots)
        {
            ApplySwingSpeed(shot);
        }
        if (PlayerShot != null)
        {
            PlayerShot(shot);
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
