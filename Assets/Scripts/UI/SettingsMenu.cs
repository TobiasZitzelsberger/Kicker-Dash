using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// PC settings (built at runtime): controls, display / audio / interface and key bindings.
/// Opened from the "MORE SETTINGS" button that Main_Menu_Script and Pause_Menu_Script add to
/// their settings panels. Every change is applied and saved immediately (PlayerData).
/// </summary>
public class SettingsMenu : MonoBehaviour
{
    private const string EntryButtonName = "More_Settings_Button";

    private static readonly int[] FrameRateOptions = { -1, 30, 60, 120, 144, 240 };
    private static readonly FullScreenMode[] WindowModes = { FullScreenMode.ExclusiveFullScreen, FullScreenMode.FullScreenWindow, FullScreenMode.Windowed };

    private static SettingsMenu instance;
    private static int lastClosedFrame = -1;

    private readonly List<Action> refreshers = new List<Action>();
    private readonly List<GameObject> pages = new List<GameObject>();
    private readonly List<Button> tabs = new List<Button>();
    private readonly List<Vector2Int> resolutions = new List<Vector2Int>();
    private Action onClosed;
    private InputActionRebindingExtensions.RebindingOperation rebinding;
    private bool destroying;
    private int rebindFinishedFrame = -10;

    public static bool IsOpen
    {
        get { return instance != null; }
    }

    /// <summary>True while the menu is open and in the frame it was closed (so Escape is not handled twice).</summary>
    public static bool BlocksInput
    {
        get { return instance != null || lastClosedFrame == Time.frameCount; }
    }

    public static void Open(Action onClosed)
    {
        if (instance != null)
        {
            return;
        }
        Canvas canvas = UiFactory.CreateCanvas("SettingsMenu", 80);
        SettingsMenu menu = canvas.gameObject.AddComponent<SettingsMenu>();
        menu.onClosed = onClosed;
        menu.Build(canvas.transform);
        menu.ShowPage(0);
    }

    /// <summary>Adds the "MORE SETTINGS" button to an existing settings panel (once).</summary>
    public static void EnsureEntryButton(Transform parent, Vector2 position, Vector2 size, float fontSize, Action onClosed)
    {
        if (parent == null || parent.Find(EntryButtonName) != null)
        {
            return;
        }
        TextMeshProUGUI label;
        Button button = UiFactory.CreateButton(parent, "MORE SETTINGS", fontSize, () => Open(onClosed), out label);
        button.gameObject.name = EntryButtonName;
        UiFactory.Place((RectTransform)button.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size);
    }

    private void Awake()
    {
        instance = this;
    }

    private void OnDestroy()
    {
        destroying = true;
        CancelRebinding();
        if (instance == this)
        {
            instance = null;
        }
    }

    private void Update()
    {
        // The Escape that cancels a rebinding must not close the menu as well.
        if (rebinding != null || Time.frameCount - rebindFinishedFrame <= 1)
        {
            return;
        }
        if (KickerInput.BackPressedThisFrame || KickerInput.PausePressedThisFrame)
        {
            Close();
        }
    }

    public void Close()
    {
        CancelRebinding();
        PlayerData.Persist();
        lastClosedFrame = Time.frameCount;
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
        Action callback = onClosed;
        Destroy(gameObject);
        instance = null;
        if (callback != null)
        {
            callback();
        }
    }

    // ------------------------------------------------------------------------------ layout

