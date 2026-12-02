using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum AbilityMode
{
    /// <summary>Single player against the AI.</summary>
    Offline,

    /// <summary>Multiplayer host: authoritative for both players.</summary>
    Host,

    /// <summary>Multiplayer client: asks the host, shows what the host reports.</summary>
    Client
}

/// <summary>
/// Runs the abilities of a match for both sides.
///  - Energy fills over time, with every ball contact and after conceding a goal (comeback).
///  - An ability is armed with its button (or the HUD slot on touch screens) and fires on the
///    next real shot: the figure still has to hit the ball with enough swing.
///  - The AI uses abilities in single player (more often on higher difficulty).
///  - In multiplayer the host decides everything; the client only sends arm requests.
///  - While a side has an ability armed, its figures pulse in the ability colour.
/// Created by Player_Controller.
/// </summary>
[DisallowMultipleComponent]
public class AbilityController : MonoBehaviour
{
    [Header("Energy")]
    [SerializeField] private float maxEnergy = 100f;
    [SerializeField] private float startEnergy = 30f;
    [SerializeField] private float energyPerSecond = 3f;
    [SerializeField] private float energyPerTouch = 6f;
    [SerializeField] private float touchEnergyCooldown = 0.3f;

    [Tooltip("Energy for the side that just conceded a goal.")]
    [SerializeField] private float comebackEnergy = 20f;

    [Header("Activation")]
    [Tooltip("How long an armed ability waits for a shot (seconds).")]
    [SerializeField] private float armDuration = 3f;

    [Header("Opponent AI")]
    [SerializeField] private bool aiUsesAbilities = true;

    [Tooltip("Seconds between two AI decisions.")]
    [SerializeField] private float aiThinkInterval = 0.6f;

    [Tooltip("Chance per decision to arm an ability, multiplied with the difficulty (1 / 1.5 / 2.5).")]
    [SerializeField] private float aiArmChance = 0.15f;

    [Header("Feedback")]
    [SerializeField] private bool showHud = true;

    private const float StateSendInterval = 0.1f;
    private const float RodRefreshInterval = 1f;

    private BallShotDetector detector;
    private BallEffects ballEffects;
    private Transform ball;
    private Vector3 fieldCenter;
    private Vector3 playerAttackDirection = Vector3.forward;
    private bool hasPlayerAttackDirection;

    private float lastLocalTouchEnergy = -999f;
    private float lastOtherTouchEnergy = -999f;
    private int lastPausedFrame = -1;
    private float nextAiThink;
    private float nextStateSend;
    private float nextRodRefresh;
    private List<Transform> playerRods = new List<Transform>();
    private List<Transform> opponentRods = new List<Transform>();

    private AbilityHud hud;
    private LoadoutMenu loadoutMenu;

    public static AbilityController Instance { get; private set; }

    public AbilityMode Mode { get; private set; }

    /// <summary>The player at this screen.</summary>
    public AbilityUser LocalUser { get; private set; }

    /// <summary>AI (single player), the client (on the host) or a mirror of the host (on the client).</summary>
    public AbilityUser OtherUser { get; private set; }

    public bool ShowHud
    {
        get { return showHud; }
    }

    public bool IsLoadoutOpen
    {
        get { return loadoutMenu != null; }
    }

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

        if (NetworkManager_Server.Singleton != null)
        {
            Mode = AbilityMode.Host;
        }
        else if (NetworkManager_Client.Singleton != null)
        {
            Mode = AbilityMode.Client;
        }
        else
        {
            Mode = AbilityMode.Offline;
        }

        LocalUser = new AbilityUser(KickerTeam.Player, maxEnergy, startEnergy);
        LocalUser.SetLoadout(AbilityCatalog.FromIds(PlayerData.save.loadout));

