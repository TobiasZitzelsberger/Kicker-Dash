using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Central input layer. Reads touch (same maths as the old Kicker_Controls scripts), mouse,
/// keyboard and gamepads once per frame and hands out per-rod commands via
/// <see cref="GetRodInput"/>. Also handles the cursor, button hints and controller rumble.
///
/// Hand mapping (same idea as the two thumbs on the phone):
///   Touch       left / right screen half  -> Left / Right rods
///   Gamepad     left / right stick        -> Left / Right rods
///   Mouse       dominant hand  (GameVariables.rightHandedControls)
///   Keyboard    other hand (W/S slide, A/D rotate; arrow keys work as well)
///   One-handed  every device drives every rod
///
/// Created automatically before the first scene loads and kept alive between scenes.
/// </summary>
[DefaultExecutionOrder(-1000)]
public class KickerInput : MonoBehaviour
{
    public const int AbilitySlotCount = 3;

    /// <summary>Touch slide factor of the mobile version (world units per pixel).</summary>
    private const float TouchSlidePerPixel = 0.035f;

    // Binding index of the keyboard and the gamepad binding inside the ability actions.
    public const int KeyboardBindingIndex = 0;
    public const int GamepadBindingIndex = 2;

    private static KickerInput instance;

    private KickerInputActions actions;
    private InputScheme activeScheme = InputScheme.MouseKeyboard;

    // Values of the current frame
    private Vector2 touchLeft;
    private Vector2 touchRight;
    private bool touchedThisFrame;
    private Vector2 mouseDelta;
    private float keyboardRotate;
    private float keyboardSlide;
    private Vector2 leftStick;
    private Vector2 rightStick;

    // Frame of the last rotation input per source. Decides relative (touch/mouse) vs. absolute (stick/keys).
    private int touchLeftFrame = -1;
    private int touchRightFrame = -1;
    private int mouseFrame = -1;
    private int keyboardFrame = -1;
    private int leftStickFrame = -1;
    private int rightStickFrame = -1;

    private bool pausePressed;
    private bool backPressed;
    private bool resetBallPressed;
    private readonly bool[] abilityPressed = new bool[AbilitySlotCount];

    private Coroutine rumbleRoutine;
    private Gamepad rumblePad;
    private bool isPlaying;

    public static InputScheme ActiveScheme
    {
        get { return instance != null ? instance.activeScheme : InputScheme.Touch; }
    }

    /// <summary>The input actions (for the rebinding menu). Null before the first scene loads.</summary>
    public static KickerInputActions Actions
    {
        get { return instance != null ? instance.actions : null; }
    }

    /// <summary>A match is running and no menu is open (rods are driven, time runs).</summary>
    public static bool IsPlaying
    {
        get { return instance != null && instance.isPlaying; }
    }

    /// <summary>Applies key bindings stored by <see cref="SaveBindingOverrides"/>.</summary>
    public static void LoadBindingOverrides(string json)
    {
        if (instance == null || instance.actions == null)
        {
            return;
        }
        instance.actions.Map.RemoveAllBindingOverrides();
        if (!string.IsNullOrEmpty(json))
        {
            instance.actions.Map.LoadBindingOverridesFromJson(json);
        }
    }

    /// <summary>Current key bindings that differ from the defaults, as JSON.</summary>
    public static string SaveBindingOverrides()
    {
        if (instance == null || instance.actions == null)
        {
            return string.Empty;
        }
        return instance.actions.Map.SaveBindingOverridesAsJson();
    }

    /// <summary>Escape or Start.</summary>
    public static bool PausePressedThisFrame
    {
        get { return instance != null && instance.pausePressed; }
    }

    /// <summary>Escape or B / Circle.</summary>
    public static bool BackPressedThisFrame
    {
        get { return instance != null && instance.backPressed; }
    }

    /// <summary>Backspace or Select / View.</summary>
    public static bool ResetBallPressedThisFrame
    {
        get { return instance != null && instance.resetBallPressed; }
    }

    public static bool AbilityPressedThisFrame(int slot)
    {
        return instance != null && slot >= 0 && slot < AbilitySlotCount && instance.abilityPressed[slot];
    }

