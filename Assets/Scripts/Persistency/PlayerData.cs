using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public static class PlayerData
{
    [System.Serializable]
    public class Save
    {

        public int invertedRotation = -1; //-1 = no, 1 = yes
        public bool rightHandedControls = true;
        public bool oneHandedControls = true;

        // PC controls (see ControlSettings)
        public float mouseRotationSensitivity = 0.75f;
        public float mouseSlideSensitivity = 0.035f;
        public float stickMaxAngle = 90f;
        public float stickSlideSpeed = 24f;
        public string bindingOverrides = "";

        // Graphics & audio (0 / -1 = leave the platform default alone)
        public int resolutionWidth = 0;
        public int resolutionHeight = 0;
        public int fullScreenMode = -1;
        public int vSyncCount = -1;
        public int frameRateLimit = 0;
        public int qualityLevel = -1;
        public float masterVolume = 1f;

        // Interface
        public bool showOnScreenButtons = false; // PC only, phones always show them
        public bool chooseLoadoutBeforeMatch = true;
        public List<string> loadout = new List<string>(AbilityCatalog.DefaultLoadout);
    }

    public static Save save = new Save();

    public static bool IsLoaded { get; private set; }

    public static void LoadSavedData()
    {
        if (PlayerPrefs.HasKey("Save"))
        {
            string saveJson = PlayerPrefs.GetString("Save");
            // Overwrite keeps the defaults for fields that older saves do not have yet.
            save = new Save();
            JsonUtility.FromJsonOverwrite(saveJson, save);
            ApplyControls();
        }
        else
        {
            // First start: store what the game currently uses.
            NewData();
        }
        IsLoaded = true;
    }

    static void SaveData()
    {
        string saveJson = JsonUtility.ToJson(save);
        PlayerPrefs.SetString("Save", saveJson);
        PlayerPrefs.Save();
    }

    /// <summary>Writes <see cref="save"/> to disk (after changing its values directly).</summary>
    public static void Persist()
    {
        SaveData();
    }

    public static void NewData()
    {
        save.invertedRotation = GameVariables.invertedRotation;
        save.rightHandedControls = GameVariables.rightHandedControls;
        save.oneHandedControls = GameVariables.oneHandedControls;

        SaveData();
    }

    /// <summary>Copies the control settings from <see cref="save"/> into the running game.</summary>
    public static void ApplyControls()
    {
        GameVariables.invertedRotation = save.invertedRotation;
        GameVariables.rightHandedControls = save.rightHandedControls;
        GameVariables.oneHandedControls = save.oneHandedControls;

        ControlSettings.MouseRotationSensitivity = save.mouseRotationSensitivity;
        ControlSettings.MouseSlideSensitivity = save.mouseSlideSensitivity;
        ControlSettings.StickMaxAngle = save.stickMaxAngle;
        ControlSettings.StickSlideSpeed = save.stickSlideSpeed;

        AudioListener.volume = Mathf.Clamp01(save.masterVolume);
        KickerInput.LoadBindingOverrides(save.bindingOverrides);
    }

    /// <summary>Resolution, window mode, VSync, frame rate and quality (desktop only for the first two).</summary>
    public static void ApplyGraphics()
    {
        if (save.qualityLevel >= 0 && save.qualityLevel < QualitySettings.names.Length)
        {
            QualitySettings.SetQualityLevel(save.qualityLevel, true);
        }
        if (save.vSyncCount >= 0)
        {
            QualitySettings.vSyncCount = save.vSyncCount;
        }
        if (save.frameRateLimit != 0)
        {
            Application.targetFrameRate = save.frameRateLimit;
        }

        if (Application.isMobilePlatform)
        {
            return;
        }
        FullScreenMode mode = save.fullScreenMode >= 0 ? (FullScreenMode)save.fullScreenMode : Screen.fullScreenMode;
        if (save.resolutionWidth > 0 && save.resolutionHeight > 0)
        {
            Screen.SetResolution(save.resolutionWidth, save.resolutionHeight, mode);
        }
        else if (save.fullScreenMode >= 0)
        {
            Screen.fullScreenMode = mode;
        }
    }
}
