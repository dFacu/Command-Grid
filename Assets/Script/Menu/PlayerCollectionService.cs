using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Administra la colección desbloqueada del jugador y otorga el Mazo de Bienvenida al primer ingreso.
/// </summary>
public static class PlayerCollectionService
{
    private const string WelcomeGrantedKey = "CommandGrid_WelcomeGranted";
    private const string UnlockedCardsKey = "CommandGrid_UnlockedCards";
    private const string SelectedCommanderKey = "CommandGrid_SelectedCommander";

    public static bool HasWelcomeGift => PlayerPrefs.GetInt(WelcomeGrantedKey, 0) == 1;

    public static void EnsureWelcomeGiftGranted()
    {
        if (HasWelcomeGift)
            return;

        // Mazo de Bienvenida: x2 unidad base + cartas iniciales para empezar a jugar de inmediato.
        var welcomeCards = new List<string>
        {
            "Kalyar la Serena",
            "Kalyar la Serena",
            "Disparo certero",
            "Disparo certero",
            "Latigo de Agua",
            "Latigo de Agua",
            "Regeneración Celular",
            "Regeneración Celular",
            "Escudo",
            "Escudo",
            "Ondas Resonantes"
        };

        PlayerPrefs.SetString(UnlockedCardsKey, string.Join("|", welcomeCards));
        PlayerPrefs.SetInt(WelcomeGrantedKey, 1);
        PlayerPrefs.Save();
    }

    public static List<CardSO> GetUnlockedCards()
    {
        EnsureWelcomeGiftGranted();

        string raw = PlayerPrefs.GetString(UnlockedCardsKey, string.Empty);
        var result = new List<CardSO>();
        if (string.IsNullOrEmpty(raw))
            return result;

        CardSO[] all = Resources.LoadAll<CardSO>("Cards");
        var byName = new Dictionary<string, CardSO>();
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && !byName.ContainsKey(all[i].cardName))
                byName[all[i].cardName] = all[i];
        }

        string[] names = raw.Split('|');
        for (int i = 0; i < names.Length; i++)
        {
            if (byName.TryGetValue(names[i], out CardSO card))
                result.Add(card);
        }

        return result;
    }

    public static void SetSelectedCommander(string commanderId)
    {
        PlayerPrefs.SetString(SelectedCommanderKey, commanderId ?? string.Empty);
        PlayerPrefs.Save();
    }

    public static CommanderSO GetSelectedCommander()
    {
        string id = PlayerPrefs.GetString(SelectedCommanderKey, string.Empty);
        CommanderSO[] all = Resources.LoadAll<CommanderSO>("Commanders");
        if (all == null || all.Length == 0)
            return null;

        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].commanderId == id)
                return all[i];
        }

        return all[0];
    }
}
