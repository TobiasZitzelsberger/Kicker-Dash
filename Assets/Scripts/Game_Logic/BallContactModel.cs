using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// How the ball reacts to the player's figures beyond the plain bounce. Everything works through
/// friction at the moment of contact - there is no force that pulls the ball towards a figure:
///
///  - Angle from sliding: the sideways movement of the figure is passed on like real friction,
///    limited to friction x push (Coulomb). Without a real push there is no side effect, and
///    pulling faster than the limit just lets the ball slip.
///  - Receiving: a figure that gives way (moves back with the ball) or is held tilted lets the
///    ball bounce much less. The ball only loses speed, it is never pulled in.
///  - Pinning: a tilted figure resting on top of the ball holds it with limited static friction.
///    Slow slides take the ball along, fast jerks make it slip, lifting the figure frees it at once.
///
/// Only the local player's rods are affected (their velocity is known exactly). Disabled in
/// network games so both players play with the same physics. Every part can be switched off in
/// the inspector of the ball during play mode to compare.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
[DefaultExecutionOrder(1000)]
public class BallContactModel : MonoBehaviour
{
    private enum ContactKind
    {
        None,
        Normal,
        Soft,
        Pin
    }

    [Header("Angle from sliding (friction during a push)")]
    [SerializeField] private bool lateralFriction = true;

    [Tooltip("Friction foot / ball. The largest extra angle is about atan(friction): 0.35 = 19 degrees.")]
    [SerializeField] private float friction = 0.35f;

    [Tooltip("Push speed (units/s) below which no friction impulse is applied.")]
    [SerializeField] private float minPushSpeed = 1f;

    [Tooltip("Bounce assumed for the push when sizing the friction limit.")]
    [SerializeField] private float nominalRestitution = 0.5f;

    [Header("Receiving the ball")]
    [SerializeField] private bool softReception = true;

    [Tooltip("Bounce of a soft reception. 0 = the ball stops dead in front of the figure.")]
    [SerializeField] private float softRestitution = 0.15f;

    [Tooltip("A figure moving back with the ball at least this fast (units/s) receives softly.")]
    [SerializeField] private float giveSpeed = 1.5f;

    [Tooltip("A figure held still at least this tilted (degrees) also receives softly.")]
    [SerializeField] private float softTiltAngle = 20f;

    [Tooltip("Faster balls (units/s, relative) cannot be received softly and bounce as usual.")]
    [SerializeField] private float maxReceiveSpeed = 25f;

    [Header("Pinning")]
    [SerializeField] private bool pinning = true;

    [Tooltip("Contact height on the ball: 0 = equator, 1 = top. Pinning needs the foot on the upper part.")]
    [SerializeField] private float pinMinContactHeight = 0.35f;

    [Tooltip("Minimum figure tilt in degrees for a pin.")]
    [SerializeField] private float pinMinTilt = 30f;

    [Tooltip("Largest acceleration (units/s^2) the static friction can give. Faster pulls make the ball slip out.")]
    [SerializeField] private float pinMaxAcceleration = 60f;

    [Header("Debug")]
    [Tooltip("Draws the friction impulses in the scene view: cyan = angle, green = soft reception, magenta = pin.")]
    [SerializeField] private bool drawGizmos = true;

    private struct DebugEvent
    {
        public Vector3 Point;
        public Vector3 Vector;
        public Color Color;
        public float Time;
    }

    private const float FrictionCooldown = 0.15f;

    private Rigidbody body;
    private float radius = 0.5f;
    private Vector3 velocityBeforeStep;
    private readonly Dictionary<KickerRodMotor, float> lastFrictionTime = new Dictionary<KickerRodMotor, float>();
    private readonly List<DebugEvent> debugEvents = new List<DebugEvent>();

    /// <summary>
    /// True if the bump of Ball_Behavior should be skipped for this contact (soft reception or
    /// pin): the ball must not be pushed away when the player is controlling it.
    /// </summary>
    public bool ShouldSkipBumper(Collision collision)
    {
        if (!isActiveAndEnabled)
        {
            return false;
        }
        ContactData data;
        if (!TryReadContact(collision, out data))
        {
            return false;
        }
        ContactKind kind = Classify(data);
        return kind == ContactKind.Soft || kind == ContactKind.Pin;
    }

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

    private void Start()
    {
        if (NetworkManager_Server.Singleton != null || NetworkManager_Client.Singleton != null)
        {
            enabled = false;
        }
    }

    // Runs after the other FixedUpdates: the velocity the physics step starts with.
    private void FixedUpdate()
    {
        velocityBeforeStep = body.velocity;
    }

    private void OnCollisionEnter(Collision collision)
    {
        HandleContact(collision, true);
    }

    private void OnCollisionStay(Collision collision)
    {
        HandleContact(collision, false);
    }

    private struct ContactData
    {
        public KickerRodMotor Rod;
        public Vector3 Point;
        public Vector3 Normal;          // on the table, from the figure towards the ball centre
        public float Height;            // contact height on the ball, -1 (bottom) .. 1 (top)
        public Vector3 FigureVelocity;  // on the table
        public Vector3 BallVelocity;    // on the table, before the physics step
        public float Approach;          // closing speed along Normal, > 0 = figure pushes into the ball
        public float Tilt;              // figure angle in degrees, 0 = upright
    }

