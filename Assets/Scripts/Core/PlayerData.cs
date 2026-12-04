using System;
using UnityEngine;

/// <summary>
/// 玩家角色資料結構，可序列化儲存至 PlayerPrefs
/// </summary>
[Serializable]
public class PlayerData
{
    public string playerName = "";
    public string birthday = "";
    public string gender = "";
    public string sexualOrientation = "";
    public string pronoun = "";
    
    // 服裝客製化
    public int skinColorIndex = 0;
    public int eyeTypeIndex = 0;
    public int hairStyleIndex = 0;
    public int topIndex = 0;
    public int bottomIndex = 0;
    public int shoesIndex = 0;
    public int accessoriesIndex = 0;

    public static PlayerData Load()
    {
        string json = PlayerPrefs.GetString("PlayerData", "");
        if (string.IsNullOrEmpty(json))
            return new PlayerData();
        
        try
        {
            return JsonUtility.FromJson<PlayerData>(json);
        }
        catch
        {
            return new PlayerData();
        }
    }

    public void Save()
    {
        PlayerPrefs.SetString("PlayerData", JsonUtility.ToJson(this));
        PlayerPrefs.Save();
    }

    public static bool HasCompletedFirstTimeSetup()
    {
        return PlayerPrefs.GetInt("HasCompletedFirstTimeSetup", 0) == 1;
    }

    public static void SetFirstTimeSetupComplete()
    {
        PlayerPrefs.SetInt("HasCompletedFirstTimeSetup", 1);
        PlayerPrefs.Save();
    }

    public static void ResetProgress()
    {
        PlayerPrefs.DeleteKey("HasCompletedFirstTimeSetup");
        PlayerPrefs.DeleteKey("PlayerData");
        PlayerPrefs.DeleteKey("TodayMood");
        PlayerPrefs.DeleteKey("Messages");
        PlayerPrefs.Save();
    }
}
