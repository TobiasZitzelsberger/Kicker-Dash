using UnityEngine;

/// <summary>
/// Moves a player rod. Replaces the touch code that used to live in Kicker_Controls_Left/Right:
/// the input comes from <see cref="KickerInput"/>, mouse / controller / keyboard movement is
/// limited like a real hand (max rotation and slide speed, no tunnelling through the ball on
/// big mouse flicks) and the motor tracks its velocity so shots and abilities can use the real
/// swing speed at the contact point (<see cref="GetPointVelocity"/>).
///
/// Touch input is applied 1:1 like before unless <see cref="limitTouchInput"/> is enabled.
/// The rod is moved via its Transform in Update exactly like the old scripts did, so the
/// collision behaviour of the ball does not change.
///
/// Added automatically by <see cref="KickerControlsBase"/>. Add it to a rod prefab yourself
/// to tune the limits per rod in the inspector.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(-100)]
public class KickerRodMotor : MonoBehaviour
{
    [Header("Limits for mouse, controller and keyboard")]
    [Tooltip("Maximum rotation speed in degrees per second.")]
    [SerializeField] private float maxAngularSpeed = 2400f;

    [Tooltip("Maximum slide speed in world units per second.")]
    [SerializeField] private float maxSlideSpeed = 60f;

    [Tooltip("How far (degrees) mouse input may run ahead of the rod. Anything beyond is dropped.")]
    [SerializeField] private float maxRotationLead = 120f;

    [Header("Touch")]
    [Tooltip("Off = touch moves the rod 1:1 like in the mobile version. On = touch is limited like the mouse.")]
    [SerializeField] private bool limitTouchInput = false;

    private KickerControlsBase[] controls;
    private Quaternion baseRotation;
    private bool wasDriven;
    private float angle;
    private float targetAngle;
    private float targetX;

    private Vector3 previousPosition;
    private Quaternion previousRotation;
    private float previousDeltaTime;

    /// <summary>Time.frameCount of the last frame in which any rod was driven by the local player.</summary>
    public static int LastDrivenFrame { get; private set; } = -1;

    /// <summary>True while at least one enabled Kicker_Controls component drives this rod.</summary>
    public bool IsDriven { get; private set; }

    /// <summary>Hands that drive this rod (both if Left and Right are enabled).</summary>
    public KickerHand Hands { get; private set; }

    /// <summary>Rotation speed around the rod axis in degrees per second.</summary>
    public float AngularVelocity { get; private set; }

    /// <summary>Slide speed along the world X axis in units per second.</summary>
    public float SlideVelocity { get; private set; }

    /// <summary>Direction towards the opponent goal: the direction the figures face at the start.</summary>
    public Vector3 AttackDirection { get; private set; }

    /// <summary>Current figure angle in degrees (0 = upright as placed in the scene).</summary>
    public float Angle
    {
        get { return angle; }
    }

    private void Awake()
    {
        controls = GetComponents<KickerControlsBase>();
        baseRotation = transform.rotation;

        Vector3 facing = baseRotation * Vector3.forward;
        facing.y = 0f;
        AttackDirection = facing.sqrMagnitude > 0.0001f ? facing.normalized : Vector3.forward;

        targetX = transform.position.x;
        ResetVelocity();
    }

    private void OnDisable()
    {
        IsDriven = false;
        wasDriven = false;
        ResetVelocity();
    }

    private void Update()
    {
        KickerHand hands;
        KickerControlsBase primary = ResolveControls(out hands);
        Hands = hands;
        IsDriven = primary != null;

        if (!IsDriven)
        {
            // AI rods, rods of the remote player or disabled controls: leave the rod alone.
            wasDriven = false;
            ResetVelocity();
            return;
        }

        LastDrivenFrame = Time.frameCount;
        if (!wasDriven)
        {
            SyncFromTransform();
            wasDriven = true;
        }

        float deltaTime = Time.deltaTime;
        if (deltaTime <= 0f)
        {
            // Paused (Time.timeScale == 0): the rods stay where they are.
            ResetVelocity();
            return;
        }

        Vector3 positionBefore = transform.position;
        Quaternion rotationBefore = transform.rotation;

        RodInput input = KickerInput.GetRodInput(hands);
        UpdateRotation(input, primary.TouchRotationFactor, deltaTime);
        UpdateSlide(input, primary.MinX, primary.MaxX, deltaTime);

        previousPosition = positionBefore;
        previousRotation = rotationBefore;
        previousDeltaTime = deltaTime;
    }