    private bool TryReadContact(Collision collision, out ContactData data)
    {
        data = new ContactData();
        if (collision.contactCount == 0)
        {
            return false;
        }
        KickerRodMotor rod = collision.collider.GetComponentInParent<KickerRodMotor>();
        if (rod == null || !rod.IsDriven)
        {
            return false;
        }

        Vector3 point = collision.GetContact(0).point;
        Vector3 centre = body.position;
        Vector3 normal = centre - point;
        normal.y = 0f;
        if (normal.sqrMagnitude < 0.000001f)
        {
            // Contact straight above the centre: push direction is the figure's movement.
            normal = rod.GetPointVelocity(point);
            normal.y = 0f;
            if (normal.sqrMagnitude < 0.000001f)
            {
                normal = rod.AttackDirection;
            }
        }
        normal.Normalize();

        Vector3 figure = rod.GetPointVelocity(point);
        figure.y = 0f;
        Vector3 ball = velocityBeforeStep;
        ball.y = 0f;

        data.Rod = rod;
        data.Point = point;
        data.Normal = normal;
        data.Height = radius > 0f ? Mathf.Clamp((point.y - centre.y) / radius, -1f, 1f) : 0f;
        data.FigureVelocity = figure;
        data.BallVelocity = ball;
        data.Approach = Vector3.Dot(figure - ball, normal);
        data.Tilt = Mathf.Abs(Mathf.DeltaAngle(0f, rod.Angle));
        return true;
    }

    private ContactKind Classify(ContactData data)
    {
        if (pinning && data.Height >= pinMinContactHeight && data.Tilt >= pinMinTilt)
        {
            return ContactKind.Pin;
        }

        if (softReception)
        {
            bool ballComesIn = Vector3.Dot(data.BallVelocity, data.Normal) < -0.5f;
            bool controllable = data.Approach > 0f && data.Approach <= maxReceiveSpeed;
            bool figureGives = Vector3.Dot(data.FigureVelocity, -data.Normal) >= giveSpeed;
            bool figureHeldTilted = data.FigureVelocity.magnitude < 1f && data.Tilt >= softTiltAngle;
            if (ballComesIn && controllable && (figureGives || figureHeldTilted))
            {
                return ContactKind.Soft;
            }
        }

        return ContactKind.Normal;
    }

    private void HandleContact(Collision collision, bool firstContact)
    {
        ContactData data;
        if (!TryReadContact(collision, out data))
        {
            return;
        }

        ContactKind kind = Classify(data);
        switch (kind)
        {
            case ContactKind.Pin:
                ApplyPin(data);
                break;
            case ContactKind.Soft:
                if (firstContact)
                {
                    ApplySoftReception(data);
                }
                break;
            case ContactKind.Normal:
                ApplyLateralFriction(data);
                break;
        }
    }

    private void ApplyLateralFriction(ContactData data)
    {
        if (!lateralFriction || data.Approach < minPushSpeed)
        {
            return;
        }

        float lastTime;
        if (lastFrictionTime.TryGetValue(data.Rod, out lastTime) && Time.time - lastTime < FrictionCooldown)
        {
            return;
        }
        lastFrictionTime[data.Rod] = Time.time;

        // Sideways sliding between foot and ball, limited by friction x push (Coulomb).
        Vector3 relative = data.FigureVelocity - data.BallVelocity;
        Vector3 sliding = relative - data.Normal * Vector3.Dot(relative, data.Normal);
        float limit = friction * (1f + nominalRestitution) * data.Approach;
        Vector3 impulse = Vector3.ClampMagnitude(sliding, limit);
        if (impulse.sqrMagnitude < 0.0001f)
        {
            return;
        }

        body.velocity += impulse;
        AddDebug(data.Point, impulse, Color.cyan);
    }

    private void ApplySoftReception(ContactData data)
    {
        // Normal speed after the contact: the figure's speed plus a small bounce. Sideways speed stays.
        float figureNormal = Vector3.Dot(data.FigureVelocity, data.Normal);
        float ballNormal = Vector3.Dot(data.BallVelocity, data.Normal);
        float newNormal = figureNormal + softRestitution * data.Approach;

        Vector3 planar = data.BallVelocity + data.Normal * (newNormal - ballNormal);
        Vector3 velocity = body.velocity;
        velocity.x = planar.x;
        velocity.z = planar.z;
        body.velocity = velocity;

        AddDebug(data.Point, data.Normal * (newNormal - ballNormal), Color.green);
    }

    private void ApplyPin(ContactData data)
    {
        // Static friction with a limit: the ball follows the foot as long as that needs less
        // than pinMaxAcceleration, otherwise it slips. The contact ends when the figure is lifted.
        Vector3 velocity = body.velocity;
        Vector3 planar = new Vector3(velocity.x, 0f, velocity.z);
        Vector3 target = Vector3.MoveTowards(planar, data.FigureVelocity, pinMaxAcceleration * Time.fixedDeltaTime);

        velocity.x = target.x;
        velocity.z = target.z;
        body.velocity = velocity;

        AddDebug(data.Point, target - planar, Color.magenta);
    }

    private void AddDebug(Vector3 point, Vector3 vector, Color color)
    {
        if (!drawGizmos || !Application.isEditor)
        {
            return;
        }
        if (debugEvents.Count > 32)
        {
            debugEvents.RemoveAt(0);
        }
        DebugEvent debugEvent = new DebugEvent();
        debugEvent.Point = point;
        debugEvent.Vector = vector;
        debugEvent.Color = color;
        debugEvent.Time = Time.time;
        debugEvents.Add(debugEvent);
    }

    private void OnDrawGizmos()
    {
        if (!drawGizmos)
        {
            return;
        }
        for (int i = 0; i < debugEvents.Count; i++)
        {
            DebugEvent debugEvent = debugEvents[i];
            if (Time.time - debugEvent.Time > 1.5f)
            {
                continue;
            }
            Gizmos.color = debugEvent.Color;
            Gizmos.DrawLine(debugEvent.Point, debugEvent.Point + debugEvent.Vector * 0.3f);
            Gizmos.DrawWireSphere(debugEvent.Point, 0.08f);
        }
    }
}
