using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Shared logic of the AI field rods (Enemy_AI and Enemy_Defense_AI were copies of each other).
/// Field names are unchanged so the values stored in the scenes and prefabs still load.
/// Subclasses only decide where the rod wants to be (<see cref="TargetX"/>).
///
/// The behaviour is identical to the old scripts, including one quirk that is kept on purpose:
/// the "lock rotation" check reads the quaternion's x component as if it were an angle. For
/// rods that are turned 180 degrees around Y (all enemy rods) that component is always 0, so the
/// rotation gets locked as soon as *any* figure of the rod is out of reach in that physics step.
/// Enable <see cref="fixKickLock"/> to only lock when no figure can reach the ball and the rod is
/// really upright - this changes how often the AI kicks, so test the difficulty again.
/// </summary>
public abstract class EnemyRodAI : MonoBehaviour
{
    [SerializeField]
    protected List<GameObject> enemies;
    [SerializeField]
    protected GameObject ball;

    [SerializeField]
    protected float left;
    [SerializeField]
    protected float right;
    [SerializeField]
    protected float movement_speed;
    [SerializeField]
    protected Quaternion forward_rotation;
    [SerializeField]
    protected Quaternion backwards_rotation;
    [SerializeField]
    protected Quaternion normal_rotation;
    [SerializeField]
    protected float turningRate = 60f;

    [Header("Kick")]
    [Tooltip("Distance between ball and figure at which the rod kicks (was hard coded 3.15).")]
    [SerializeField]
    protected float kickReach = 3.15f;

    [Tooltip("Torque of a kick, multiplied with the difficulty (was hard coded 800).")]
    [SerializeField]
    protected float kickTorque = 800f;

    [Tooltip("Off = old behaviour (see class comment). On = lock only when no figure is in reach and the rod is upright.")]
    [SerializeField]
    protected bool fixKickLock = false;

    [Tooltip("Used with Fix Kick Lock: maximum angle (degrees) from the normal rotation that counts as upright.")]
    [SerializeField]
    protected float uprightAngle = 6f;

    private const RigidbodyConstraints Spinning = RigidbodyConstraints.FreezeRotationZ | RigidbodyConstraints.FreezeRotationY
        | RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ | RigidbodyConstraints.FreezePositionY;

    private const RigidbodyConstraints Locked = RigidbodyConstraints.FreezeRotationZ | RigidbodyConstraints.FreezeRotationY
        | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezePositionZ;

    protected Rigidbody rb;

    /// <summary>World X position the rod wants to reach for the given ball position.</summary>
    protected virtual float TargetX(float ballX)
    {
        return ballX;
    }

    protected virtual void Awake()
    {
        // Lets shots, abilities and the "armed" glow see this rod as an opponent rod.
        if (GetComponent<RodVelocityTracker>() == null)
        {
            gameObject.AddComponent<RodVelocityTracker>();
        }
    }

    protected virtual void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.centerOfMass = new Vector3(0, 0, 0);
        movement_speed *= GameVariables.difficulty;
    }

    protected virtual void Update()
    {
        float minX = Mathf.Min(left, right);
        float maxX = Mathf.Max(left, right);

        // Move to the target x position, limited to the rod's range.
        Vector3 target = transform.position;
        target.x = Mathf.Clamp(TargetX(ball.transform.position.x), minX, maxX);
        transform.position = Vector3.MoveTowards(transform.position, target, Time.deltaTime * movement_speed);

        if (transform.position.z < ball.transform.position.z - 1.0f) //rotate to to 90 degree position if ball is in behind
        {
            rb.constraints = Spinning;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, forward_rotation, turningRate * Time.deltaTime);
        }
        else if (transform.position.z > ball.transform.position.z + 3.5f) //rotate to upright position if ball is in front
        {
            rb.constraints = Spinning;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, normal_rotation, turningRate * Time.deltaTime);
        }
    }

    protected virtual void FixedUpdate()
    {
        if (fixKickLock)
        {
            FixedUpdateFixed();
            return;
        }

        foreach (GameObject o in enemies)
        {
            float distance = Vector3.Distance(ball.transform.position, o.transform.position);
            if (distance < kickReach && transform.position.z > ball.transform.position.z - 2f)  //Add torque when ball is in reach
            {
                rb.constraints = Spinning;
                rb.AddRelativeTorque(new Vector3(-kickTorque * GameVariables.difficulty, 0, 0));
            }
            else if (rb.rotation.x < 0.05f && rb.rotation.x > -0.05f) //lock rotation after ball is gone (see class comment)
            {
                rb.constraints = Locked;
            }
        }
    }

    private void FixedUpdateFixed()
    {
        bool inReach = false;
        foreach (GameObject o in enemies)
        {
            float distance = Vector3.Distance(ball.transform.position, o.transform.position);
            if (distance < kickReach && transform.position.z > ball.transform.position.z - 2f)
            {
                inReach = true;
                break;
            }
        }

        if (inReach)
        {
            rb.constraints = Spinning;
            rb.AddRelativeTorque(new Vector3(-kickTorque * GameVariables.difficulty, 0, 0));
        }
        else if (Quaternion.Angle(rb.rotation, normal_rotation) < uprightAngle)
        {
            rb.constraints = Locked;
        }
    }
}