    private void Build(Transform root)
    {
        Image dim = UiFactory.CreateImage(root, "Dim", new Color(0f, 0f, 0f, 0.6f));
        UiFactory.Stretch(dim.rectTransform, 0f);

        Image panel = UiFactory.CreateImage(root, "Panel", UiFactory.PanelColor);
        UiFactory.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1240f, 1000f));
        UiFactory.AddVerticalLayout(panel.gameObject, 12f, 30);

        TextMeshProUGUI title = UiFactory.CreateText(panel.transform, "SETTINGS", 50f, TextAlignmentOptions.Center);
        title.fontStyle = FontStyles.Bold;
        UiFactory.Size(title, -1f, 64f, 1f);

        RectTransform tabRow = UiFactory.CreateRect(panel.transform, "Tabs");
        HorizontalLayoutGroup tabLayout = UiFactory.AddHorizontalLayout(tabRow.gameObject, 12f);
        tabLayout.childForceExpandWidth = true;
        UiFactory.Size(tabRow, -1f, 64f, 1f);

        RectTransform pageArea = UiFactory.CreateRect(panel.transform, "Pages");
        UiFactory.Size(pageArea, -1f, 704f, 1f);

        string[] names = { "CONTROLS", "DISPLAY & AUDIO", "KEYS" };
        for (int i = 0; i < names.Length; i++)
        {
            int page = i;
            TextMeshProUGUI tabLabel;
            Button tab = UiFactory.CreateButton(tabRow, names[i], 28f, () => ShowPage(page), out tabLabel);
            tabs.Add(tab);

            RectTransform pageRect = UiFactory.CreateRect(pageArea, names[i]);
            UiFactory.Stretch(pageRect, 0f);
            UiFactory.AddVerticalLayout(pageRect.gameObject, 6f, 4);
            pages.Add(pageRect.gameObject);
        }

        BuildControlsPage(pages[0].transform);
        BuildDisplayPage(pages[1].transform);
        BuildKeysPage(pages[2].transform);

        TextMeshProUGUI backLabel;
        Button back = UiFactory.CreateButton(panel.transform, "BACK", 32f, Close, out backLabel);
        backLabel.fontStyle = FontStyles.Bold;
        UiFactory.Size(back, -1f, 72f, 1f);

        Refresh();
    }

    private void ShowPage(int index)
    {
        for (int i = 0; i < pages.Count; i++)
        {
            pages[i].SetActive(i == index);
            UiFactory.SetButtonColor(tabs[i], i == index ? new Color(0.32f, 0.36f, 0.44f, 1f) : UiFactory.ButtonColor);
        }
        if (EventSystem.current != null && KickerInput.ActiveScheme == InputScheme.Gamepad)
        {
            EventSystem.current.SetSelectedGameObject(tabs[index].gameObject);
        }
    }

    private void Refresh()
    {
        for (int i = 0; i < refreshers.Count; i++)
        {
            refreshers[i]();
        }
    }

    private void Changed()
    {
        PlayerData.ApplyControls();
        PlayerData.Persist();
        Refresh();
    }

    // ------------------------------------------------------------------------------ pages

    private void BuildControlsPage(Transform page)
    {
        AddStepper(page, "Mouse: rotation sensitivity",
            () => PlayerData.save.mouseRotationSensitivity.ToString("0.00"),
            step => PlayerData.save.mouseRotationSensitivity = Mathf.Clamp(PlayerData.save.mouseRotationSensitivity + step * 0.05f, 0.1f, 3f));
        AddStepper(page, "Mouse: slide sensitivity",
            () => PlayerData.save.mouseSlideSensitivity.ToString("0.000"),
            step => PlayerData.save.mouseSlideSensitivity = Mathf.Clamp(PlayerData.save.mouseSlideSensitivity + step * 0.005f, 0.005f, 0.15f));
        AddStepper(page, "Controller: figure angle at full stick",
            () => Mathf.RoundToInt(PlayerData.save.stickMaxAngle) + " deg",
            step => PlayerData.save.stickMaxAngle = Mathf.Clamp(PlayerData.save.stickMaxAngle + step * 5f, 30f, 120f));
        AddStepper(page, "Controller: slide speed",
            () => Mathf.RoundToInt(PlayerData.save.stickSlideSpeed).ToString(),
            step => PlayerData.save.stickSlideSpeed = Mathf.Clamp(PlayerData.save.stickSlideSpeed + step * 2f, 6f, 60f));
        AddToggle(page, "Inverted rotation",
            () => PlayerData.save.invertedRotation == 1,
            on => PlayerData.save.invertedRotation = on ? 1 : -1);
        AddToggle(page, "One-handed controls (all rods together)",
            () => PlayerData.save.oneHandedControls,
            on => PlayerData.save.oneHandedControls = on);
        AddToggle(page, "Left-handed (mouse drives the left-hand rods)",
            () => !PlayerData.save.rightHandedControls,
            on => PlayerData.save.rightHandedControls = !on);
        AddNote(page, "One-/two-handed changes apply from the next match.");
    }

    private void BuildDisplayPage(Transform page)
    {
        if (!Application.isMobilePlatform)
        {
            CollectResolutions();
            AddChoice(page, "Resolution", ResolutionText, ChangeResolution);
            AddChoice(page, "Window mode", WindowModeText, ChangeWindowMode);
        }
        AddToggle(page, "VSync",
            () => QualitySettings.vSyncCount > 0,
            on =>
            {
                PlayerData.save.vSyncCount = on ? 1 : 0;
                PlayerData.ApplyGraphics();
            });
        AddChoice(page, "Frame rate limit", FrameRateText, ChangeFrameRate);
        AddChoice(page, "Quality",
            () => QualitySettings.names.Length > 0 ? QualitySettings.names[QualitySettings.GetQualityLevel()] : "-",
            step =>
            {
                int count = QualitySettings.names.Length;
                if (count == 0)
                {
                    return;
                }
                PlayerData.save.qualityLevel = (QualitySettings.GetQualityLevel() + step + count) % count;
                PlayerData.ApplyGraphics();
            });
        AddStepper(page, "Volume",
            () => Mathf.RoundToInt(PlayerData.save.masterVolume * 100f) + " %",
            step => PlayerData.save.masterVolume = Mathf.Clamp01(PlayerData.save.masterVolume + step * 0.1f));
        if (!Application.isMobilePlatform)
        {
            AddToggle(page, "On-screen buttons (pause, reset, audio)",
                () => PlayerData.save.showOnScreenButtons,
                on =>
                {
                    PlayerData.save.showOnScreenButtons = on;
                    if (Pause_Menu_Script.Current != null)
                    {
                        Pause_Menu_Script.Current.ApplyOnScreenButtons();
                    }
                });
        }
        AddToggle(page, "Choose abilities before every match",
            () => PlayerData.save.chooseLoadoutBeforeMatch,
            on => PlayerData.save.chooseLoadoutBeforeMatch = on);
    }

    private void BuildKeysPage(Transform page)
    {
        KickerInputActions actions = KickerInput.Actions;
        if (actions == null)
        {
            AddNote(page, "Input is not ready yet.");
            return;
        }

        AddNote(page, "Click a key to change it. Escape cancels.");
        // Composite parts: 1 = negative, 2 = positive (see KickerInputActions).
        AddRebindRow(page, "Rotate back (keyboard)", actions.KeyboardRotate, 1, null, -1);
        AddRebindRow(page, "Rotate forward (keyboard)", actions.KeyboardRotate, 2, null, -1);
        AddRebindRow(page, "Slide up (keyboard)", actions.KeyboardSlide, 2, null, -1);
        AddRebindRow(page, "Slide down (keyboard)", actions.KeyboardSlide, 1, null, -1);
        for (int i = 0; i < actions.Abilities.Length; i++)
        {
            AddRebindRow(page, "Ability " + (i + 1) + " (key / controller)", actions.Abilities[i],
                KickerInput.KeyboardBindingIndex, actions.Abilities[i], KickerInput.GamepadBindingIndex);
        }
        AddRebindRow(page, "Reset ball (key / controller)", actions.ResetBall, 0, actions.ResetBall, 1);

        TextMeshProUGUI resetLabel;
        Button reset = UiFactory.CreateButton(page, "RESET KEYS TO DEFAULT", 26f, ResetBindings, out resetLabel);
        UiFactory.Size(reset, -1f, 56f, 1f);
    }

    // ------------------------------------------------------------------------------ rows

    private RectTransform CreateRow(Transform page, string label, float height)
    {
        RectTransform row = UiFactory.CreateRect(page, label);
        UiFactory.AddHorizontalLayout(row.gameObject, 10f);
        UiFactory.Size(row, -1f, height, 1f);

        TextMeshProUGUI text = UiFactory.CreateText(row, label, 26f, TextAlignmentOptions.MidlineLeft);
        UiFactory.Size(text, 560f, height, 1f);
        return row;
    }

    private void AddNote(Transform page, string text)
    {
        TextMeshProUGUI note = UiFactory.CreateText(page, text, 22f, TextAlignmentOptions.MidlineLeft);
        note.color = new Color(1f, 1f, 1f, 0.6f);
        UiFactory.Size(note, -1f, 40f, 1f);
    }

    private void AddStepper(Transform page, string label, Func<string> value, Action<int> change)
    {
        AddValueRow(page, label, value, change, "-", "+");
    }

    private void AddChoice(Transform page, string label, Func<string> value, Action<int> change)
    {
        AddValueRow(page, label, value, change, "<", ">");
    }

    private void AddValueRow(Transform page, string label, Func<string> value, Action<int> change, string lessText, string moreText)
    {
        RectTransform row = CreateRow(page, label, 60f);
        TextMeshProUGUI dummy;

        Button less = UiFactory.CreateButton(row, lessText, 30f, () => { change(-1); Changed(); }, out dummy);
        UiFactory.Size(less, 64f, 60f, 0f);

        TextMeshProUGUI valueText = UiFactory.CreateText(row, string.Empty, 26f, TextAlignmentOptions.Center);
        UiFactory.Size(valueText, 300f, 60f, 0f);

        Button more = UiFactory.CreateButton(row, moreText, 30f, () => { change(1); Changed(); }, out dummy);
        UiFactory.Size(more, 64f, 60f, 0f);

        refreshers.Add(() => valueText.text = value());
    }

    private void AddToggle(Transform page, string label, Func<bool> get, Action<bool> set)
    {
        RectTransform row = CreateRow(page, label, 60f);
        TextMeshProUGUI stateText;
        Button button = UiFactory.CreateButton(row, string.Empty, 26f, () => { set(!get()); Changed(); }, out stateText);
        UiFactory.Size(button, 448f, 60f, 0f);
        refreshers.Add(() => stateText.text = get() ? "ON" : "OFF");
    }

    private void AddRebindRow(Transform page, string label, InputAction keyAction, int keyIndex, InputAction padAction, int padIndex)
    {
        RectTransform row = CreateRow(page, label, 52f);
        AddRebindButton(row, keyAction, keyIndex, "<Keyboard>");
        if (padAction != null)
        {
            AddRebindButton(row, padAction, padIndex, "<Gamepad>");
        }
        else
        {
            RectTransform spacer = UiFactory.CreateRect(row, "Spacer");
            UiFactory.Size(spacer, 219f, 52f, 0f);
        }
    }

    private void AddRebindButton(Transform row, InputAction action, int bindingIndex, string devicePath)
    {
        // Initialised because the lambda below captures it before CreateButton assigns it.
        TextMeshProUGUI text = null;
        Button button = UiFactory.CreateButton(row, string.Empty, 24f, () => StartRebinding(action, bindingIndex, devicePath, text), out text);
        UiFactory.Size(button, 219f, 52f, 0f);
        refreshers.Add(() =>
        {
            if (rebinding == null && bindingIndex < action.bindings.Count)
            {
                text.text = action.GetBindingDisplayString(bindingIndex);
            }
        });
    }

    // ------------------------------------------------------------------------------ rebinding

    private void StartRebinding(InputAction action, int bindingIndex, string devicePath, TextMeshProUGUI text)
    {
        if (rebinding != null || bindingIndex >= action.bindings.Count)
        {
            return;
        }
        action.Disable();
        text.text = "Press...";
        rebinding = action.PerformInteractiveRebinding(bindingIndex)
            .WithControlsHavingToMatchPath(devicePath)
            .WithCancelingThrough("<Keyboard>/escape")
            .OnMatchWaitForAnother(0.1f)
            .OnComplete(operation => FinishRebinding(action))
            .OnCancel(operation => FinishRebinding(action))
            .Start();
    }

    private void FinishRebinding(InputAction action)
    {
        if (rebinding != null)
        {
            rebinding.Dispose();
            rebinding = null;
        }
        action.Enable();
        PlayerData.save.bindingOverrides = KickerInput.SaveBindingOverrides();
        PlayerData.Persist();
        rebindFinishedFrame = Time.frameCount;
        if (!destroying)
        {
            Refresh();
        }
    }

    private void CancelRebinding()
    {
        if (rebinding != null)
        {
            rebinding.Cancel();
        }
    }

    private void ResetBindings()
    {
        CancelRebinding();
        PlayerData.save.bindingOverrides = string.Empty;
        KickerInput.LoadBindingOverrides(string.Empty);
        PlayerData.Persist();
        Refresh();
    }

    // ------------------------------------------------------------------------------ graphics

    private void CollectResolutions()
    {
        resolutions.Clear();
        Resolution[] available = Screen.resolutions;
        for (int i = 0; i < available.Length; i++)
        {
            Vector2Int size = new Vector2Int(available[i].width, available[i].height);
            if (!resolutions.Contains(size))
            {
                resolutions.Add(size);
            }
        }
        Vector2Int current = new Vector2Int(Screen.width, Screen.height);
        if (!resolutions.Contains(current))
        {
            resolutions.Add(current);
        }
        resolutions.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
    }

    private int CurrentResolutionIndex()
    {
        Vector2Int current = PlayerData.save.resolutionWidth > 0
            ? new Vector2Int(PlayerData.save.resolutionWidth, PlayerData.save.resolutionHeight)
            : new Vector2Int(Screen.width, Screen.height);
        int index = resolutions.IndexOf(current);
        return index >= 0 ? index : resolutions.Count - 1;
    }

    private string ResolutionText()
    {
        if (resolutions.Count == 0)
        {
            return "-";
        }
        Vector2Int size = resolutions[CurrentResolutionIndex()];
        return size.x + " x " + size.y;
    }

    private void ChangeResolution(int step)
    {
        if (resolutions.Count == 0)
        {
            return;
        }
        int index = Mathf.Clamp(CurrentResolutionIndex() + step, 0, resolutions.Count - 1);
        PlayerData.save.resolutionWidth = resolutions[index].x;
        PlayerData.save.resolutionHeight = resolutions[index].y;
        PlayerData.ApplyGraphics();
    }

    private string WindowModeText()
    {
        FullScreenMode mode = PlayerData.save.fullScreenMode >= 0 ? (FullScreenMode)PlayerData.save.fullScreenMode : Screen.fullScreenMode;
        switch (mode)
        {
            case FullScreenMode.ExclusiveFullScreen:
                return "Fullscreen";
            case FullScreenMode.FullScreenWindow:
                return "Borderless";
            default:
                return "Windowed";
        }
    }

    private void ChangeWindowMode(int step)
    {
        FullScreenMode mode = PlayerData.save.fullScreenMode >= 0 ? (FullScreenMode)PlayerData.save.fullScreenMode : Screen.fullScreenMode;
        int index = Array.IndexOf(WindowModes, mode);
        if (index < 0)
        {
            index = 1;
        }
        index = (index + step + WindowModes.Length) % WindowModes.Length;
        PlayerData.save.fullScreenMode = (int)WindowModes[index];
        PlayerData.ApplyGraphics();
    }

    private string FrameRateText()
    {
        int limit = PlayerData.save.frameRateLimit != 0 ? PlayerData.save.frameRateLimit : Application.targetFrameRate;
        return limit > 0 ? limit + " FPS" : "Unlimited";
    }

    private void ChangeFrameRate(int step)
    {
        int limit = PlayerData.save.frameRateLimit != 0 ? PlayerData.save.frameRateLimit : Application.targetFrameRate;
        int index = Array.IndexOf(FrameRateOptions, limit);
        if (index < 0)
        {
            index = 0;
        }
        index = (index + step + FrameRateOptions.Length) % FrameRateOptions.Length;
        PlayerData.save.frameRateLimit = FrameRateOptions[index];
        PlayerData.ApplyGraphics();
    }
}
