using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Physical and visual ability effects on the ball: launch, curve (spin), phasing through
/// opponent figures, coloured trail and tint. Effects end on their own or as soon as the ball
/// is reset (goal, stall respawn, reset button). Added by <see cref="AbilityController"/>.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
public class BallEffects : MonoBehaviour
{
    [SerializeField] private float trailTime = 0.3f;

    [Tooltip("A position jump larger than this within one physics step counts as a reset and clears all effects.")]
    [SerializeField] private float teleportDistance = 4f;

    private Rigidbody body;
    private Collider ballCollider;
    private Material tintMaterial;
    private Color baseColor;
    private bool canTint;
    private TrailRenderer trail;
    private Material trailMaterial;

    private float spinRate;      // degrees per second the flight direction turns, sign = side
    private float spinDecay;     // per second
    private float spinTimeLeft;

    private readonly List<Collider> phasedColliders = new List<Collider>();
    private float phaseTimeLeft;

    private float highlightTimeLeft;
    private Vector3 lastPosition;

    public bool IsSpinning
    {
        get { return spinTimeLeft > 0f; }
    }

    public bool IsPhasing
    {
        get { return phasedColliders.Count > 0; }
    }

    /// <summary>Ball velocity on the table plane.</summary>
    public Vector3 PlanarVelocity
    {
        get
        {
            Vector3 velocity = body.velocity;
            velocity.y = 0f;
            return velocity;
        }
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody>();
        ballCollider = GetComponent<Collider>();

        Renderer ballRenderer = GetComponent<Renderer>();
        if (ballRenderer != null && ballRenderer.sharedMaterial != null && ballRenderer.sharedMaterial.HasProperty("_Color"))
        {
            tintMaterial = ballRenderer.material; // instance for this ball, destroyed in OnDestroy
            baseColor = tintMaterial.color;
            canTint = true;
        }

        CreateTrail();
        lastPosition = body.position;
    }

    private void OnDestroy()
    {
        EndPhase();
        if (tintMaterial != null)
        {
            Destroy(tintMaterial);
        }
        if (trailMaterial != null)
        {
            Destroy(trailMaterial);
        }
    }

    /// <summary>Sets the ball's velocity on the table plane.</summary>
    public void Launch(Vector3 velocity)
    {
        velocity.y = 0f;
        body.velocity = velocity;
    }

    /// <summary>Coloured trail and tint for the given time.</summary>
    public void Highlight(Color color, float duration)
    {
        highlightTimeLeft = Mathf.Max(highlightTimeLeft, duration);
        if (trail != null)
        {
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = gradient;
            trail.emitting = true;
        }
        if (canTint)
        {
            tintMaterial.color = Color.Lerp(baseColor, color, 0.65f);
        }
    }

    /// <summary>
    /// Makes the ball curve: its flight direction turns by <paramref name="turnRateDegrees"/>
    /// per second (positive = to the right), wearing off with <paramref name="decayPerSecond"/>.
    /// </summary>
    public void StartSpin(float turnRateDegrees, float decayPerSecond, float duration)
    {
        spinRate = turnRateDegrees;
        spinDecay = Mathf.Max(0f, decayPerSecond);
        spinTimeLeft = duration;
    }

    /// <summary>The ball passes through the given colliders for <paramref name="duration"/> seconds.</summary>
    public void StartPhase(List<Collider> colliders, float duration)
    {
        EndPhase();
        if (ballCollider == null || colliders == null)
        {
            return;
        }
        for (int i = 0; i < colliders.Count; i++)
        {
            Collider other = colliders[i];
            if (other == null || other == ballCollider || !other.enabled || !other.gameObject.activeInHierarchy)
            {
                continue;
            }
            Physics.IgnoreCollision(ballCollider, other, true);
            phasedColliders.Add(other);
        }
        phaseTimeLeft = duration;
    }

    public void ClearEffects()
    {
        spinTimeLeft = 0f;
        spinRate = 0f;
        EndPhase();
        EndHighlight();
        if (trail != null)
        {
            trail.Clear();
        }
    }

    private void FixedUpdate()
    {
        float deltaTime = Time.fixedDeltaTime;

        // Goal, stall respawn or reset button teleport the ball: end all effects.
        Vector3 position = body.position;
        if ((position - lastPosition).sqrMagnitude > teleportDistance * teleportDistance)
        {
            ClearEffects();
        }
        lastPosition = position;

        if (spinTimeLeft > 0f)
        {
            Vector3 velocity = body.velocity;
            if (velocity.x * velocity.x + velocity.z * velocity.z > 1f)
            {
                // Turning the velocity keeps the speed and gives a clean curve.
                body.velocity = Quaternion.AngleAxis(spinRate * deltaTime, Vector3.up) * velocity;
            }
            spinRate *= Mathf.Exp(-spinDecay * deltaTime);
            spinTimeLeft -= deltaTime;
            if (Mathf.Abs(spinRate) < 1f)
            {
                spinTimeLeft = 0f;
            }
        }

        if (phaseTimeLeft > 0f)
        {
            phaseTimeLeft -= deltaTime;
            if (phaseTimeLeft <= 0f)
            {
                EndPhase();
            }
        }
    }

    private void Update()
    {
        if (highlightTimeLeft <= 0f)
        {
            return;
        }
        highlightTimeLeft -= Time.deltaTime;
        if (highlightTimeLeft <= 0f)
        {
            EndHighlight();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (spinTimeLeft <= 0f)
        {
            return;
        }
        // Rods have a rigidbody, walls do not: a figure stops the spin, a wall bounce halves it.
        if (collision.rigidbody != null)
        {
            spinTimeLeft = 0f;
            spinRate = 0f;
        }
        else
        {
            spinRate *= 0.5f;
        }
    }

    private void EndPhase()
    {
        bool ballActive = ballCollider != null && ballCollider.enabled && ballCollider.gameObject.activeInHierarchy;
        for (int i = 0; i < phasedColliders.Count; i++)
        {
            Collider other = phasedColliders[i];
            // Deactivated colliders lose the ignore state anyway (and Unity logs an error for them).
            if (ballActive && other != null && other.enabled && other.gameObject.activeInHierarchy)
            {
                Physics.IgnoreCollision(ballCollider, other, false);
            }
        }
        phasedColliders.Clear();
        phaseTimeLeft = 0f;
    }

    private void EndHighlight()
    {
        highlightTimeLeft = 0f;
        if (trail != null)
        {
            trail.emitting = false;
        }
        if (canTint)
        {
            tintMaterial.color = baseColor;
        }
    }

    private void CreateTrail()
    {
        // A GameObject can only have one renderer, so the trail lives on a child.
        GameObject trailObject = new GameObject("AbilityTrail");
        trailObject.transform.SetParent(transform, false);

        trail = trailObject.AddComponent<TrailRenderer>();
        trail.time = trailTime;
        trail.minVertexDistance = 0.05f;
        trail.autodestruct = false;
        trail.emitting = false;
        trail.shadowCastingMode = ShadowCastingMode.Off;
        trail.receiveShadows = false;
        trail.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));

        float width = 0.8f;
        SphereCollider sphere = ballCollider as SphereCollider;
        if (sphere != null)
        {
            width = sphere.radius * 2f * Mathf.Abs(transform.lossyScale.x) * 0.8f;
        }
        trail.widthMultiplier = width;

        // "Sprites/Default" is in the always included shaders of this project.
        Shader shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            trailMaterial = new Material(shader);
            trail.sharedMaterial = trailMaterial;
        }
    }
}
