using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Persiste el mazo personalizado del jugador en PlayerPrefs y lo aplica a SelectedDeckSession.
/// </summary>
public static class CustomDeckService
{
    private const string CustomDeckKey = "CommandGrid_CustomDeck";

    public static bool HasCustomDeck => !string.IsNullOrEmpty(PlayerPrefs.GetString(CustomDeckKey, string.Empty));

    public static void SaveCustomDeck(List<CardSO> cards, string deckName = "Mazo Personalizado")
    {
        if (cards == null) return;

        var names = new List<string>();
        for (int i = 0; i < cards.Count; i++)
        {
            if (cards[i] != null)
                names.Add(cards[i].cardName);
        }

        PlayerPrefs.SetString(CustomDeckKey, string.Join("|", names));
        PlayerPrefs.Save();

        SelectedDeckSession.SetCustomDeck(deckName, cards);
    }

    public static List<CardSO> LoadCustomDeck()
    {
        string raw = PlayerPrefs.GetString(CustomDeckKey, string.Empty);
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
            if (byName.TryGetValue(names[i], out CardSO c))
                result.Add(c);
        }

        return result;
    }
}