    /// <summary>Button label for an ability slot that matches the device the player is using.</summary>
    public static string GetAbilityHint(int slot)
    {
        if (slot < 0 || slot >= AbilitySlotCount)
        {
            return string.Empty;
        }
        if (instance == null || instance.actions == null)
        {
            return string.Empty;
        }
        // Built from the bindings, so rebinding in the settings shows up here as well.
        InputAction action = instance.actions.Abilities[slot];
        switch (ActiveScheme)
        {
            case InputScheme.Gamepad:
                return action.GetBindingDisplayString(GamepadBindingIndex);
            case InputScheme.MouseKeyboard:
                return action.GetBindingDisplayString(KeyboardBindingIndex);
            default:
                return string.Empty;
        }
    }

    /// <summary>Short controller rumble. Does nothing unless the player is using a gamepad.</summary>
    public static void Rumble(float lowFrequency, float highFrequency, float duration)
    {
        if (instance == null || duration <= 0f || instance.activeScheme != InputScheme.Gamepad)
        {
            return;
        }
        Gamepad pad = Gamepad.current;
        if (pad != null)
        {
            instance.StartRumble(pad, lowFrequency, highFrequency, duration);
        }
    }

    /// <summary>Input for a rod driven by the given hand(s) in the current frame.</summary>
    public static RodInput GetRodInput(KickerHand hands)
    {
        if (instance == null || hands == KickerHand.None)
        {
            return new RodInput();
        }
        return instance.BuildRodInput(hands);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null)
        {
            return;
        }
        GameObject go = new GameObject("KickerInput");
        DontDestroyOnLoad(go);
        go.AddComponent<KickerInput>();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        activeScheme = Application.isMobilePlatform ? InputScheme.Touch : InputScheme.MouseKeyboard;
        actions = new KickerInputActions();
        actions.Enable();

        // Settings (sensitivity, key bindings, ...) before the first scene uses them.
        if (PlayerData.IsLoaded)
        {
            PlayerData.ApplyControls();
        }
        else
        {
            PlayerData.LoadSavedData();
        }

        // Controller / keyboard navigation for every menu.
        gameObject.AddComponent<UiNavigation>();
    }

    private void Start()
    {
        PlayerData.ApplyGraphics();
    }

    private void OnDestroy()
    {
        if (instance != this)
        {
            return;
        }
        StopRumble();
        if (actions != null)
        {
            actions.Disable();
        }
        instance = null;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
        {
            StopRumble();
        }
    }

    private void Update()
    {
        int frame = Time.frameCount;
        ReadTouches(frame);
        ReadMouse(frame);
        ReadKeyboard(frame);
        ReadGamepad(frame);

        pausePressed = actions.Pause.WasPressedThisFrame();
        backPressed = actions.Back.WasPressedThisFrame();
        resetBallPressed = actions.ResetBall.WasPressedThisFrame();
        for (int i = 0; i < AbilitySlotCount; i++)
        {
            abilityPressed[i] = actions.Abilities[i].WasPressedThisFrame();
        }
    }

    private void LateUpdate()
    {
        UpdateCursor();
    }

    // ------------------------------------------------------------------------------ reading

    private void ReadTouches(int frame)
    {
        touchLeft = Vector2.zero;
        touchRight = Vector2.zero;
        touchedThisFrame = false;

#if ENABLE_LEGACY_INPUT_MANAGER
        // Same split as the old Kicker_Controls_Left/Right: the half where the touch started.
        int half = Screen.width / 2;
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);
            if (AbilityHud.IsOverHud(touch.rawPosition))
            {
                continue; // ability buttons, not rod control
            }
            touchedThisFrame = true;
            if (touch.rawPosition.x < half)
            {
                touchLeft += touch.deltaPosition;
                touchLeftFrame = frame;
            }
            else if (touch.rawPosition.x > half)
            {
                touchRight += touch.deltaPosition;
                touchRightFrame = frame;
            }
        }
#else
        Touchscreen screen = Touchscreen.current;
        if (screen != null)
        {
            float half = Screen.width / 2;
            var touches = screen.touches;
            for (int i = 0; i < touches.Count; i++)
            {
                var touch = touches[i];
                if (!touch.isInProgress)
                {
                    continue;
                }
                Vector2 start = touch.startPosition.ReadValue();
                if (AbilityHud.IsOverHud(start))
                {
                    continue; // ability buttons, not rod control
                }
                touchedThisFrame = true;
                Vector2 delta = touch.delta.ReadValue();
                if (start.x < half)
                {
                    touchLeft += delta;
                    touchLeftFrame = frame;
                }
                else if (start.x > half)
                {
                    touchRight += delta;
                    touchRightFrame = frame;
                }
            }
        }
