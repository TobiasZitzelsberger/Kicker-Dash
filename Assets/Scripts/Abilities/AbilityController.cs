using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Arcade abilities for the local player.
///  - Energy fills over time and with every ball contact of the player's figures.
///  - An ability is armed with its button (Q / E / Space, LMB / RMB / MMB, RT / LT / RB).
///  - It fires on the next real shot: the figure still has to hit the ball with enough swing,
///    so the skill of the shot stays with the player.
/// Created by Player_Controller in single player matches. The HUD is a placeholder (IMGUI).
/// </summary>
[DisallowMultipleComponent]
public class AbilityController : MonoBehaviour
{
    [Tooltip("Slots 1-3. Leave empty to use Power, Spin and Phase Shot with the default values.")]
    [SerializeField] private List<ShotAbility> abilities = new List<ShotAbility>();

    [Header("Energy")]
    [SerializeField] private float maxEnergy = 100f;
    [SerializeField] private float startEnergy = 30f;
    [SerializeField] private float energyPerSecond = 3f;
    [SerializeField] private float energyPerTouch = 6f;
    [SerializeField] private float touchEnergyCooldown = 0.3f;

    [Header("Activation")]
    [Tooltip("How long an armed ability waits for a shot (seconds).")]
    [SerializeField] private float armDuration = 3f;

    [Header("HUD (placeholder)")]
    [SerializeField] private bool showHud = true;

    private readonly List<ShotAbility> createdDefaults = new List<ShotAbility>();
    private BallShotDetector detector;
    private BallEffects ballEffects;
    private float armedUntil;
    private float lastTouchEnergyTime = -999f;
    private int lastPausedFrame = -1;

    private string message;
    private Color messageColor = Color.white;
    private float messageUntil;
    private GUIStyle slotStyle;
    private GUIStyle messageStyle;
    private int styleScreenHeight;

    public static AbilityController Instance { get; private set; }

    public float Energy { get; private set; }

    public float MaxEnergy
    {
        get { return maxEnergy; }
    }

    /// <summary>Index of the armed ability, -1 if none.</summary>
    public int ArmedIndex { get; private set; }

    public static AbilityController CreateForMatch()
    {
        if (Instance != null)
        {
            return Instance;
        }
        GameObject host = new GameObject("Abilities");
        return host.AddComponent<AbilityController>();
    }

    private void Awake()
    {
        Instance = this;
        ArmedIndex = -1;
        if (abilities.Count == 0)
        {
            AddDefault(ScriptableObject.CreateInstance<PowerShotAbility>());
            AddDefault(ScriptableObject.CreateInstance<SpinShotAbility>());
            AddDefault(ScriptableObject.CreateInstance<PhaseShotAbility>());
        }
        Energy = Mathf.Clamp(startEnergy, 0f, maxEnergy);
    }

    private void Start()
    {
        Ball_Behavior ball = FindObjectOfType<Ball_Behavior>();
        if (ball == null)
        {
            Debug.LogWarning("AbilityController: no Ball_Behavior in this scene, abilities are disabled.");
            enabled = false;
            return;
        }

        detector = ball.GetComponent<BallShotDetector>();
        if (detector == null)
        {
            detector = ball.gameObject.AddComponent<BallShotDetector>();
        }
        ballEffects = ball.GetComponent<BallEffects>();
        if (ballEffects == null)
        {
            ballEffects = ball.gameObject.AddComponent<BallEffects>();
        }

        detector.PlayerTouched += OnPlayerTouched;
        detector.PlayerShot += OnPlayerShot;
    }

