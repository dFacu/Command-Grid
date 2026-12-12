using UnityEngine;

/// <summary>
/// Persiste y normaliza el nombre elegido por el jugador entre sesiones y escenas.
/// </summary>
public static class PlayerProfileService
{
    public const string PlayerNamePrefKey = "CommandGrid_PlayerName";
    public const string DefaultPlayerName = "Comandante";
    public const int MaxPlayerNameLength = 16;

    public static bool HasSavedPlayerName
    {
        get
        {
            string stored = PlayerPrefs.GetString(PlayerNamePrefKey, string.Empty);
            return !string.IsNullOrWhiteSpace(stored);
        }
    }

    public static string GetPlayerName()
    {
        string stored = PlayerPrefs.GetString(PlayerNamePrefKey, string.Empty);
        string clean = SanitizeName(stored);
        return string.IsNullOrEmpty(clean) ? DefaultPlayerName : clean;
    }

    public static string SetPlayerName(string rawName)
    {
        string clean = SanitizeName(rawName);
        if (string.IsNullOrEmpty(clean))
            clean = DefaultPlayerName;

        PlayerPrefs.SetString(PlayerNamePrefKey, clean);
        PlayerPrefs.Save();
        return clean;
    }

    public static string SanitizeName(string rawName)
    {
        if (string.IsNullOrWhiteSpace(rawName))
            return string.Empty;

        string trimmed = rawName.Trim();
        if (trimmed.Length > MaxPlayerNameLength)
            trimmed = trimmed.Substring(0, MaxPlayerNameLength).TrimEnd();

        return trimmed;
    }
}
