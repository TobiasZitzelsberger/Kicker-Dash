using UnityEngine.InputSystem;

/// <summary>
/// Input actions of the game, defined in code so no asset has to be imported.
/// Can later be moved into an .inputactions asset to build a rebinding menu.
/// Mouse delta is read directly from the device in <see cref="KickerInput"/>.
/// </summary>
public sealed class KickerInputActions
{
    public readonly InputActionMap Map;

    public readonly InputAction LeftStick;
    public readonly InputAction RightStick;
    public readonly InputAction KeyboardRotate;
    public readonly InputAction KeyboardSlide;

    /// <summary>Ability slots 1-3: Q / E / Space, left / right / middle mouse button, RT / LT / RB+LB.</summary>
    public readonly InputAction[] Abilities;

    public readonly InputAction Pause;
    public readonly InputAction Back;
    public readonly InputAction ResetBall;

    public KickerInputActions()
    {
        Map = new InputActionMap("Kicker");

        LeftStick = Map.AddAction("LeftStick", InputActionType.Value, "<Gamepad>/leftStick");
        LeftStick.expectedControlType = "Vector2";
        RightStick = Map.AddAction("RightStick", InputActionType.Value, "<Gamepad>/rightStick");
        RightStick.expectedControlType = "Vector2";

        // Positive = like swiping / pushing the stick to the right.
        KeyboardRotate = Map.AddAction("KeyboardRotate", InputActionType.Value);
        KeyboardRotate.expectedControlType = "Axis";
        KeyboardRotate.AddCompositeBinding("1DAxis")
            .With("Negative", "<Keyboard>/a")
            .With("Positive", "<Keyboard>/d");
        KeyboardRotate.AddCompositeBinding("1DAxis")
            .With("Negative", "<Keyboard>/leftArrow")
            .With("Positive", "<Keyboard>/rightArrow");

        // Positive = like swiping / pushing the stick up.
        KeyboardSlide = Map.AddAction("KeyboardSlide", InputActionType.Value);
        KeyboardSlide.expectedControlType = "Axis";
        KeyboardSlide.AddCompositeBinding("1DAxis")
            .With("Negative", "<Keyboard>/s")
            .With("Positive", "<Keyboard>/w");
        KeyboardSlide.AddCompositeBinding("1DAxis")
            .With("Negative", "<Keyboard>/downArrow")
            .With("Positive", "<Keyboard>/upArrow");

        Abilities = new InputAction[3];
        Abilities[0] = AddButton("Ability1", "<Keyboard>/q", "<Mouse>/leftButton", "<Gamepad>/rightTrigger");
        Abilities[1] = AddButton("Ability2", "<Keyboard>/e", "<Mouse>/rightButton", "<Gamepad>/leftTrigger");
        Abilities[2] = AddButton("Ability3", "<Keyboard>/space", "<Mouse>/middleButton", "<Gamepad>/rightShoulder", "<Gamepad>/leftShoulder");

        Pause = AddButton("Pause", "<Keyboard>/escape", "<Gamepad>/start");
        Back = AddButton("Back", "<Keyboard>/escape", "<Gamepad>/buttonEast");
        ResetBall = AddButton("ResetBall", "<Keyboard>/backspace", "<Gamepad>/select");
    }

    public void Enable()
    {
        Map.Enable();
    }

    public void Disable()
    {
        Map.Disable();
    }

    private InputAction AddButton(string name, params string[] bindings)
    {
        InputAction action = Map.AddAction(name, InputActionType.Button);
        for (int i = 0; i < bindings.Length; i++)
        {
            action.AddBinding(bindings[i]);
        }
        return action;
    }
}