    private void OnDestroy()
    {
        if (detector != null)
        {
            detector.PlayerTouched -= OnPlayerTouched;
            detector.PlayerShot -= OnPlayerShot;
        }
        for (int i = 0; i < createdDefaults.Count; i++)
        {
            if (createdDefaults[i] != null)
            {
                Destroy(createdDefaults[i]);
            }
        }
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Update()
    {
        if (Time.timeScale <= 0f)
        {
            lastPausedFrame = Time.frameCount;
            return;
        }

        Energy = Mathf.Min(maxEnergy, Energy + energyPerSecond * Time.deltaTime);
        if (ArmedIndex >= 0 && Time.time > armedUntil)
        {
            ArmedIndex = -1;
        }

        // The click on "Resume" must not arm an ability (left mouse button = slot 1).
        if (Time.frameCount - lastPausedFrame <= 1)
        {
            return;
        }

        int slots = Mathf.Min(abilities.Count, KickerInput.AbilitySlotCount);
        for (int i = 0; i < slots; i++)
        {
            if (KickerInput.AbilityPressedThisFrame(i))
            {
                ToggleArm(i);
            }
        }
    }

    /// <summary>Arms the ability (or disarms it if it is already armed). Can be called from UI buttons.</summary>
    public void ToggleArm(int index)
    {
        if (index < 0 || index >= abilities.Count || abilities[index] == null)
        {
            return;
        }
        if (ArmedIndex == index)
        {
            ArmedIndex = -1;
            return;
        }
        if (Energy < abilities[index].EnergyCost)
        {
            ShowMessage("Not enough energy", new Color(1f, 1f, 1f, 0.75f), 0.6f);
            return;
        }
        ArmedIndex = index;
        armedUntil = Time.time + armDuration;
    }

    private void AddDefault(ShotAbility ability)
    {
        abilities.Add(ability);
        createdDefaults.Add(ability);
    }

    private void OnPlayerTouched(KickerRodMotor rod)
    {
        if (Time.time - lastTouchEnergyTime < touchEnergyCooldown)
        {
            return;
        }
        lastTouchEnergyTime = Time.time;
        Energy = Mathf.Min(maxEnergy, Energy + energyPerTouch);
    }

    private void OnPlayerShot(ShotInfo shot)
    {
        if (ArmedIndex < 0 || ArmedIndex >= abilities.Count || ballEffects == null)
        {
            return;
        }
        ShotAbility ability = abilities[ArmedIndex];
        if (ability == null || shot.ForwardSpeed < ability.MinSwingSpeed || Energy < ability.EnergyCost)
        {
            return;
        }

        Energy -= ability.EnergyCost;
        ArmedIndex = -1;
        ability.Apply(shot, ballEffects);

        ShowMessage(ability.DisplayName.ToUpperInvariant() + "!", ability.AbilityColor, 0.9f);
        KickerInput.Rumble(ability.RumbleLow, ability.RumbleHigh, ability.RumbleDuration);
        if (ability.HitStopDuration > 0f)
        {
            StartCoroutine(HitStop(ability.HitStopDuration));
        }
    }

    private IEnumerator HitStop(float duration)
    {
        // Only when the game runs normally; never interfere with pause or game over.
        if (!Mathf.Approximately(Time.timeScale, 1f))
        {
            yield break;
        }
        const float slowMotion = 0.05f;
        Time.timeScale = slowMotion;
        yield return new WaitForSecondsRealtime(duration);
        if (Mathf.Approximately(Time.timeScale, slowMotion))
        {
            Time.timeScale = 1f;
        }
    }

    private void ShowMessage(string text, Color color, float duration)
    {
        message = text;
        messageColor = color;
        messageUntil = Time.unscaledTime + duration;
    }

    // ------------------------------------------------------------------------------ HUD

    private void OnGUI()
    {
        if (!showHud || Time.timeScale <= 0f || abilities.Count == 0)
        {
            return;
        }

        float scale = Screen.height / 1080f;
        EnsureStyles(scale);
        Color previous = GUI.color;

        int count = abilities.Count;
        float width = Mathf.Min(Screen.width - 40f * scale, (200f * count + 28f) * scale);
        float height = 104f * scale;
        Rect panel = new Rect((Screen.width - width) * 0.5f, Screen.height - height - 20f * scale, width, height);
        DrawRect(panel, new Color(0f, 0f, 0f, 0.55f));

        // Energy bar
        Rect bar = new Rect(panel.x + 14f * scale, panel.y + 12f * scale, panel.width - 28f * scale, 12f * scale);
        DrawRect(bar, new Color(1f, 1f, 1f, 0.15f));
        DrawRect(new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(Energy / maxEnergy), bar.height), new Color(1f, 0.85f, 0.2f, 0.95f));

        // Ability slots
        float slotTop = bar.yMax + 10f * scale;
        float slotWidth = bar.width / count;
        for (int i = 0; i < count; i++)
        {
            ShotAbility ability = abilities[i];
            if (ability == null)
            {
                continue;
            }
            Rect slot = new Rect(bar.x + i * slotWidth + 4f * scale, slotTop, slotWidth - 8f * scale, panel.yMax - slotTop - 10f * scale);
            bool armed = i == ArmedIndex;
            bool affordable = Energy >= ability.EnergyCost;
            Color tint = ability.AbilityColor;
            DrawRect(slot, armed ? tint : new Color(tint.r, tint.g, tint.b, affordable ? 0.35f : 0.12f));

            string label;
            if (armed)
            {
                label = ability.DisplayName + "\nREADY - shoot!";
            }
            else
            {
                string hint = KickerInput.GetAbilityHint(i);
                label = (hint.Length > 0 ? "[" + hint + "]  " : string.Empty) + ability.DisplayName
                        + "\n" + Mathf.RoundToInt(ability.EnergyCost) + " energy";
            }
            GUI.color = armed ? Color.black : (affordable ? Color.white : new Color(1f, 1f, 1f, 0.45f));
            GUI.Label(slot, label, slotStyle);
            GUI.color = previous;
        }

        if (!string.IsNullOrEmpty(message) && Time.unscaledTime < messageUntil)
        {
            GUI.color = messageColor;
            GUI.Label(new Rect(0f, Screen.height * 0.3f, Screen.width, 90f * scale), message, messageStyle);
        }
        GUI.color = previous;
    }

    private void EnsureStyles(float scale)
    {
        if (slotStyle != null && styleScreenHeight == Screen.height)
        {
            return;
        }
        styleScreenHeight = Screen.height;

        slotStyle = new GUIStyle(GUI.skin.label);
        slotStyle.alignment = TextAnchor.MiddleCenter;
        slotStyle.wordWrap = true;
        slotStyle.fontStyle = FontStyle.Bold;
        slotStyle.fontSize = Mathf.Max(10, Mathf.RoundToInt(19f * scale));
        slotStyle.normal.textColor = Color.white;

        messageStyle = new GUIStyle(slotStyle);
        messageStyle.fontSize = Mathf.Max(16, Mathf.RoundToInt(56f * scale));
    }

    private static void DrawRect(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }
}
