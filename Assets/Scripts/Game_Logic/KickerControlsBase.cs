using UnityEngine;

/// <summary>
/// Settings of a player rod (slide range, touch rotation factor) and the hand that drives it.
/// The movement itself is done by <see cref="KickerRodMotor"/>, which is added automatically.
/// Player_Controller enables either Kicker_Controls_Left or Kicker_Controls_Right per rod
/// (one- / two-handed, left- / right-handed); if both are enabled, both hands drive the rod.
/// </summary>
public abstract class KickerControlsBase : MonoBehaviour
{
    // Field names are unchanged so the values stored in the scenes and prefabs still load.
    [Tooltip("Upper bound of the rod position on the X axis.")]
    [SerializeField] protected float left;

    [Tooltip("Lower bound of the rod position on the X axis.")]
    [SerializeField] protected float right;

    [Tooltip("Degrees of rotation per pixel of a touch swipe.")]
    [SerializeField] protected float speed = 1.5F;

    public abstract KickerHand Hand { get; }

    public float MinX
    {
        get { return Mathf.Min(left, right); }
    }

    public float MaxX
    {
        get { return Mathf.Max(left, right); }
    }

    public float TouchRotationFactor
    {
        get { return speed; }
    }

    protected virtual void Awake()
    {
        if (GetComponent<KickerRodMotor>() == null)
        {
            gameObject.AddComponent<KickerRodMotor>();
        }
    }

    // Keeps the "enabled" checkbox in the inspector, Player_Controller toggles it.
    protected virtual void OnEnable()
    {
    }
}