        OtherUser = new AbilityUser(KickerTeam.Opponent, maxEnergy, startEnergy);
        if (Mode == AbilityMode.Offline)
        {
            OtherUser.SetLoadout(AiLoadout());
        }
    }

    private void Start()
    {
        GameObject ballObject = FindBall();
        if (ballObject == null)
        {
            Debug.LogWarning("AbilityController: no ball found, abilities are disabled.");
            enabled = false;
            return;
        }
        ball = ballObject.transform;
        fieldCenter = ball.position;

        ballEffects = ballObject.GetComponent<BallEffects>();
        if (ballEffects == null)
        {
            ballEffects = ballObject.AddComponent<BallEffects>();
        }

        // Only the authoritative side simulates abilities.
        if (Mode != AbilityMode.Client)
        {
            detector = ballObject.GetComponent<BallShotDetector>();
            if (detector == null)
            {
                detector = ballObject.AddComponent<BallShotDetector>();
            }
            detector.Touched += OnTouched;
            detector.Shot += OnShot;
            MatchScore.GoalScored += OnGoal;
        }

        hud = AbilityHud.Create(this);

        if (Mode == AbilityMode.Offline && PlayerData.save.chooseLoadoutBeforeMatch)
        {
            OpenLoadout();
        }
    }

    private void OnDestroy()
    {
        if (detector != null)
        {
            detector.Touched -= OnTouched;
            detector.Shot -= OnShot;
        }
        MatchScore.GoalScored -= OnGoal;
        SetGlow(playerRods, null);
        SetGlow(opponentRods, null);
        if (hud != null)
        {
            Destroy(hud.gameObject);
        }
        if (Instance == this)
        {
            Instance = null;
        }
    }

    /// <summary>Opens the loadout screen (pauses the game until confirmed).</summary>
    public void OpenLoadout()
    {
        if (loadoutMenu != null)
        {
            return;
        }
        LocalUser.Disarm();
        loadoutMenu = LoadoutMenu.Open(AbilityCatalog.FromIds(PlayerData.save.loadout), OnLoadoutConfirmed);
    }

    private void OnLoadoutConfirmed(List<ShotAbility> loadout)
    {
        loadoutMenu = null;
        LocalUser.SetLoadout(loadout);
    }

    private void Update()
    {
        UpdateRods();

        if (Time.timeScale <= 0f || loadoutMenu != null)
        {
            lastPausedFrame = Time.frameCount;
            UpdateGlow();
            return;
        }

        if (Mode != AbilityMode.Client)
        {
            LocalUser.Tick(Time.deltaTime, energyPerSecond, Time.time);
            OtherUser.Tick(Time.deltaTime, energyPerSecond, Time.time);
        }
        if (Mode == AbilityMode.Offline && aiUsesAbilities)
        {
            TickAi();
        }
        if (Mode == AbilityMode.Host && Time.unscaledTime >= nextStateSend)
        {
            nextStateSend = Time.unscaledTime + StateSendInterval;
            AbilityNetwork.SendState(OtherUser.Energy, OtherUser.ArmedId, LocalUser.ArmedId);
        }

        // The click on "Resume" must not arm an ability (left mouse button = slot 1).
        if (Time.frameCount - lastPausedFrame > 1)
        {
            int slots = Mathf.Min(LocalUser.SlotCount, KickerInput.AbilitySlotCount);
            for (int i = 0; i < slots; i++)
            {
                if (KickerInput.AbilityPressedThisFrame(i))
                {
                    RequestArm(i);
                }
            }
        }

        UpdateGlow();
    }

    /// <summary>Arms (or disarms) the ability in the given slot of the local player. Used by keys, pads and the HUD.</summary>
    public void RequestArm(int slot)
    {
        if (Time.timeScale <= 0f || loadoutMenu != null)
        {
            return;
        }
        ShotAbility ability = LocalUser.GetSlot(slot);
        if (ability == null)
        {
            return;
        }

        bool disarm = LocalUser.Armed == ability;
        if (!disarm && LocalUser.Energy < ability.EnergyCost)
        {
            ShowMessage("Not enough energy", new Color(1f, 1f, 1f, 0.75f), 0.6f);
            return;
        }

        if (Mode == AbilityMode.Client)
        {
            // The host decides; the HUD updates when its answer arrives.
            AbilityNetwork.SendArmRequest(disarm ? string.Empty : ability.Id);
            return;
        }

        if (disarm)
        {
            LocalUser.Disarm();
        }
        else
        {
            LocalUser.TryArm(ability, Time.time, armDuration);
        }
    }

    // ------------------------------------------------------------------------------ events

    private void OnTouched(KickerTeam team, Transform rod)
    {
        if (team == KickerTeam.Player)
        {
            if (Time.time - lastLocalTouchEnergy >= touchEnergyCooldown)
            {
                lastLocalTouchEnergy = Time.time;
                LocalUser.AddEnergy(energyPerTouch);
            }
        }
        else if (Time.time - lastOtherTouchEnergy >= touchEnergyCooldown)
        {
            lastOtherTouchEnergy = Time.time;
            OtherUser.AddEnergy(energyPerTouch);
        }
    }

    private void OnShot(ShotInfo shot)
    {
        AbilityUser user = shot.Team == KickerTeam.Player ? LocalUser : OtherUser;
        ShotAbility ability = user.ConsumeFor(shot);
        if (ability == null || ballEffects == null)
        {
            return;
        }

        ability.Apply(shot, ballEffects);
        bool local = user == LocalUser;
        PlayFeedback(ability, local);

        if (Mode == AbilityMode.Host)
        {
            AbilityNetwork.SendFired(!local, ability.Id);
        }
    }

    private void OnGoal(Goal_Script goal)
    {
        if (!hasPlayerAttackDirection || goal == null)
        {
            return;
        }
        // A goal on the side the player attacks was scored by the player.
        bool playerScored = Vector3.Dot(goal.transform.position - fieldCenter, playerAttackDirection) > 0f;
        AbilityUser conceded = playerScored ? OtherUser : LocalUser;
        conceded.AddEnergy(comebackEnergy);
        LocalUser.Disarm();
        OtherUser.Disarm();
        if (ballEffects != null)
        {
            ballEffects.ClearEffects();
        }
    }

    // ------------------------------------------------------------------------------ network

    /// <summary>Host: the client wants to arm an ability (empty id = disarm).</summary>
    public void OnRemoteArmRequest(string abilityId)
    {
        if (Mode != AbilityMode.Host)
        {
            return;
        }
        if (string.IsNullOrEmpty(abilityId))
        {
            OtherUser.Disarm();
            return;
        }
        OtherUser.TryArm(AbilityCatalog.Get(abilityId), Time.time, armDuration);
    }

    /// <summary>Client: state reported by the host.</summary>
    public void OnHostState(float clientEnergy, string clientArmedId, string hostArmedId)
    {
        if (Mode != AbilityMode.Client)
        {
            return;
        }
        LocalUser.SetMirror(clientEnergy, AbilityCatalog.Get(clientArmedId));
        OtherUser.SetMirror(OtherUser.Energy, AbilityCatalog.Get(hostArmedId));
    }

    /// <summary>Client: an ability fired on the host.</summary>
    public void OnHostFired(bool byClient, string abilityId)
    {
        if (Mode != AbilityMode.Client)
        {
            return;
        }
        ShotAbility ability = AbilityCatalog.Get(abilityId);
        if (ability == null)
        {
            return;
        }
        if (byClient)
        {
            LocalUser.Disarm();
        }
        else
        {
            OtherUser.Disarm();
        }
        if (ballEffects != null)
        {
            ballEffects.Highlight(ability.AbilityColor, ability.VisualDuration);
        }
        PlayFeedback(ability, byClient);
    }

    // ------------------------------------------------------------------------------ AI

    private List<ShotAbility> AiLoadout()
    {
        // Easy: no phase shot.
        string[] ids = GameVariables.difficulty <= 1f
            ? new[] { "power", "spin", "bank" }
            : new[] { "power", "spin", "phase" };
        return AbilityCatalog.FromIds(ids);
    }

    private void TickAi()
    {
        if (Time.time < nextAiThink)
        {
            return;
        }
        nextAiThink = Time.time + aiThinkInterval * UnityEngine.Random.Range(0.7f, 1.3f);

        if (OtherUser.Armed != null || !hasPlayerAttackDirection)
        {
            return;
        }
        // Only when the ball is in the half the AI attacks.
        if (Vector3.Dot(ball.position - fieldCenter, -playerAttackDirection) <= 0f)
        {
            return;
        }
        if (UnityEngine.Random.value > aiArmChance * GameVariables.difficulty)
        {
            return;
        }

        List<ShotAbility> affordable = new List<ShotAbility>();
        for (int i = 0; i < OtherUser.SlotCount; i++)
        {
            ShotAbility ability = OtherUser.GetSlot(i);
            if (ability != null && OtherUser.Energy >= ability.EnergyCost)
            {
                affordable.Add(ability);
            }
        }
        if (affordable.Count > 0)
        {
            OtherUser.TryArm(affordable[UnityEngine.Random.Range(0, affordable.Count)], Time.time, armDuration);
        }
    }

    // ------------------------------------------------------------------------------ feedback

    private void PlayFeedback(ShotAbility ability, bool local)
    {
        string text = local ? ability.DisplayName.ToUpperInvariant() + "!" : "OPPONENT " + ability.DisplayName.ToUpperInvariant() + "!";
        ShowMessage(text, ability.AbilityColor, 0.9f);
        if (local)
        {
            KickerInput.Rumble(ability.RumbleLow, ability.RumbleHigh, ability.RumbleDuration);
        }
        // Slow motion would desync the two players in multiplayer.
        if (Mode == AbilityMode.Offline && ability.HitStopDuration > 0f)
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
        if (hud != null)
        {
            hud.ShowMessage(text, color, duration);
        }
    }

    // ------------------------------------------------------------------------------ rods

    private void UpdateRods()
    {
        if (Time.unscaledTime < nextRodRefresh)
        {
            return;
        }
        nextRodRefresh = Time.unscaledTime + RodRefreshInterval;

        List<Transform> newPlayerRods = TeamRods.FindRoots(KickerTeam.Player);
        List<Transform> newOpponentRods = TeamRods.FindRoots(KickerTeam.Opponent);

        // Rods that changed sides (or disappeared) must stop glowing.
        for (int i = 0; i < playerRods.Count; i++)
        {
            if (playerRods[i] != null && !newPlayerRods.Contains(playerRods[i]))
            {
                SetGlow(playerRods[i], null);
            }
        }
        for (int i = 0; i < opponentRods.Count; i++)
        {
            if (opponentRods[i] != null && !newOpponentRods.Contains(opponentRods[i]))
            {
                SetGlow(opponentRods[i], null);
            }
        }
        playerRods = newPlayerRods;
        opponentRods = newOpponentRods;

        if (!hasPlayerAttackDirection)
        {
            for (int i = 0; i < playerRods.Count; i++)
            {
                KickerRodMotor motor = playerRods[i].GetComponent<KickerRodMotor>();
                if (motor != null)
                {
                    playerAttackDirection = motor.AttackDirection;
                    hasPlayerAttackDirection = true;
                    break;
                }
            }
        }
    }

    private void UpdateGlow()
    {
        SetGlow(playerRods, LocalUser.Armed);
        SetGlow(opponentRods, OtherUser.Armed);
    }

    private static void SetGlow(List<Transform> rods, ShotAbility armed)
    {
        for (int i = 0; i < rods.Count; i++)
        {
            SetGlow(rods[i], armed);
        }
    }

    private static void SetGlow(Transform rod, ShotAbility armed)
    {
        if (rod == null)
        {
            return;
        }
        RodGlow glow = rod.GetComponent<RodGlow>();
        if (glow == null)
        {
            if (armed == null)
            {
                return;
            }
            glow = rod.gameObject.AddComponent<RodGlow>();
        }
        glow.SetGlow(armed != null, armed != null ? armed.AbilityColor : Color.white);
    }

    private GameObject FindBall()
    {
        if (Mode == AbilityMode.Client)
        {
            ClientController client = FindObjectOfType<ClientController>();
            return client != null ? client.Ball : null;
        }
        Ball_Behavior behaviour = FindObjectOfType<Ball_Behavior>();
        return behaviour != null ? behaviour.gameObject : null;
    }
}
