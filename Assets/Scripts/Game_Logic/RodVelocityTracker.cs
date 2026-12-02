using UnityEngine;

/// <summary>
/// Measures how a rod that is NOT driven by the local player moves (AI rods, the other player's
/// rods in multiplayer). Marks the rod as an opponent rod for shots, abilities and the "armed"
/// glow. Samples the pose once per physics step, after the AI / network scripts moved it.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(1000)]
public class RodVelocityTracker : MonoBehaviour
{
    private Rigidbody body;
    private Vector3 lastPosition;
    private Quaternion lastRotation;
    private Vector3 previousPosition;
    private Quaternion previousRotation;
    private float sampleDeltaTime;

    /// <summary>Direction towards the goal this rod attacks: the direction the figures face at the start.</summary>
    public Vector3 AttackDirection { get; private set; }

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        Vector3 facing = transform.rotation * Vector3.forward;
        facing.y = 0f;
        AttackDirection = facing.sqrMagnitude > 0.0001f ? facing.normalized : Vector3.back;

        lastPosition = previousPosition = transform.position;
        lastRotation = previousRotation = transform.rotation;
    }

    private void FixedUpdate()
    {
        previousPosition = lastPosition;
        previousRotation = lastRotation;
        lastPosition = transform.position;
        lastRotation = transform.rotation;
        sampleDeltaTime = Time.fixedDeltaTime;
    }

    /// <summary>Velocity of a point that moves with the rod (e.g. a figure's foot) in world space.</summary>
    public Vector3 GetPointVelocity(Vector3 worldPoint)
    {
        Vector3 sampled = Vector3.zero;
        if (sampleDeltaTime > 0f)
        {
            Vector3 local = Quaternion.Inverse(lastRotation) * (worldPoint - lastPosition);
            Vector3 now = lastPosition + lastRotation * local;
            Vector3 before = previousPosition + previousRotation * local;
            sampled = (now - before) / sampleDeltaTime;
        }

        // AI rods kick with physics torque: that part only shows up in the rigidbody.
        if (body != null && !body.isKinematic)
        {
            Vector3 physical = body.GetPointVelocity(worldPoint);
            if (physical.sqrMagnitude > sampled.sqrMagnitude)
            {
                return physical;
            }
        }
        return sampled;
    }
}