#endif

        if (touchedThisFrame)
        {
            activeScheme = InputScheme.Touch;
        }
    }

    private void ReadMouse(int frame)
    {
        Mouse mouse = Mouse.current;
        // Touch screens (phones, Windows tablets) also emit mouse events - never count them twice.
        if (mouse == null || touchedThisFrame)
        {
            mouseDelta = Vector2.zero;
            return;
        }

        mouseDelta = mouse.delta.ReadValue();
        if (Mathf.Abs(mouseDelta.x) > 0.5f)
        {
            mouseFrame = frame;
        }

        bool clicked = mouse.leftButton.wasPressedThisFrame
                       || mouse.rightButton.wasPressedThisFrame
                       || mouse.middleButton.wasPressedThisFrame;
        if (clicked || mouseDelta.sqrMagnitude > 4f)
        {
            activeScheme = InputScheme.MouseKeyboard;
        }
    }

    private void ReadKeyboard(int frame)
    {
        keyboardRotate = actions.KeyboardRotate.ReadValue<float>();
        keyboardSlide = actions.KeyboardSlide.ReadValue<float>();
        if (Mathf.Abs(keyboardRotate) > 0.01f)
        {
            keyboardFrame = frame;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && keyboard.anyKey.wasPressedThisFrame)
        {
            activeScheme = InputScheme.MouseKeyboard;
        }
    }

    private void ReadGamepad(int frame)
    {
        leftStick = actions.LeftStick.ReadValue<Vector2>();
        rightStick = actions.RightStick.ReadValue<Vector2>();

        float threshold = ControlSettings.StickActivityThreshold;
        if (Mathf.Abs(leftStick.x) > threshold)
        {
            leftStickFrame = frame;
        }
        if (Mathf.Abs(rightStick.x) > threshold)
        {
            rightStickFrame = frame;
        }

        Gamepad pad = Gamepad.current;
        if (pad == null)
        {
            return;
        }

        bool sticks = leftStick.sqrMagnitude > threshold * threshold || rightStick.sqrMagnitude > threshold * threshold;
        bool buttons = pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame
                       || pad.buttonNorth.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame
                       || pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame
                       || pad.leftTrigger.wasPressedThisFrame || pad.rightTrigger.wasPressedThisFrame
                       || pad.startButton.wasPressedThisFrame || pad.selectButton.wasPressedThisFrame;
        if (sticks || buttons)
        {
            activeScheme = InputScheme.Gamepad;
        }
    }

    // ------------------------------------------------------------------------------ rod input

    private RodInput BuildRodInput(KickerHand hands)
    {
        RodInput input = new RodInput();

        bool oneHanded = GameVariables.oneHandedControls;
        KickerHand mouseHand = GameVariables.rightHandedControls ? KickerHand.Right : KickerHand.Left;
        KickerHand keyboardHand = mouseHand == KickerHand.Right ? KickerHand.Left : KickerHand.Right;

        bool useTouchLeft = (hands & KickerHand.Left) != 0;
        bool useTouchRight = (hands & KickerHand.Right) != 0;
        bool useMouse = oneHanded || (hands & mouseHand) != 0;
        bool useKeyboard = oneHanded || (hands & keyboardHand) != 0;
        bool useLeftStick = oneHanded || (hands & KickerHand.Left) != 0;
        bool useRightStick = oneHanded || (hands & KickerHand.Right) != 0;

        float rotationSign = GameVariables.invertedRotation;
        float movementSign = GameVariables.invertedMovement;

        // Touch: identical maths to the old Kicker_Controls scripts.
        Vector2 touch = Vector2.zero;
        if (useTouchLeft)
        {
            touch += touchLeft;
        }
        if (useTouchRight)
        {
            touch += touchRight;
        }
        input.TouchRotationPixels = touch.x * rotationSign;
        input.TouchSlide = -TouchSlidePerPixel * touch.y * movementSign;

        // Mouse: relative like touch, but speed limited by the motor.
        if (useMouse)
        {
            input.PointerRotation = mouseDelta.x * ControlSettings.MouseRotationSensitivity * rotationSign;
            input.PointerSlide = -mouseDelta.y * ControlSettings.MouseSlideSensitivity * movementSign;
        }

        // Sticks / keys: absolute angle and slide velocity, the strongest deflection wins.
        float angle = 0f;
        float slide = 0f;
        if (useKeyboard)
        {
            KeepStrongest(keyboardRotate * ControlSettings.KeyboardMaxAngle, ref angle);
            KeepStrongest(keyboardSlide * ControlSettings.KeyboardSlideSpeed, ref slide);
        }
        if (useLeftStick)
        {
            KeepStrongest(leftStick.x * ControlSettings.StickMaxAngle, ref angle);
            KeepStrongest(StickSlide(leftStick.y), ref slide);
        }
        if (useRightStick)
        {
            KeepStrongest(rightStick.x * ControlSettings.StickMaxAngle, ref angle);
            KeepStrongest(StickSlide(rightStick.y), ref slide);
        }
        // "Right" behaves like a swipe to the right, "up" like a swipe up.
        input.AbsoluteAngle = angle * rotationSign;
        input.SlideVelocity = -slide * movementSign;

        // The source that was used last decides how the rotation is controlled.
        int relativeFrame = -1;
        int absoluteFrame = -1;
        if (useTouchLeft)
        {
            relativeFrame = Mathf.Max(relativeFrame, touchLeftFrame);
        }
        if (useTouchRight)
        {
            relativeFrame = Mathf.Max(relativeFrame, touchRightFrame);
        }
        if (useMouse)
        {
            relativeFrame = Mathf.Max(relativeFrame, mouseFrame);
        }
        if (useKeyboard)
        {
            absoluteFrame = Mathf.Max(absoluteFrame, keyboardFrame);
        }
        if (useLeftStick)
        {
            absoluteFrame = Mathf.Max(absoluteFrame, leftStickFrame);
        }
        if (useRightStick)
        {
            absoluteFrame = Mathf.Max(absoluteFrame, rightStickFrame);
        }
        input.RotationMode = absoluteFrame >= 0 && absoluteFrame >= relativeFrame
            ? RodRotationMode.Absolute
            : RodRotationMode.Relative;

        return input;
    }

    private static float StickSlide(float value)
    {
        float curved = Mathf.Sign(value) * Mathf.Pow(Mathf.Abs(value), ControlSettings.StickSlideExponent);
        return curved * ControlSettings.StickSlideSpeed;
    }

    private static void KeepStrongest(float candidate, ref float best)
    {
        if (Mathf.Abs(candidate) > Mathf.Abs(best))
        {
            best = candidate;
        }
    }

    // ------------------------------------------------------------------------------ cursor

    private void UpdateCursor()
    {
        if (Application.isMobilePlatform)
        {
            int frame = KickerRodMotor.LastDrivenFrame;
            isPlaying = frame >= 0 && frame >= Time.frameCount - 1 && Time.timeScale > 0f;
            return;
        }

        int drivenFrame = KickerRodMotor.LastDrivenFrame;
        bool inMatch = drivenFrame >= 0 && drivenFrame >= Time.frameCount - 1;
        Pause_Menu_Script menu = Pause_Menu_Script.Current;
        bool menuOpen = menu != null && menu.IsMenuOpen;
        bool playing = inMatch && !menuOpen && !SettingsMenu.IsOpen && Time.timeScale > 0f && Application.isFocused;
        isPlaying = playing;

        // Mouse play: lock and hide the cursor. Controller play: just hide it.
        CursorLockMode lockMode = playing && activeScheme == InputScheme.MouseKeyboard
            ? CursorLockMode.Locked
            : CursorLockMode.None;
        bool visible = !(playing && activeScheme != InputScheme.Touch);

        if (Cursor.lockState != lockMode)
        {
            Cursor.lockState = lockMode;
        }
        if (Cursor.visible != visible)
        {
            Cursor.visible = visible;
        }
    }

    // ------------------------------------------------------------------------------ rumble

    private void StartRumble(Gamepad pad, float lowFrequency, float highFrequency, float duration)
    {
        StopRumble();
        rumblePad = pad;
        pad.SetMotorSpeeds(Mathf.Clamp01(lowFrequency), Mathf.Clamp01(highFrequency));
        rumbleRoutine = StartCoroutine(StopRumbleAfter(duration));
    }

    private IEnumerator StopRumbleAfter(float duration)
    {
        yield return new WaitForSecondsRealtime(duration);
        rumbleRoutine = null;
        StopRumble();
    }

    private void StopRumble()
    {
        if (rumbleRoutine != null)
        {
            StopCoroutine(rumbleRoutine);
            rumbleRoutine = null;
        }
        if (rumblePad != null && rumblePad.added)
        {
            rumblePad.SetMotorSpeeds(0f, 0f);
        }
        rumblePad = null;
    }
}
