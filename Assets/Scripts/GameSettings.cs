using UnityEngine;

public static class GameSettings
{
    private const string SensKey = "MouseSensitivity";
    private const string HardcoreKey = "IsHardcoreMode";

    public static float MouseSensitivity
    {
        
        get => PlayerPrefs.GetFloat(SensKey, 6.0f);
        set
        {
            
            float snapped = Mathf.Round(value * 2f) * 0.5f;
            PlayerPrefs.SetFloat(SensKey, snapped);
            PlayerPrefs.Save();
        }
    }

    public static bool IsHardcoreMode
    {
        get => PlayerPrefs.GetInt(HardcoreKey, 0) == 1;
        set
        {
            PlayerPrefs.SetInt(HardcoreKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}