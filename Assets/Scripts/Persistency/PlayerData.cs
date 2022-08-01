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
    }

    public static Save save = new Save();

    public static void LoadSavedData()
    {
        if (PlayerPrefs.HasKey("Save"))
        {
            string saveJson = PlayerPrefs.GetString("Save");
            save = JsonUtility.FromJson<Save>(saveJson);

            GameVariables.invertedRotation = save.invertedRotation;
            GameVariables.rightHandedControls = save.rightHandedControls;
            GameVariables.oneHandedControls = save.oneHandedControls;
        }
        else
        {
            SaveData();
        }
    }

    static void SaveData()
    {
        string saveJson = JsonUtility.ToJson(save);
        PlayerPrefs.SetString("Save", saveJson);
        PlayerPrefs.Save();
    }

    public static void NewData()
    {
        save.invertedRotation = GameVariables.invertedRotation;
        save.rightHandedControls = GameVariables.rightHandedControls;
        save.oneHandedControls = GameVariables.oneHandedControls;

        SaveData();
    }
}