    /// <summary>
    /// Velocity of a point that moves with the rod (e.g. the foot of a figure) during the last
    /// frame. Works for any rod orientation because it compares the last two poses.
    /// </summary>
    public Vector3 GetPointVelocity(Vector3 worldPoint)
    {
        if (previousDeltaTime <= 0f)
        {
            return Vector3.zero;
        }
        Vector3 local = Quaternion.Inverse(transform.rotation) * (worldPoint - transform.position);
        Vector3 previousWorld = previousPosition + previousRotation * local;
        return (worldPoint - previousWorld) / previousDeltaTime;
    }

    private void UpdateRotation(RodInput input, float touchFactor, float deltaTime)
    {
        if (input.RotationMode == RodRotationMode.Absolute)
        {
            // Same orientation expressed within -180..180, so a swing from back to front passes
            // the lowest point (where the ball is) instead of going over the top.
            angle = Mathf.DeltaAngle(0f, angle);
            targetAngle = input.AbsoluteAngle;
        }

        float startAngle = angle;

        if (input.RotationMode == RodRotationMode.Relative)
        {
            float touch = input.TouchRotationPixels * touchFactor;
            if (limitTouchInput)
            {
                targetAngle += touch;
            }
            else
            {
                angle += touch;
                targetAngle += touch;
            }
            targetAngle += input.PointerRotation;
            targetAngle = Mathf.Clamp(targetAngle, angle - maxRotationLead, angle + maxRotationLead);
        }

        angle = Mathf.MoveTowards(angle, targetAngle, maxAngularSpeed * deltaTime);

        // Keep the numbers small when the rod is spun a lot.
        if (Mathf.Abs(angle) > 3600f)
        {
            float wrap = 360f * Mathf.Round(angle / 360f);
            angle -= wrap;
            targetAngle -= wrap;
            startAngle -= wrap;
        }

        AngularVelocity = (angle - startAngle) / deltaTime;
        // Same as the old transform.Rotate(v, 0, 0) calls, just from an absolute angle.
        transform.rotation = baseRotation * Quaternion.AngleAxis(angle, Vector3.right);
    }

    private void UpdateSlide(RodInput input, float minX, float maxX, float deltaTime)
    {
        Vector3 position = transform.position;
        float x = position.x;
        float startX = x;

        if (limitTouchInput)
        {
            targetX += input.TouchSlide;
        }
        else
        {
            x += input.TouchSlide;
            targetX += input.TouchSlide;
        }
        targetX += input.PointerSlide + input.SlideVelocity * deltaTime;
        targetX = Mathf.Clamp(targetX, minX, maxX);

        x = Mathf.Clamp(x, minX, maxX);
        x = Mathf.MoveTowards(x, targetX, maxSlideSpeed * deltaTime);

        SlideVelocity = (x - startX) / deltaTime;
        position.x = x;
        transform.position = position;
    }

    private KickerControlsBase ResolveControls(out KickerHand hands)
    {
        hands = KickerHand.None;
        KickerControlsBase primary = null;
        if (controls == null)
        {
            return null;
        }
        for (int i = 0; i < controls.Length; i++)
        {
            KickerControlsBase control = controls[i];
            if (control == null || !control.isActiveAndEnabled)
            {
                continue;
            }
            hands |= control.Hand;
            if (primary == null)
            {
                primary = control;
            }
        }
        return primary;
    }

    private void SyncFromTransform()
    {
        // The rod only rotates around its local X axis: angle = 2 * atan2(q.x, q.w).
        Quaternion relative = Quaternion.Inverse(baseRotation) * transform.rotation;
        angle = Mathf.DeltaAngle(0f, 2f * Mathf.Atan2(relative.x, relative.w) * Mathf.Rad2Deg);
        targetAngle = angle;
        targetX = transform.position.x;
        ResetVelocity();
    }

    private void ResetVelocity()
    {
        AngularVelocity = 0f;
        SlideVelocity = 0f;
        previousPosition = transform.position;
        previousRotation = transform.rotation;
        previousDeltaTime = 0f;
    }
}
